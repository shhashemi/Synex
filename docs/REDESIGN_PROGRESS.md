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
- U2.2a: done.
- U2.2b: done.
- U2.3a: done.
- U2.3b: done.
- Next: U2.4.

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
- U2.3a: linked banner resources load at run time (CI only builds).
- REFERENCE.md "Conflicts" other than 6 and 7: proposals await the user's OK.

## VISUAL CHECK
- Web: `dotnet run --project src/Synex.Server` - soft red lights, sticky
  header, mobile menu, home layout, admin login.
- U2.2b: `dotnet run --project src/Synex.Client` - click or Enter on an account
  with settings opens game settings; its lookup and nickname buttons do not;
  rows without settings stay; check disc and arrow (pointing left) at the left;
  no overflow at the smallest window; first-run card glow.
- U2.3a: `dotnet run --project src/Synex.Client` - game settings: banner behind
  the title (not mirrored, name readable), save and read again at the left, red
  selected pill, no banner without an account.
- U2.3b (same command): row dividers and value chips, long values end in an
  ellipsis with tooltip, green/amber boxes, centred empty state (no account, no
  match), progress bar on read again.
- App (same command): sidebar glow, dark title bar, home bento cards.

## Files touched
- U0.1: docs/REDESIGN_PLAN.md, docs/REDESIGN_PROGRESS.md, docs/UI_INVENTORY.md.
- U0.2: docs/REFERENCE.md, docs/reference/ui-reference.png, docs/REDESIGN_PROGRESS.md.
- U0.3: docs/REDESIGN_PLAN.md, docs/REDESIGN_PROGRESS.md.
- Phase 1: wwwroot/css, Client Themes, Motion, docs/DESIGN.md (see git log).
- U2.1: Client MainWindow.xaml(.cs), ViewModels/ShellViewModel.cs, Synex.Client.csproj, Assets/synex-logo.png.
- U2.2a: Client Views/GamePickerView.xaml.
- U2.2b: Client Views/GamePickerView.xaml(.cs), ViewModels/HomePageViewModel.cs,
  Localization/PersianLocalizationService.cs.
- U2.3a: Client Views/CurrentSettingsView.xaml, Themes/GameBanner.cs,
  Synex.Client.csproj, ViewModels/CurrentSettingsPageViewModel.cs, GameIconTests.
- U2.3b: Client Views/CurrentSettingsView.xaml.
