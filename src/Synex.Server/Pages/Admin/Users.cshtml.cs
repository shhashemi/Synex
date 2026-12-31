using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Synex.Core.Formatting;
using Synex.Server.Admin;

namespace Synex.Server.Pages.Admin;

public sealed class UsersModel(AdminData data) : PageModel
{
    public static readonly JalaliDateService Dates = new(TimeZoneInfo.Utc);

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? Search { get; set; }

    [BindProperty(SupportsGet = true, Name = "n")]
    public int Number { get; set; } = 1;

    public IReadOnlyList<AdminUserRow> Rows { get; private set; } = [];

    public bool HasMore { get; private set; }

    [TempData]
    public string? Message { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Number = Math.Max(Number, 1);
        (Rows, HasMore) = await data.FindUsersAsync(Search, Number, cancellationToken);
    }
}
