using Synex.Server.Admin;
using Synex.Server.Data;
using Xunit;

namespace Synex.Tests.Server;

public sealed class AdFormTests
{
    private static AdForm Valid() => new()
    {
        Title = " ad ",
        ImageUrl = "https://example.com/a.png",
        TargetUrl = "https://example.com",
        StartDate = new DateOnly(2026, 1, 1),
        EndDate = new DateOnly(2026, 1, 1),
    };

    [Fact]
    public void ApplyTo_CoversTheWholeEndDayAndRoundTrips()
    {
        var ad = new Ad { Title = "", ImageUrl = "", TargetUrl = "" };
        var form = Valid();
        Assert.Empty(form.Validate());

        form.ApplyTo(ad);

        Assert.Equal("ad", ad.Title);
        Assert.Equal(TimeSpan.FromDays(1), ad.EndsAtUtc - ad.StartsAtUtc);
        Assert.Equal(form.EndDate, AdForm.From(ad).EndDate);
    }

    [Fact]
    public void Validate_ReportsEveryProblem()
    {
        var form = Valid();
        form.Title = " ";
        form.ImageUrl = "http://example.com/a.png";
        form.TargetUrl = "javascript:alert(1)";
        form.EndDate = new DateOnly(2025, 12, 31);

        Assert.Equal(4, form.Validate().Count);
    }

    [Fact]
    public void Validate_RejectsDatesOutOfRange()
    {
        var form = Valid();
        form.EndDate = DateOnly.MaxValue;

        Assert.Single(form.Validate());
    }
}
