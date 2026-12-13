using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace SverigeId.Sample.Authentication;

public static class SwedenConnectAuthExtensions
{
    public static IServiceCollection AddSwedenConnectAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<SwedenConnectOptions>()
            .Bind(configuration.GetSection(SwedenConnectOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.PrivateKeyPem) || !string.IsNullOrWhiteSpace(o.PrivateKeyPath),
                "SwedenConnect:PrivateKeyPem or SwedenConnect:PrivateKeyPath is required.")
            .ValidateOnStart();

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<SwedenConnectOptions>>().Value;
            return SigningKeyLoader.Load(options.PrivateKeyPem, options.PrivateKeyPath, options.KeyId);
        });

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<SwedenConnectOptions>>().Value;
            var key = sp.GetRequiredService<SecurityKey>();
            return new ClientAssertionFactory(key, options.TokenEndpointAuthSigningAlg);
        });

        services.AddHttpClient(nameof(SignedUserInfoValidator));
        services.AddSingleton<SignedUserInfoValidator>();

        services
            .AddAuthentication(o =>
            {
                o.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                o.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
            })
            .AddCookie(o =>
            {
                o.Cookie.Name = "sverigeid.sample";
                o.SlidingExpiration = true;
            })
            .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, _ => { });

        services.AddSingleton<IConfigureOptions<OpenIdConnectOptions>, SwedenConnectOpenIdConnectSetup>();

        return services;
    }
}

internal sealed class SwedenConnectOpenIdConnectSetup : IConfigureNamedOptions<OpenIdConnectOptions>
{
    private readonly SwedenConnectOptions _options;
    private readonly ClientAssertionFactory _assertions;
    private readonly SignedUserInfoValidator _userInfo;
    private readonly ILogger<SwedenConnectOpenIdConnectSetup> _logger;

    public SwedenConnectOpenIdConnectSetup(
        IOptions<SwedenConnectOptions> options,
        ClientAssertionFactory assertions,
        SignedUserInfoValidator userInfo,
        ILogger<SwedenConnectOpenIdConnectSetup> logger)
    {
        _options = options.Value;
        _assertions = assertions;
        _userInfo = userInfo;
        _logger = logger;
    }

    public void Configure(OpenIdConnectOptions options) =>
        Configure(OpenIdConnectDefaults.AuthenticationScheme, options);

