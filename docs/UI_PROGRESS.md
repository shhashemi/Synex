# Synex — UI redesign progress

## Steps
- [x] U0.1 — audit, branch, design docs
- [x] U0.2 — web tokens and base
- [x] U0.3 — app tokens and icons (phase U closed, PR opened)
- [x] W1 — header, mobile menu, footer, layout utilities
- [x] W2 — hero, background, SVG app illustration
- [x] W3 — features, steps, games, share code, plans, FAQ
- [x] W4 — scroll reveals, stagger, code roll, page transitions
- [x] W5 — download, tutorial, privacy, terms
- [x] W6 — error page, empty-state and form components
- [x] W7 — admin panel
- [ ] W8
- [ ] P1–P12
- [ ] Z1

## Decisions
- `ui-redesign` branched from `dev` (main was 128 commits behind).
- Dark only; brand red #E0203A kept as red-600.
- Font stays Vazir; "Vazirmatn" is first in the stack if added later.

## Open points
- W3 presents sync and share codes as available (they are implemented); confirm.
- Error pages are wired only for requests accepting HTML; APIs unchanged.
- No real statistics exist, so the only counter is the share-code roll.
- Plan limits are admin-editable, so the page shows no numbers or prices.
- CI runs only for main/dev pushes and PRs: commits on `ui-redesign` are not
  checked until a PR is opened.
- A PR to main will also carry dev's unmerged commits.

## Open VISUAL CHECK
- App (U0.3): starts, darker surfaces, darker red button hover.
- Web: mobile menu, motion, FAQ, tutorial steps, /error/404.
- Admin: tables as cards on a phone, forms save as before, logout.

## Files per step
- U0.1: docs/DESIGN.md, docs/UI_PLAN.md, docs/UI_PROGRESS.md
- U0.2: wwwroot/css/{tokens,site}.css, Pages/Shared/_SiteLayout.cshtml
  (checked with a static render at 360/768/1280/1920, no overflow; admin
  layout untouched until W7).
- U0.3: Client/Themes/{Colors,Layout,Motion,Icons,Theme,Typography,Controls}.xaml
  (XML checked only; WPF not run here).
- W1: Pages/Shared/_SiteLayout.cshtml, wwwroot/css/site.css, wwwroot/js/site.js
- W2: Pages/Index.cshtml, Pages/Shared/{_HeroArt,_SiteLayout}.cshtml,
  wwwroot/css/{landing,site}.css
- W3: Pages/Index.cshtml, wwwroot/css/landing.css
- W4: wwwroot/{css/motion.css,js/motion.js}, Pages/Shared/_SiteLayout.cshtml
- W5: Pages/{Download,Tutorial,Privacy,Terms}.cshtml, wwwroot/css/pages.css,
  wwwroot/js/motion.js (text unchanged)
- W6: Server/{Errors/ErrorPages.cs,Program.cs}, Pages/Error.cshtml(.cs),
  wwwroot/css/components.css, tests/Server/ErrorPagesTests.cs
- W7: Pages/Shared/_AdminLayout.cshtml, Pages/Admin/**.cshtml,
  wwwroot/css/admin.css (field names and handlers unchanged)
