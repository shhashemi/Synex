using Synex.Core.Formatting;
using Xunit;

namespace Synex.Tests.Formatting;

public sealed class JalaliDateServiceTests
{
    private static readonly TimeZoneInfo Tehran = TimeZoneInfo.CreateCustomTimeZone(
        "Test/Tehran", new TimeSpan(3, 30, 0), "Test Tehran", "Test Tehran");

    private readonly JalaliDateService _service = new(Tehran);

    [Theory]
    [InlineData(2024, 3, 20, "۱۴۰۳/۰۱/۰۱")]
    [InlineData(2025, 3, 20, "۱۴۰۳/۱۲/۳۰")]
    [InlineData(2025, 3, 21, "۱۴۰۴/۰۱/۰۱")]
    [InlineData(2026, 12, 27, "۱۴۰۵/۱۰/۰۶")]
    public void FormatShortDate_ConvertsToJalali(int year, int month, int day, string expected)
    {
        var value = new DateTimeOffset(year, month, day, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(expected, _service.FormatShortDate(value));
    }

    [Fact]
    public void FormatLongDate_UsesPersianDayAndMonthNames()
    {
        var value = new DateTimeOffset(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal("یکشنبه ۶ دی ۱۴۰۵", _service.FormatLongDate(value));
    }

    [Fact]
    public void FormatDateTime_AppliesTimeZoneAcrossMidnight()
    {
        var value = new DateTimeOffset(2024, 3, 19, 21, 0, 0, TimeSpan.Zero);

        Assert.Equal("۱۴۰۳/۰۱/۰۱ ۰۰:۳۰", _service.FormatDateTime(value));
    }
}
