# Changes — progress

Branch: `changes-v3` (from `main` @ 0448aae). Phase PRs target `main`.

## Status
- R0.1: done.
- R1.1: done. Tool in `tools/prepare-assets`; `synex-assets-ready.zip` (43 files)
  handed to the user to extract and commit.
- R1.2a: done (icon wired). Assets committed by the user (0b3c4b5).
- R1.2b: done (tokens match the logo: pure red, warm near-black).
- R1.3a: done (website and admin).
- R1.3b: done. Phase 1 complete, PR to `main` opened.
- R2.1: done (caption buttons).
- R2.2: done (behavior and tests; not applied to any view yet).
- R2.3: done. Phase 2 complete (same PR #3, still open).
- Next: R3.1 (server: remove Free/Pro).

## Decisions
- R8: native title bar kept (no custom chrome), so drag, resize, Alt+Space and
  snap layouts are untouched; only FlowDirection moved off the Window.
- R1.2 split into a/b (file cap). WPF window and taskbar use the exe icon and
  `vpk pack --icon` already points at `synex.ico`, so no app code changed.
- `main` checked: contains all of `dev` and `ui-redesign`.
- Old `changes-v2` branch is ignored and left untouched.
- Assets ZIP: 7 PNGs, no notes file, all purposes clear (docs/ASSETS.md).
- CS2 name image: dark lettering becomes white, orange "2" unchanged.
- Tool is Python + Pillow (permissive licence; no .NET in the sandbox).
- R6 banner stops at 1248 px (source width).

## VERIFY
- R2.3: large lists stay smooth and idle CPU is ~0 (needs a real machine).
- R2.2: touchpad detection (delta not a multiple of 120) on a real touchpad.
- R2.1: buttons on the right on a real Windows machine (CI cannot show it).
- R1.3: Velopack packTitle is now "Synex"; check that updating an existing
  install does not leave a second, old-named shortcut (build-release.ps1).
- R1.2-R1.3: not built locally (no .NET); CI runs on the PR.

## VISUAL CHECK
- R2.3: wheel, PageUp/Down, track click, thumb drag, nested end hand-off,
  Light appearance toggled live.
- R2.1: buttons top-right, icon and title left, sidebar still right, save
  dialog RTL, dropdowns and tooltips RTL, snap layouts on maximize.
- R1.1: icon checked on light/dark at 16-1024 px; user to check the 16 px
  `synex.ico` frame on a real taskbar (after R1.2).
- R1.2b: buttons, links, sidebar, hero art in web and app (also Light appearance).
- R1.2a: browser tab, header logo, admin header, taskbar, exe and Setup icon.

## Files touched
- R0.1: docs/CHANGES_PLAN.md, docs/CHANGES_PROGRESS.md, docs/ASSETS.md.
- R1.1: tools/prepare-assets/{prepare_assets.py,requirements.txt,README.md}.
- R1.2a: _SiteLayout.cshtml, _AdminLayout.cshtml, README.md, docs/CHANGES_PLAN.md.
- R1.2b: tokens.css, Colors.xaml, _HeroArt.cshtml, landing.css, pages.css,
  admin.css, docs/DESIGN.md.
- R1.3a: Index, Download, Terms, Tutorial, _SiteLayout, _AdminLayout (.cshtml).
- R1.3b: Brand.cs, BrandNameTests.cs, OtpService, GoogleSignInFlow,
  PersianLocalizationService, build-release.ps1.
- R2.1: App.xaml, App.xaml.cs, MainWindow.xaml, SaveProfileDialog.xaml,
  WindowFlowDirectionTests.cs.
- R2.2: SmoothScrollMath.cs, SmoothScroll.cs, MotionBehaviors.cs,
  SmoothScrollMathTests.cs.
- R2.3: Controls.xaml, MainWindow.xaml, SmoothScrollStyleTests.cs.
