using System.Globalization;
using System.Windows;

namespace Synex.Client.Localization;

/// <summary>
/// Only implementation for now: a fixed Persian string table. Strings are
/// added here as later steps need them (step D2's theme, D4's shell, ...);
/// nothing elsewhere should hold a literal UI string.
/// </summary>
public sealed class PersianLocalizationService : ILocalizationService
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("fa-IR");

    private static readonly Dictionary<string, string> Strings = new(StringComparer.Ordinal)
    {
        ["AppTitle"] = "سینکس",
        ["Loading"] = "در حال بارگذاری...",
        ["Error.Title"] = "خطای سینکس",
        ["Error.Message"] = "خطای پیش‌بینی‌نشده‌ای رخ داد. جزئیات در این فایل ثبت شد:",
        ["Nav.Home"] = "خانه",
        ["Nav.Settings"] = "تنظیمات",
        ["Page.Home.Description"] = "به سینکس خوش آمدید. انتخاب بازی و حساب به‌زودی در اینجا قرار می‌گیرد.",
        ["Page.Settings.Description"] = "تنظیمات برنامه به‌زودی در اینجا قرار می‌گیرد.",
    };

    public CultureInfo CurrentCulture => Culture;

    public FlowDirection FlowDirection => FlowDirection.RightToLeft;

    public string GetString(string key) => Strings.TryGetValue(key, out var value) ? value : key;
}
