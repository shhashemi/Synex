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
        ["Welcome.Title"] = "به سینکس خوش آمدید",
        ["Welcome.Steps"] = "۱. بازی و حساب را انتخاب کنید.\n"
            + "۲. در «تنظیمات بازی» تنظیمات فعلی را ببینید و به‌صورت پروفایل ذخیره کنید.\n"
            + "۳. در «پروفایل‌ها» یک پروفایل را روی حساب انتخاب‌شده اعمال کنید. پیش از آن بازی و لانچر را ببندید.\n"
            + "پیش از هر تغییر پشتیبان گرفته می‌شود. همه‌چیز روی همین کامپیوتر می‌ماند و به اینترنت نیاز ندارد.",
        ["Welcome.Dismiss"] = "متوجه شدم",
        ["Nav.Home"] = "خانه",
        ["Nav.Settings"] = "تنظیمات برنامه",
        ["Nav.Current"] = "تنظیمات بازی",
        ["Picker.Games"] = "بازی‌ها",
        ["Picker.Accounts"] = "حساب‌ها",
        ["Picker.Refresh"] = "جستجوی دوباره",
        ["Picker.Installed"] = "نصب شده",
        ["Picker.NotInstalled"] = "محل نصب پیدا نشد",
        ["Picker.HasSettings"] = "فایل تنظیمات موجود است",
        ["Picker.NoSettings"] = "فایل تنظیماتی پیدا نشد",
        ["Picker.NoAccounts"] = "حسابی پیدا نشد. یک بار بازی را اجرا کنید و دوباره جستجو کنید.",
        ["Picker.ChooseAccount"] = "یک حساب را انتخاب کنید.",
        ["Picker.Selected"] = "حساب انتخاب شد. برای دیدن تنظیمات، «تنظیمات بازی» را باز کنید.",
        ["Viewer.Search"] = "جستجو",
        ["Viewer.Refresh"] = "خواندن دوباره",
        ["Viewer.NoSelection"] = "ابتدا در «خانه» یک بازی و حساب را انتخاب کنید.",
        ["Viewer.Empty"] = "تنظیمی پیدا نشد.",
        ["Viewer.NoMatch"] = "موردی مطابق جستجو پیدا نشد.",
        ["Viewer.Failed"] = "خواندن تنظیمات انجام نشد.",
        ["Viewer.SomeFailed"] = "بعضی از فایل‌های تنظیمات خوانده نشدند.",
        ["Viewer.MachineSpecific"] = "وابسته به این کامپیوتر",
        ["Viewer.SaveProfile"] = "ذخیره‌ی پروفایل",
        ["Save.Title"] = "ذخیره‌ی پروفایل",
        ["Save.Name"] = "نام پروفایل",
        ["Save.PrivacyNote"] = "اطلاعات شخصی، مثل نام بازیکن و دستگاه‌های صدا، ذخیره نمی‌شود.",
        ["Save.Confirm"] = "ذخیره",
        ["Save.Cancel"] = "انصراف",
        ["Save.Done"] = "پروفایل ذخیره شد.",
        ["Save.Failed"] = "ذخیره‌ی پروفایل انجام نشد.",
        ["Nav.Profiles"] = "پروفایل‌ها",
        ["Library.Rename"] = "تغییر نام",
        ["Library.Delete"] = "حذف",
        ["Library.ConfirmDelete"] = "پروفایل «{0}» برای همیشه حذف شود؟",
        ["Library.Empty"] = "هنوز پروفایلی ذخیره نشده است.",
        ["Library.Failed"] = "کار روی پروفایل‌ها انجام نشد.",
        ["Library.Apply"] = "اعمال…",
        ["Apply.Title"] = "انتخاب تنظیمات برای اعمال",
        ["Apply.Back"] = "بازگشت",
        ["Apply.Target"] = "مقصد: {0}، حساب {1}",
        ["Apply.Count"] = "{0} مورد از {1} انتخاب شده است.",
        ["Apply.NeedAccount"] = "ابتدا در «خانه» حسابی از بازی همین پروفایل را انتخاب کنید.",
        ["Apply.Expand"] = "باز و بسته کردن {0}",
        ["Apply.Failed"] = "این پروفایل خوانده نشد.",
        ["Apply.Preview"] = "پیش‌نمایش تغییرات",
        ["Diff.Title"] = "پیش‌نمایش تغییرات",
        ["Diff.Setting"] = "تنظیم",
        ["Diff.Current"] = "مقدار فعلی",
        ["Diff.New"] = "مقدار پروفایل",
        ["Diff.Summary"] = "{0} تنظیم تغییر می‌کند و {1} تنظیم از قبل یکسان است.",
        ["Diff.Missing"] = "در مقصد وجود ندارد؛ نوشته نمی‌شود",
        ["Diff.MissingCount"] = "{0} تنظیم در مقصد وجود ندارد و نوشته نمی‌شود.",
        ["Diff.Failed"] = "پیش‌نمایش ساخته نشد.",
        ["Run.Apply"] = "اعمال تنظیمات",
        ["Run.CloudWarning"] = "همگام‌سازی ابری استیم یا یوبی‌سافت ممکن است تغییرات را بازنویسی کند.",
        ["Run.Confirm"] = "{0} تنظیم تغییر می‌کند. پیش از تغییر پشتیبان گرفته می‌شود. ادامه می‌دهید؟",
        ["Run.Stage.CheckingProcesses"] = "بررسی برنامه‌های باز...",
        ["Run.Stage.ReadingFiles"] = "خواندن فایل‌ها...",
        ["Run.Stage.Writing"] = "پشتیبان‌گیری و نوشتن...",
        ["Run.Blocked"] = "ابتدا این برنامه‌ها را ببندید و دوباره تلاش کنید: {0}",
        ["Run.NoChanges"] = "تغییری لازم نبود.",
        ["Run.Done"] = "تنظیمات اعمال شد. پشتیبان: {0}",
        ["Run.Partial"] = "بعضی از فایل‌ها نوشته نشدند. پشتیبان: {0}",
        ["Run.Error"] = "اعمال انجام نشد. ممکن است فایلی خوانده یا نوشته نشده باشد.",
        ["Nav.Backups"] = "پشتیبان‌ها",
        ["Backups.Restore"] = "بازیابی",
        ["Backups.Details"] = "حساب {0} · {1} فایل",
        ["Backups.Confirm"] = "فایل‌ها به وضعیت «{0}» برمی‌گردند. از وضعیت فعلی پشتیبان گرفته می‌شود. ادامه می‌دهید؟",
        ["Backups.Empty"] = "هنوز پشتیبانی ساخته نشده است.",
        ["Backups.Done"] = "بازیابی انجام شد.",
        ["Backups.Failed"] = "کار روی پشتیبان‌ها کامل انجام نشد.",
        ["Category.All"] = "همه",
        ["Category.KeyBindings"] = "کلیدها",
        ["Category.Video"] = "تصویر",
        ["Category.Audio"] = "صدا",
        ["Category.Mouse"] = "ماوس",
        ["Category.CrosshairGameplay"] = "نشانه و بازی",
        ["Category.Other"] = "سایر / پیشرفته",
        ["Picker.Failed"] = "جستجوی بازی‌ها انجام نشد.",
        ["Settings.Appearance"] = "ظاهر",
        ["Settings.Light"] = "ظاهر سبک",
        ["Settings.LightNote"] = "سایه‌ها و انیمیشن‌ها خاموش می‌شوند.",
        ["Settings.Paths"] = "مسیر پوشه‌ها",
        ["Settings.PathsNote"] = "خالی یعنی تشخیص خودکار. فقط اگر بازی یا حساب پیدا نشد پر کنید.",
        ["Settings.SteamPath"] = "پوشه‌ی نصب استیم",
        ["Settings.R6Path"] = "پوشه‌ی Rainbow Six - Siege در اسناد",
        ["Settings.Browse"] = "انتخاب پوشه…",
        ["Settings.SavePaths"] = "ذخیره‌ی مسیرها",
        ["Settings.Saved"] = "مسیرها ذخیره شدند.",
        ["Settings.BadPath"] = "این پوشه پیدا نشد. مسیر کامل یک پوشه‌ی موجود را وارد کنید.",
        ["Settings.SaveFailed"] = "تنظیمات ذخیره نشد.",
        ["Settings.Language"] = "زبان",
        ["Settings.LanguageNote"] = "فارسی (زبان‌های دیگر بعداً اضافه می‌شوند)",
    };

    public CultureInfo CurrentCulture => Culture;

    public FlowDirection FlowDirection => FlowDirection.RightToLeft;

    public string GetString(string key) => Strings.TryGetValue(key, out var value) ? value : key;
}
