# Redesign progress

Branch `ui-v3`, from `dev` @ 194b347.

## Status
- Phases 0-3: done (U0.1-U3.10). PR #5 (not merged yet) also carries phase 4.
- U4.1-U4.3: done. Phase 4 complete.
- U5.1: done (website audit, W01-W22).
- U5.2: done (static app audit, A01-A30, marked `[~]`). Next: U5.3.

## Decisions
- GitHub is connected (since 2027-01-01): steps are committed and pushed to
  `ui-v3` directly. One `ui-v3` -> `dev` PR at the end of each phase.
- R9 (smooth scrolling) was ported to `dev` before this branch.
- `main` has only merge commits that `dev` lacks; no content difference.
- The site has no Support or About page; map them to in-page sections or ask.

- No copy button on setting rows and no sidebar light switch (user decision).

- User decisions: themed confirm dialog (U2.10); account click opens game
  settings (R10, build in U2.2b); draft PR #5 for CI.
- U2.10: confirm buttons read "تأیید" / "انصراف" (no generic yes/no key
  existed); "No" stays the IsDefault+IsCancel button, same safe default as
  the old MessageBox. Crash message (A25) and folder picker (A26) are
  unchanged native dialogs, as planned.

- U3.1: delivered as a git patch. Nav collapses below 56rem; Support = #faq,
  About = footer. Wider landing content moves to U3.2.

- U3.2: the app illustration in the hero is replaced by the CS2/R6 banners;
  only the hero is wider than the text column.

- U4.3: removed the update card's drop shadow (large effect area, blurred
  text); ad rotation pauses while minimized; per-monitor DPI manifest.

- U5.1: delivered as a git patch (ZIP upload). One fix: focus ring on date
  inputs.

- U5.2: delivered as a git patch (ZIP upload). One fix: the sidebar indicator
  fade now uses `MotionBehaviors.Appear`, so Light appearance and reduced
  motion turn it off.

## VERIFY
- U5.2: static checks only (XML, resource and text keys, view-model members,
  button names). Not built or run; mark A items `[x]` after the visual check.
- U5.1: checked on static copies of the pages with sample data in Chromium
  (360/768/1280, menu, FAQ, no-JS, keyboard focus), not a running server;
  hover and full motion were not reviewed visually. No dotnet build or CI run.
- U4.3: CI builds only; idle CPU/GPU, DPI and monitor moves not measured.
- U4.2: checked on static renders of public pages at 360/768/1280/1920
  (no overflow); no screen reader, real device or live server.
- U4.1: dialog entrance plays on first open (built by CI only, not run).
- U3.9: Razor not built locally (no SDK); CI on PR #5 covers it.
- U3.3: wording of the new cards (accounts, detection, second computer).
- U3.2: Razor not built; banners were previewed in a static render.
- U3.1: `dotnet build/test` not run; preview was a static render of the layout.
- U2.3a: linked banner resources load at run time (CI only builds).
- REFERENCE.md "Conflicts" other than 6 and 7: proposals await the user's OK.

## VISUAL CHECK
- Web: `dotnet run --project src/Synex.Server` - soft red lights, sticky
  header, mobile menu, home layout, admin login.
- App (`dotnet run --project src/Synex.Client`): U2.2b-U2.10 screens,
  account click, smallest window, confirm dialog (Enter/Escape cancel).
- U3.1-U3.5: nav underline and mobile menu, hero crops, features and game
  cards, FAQ, download with and without `Site:DownloadUrl`.
- U3.6-U3.8: privacy/terms/tutorial, `/error/404`, Google result page,
  admin header, login and dashboard.
- U3.9: users search/empty/paging, ad status badges and toggle, ad form
  (new, edit, delete, errors), phone width.
- U3.10: scroll reveals, header progress line, page transitions; nothing
  hidden with JS off or reduced motion.
- U4.1: sidebar glow on switching pages, confirm and save-name dialogs fade
  in, update banner entrance; none of it in Light appearance.
- U4.2: tablet steps/games, footer links on a phone, Download nav button.
- Also: sidebar, home cards, game settings header and rows.
- U4.3: idle CPU/GPU near 0% (also minimized); 100-200% scaling, moving
  between monitors; at 200% the sidebar nav still reachable with an ad;
  setting key sits under its name (right side).

## Files touched
- U5.2: MainWindow.xaml, UI_INVENTORY.md.
- U5.1: components.css, UI_INVENTORY.md.
- U3.1-U3.7: server Pages, site/landing/pages CSS, site.js,
  GoogleSignInFlow.cs (see git log).
- U3.9: Admin/Users, Admin/Ads/{Index,Edit}, admin.css.
- U3.10: motion.css, motion.js.
- U4.1: MainWindow, ConfirmDialog, SaveProfileDialog XAML.
- U4.2: site.css, landing.css.
- U4.3: AdSlotViewModel, AnimationHelper, MainWindow.xaml.cs,
  CurrentSettingsView, Client csproj, app.manifest.
- Phases 0-2: docs, wwwroot/css, Client Themes, Motion, views, view models
  and services (see git log).

## Home hero: split layout (on dev)
- Text right, banner left; one column below 56rem. Logos are cut from the banner
  (`img/hero/logo-*.png`) and the painted ones are cropped off.
- Feature highlights moved under the hero; the eyebrow line was removed.
- Valorant and Rust logos are shown on owner request; neither is supported yet.
- VERIFY: checked on a static render, not the running server.
