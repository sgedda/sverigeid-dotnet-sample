using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SverigeId.Sample.Authentication;

namespace SverigeId.Sample.Pages;

[Authorize]
public class ClaimsModel : PageModel
{
    public string? Acr { get; private set; }
    public string? NationalId { get; private set; }
    public IReadOnlyList<Claim> Claims { get; private set; } = [];

    public void OnGet()
    {
        Acr = User.FindFirst("acr")?.Value;
        NationalId = ClaimMapping.GetNationalIdentityNumber(User);
        Claims = User.Claims
            .OrderBy(c => c.Type, StringComparer.Ordinal)
            .ThenBy(c => c.Value, StringComparer.Ordinal)
            .ToList();
    }
}
