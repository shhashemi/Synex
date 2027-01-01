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
- Next: U2.9.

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
- U2.2b: `dotnet run --project src/Synex.Client` - click/Enter on an account
  opens game settings; row buttons do not; smallest window has no overflow.
- U2.4 (same command): profile tiles (glow and check when picked), empty state,
  apply/rename/delete/share still work; dialog icon, privacy note (hidden on
  rename), Enter saves, Esc cancels.
- U2.5 (same command): apply header and back; category bars, chevron points
  left when closed; tri-state ticks, select all, preview; empty state without an
  account.
- U2.6 (same command): preview header, headers over their columns, current and
  new values, extra accounts, progress, confirm, result box, cloud warning.
- U2.7 (same command): backup tiles, restore, messages; share code create,
  copy, revoke, import; profile tiles unchanged after the style move.
- U2.8 (same command): account card; email, code, Google waiting/cancel, message,
  signed in, sign out; Enter sends and verifies.
- Also: sidebar, home cards, game settings header and rows.

## Files touched
- Phase 0: docs only.
- Phase 1: wwwroot/css, Client Themes, Motion, docs/DESIGN.md (see git log).
- U2.1-U2.2b: Client shell, home view and view model (see git log).
- U2.3a-b: Client CurrentSettings view, GameBanner, csproj (see git log).
- U2.4-U2.7: Client Views (library, dialog, apply, tree, diff, backups, share),
  Themes/Controls.xaml (see git log).
- U2.8: Client Views/AccountView.xaml.
