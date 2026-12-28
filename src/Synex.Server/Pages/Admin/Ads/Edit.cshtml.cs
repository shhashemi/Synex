using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Synex.Server.Admin;
using Synex.Server.Data;

namespace Synex.Server.Pages.Admin.Ads;

public sealed class EditModel(SynexDbContext db) : PageModel
{
    /// <summary>The ad being edited; null while creating one.</summary>
    [BindProperty(SupportsGet = true)]
    public Guid? Id { get; set; }

    [BindProperty]
    public AdForm Form { get; set; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (Id is null)
        {
            Form.IsActive = true;
            return Page();
        }

        var ad = await db.Ads.AsNoTracking().FirstOrDefaultAsync(a => a.Id == Id, cancellationToken);
        if (ad is null)
        {
            return NotFound();
        }

        Form = AdForm.From(ad);
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        // A date the binder could not read must not be saved as "no date".
        Errors = ModelState.IsValid ? Form.Validate() : ["یکی از مقدارها خوانده نشد."];
        if (Errors.Count > 0)
        {
            return Page();
        }

        var ad = Id is null
            ? null
            : await db.Ads.FirstOrDefaultAsync(a => a.Id == Id, cancellationToken);
        if (Id is not null && ad is null)
        {
            return NotFound();
        }

        if (ad is null)
        {
            ad = new Ad { Title = string.Empty, ImageUrl = string.Empty, TargetUrl = string.Empty };
            db.Ads.Add(ad);
        }

        Form.ApplyTo(ad);
        await db.SaveChangesAsync(cancellationToken);

        return RedirectToPage("Index");
    }

    public async Task<IActionResult> OnPostDeleteAsync(bool confirm, CancellationToken cancellationToken)
    {
        if (!confirm)
        {
            return RedirectToPage(new { id = Id });
        }

        // The database removes the ad's events with it.
        await db.Ads.Where(a => a.Id == Id).ExecuteDeleteAsync(cancellationToken);

        return RedirectToPage("Index");
    }
}
