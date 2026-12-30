using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Synex.Server.Pages;

/// <summary>Shown for error status codes, see <see cref="Errors.ErrorPages"/>.</summary>
// A failed POST is re-executed here, so no antiforgery check.
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class ErrorModel : PageModel
{
    public int Code { get; private set; }

    public void OnGet(int? code) => Show(code);

    public void OnPost(int? code) => Show(code);

    private void Show(int? code)
    {
        Code = code is >= 400 and <= 599 ? code.Value : 404;
        Response.StatusCode = Code;
    }
}
