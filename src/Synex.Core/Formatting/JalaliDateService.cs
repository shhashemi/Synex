using System.Globalization;

namespace Synex.Core.Formatting;

/// <summary>Formats instants as Persian (Jalali / Solar Hijri) dates with Persian digits, for UI text.</summary>
public interface IJalaliDateService
{
    /// <summary>Numeric date, e.g. 1405/10/06 (in Persian digits).</summary>
    string FormatShortDate(DateTimeOffset value);

    /// <summary>Weekday, day, month name and year.</summary>
    string FormatLongDate(DateTimeOffset value);

    /// <summary>Numeric date followed by the 24-hour time.</summary>
    string FormatDateTime(DateTimeOffset value);
}

/// <summary>
/// Uses <see cref="PersianCalendar"/> explicitly, so the output does not depend
/// on the current culture or the operating system's calendar settings.
/// </summary>
public sealed class JalaliDateService : IJalaliDateService
{
    private static readonly PersianCalendar Calendar = new();

    private static readonly string[] MonthNames =
    {
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    };

    // Indexed by System.DayOfWeek (Sunday = 0).
    private static readonly string[] DayNames =
    {
        "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه",
    };

    private readonly TimeZoneInfo _timeZone;

    /// <summary>Displays dates in the machine's local time zone.</summary>
    public JalaliDateService()
        : this(TimeZoneInfo.Local)
    {
    }

    public JalaliDateService(TimeZoneInfo timeZone)
    {
        _timeZone = timeZone ?? throw new ArgumentNullException(nameof(timeZone));
    }

    public string FormatShortDate(DateTimeOffset value) => ToPersianDigits(ShortDate(ToLocal(value)));

    public string FormatLongDate(DateTimeOffset value)
    {
        var local = ToLocal(value);
        var month = MonthNames[Calendar.GetMonth(local) - 1];
        var text = string.Create(
            CultureInfo.InvariantCulture,
            $"{DayNames[(int)local.DayOfWeek]} {Calendar.GetDayOfMonth(local)} {month} {Calendar.GetYear(local)}");
        return ToPersianDigits(text);
    }

    public string FormatDateTime(DateTimeOffset value)
    {
        var local = ToLocal(value);
        var time = local.ToString("HH:mm", CultureInfo.InvariantCulture);
        return ToPersianDigits($"{ShortDate(local)} {time}");
    }

    private DateTime ToLocal(DateTimeOffset value) => TimeZoneInfo.ConvertTime(value, _timeZone).DateTime;

    private static string ShortDate(DateTime local) => string.Create(
        CultureInfo.InvariantCulture,
        $"{Calendar.GetYear(local):0000}/{Calendar.GetMonth(local):00}/{Calendar.GetDayOfMonth(local):00}");

    private static string ToPersianDigits(string text) => string.Create(text.Length, text, static (span, source) =>
    {
        for (var i = 0; i < source.Length; i++)
        {
            var c = source[i];
            span[i] = c is >= '0' and <= '9' ? (char)('\u06F0' + (c - '0')) : c;
        }
    });
}
