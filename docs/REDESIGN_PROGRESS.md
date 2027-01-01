# Redesign progress

Branch `ui-v3`, from `dev` @ 194b347.

## Status
- Phases 0, 1 and 2: done (U0.1-U2.10).
- U3.1: done.
- U3.2: done.
- U3.3: done.
- Next: U3.4.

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

## VERIFY
- U3.3: wording of the new cards (accounts, detection, second computer).
- U3.2: Razor not built; banners were previewed in a static render.
- U3.1: `dotnet build/test` not run; preview was a static render of the layout.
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
- U3.1: nav underline follows scroll; menu closes after a link; footer
  columns; nav links from Download/Privacy pages reach the home sections.
- U3.2: hero in two columns on desktop, stacked on mobile; banner crops;
  down arrow goes to features.
- U3.3: features bento at desktop, tablet and mobile widths.
- Also: sidebar, home cards, game settings header and rows.

## Files touched
- U3.3: Index.cshtml, landing.css.
- U3.2: Index.cshtml, _HeroArt.cshtml, landing.css.
- U3.1: _SiteLayout.cshtml, Index.cshtml (section ids), site.css, site.js.
- Phases 0-2: docs, wwwroot/css, Client Themes, Motion, views, view models
  and services (see git log).
