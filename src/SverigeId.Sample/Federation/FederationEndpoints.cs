using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Federation;

public static class FederationEndpoints
{
    public static IEndpointRouteBuilder MapSwedenConnectFederation(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/.well-known/openid-federation", (EntityStatementService statements) =>
        {
            if (!statements.IsEnabled)
            {
                return Results.NotFound(new
                {
                    error = "federation_disabled",
                    message = "Enable SwedenConnect:Federation:Enabled to publish an entity configuration. " +
                              "Alternatively register metadata in the Sweden Connect portal (hosted EC)."
                });
            }

            var jwt = statements.CreateEntityStatement();
            return Results.Content(jwt, SwedenConnectConstants.OpenIdFederationContentType);
        });

        endpoints.MapGet("/jwks", (EntityStatementService statements) =>
        {
            var jwks = statements.CreatePublicJwks();
            return Results.Json(new
            {
                keys = jwks.Keys.Select(k =>
                {
                    var o = new Dictionary<string, string?>
                    {
                        ["kty"] = k.Kty,
                        ["kid"] = k.Kid,
                        ["use"] = k.Use,
                        ["alg"] = k.Alg
                    };
                    if (k.Kty == "RSA")
                    {
                        o["n"] = k.N;
                        o["e"] = k.E;
                    }
                    else if (k.Kty == "EC")
                    {
                        o["crv"] = k.Crv;
                        o["x"] = k.X;
                        o["y"] = k.Y;
                    }

                    return o;
                })
            });
        });

        return endpoints;
    }
}
