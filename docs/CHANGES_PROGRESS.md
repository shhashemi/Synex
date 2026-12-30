# Changes v2 — progress

Base: `changes-v2` branched from `dev` (repo has no `main`; see note in
docs/CHANGES_PLAN.md). Phase PRs target `dev`.

## Status
- R0.1: done. Branch created, plan/progress docs committed, assets ZIP
  inspected, manifest written to docs/ASSETS.md.
- Next: R1.1 (asset pipeline).

## Decisions
- PR target is `dev`, not `main` (user confirmed, no `main` branch exists).
- Assets ZIP had no notes file; all 7 filenames were unambiguous
  (SynexIcon, CS2Icon/Banner/Text, R6Icon/Banner/Text) — nothing to ask
  about.
- `docs/ASSETS.md` already existed (icon/font manifest from earlier work);
  appended a new section rather than overwriting it.

## VERIFY
- SynexIcon.png: confirmed opaque black (alpha 255) margin around a
  rounded-square red/white "S" mark — matches R1's description, mask-based
  crop is required (not color-key), will be handled in R1.1.
- CS2Icon.png is fully opaque (no alpha) with its own orange/navy
  background — used as a square icon/thumbnail as-is, not mask-cropped.
- R6Icon.png / CS2Text.png / R6Text.png already have real transparency.
- CS2Banner.png / R6Banner.png are opaque rectangular key-art, meant as
  `background-size: cover` sources — this is official game key art, not
  Synex's own IP; R3's "not affiliated with Valve or Ubisoft" footer
  covers this and must ship together with the cards that use them.

## VISUAL CHECK
(none yet — no rendered UI in this step)

## Files touched
- R0.1: docs/CHANGES_PLAN.md (new), docs/CHANGES_PROGRESS.md (new),
  docs/ASSETS.md (appended).
