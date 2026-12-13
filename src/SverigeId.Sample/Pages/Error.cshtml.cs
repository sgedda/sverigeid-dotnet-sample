using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SverigeId.Sample.Pages;

public class ErrorModel : PageModel
{
    public string Message { get; private set; } = "Okänt fel";

    public void OnGet(string? message)
    {
        if (!string.IsNullOrWhiteSpace(message))
        {
            Message = message;
        }
    }
}
