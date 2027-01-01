# Redesign progress

Branch `ui-v3`, from `dev` @ 194b347.

## Status
- U0.1: done (docs only).
- U0.2: done (docs/REFERENCE.md and reference image).
- U0.3: done and approved.
- U1.1: done.
- U1.2: done.
- U1.3: done.
- U1.4: done.
- U1.5: done (phase 1 complete).
- U2.1: done.
- Next: U2.2a.

## Decisions
- GitHub is connected (since 2027-01-01): steps are committed and pushed to
  `ui-v3` directly. One `ui-v3` -> `dev` PR at the end of each phase.
- R9 (smooth scrolling) was ported to `dev` before this branch.
- `main` has only merge commits that `dev` lacks; no content difference.
- The site has no Support or About page; map them to in-page sections or ask.

- No copy button on setting rows and no sidebar light switch (user decision).

- User decisions: themed confirm dialog (U2.10); account click opens game
  settings (R10, build in U2.2b); draft PR #5 for CI.

## VERIFY
- REFERENCE.md "Conflicts" other than 6 and 7: proposals await the user's OK.

## VISUAL CHECK
- Web: `dotnet run --project src/Synex.Server` - soft red lights, sticky
  header, mobile menu, home layout, admin login.
- App: `dotnet run --project src/Synex.Client` - sidebar on the right with
  logo, red glow on the active item (not clipped); dark title bar, buttons on
  the right; at minimum window size with an ad the nav scrolls; date, update
  banner; Light appearance removes glows.

## Files touched
- U0.1: docs/REDESIGN_PLAN.md, docs/REDESIGN_PROGRESS.md, docs/UI_INVENTORY.md.
- U0.2: docs/REFERENCE.md, docs/reference/ui-reference.png, docs/REDESIGN_PROGRESS.md.
- U0.3: docs/REDESIGN_PLAN.md, docs/REDESIGN_PROGRESS.md.
- U1.1: wwwroot/css/{tokens,site}.css, Pages/Shared/_{Site,Admin}Layout.cshtml, docs/DESIGN.md, REDESIGN_PLAN.md.
- U1.2: wwwroot/css/{components,site}.css, Pages/Shared/{_Icons,_SiteLayout}.cshtml, docs/DESIGN.md; removed synex-U0.1.patch.
- U1.3: Client Themes/{Colors,Layout,Theme,Surfaces,Icons,Glass,Glass.Flat}.xaml, Themes/AppearanceResources.cs, App.xaml.cs, docs/DESIGN.md.
- U1.4: Client Themes/{Controls,Glass,Glass.Flat}.xaml.
- U1.5: Client Themes/{Controls,Surfaces}.xaml, Motion/MotionBehaviors.cs, docs/DESIGN.md.
- U2.1: Client MainWindow.xaml(.cs), ViewModels/ShellViewModel.cs, Synex.Client.csproj, Assets/synex-logo.png.
