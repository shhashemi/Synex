<p align="center"><img src="docs/assets/synex-icon-128.png" alt="Synex" width="96" height="96" /></p>

# Synex

Synex یک اپلیکیشن دسکتاپ ویندوزی به‌همراه یک بک‌اند است که به گیمرها اجازه
می‌دهد تنظیمات بازی‌هایشان را با نام دلخواه ذخیره، مشاهده، اشتراک‌گذاری و
روی اکانت‌ها/سیستم‌های دیگر اعمال کنند. بازی‌های اولیه: Counter-Strike 2 و
Rainbow Six Siege.

## امکانات

- خواندن و اعمال انتخابی (تری‌استیت) تنظیمات بازی، با پیش‌نمایش تفاوت‌ها
  قبل از اعمال و پشتیبان‌گیری خودکار.
- ذخیره و مدیریت چند پروفایل تنظیمات به‌صورت محلی، بدون نیاز به سرور.
- اشتراک‌گذاری یک پروفایل با کد کوتاه بین دو کاربر، با حذف خودکار داده‌های
  شخصی (نام اکانت، شناسه‌ها) پیش از آپلود.
- ورود با ایمیل (کد یک‌بارمصرف) یا گوگل و همگام‌سازی پروفایل‌ها بین سیستم‌ها.
- به‌روزرسانی خودکار کلاینت (Velopack) و دریافت امضاشده‌ی تعریف بازی‌های جدید.
- کاملاً راست‌چین و فارسی، شامل تاریخ شمسی.

## توسعه

```
dotnet build                                  # کل سالوشن
dotnet test tests/Synex.Tests                 # تست‌های واحد (چندپلتفرمی)
dotnet run --project src/Synex.Probe -- --steam-path "..."   # فقط ویندوز
dotnet run --project src/Synex.Client          # فقط ویندوز (WPF)
dotnet run --project src/Synex.Server          # لینوکس/ویندوز (ASP.NET Core)
```

`Synex.Core` بدون وابستگی به ویندوز است و روی هر پلتفرمی بیلد و تست می‌شود؛
`Synex.Client` فقط روی ویندوز اجرا می‌شود. برای افزودن یک بازی جدید
[`docs/ADDING-A-GAME.md`](docs/ADDING-A-GAME.md) را ببینید.

## مستندات

- [`docs/SPEC.md`](docs/SPEC.md) — مشخصات کامل محصول
- [`docs/PLAN.md`](docs/PLAN.md) — نقشه گام‌به‌گام ساخت
- [`docs/PROGRESS.md`](docs/PROGRESS.md) — وضعیت فعلی و گام بعدی
- [`docs/ASSETS.md`](docs/ASSETS.md) — فایل‌های باینری پروژه (آیکون، فونت) و منبع هرکدام
- [`docs/ADDING-A-GAME.md`](docs/ADDING-A-GAME.md) — افزودن یک بازی پشتیبانی‌شده‌ی جدید
- [`docs/TEST-CHECKLIST.md`](docs/TEST-CHECKLIST.md) — چک‌لیست تست دستی کلاینت
- [`docs/SECURITY-CHECKLIST.md`](docs/SECURITY-CHECKLIST.md) — چک‌لیست امنیت و QA پیش از انتشار
- [`docs/UPDATING.fa.md`](docs/UPDATING.fa.md) — ساخت، امضا، انتشار و بازگردانی نسخه
- [`docs/DEPLOY.md`](docs/DEPLOY.md) — استقرار سرور روی لینوکس (Docker/systemd)

## ساختار مخزن

```
src/Synex.Core    کتابخانه هسته، بدون وابستگی به ویندوز
src/Synex.Shared   مدل‌های مشترک بین کلاینت و سرور (DTO، شمای تعریف بازی)
src/Synex.Client   اپلیکیشن ویندوزی (WPF)
src/Synex.Server   بک‌اند (ASP.NET Core)
src/Synex.Probe    ابزار کنسولی تشخیص مسیرهای نصب بازی
tests/Synex.Tests  تست‌های واحد
data/definitions   تعریف‌های JSON بازی‌ها
data/catalog       کاتالوگ فارسی تنظیمات شناخته‌شده
deploy/            فایل‌های استقرار سرور (Docker، nginx، systemd)
docs/              مستندات پروژه
```

## وضعیت

فازهای A تا H (پایه، موتور هسته، پشتیبانی بازی‌های واقعی، پوسته کلاینت،
صفحات آفلاین، سرور، کلاینت آنلاین، انتشار) کامل شده‌اند؛ کلاینت هنوز روی یک
PC واقعی اجرا نشده و سرور هنوز با کلاینت واقعی تست نشده — پیش از استقرار
واقعی، [`docs/SECURITY-CHECKLIST.md`](docs/SECURITY-CHECKLIST.md) و موارد
VERIFY در [`docs/PROGRESS.md`](docs/PROGRESS.md) را مرور کنید.
