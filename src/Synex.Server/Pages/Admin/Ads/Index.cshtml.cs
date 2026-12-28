using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Synex.Core.Formatting;
using Synex.Server.Data;

namespace Synex.Server.Pages.Admin.Ads;

public sealed record AdRow(Guid Id, string Title, string Status, string Period, bool IsActive, int Impressions, int Clicks);

public sealed class IndexModel(SynexDbContext db, TimeProvider time) : PageModel
{
    // UTC, matching how AdForm reads the typed days.
    private static readonly JalaliDateService Dates = new(TimeZoneInfo.Utc);

    public IReadOnlyList<AdRow> Rows { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var ads = await db.Ads.AsNoTracking().OrderBy(a => a.Title).ToListAsync(cancellationToken);
        var counts = await db.AdEvents
            .GroupBy(e => new { e.AdId, e.Type })
            .Select(g => new { g.Key.AdId, g.Key.Type, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var byAd = counts.ToDictionary(c => (c.AdId, c.Type), c => c.Count);
        var now = time.GetUtcNow();

        Rows = ads.Select(ad => new AdRow(
            ad.Id,
            ad.Title,
            !ad.IsActive ? "خاموش"
                : ad.StartsAtUtc > now ? "زمان‌بندی‌شده"
                : ad.EndsAtUtc <= now ? "تمام‌شده"
                : "در حال نمایش",
            $"{Format(ad.StartsAtUtc)} تا {Format(ad.EndsAtUtc?.AddDays(-1))}",
            ad.IsActive,
            byAd.GetValueOrDefault((ad.Id, AdEventType.Impression)),
            byAd.GetValueOrDefault((ad.Id, AdEventType.Click)))).ToList();
    }

    public async Task<IActionResult> OnPostToggleAsync(Guid id, bool active, CancellationToken cancellationToken)
    {
        await db.Ads.Where(a => a.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.IsActive, active), cancellationToken);

        return RedirectToPage();
    }

    private static string Format(DateTimeOffset? value) => value is { } date ? Dates.FormatShortDate(date) : "—";
}
