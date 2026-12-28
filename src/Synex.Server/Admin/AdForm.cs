using Synex.Server.Ads;
using Synex.Server.Data;

namespace Synex.Server.Admin;

/// <summary>
/// What an admin types for an ad. Dates are whole UTC days and the end day is
/// included.
/// </summary>
public sealed class AdForm
{
    public string? Title { get; set; }

    public string? ImageUrl { get; set; }

    public string? TargetUrl { get; set; }

    public bool IsActive { get; set; }

    public DateOnly? StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public static AdForm From(Ad ad) => new()
    {
        Title = ad.Title,
        ImageUrl = ad.ImageUrl,
        TargetUrl = ad.TargetUrl,
        IsActive = ad.IsActive,
        StartDate = ad.StartsAtUtc is { } start ? DateOnly.FromDateTime(start.UtcDateTime) : null,
        EndDate = ad.EndsAtUtc is { } end ? DateOnly.FromDateTime(end.UtcDateTime).AddDays(-1) : null,
    };

    /// <summary>Persian messages for the problems; empty if the form can be saved.</summary>
    public IReadOnlyList<string> Validate()
    {
        var errors = new List<string>();

        if (Title?.Trim() is not { Length: > 0 and <= 100 })
        {
            errors.Add("عنوان لازم است و حداکثر ۱۰۰ نویسه دارد.");
        }

        if (!IsValidUrl(ImageUrl))
        {
            errors.Add("نشانی تصویر باید با https شروع شود.");
        }

        if (!IsValidUrl(TargetUrl))
        {
            errors.Add("نشانی مقصد باید با https شروع شود.");
        }

        if (StartDate is { Year: < 2000 or > 2100 } || EndDate is { Year: < 2000 or > 2100 })
        {
            errors.Add("سال تاریخ باید بین ۲۰۰۰ تا ۲۱۰۰ باشد.");
        }
        else if (EndDate < StartDate)
        {
            errors.Add("تاریخ پایان پیش از تاریخ شروع است.");
        }

        return errors;
    }

    /// <summary>Call only after <see cref="Validate"/> found nothing.</summary>
    public void ApplyTo(Ad ad)
    {
        ad.Title = Title!.Trim();
        ad.ImageUrl = ImageUrl!.Trim();
        ad.TargetUrl = TargetUrl!.Trim();
        ad.IsActive = IsActive;
        ad.StartsAtUtc = StartDate is { } start ? Midnight(start) : null;
        ad.EndsAtUtc = EndDate is { } end ? Midnight(end.AddDays(1)) : null;
    }

    private static bool IsValidUrl(string? url) =>
        url?.Trim() is { Length: <= 2048 } text && AdsService.IsSafeUrl(text);

    private static DateTimeOffset Midnight(DateOnly day) => new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