    public void Configure(string? name, OpenIdConnectOptions options)
    {
        if (!string.Equals(name, OpenIdConnectDefaults.AuthenticationScheme, StringComparison.Ordinal))
        {
            return;
        }

        options.Authority = _options.Authority;
        options.ClientId = _options.ClientId;
        options.ResponseType = OpenIdConnectResponseType.Code;
        // SverigeID announces only response_mode=query (not form_post).
        options.ResponseMode = OpenIdConnectResponseMode.Query;
        options.UsePkce = true;
        options.SaveTokens = true;
        options.MapInboundClaims = false;
        // Custom signed UserInfo validation replaces the built-in fetch.
        options.GetClaimsFromUserInfoEndpoint = false;
        options.RequireHttpsMetadata = true;
        options.CallbackPath = "/signin-oidc";
        options.SignedOutCallbackPath = "/signout-callback-oidc";
        options.PushedAuthorizationBehavior = PushedAuthorizationBehavior.Disable;

        options.Scope.Clear();
        options.Scope.Add("openid");
        options.Scope.Add(SwedenConnectConstants.ScopeNaturalPersonNumber);
        options.Scope.Add(SwedenConnectConstants.ScopeNaturalPersonInfo);

        ClaimMapping.ConfigureSwedenConnectClaimActions(options);

        options.TokenValidationParameters.NameClaimType = "name";
        options.TokenValidationParameters.ClockSkew = TimeSpan.FromMinutes(1);
        options.TokenValidationParameters.ValidAlgorithms =
        [
            SecurityAlgorithms.EcdsaSha384,
            SecurityAlgorithms.EcdsaSha256,
            SecurityAlgorithms.EcdsaSha512,
            SecurityAlgorithms.RsaSha256,
            SecurityAlgorithms.RsaSha384,
            SecurityAlgorithms.RsaSha512,
            SecurityAlgorithms.RsaSsaPssSha256,
            SecurityAlgorithms.RsaSsaPssSha384,
            SecurityAlgorithms.RsaSsaPssSha512
        ];

        options.Events = new OpenIdConnectEvents
        {
            OnRedirectToIdentityProvider = ctx =>
            {
                if (_options.RequestAcrAsEssential)
                {
                    // Essential acr via claims parameter (Swedish OIDC Profile §2.1.6).
                    // Do not also send acr_values when using claims.
                    var claims = JsonSerializer.Serialize(new
                    {
                        id_token = new
                        {
                            acr = new
                            {
                                essential = true,
                                values = new[] { _options.RequiredAcr }
                            }
                        }
                    });
                    ctx.ProtocolMessage.SetParameter("claims", claims);
                }
                else
                {
                    ctx.ProtocolMessage.AcrValues = _options.RequiredAcr;
                }

                return Task.CompletedTask;
            },

            OnAuthorizationCodeReceived = async ctx =>
            {
                // Options.Configuration is null when Authority discovery is used.
                var oidcConfig = await ctx.Options.ConfigurationManager!
                    .GetConfigurationAsync(ctx.HttpContext.RequestAborted);
                var tokenEndpoint = oidcConfig.TokenEndpoint
                    ?? throw new InvalidOperationException("OP discovery did not return token_endpoint.");

                var assertion = _assertions.Create(ctx.Options.ClientId!, tokenEndpoint);
                ctx.TokenEndpointRequest!.ClientAssertionType =
                    SwedenConnectConstants.PrivateKeyJwtAssertionType;
                ctx.TokenEndpointRequest.ClientAssertion = assertion;
            },

            OnTokenValidated = async ctx =>
            {
                var identity = (ClaimsIdentity)ctx.Principal!.Identity!;

                // Default ClaimActions delete acr; restore it from the validated ID token.
                if (ctx.SecurityToken is JwtSecurityToken jwt)
                {
                    var tokenAcr = jwt.Claims.FirstOrDefault(c => c.Type == "acr")?.Value;
                    if (!string.IsNullOrEmpty(tokenAcr) && identity.FindFirst("acr") is null)
                    {
                        identity.AddClaim(new Claim("acr", tokenAcr));
                    }
                }

                try
                {
                    AcrAssurance.EnsureRequiredAcr(ctx.Principal, _options.RequiredAcr);
                }
                catch (InvalidOperationException ex)
                {
                    ctx.Fail(ex.Message);
                    return;
                }

                if (!_options.ValidateSignedUserInfo)
                {
                    return;
                }

                var accessToken = ctx.TokenEndpointResponse?.AccessToken;
                if (string.IsNullOrEmpty(accessToken))
                {
                    _logger.LogWarning("No access token available; skipping UserInfo.");
                    return;
                }

                var oidcConfig = await ctx.Options.ConfigurationManager!
                    .GetConfigurationAsync(ctx.HttpContext.RequestAborted);

                try
                {
                    var userInfoClaims = await _userInfo.FetchAndValidateAsync(
                        oidcConfig,
                        accessToken,
                        expectedAudience: ctx.Options.ClientId!,
                        ctx.HttpContext.RequestAborted);
                    ClaimMapping.MergeUniqueClaims(identity, userInfoClaims);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Signed UserInfo validation failed.");
                    ctx.Fail("UserInfo validation failed: " + ex.Message);
                }
            },

            OnRemoteFailure = ctx =>
            {
                _logger.LogError(ctx.Failure, "Sweden Connect remote authentication failed.");
                ctx.Response.Redirect("/Error?message=" + Uri.EscapeDataString(ctx.Failure?.Message ?? "remote_failure"));
                ctx.HandleResponse();
                return Task.CompletedTask;
            }
        };
    }
}
