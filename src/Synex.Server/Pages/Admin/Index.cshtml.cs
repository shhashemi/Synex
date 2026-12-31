using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Synex.Server.Admin;

namespace Synex.Server.Pages.Admin;

public sealed class IndexModel(AdminData data) : PageModel
{
    public AdminStats Stats { get; private set; } = new(0, 0, 0, 0, 0, 0);

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Stats = await data.GetStatsAsync(cancellationToken);

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync(AdminAuth.Scheme);
        return RedirectToPage("/Admin/Login");
    }
}
