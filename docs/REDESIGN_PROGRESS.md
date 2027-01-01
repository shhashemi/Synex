# Redesign progress

Branch `ui-v3`, from `dev` @ 194b347.

## Status
- U0.1: done (docs only).
- U0.2: done (docs/REFERENCE.md and reference image).
- Next: U0.3.

## Decisions
- GitHub is connected (since 2027-01-01): steps are committed and pushed to
  `ui-v3` directly. One `ui-v3` -> `dev` PR at the end of each phase.
- R9 (smooth scrolling) was ported to `dev` before this branch.
- `main` has only merge commits that `dev` lacks; no content difference.
- The site has no Support or About page; map them to in-page sections or ask.

## VERIFY
- CI runs only for `dev` and `main`, so pushes to `ui-v3` are checked only
  once a PR to `dev` is open.
- `synex-U0.1.patch` (repo root) is a leftover; delete after user approval.
- R10 (clicking an account opens game settings) was not found on `dev`. The
  plan assumes it exists (U2.2). Needs the user's decision.
- R9 CI result on `dev` not seen.
- REFERENCE.md "Conflicts": proposed resolutions await the user's OK,
  especially 6 (copy icon) and 7 (sidebar light switch).

## VISUAL CHECK
- None (no UI change yet).

## Files touched
- U0.1: docs/REDESIGN_PLAN.md, docs/REDESIGN_PROGRESS.md, docs/UI_INVENTORY.md.
- U0.2: docs/REFERENCE.md, docs/reference/ui-reference.png, docs/REDESIGN_PROGRESS.md.
