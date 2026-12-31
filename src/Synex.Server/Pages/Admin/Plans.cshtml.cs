using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Admin;
using Synex.Server.Data;

namespace Synex.Server.Pages.Admin;

public sealed class PlansModel(SynexDbContext db, AdminData data) : PageModel
{
    public IReadOnlyList<Plan> Plans { get; private set; } = [];

    [TempData]
    public string? Message { get; set; }

    public async Task OnGetAsync(CancellationToken cancellationToken) =>
        Plans = await db.Plans.AsNoTracking().OrderBy(p => p.Id).ToListAsync(cancellationToken);

    public async Task<IActionResult> OnPostSaveAsync(
        int id, int maxProfiles, int maxGameAccounts, bool showsAds, CancellationToken cancellationToken)
    {
        var saved = ModelState.IsValid
            && await data.SetPlanLimitsAsync(id, maxProfiles, maxGameAccounts, showsAds, cancellationToken);
        Message = saved ? "محدودیت‌ها ذخیره شد." : "مقدارها پذیرفته نشدند.";

        return RedirectToPage();
    }
}
