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
- U2.4: done.
- U2.5: done.
- U2.6: done.
- U2.7: done.
- U2.8: done.
- U2.9: done.
- U2.10: done (phase 2 complete).
- Next: U3.1.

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

## VERIFY
- U2.3a: linked banner resources load at run time (CI only builds).
- REFERENCE.md "Conflicts" other than 6 and 7: proposals await the user's OK.

## VISUAL CHECK
- Web: `dotnet run --project src/Synex.Server` - soft red lights, sticky
  header, mobile menu, home layout, admin login.
- U2.2b: `dotnet run --project src/Synex.Client` - click/Enter on an account
  opens game settings; row buttons do not; smallest window has no overflow.
- U2.4-U2.8 (same command): profiles, apply, preview, backups, share, account.
- U2.9: app settings: update check/download/restart, light switch, browse/save
  paths, consent, clear cache, messages.
- U2.10: trigger a confirm (e.g. delete a profile, revoke a share code) -
  glass dialog with warning icon, RTL layout, Enter/Escape both cancel.
- Also: sidebar, home cards, game settings header and rows.

## Files touched
- Phase 0: docs only.
- Phase 1: wwwroot/css, Client Themes, Motion, docs/DESIGN.md (see git log).
- U2.1-U2.2b: Client shell, home view and view model (see git log).
- U2.3a-b: Client CurrentSettings view, GameBanner, csproj (see git log).
- U2.4-U2.7: Client Views (library, dialog, apply, tree, diff, backups, share),
  Themes/Controls.xaml (see git log).
- U2.8: Client Views/AccountView.xaml.
- U2.9: Client Views/SettingsView.xaml.
- U2.10: Client Services/IConfirmDialog.cs, new Views/ConfirmDialog.xaml(.cs),
  new ViewModels/ConfirmViewModel.cs, Localization/PersianLocalizationService.cs.
