# UI inventory

Mark `[x]` only after the item is redesigned and checked on its own.
Paths: W = `src/Synex.Server`, A = `src/Synex.Client`.

## Stack
.NET 8. Web: ASP.NET Core Razor Pages, plain CSS and JS, Vazirmatn. App: WPF,
MVVM (CommunityToolkit), DI, Velopack updates. Shared logic: `Synex.Core`,
`Synex.Shared`. Tests: xUnit (`tests/Synex.Tests`). CI: Linux + Windows on
push/PR to `dev` and `main`.

## Website (W)
Shared
- [ ] W01 Site layout: header, nav (incl. mobile menu), skip link, footer. `Pages/Shared/_SiteLayout.cshtml`, `wwwroot/js/site.js`
- [ ] W02 Hero artwork partial. `Pages/Shared/_HeroArt.cshtml`
- [ ] W03 Tokens, base, components (buttons, cards, forms, focus, empty state). `wwwroot/css/{tokens,site,components}.css`
- [ ] W04 Motion layer; no-JS and reduced motion. `css/motion.css`, `js/motion.js`

Home `/` (`Pages/Index.cshtml`, `css/landing.css`)
- [ ] W05 Hero and CTAs
- [ ] W06 Features
- [ ] W07 How it works
- [ ] W08 Supported games: CS2, R6, "more soon"; hover and reduced motion
- [ ] W09 Share by 6-digit code
- [ ] W10 FAQ (closed/open)

Other pages (`css/pages.css`)
- [ ] W11 `/download`: link available / no link yet. `Pages/Download.cshtml`
- [ ] W12 `/privacy`
- [ ] W13 `/terms`
- [ ] W14 `/tutorial`
- [ ] W15 `/error/{code}`: 404, 429, 5xx, other
- [ ] W16 Google sign-in browser result page: success, failure. `src/Synex.Core/Online/GoogleSignInFlow.cs`

Admin (`css/admin.css`)
- [ ] W17 Admin layout: header, nav, logout. `Pages/Shared/_AdminLayout.cshtml`
- [ ] W18 Login: email step, code step, error. `Pages/Admin/Login.cshtml`
- [ ] W19 Dashboard. `Pages/Admin/Index.cshtml`
- [ ] W20 Users: search, empty, table, paging. `Pages/Admin/Users.cshtml`
- [ ] W21 Ads list: empty, table, toggle. `Pages/Admin/Ads/Index.cshtml`
- [ ] W22 Ad form: new, edit, delete, validation. `Pages/Admin/Ads/Edit.cshtml`

Brand assets used as is: `wwwroot/img`, `favicon.ico`, `fonts`.

## Desktop app (A)
Shell (`MainWindow.xaml`)
- [ ] A01 Window, native caption buttons (right), LTR chrome / RTL content
- [ ] A02 Sidebar: brand, 6 nav items, active indicator
- [ ] A03 Sidebar status: version, update dot and tooltip
- [ ] A04 Ad slot: hidden / shown
- [ ] A05 Page header (title, date), update banner, page transition. `Views/PageTemplates.xaml`

Screens (`Views/`)
- [ ] A06 Home: games list, installed status, accounts list, refresh, status line, empty. `GamePickerView`
- [ ] A07 Home: first-run welcome card
- [ ] A08 Home: account row name/ID, status, "has settings" mark, name lookup, nickname editing
- [ ] A09 Game settings: header, refresh, save profile, search, category pills. `CurrentSettingsView`
- [ ] A10 Game settings: rows, notes; no account, empty, status, warning, message
- [ ] A11 Profile library: list, apply, rename, delete, empty, message. `ProfileLibraryView`
- [ ] A12 Share by code: create, copy, revoke, import, code list, no selection, message. `ShareView`
- [ ] A13 Apply: target account, preview, back, message. `ApplyView`
- [ ] A14 Selection tree: tri-state checks, expand, counts, notes, select all. `SelectionTreeView`
- [ ] A15 Diff preview: summary, current/new values, warnings, empty. `DiffView`
- [ ] A16 Apply run: extra accounts, progress, cloud warning, results
- [ ] A17 Backups: list, restore, empty, message. `BackupsView`
- [ ] A18 Account: signed out, Google, waiting/cancel, message. `AccountView`
- [ ] A19 Account: email step, code step, resend, signed in
- [ ] A20 Settings: updates (check, download, restart, message). `SettingsView`
- [ ] A21 Settings: appearance (Light), language
- [ ] A22 Settings: game paths (browse, save), privacy (lookup consent, clear cache)

Dialogs
- [ ] A23 Save/rename profile dialog. `Views/SaveProfileDialog.xaml`
- [ ] A24 Confirm dialog (themed): apply, restore, delete, revoke, lookup consent. `Services/IConfirmDialog.cs`, `Views/ConfirmDialog.xaml(.cs)`, `ViewModels/ConfirmViewModel.cs`
- [ ] A25 Crash message (native MessageBox). `Services/CrashReporter.cs`
- [ ] A26 Folder picker (native Windows, not restylable)

Shared (`Themes/`)
- [ ] A27 Colors, typography, layout, surfaces. `Colors|Typography|Layout|Surfaces|Theme.xaml`
- [ ] A28 Controls: buttons, inputs, checkboxes, lists, scrollbars, tooltips, progress. `Controls.xaml`
- [ ] A29 Icons and game icons. `Icons.xaml`, `GameIcon.cs`, `IconKeyConverter.cs`
- [ ] A30 Motion and smooth scrolling; Light appearance. `Motion.xaml`, `Motion/`
