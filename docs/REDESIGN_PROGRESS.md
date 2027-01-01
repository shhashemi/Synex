# Redesign progress

Branch `ui-v3`, from `dev` @ 194b347.

## Status
- U0.1: done (docs only).
- U0.2: done (docs/REFERENCE.md and reference image).
- U0.3: done and approved.
- U1.1: done.
- Next: U1.2.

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
- `synex-U0.1.patch` (repo root) is a leftover; delete after user approval.
- R9 CI result on `dev` not seen.
- REFERENCE.md "Conflicts" other than 6 and 7: proposals await the user's OK.

## VISUAL CHECK
- U1.1: `dotnet run --project src/Synex.Server` - darker page with two soft red
  lights; cards and header readable; primary button still clear; admin login
  unchanged in layout.

## Files touched
- U0.1: docs/REDESIGN_PLAN.md, docs/REDESIGN_PROGRESS.md, docs/UI_INVENTORY.md.
- U0.2: docs/REFERENCE.md, docs/reference/ui-reference.png, docs/REDESIGN_PROGRESS.md.
- U0.3: docs/REDESIGN_PLAN.md, docs/REDESIGN_PROGRESS.md.
- U1.1: wwwroot/css/{tokens,site}.css, Pages/Shared/_{Site,Admin}Layout.cshtml, docs/DESIGN.md, REDESIGN_PLAN.md.
