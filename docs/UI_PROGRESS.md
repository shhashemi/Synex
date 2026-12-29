# Synex — UI redesign progress

## Steps
- [x] U0.1 — audit, branch, design docs
- [x] U0.2 — web tokens and base
- [ ] U0.3
- [ ] W1–W8
- [ ] P1–P12
- [ ] Z1

## Decisions
- `ui-redesign` branched from `dev` (main was 128 commits behind).
- Dark only; brand red #E0203A kept as red-600.
- Font stays Vazir; "Vazirmatn" is first in the stack if added later.

## Open points
- CI runs only for main/dev pushes and PRs: commits on `ui-redesign` are not
  checked until a PR is opened.
- A PR to main will also carry dev's unmerged commits.

## Open VISUAL CHECK
- DESIGN.md: red and neutral palette looks right.
- Web: header, hero and cards at phone and desktop width; focus ring on Tab.

## Files per step
- U0.1: docs/DESIGN.md, docs/UI_PLAN.md, docs/UI_PROGRESS.md
- U0.2: wwwroot/css/{tokens,site}.css, Pages/Shared/_SiteLayout.cshtml
  (checked with a static render at 360/768/1280/1920, no overflow; admin
  layout untouched until W7).
