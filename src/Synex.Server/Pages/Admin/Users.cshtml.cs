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

    public async Task<IActionResult> OnPostPlanAsync(
        Guid userId, int planId, DateOnly? lastDay, CancellationToken cancellationToken)
    {
        // A date the binder could not read must not become "no end".
        var saved = ModelState.IsValid && await data.SetUserPlanAsync(userId, planId, lastDay, cancellationToken);
        Message = saved ? "پلن ذخیره شد." : "پلن ذخیره نشد؛ تاریخ پایان باید در آینده باشد.";

        return RedirectToPage(new { q = Search, n = Number });
    }
}
