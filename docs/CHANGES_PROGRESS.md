# Changes v2 — progress

Base: `changes-v2` branched from `dev` (repo has no `main`; see note in
docs/CHANGES_PLAN.md). Phase PRs target `dev`.

## Status
- R0.1: done. Branch, plan/progress docs, ZIP inspected, manifest in
  docs/ASSETS.md.
- R1.1: done. `tools/prepare-assets/prepare_assets.py` built and run
  against the real source ZIP; `synex-assets-ready.zip` (39 files,
  repo-relative paths) sent to the user to extract and commit.
- Next: R1.2 (wire the icon into the app/site + align design tokens).

## Decisions
- PR target is `dev`, not `main` (no `main` branch exists; confirmed).
- ZIP had no notes file; all 7 filenames were unambiguous — nothing to
  ask about. `docs/ASSETS.md` already existed; appended rather than
  overwrote.
- R1.1 uses Python + Pillow (HPND, permissive), not SkiaSharp/
  ImageMagick: no `dotnet` toolchain in this sandbox to build/run a C#
  tool, and the plan says to run and visually verify rather than ship
  something untested. Reasoning is in `tools/prepare-assets/README.md`.
- Icon mask: bounding box found by scanning inward from the 4 edge
  midpoints to the first non-black pixel (not a flood fill, so it can't
  leak through the shape's own near-black interior); corner radius
  measured the same way near a corner. Verified visually at 16px/512px
  on light/dark backgrounds (shown in chat) — clean, no leaking/clipping.
- R6 game icon (non-square shield) is centered on a transparent square
  canvas per size, not stretched.
- Game-name wordmarks: source PNG = sharp `@2x`; `1x` is a half-size
  downscale (no higher-res source exists).

## VERIFY
- CS2Banner.png / R6Banner.png are official game key art (Valve/
  Ubisoft), not Synex IP; R3's "not affiliated" footer must ship
  together with the cards that use them (R4.2).

## VISUAL CHECK
- R1.1 (already checked, screenshots in chat): masked icon at 16/512px
  on light+dark; OG image; CS2/R6 game icons; an R6 banner+scrim+
  wordmark mock-up (pipeline sanity check only — real card CSS is R4.2).
- When you extract `synex-assets-ready.zip`: open `favicon.ico` and
  `synex.ico` in an icon viewer for all embedded sizes, and glance at
  `img/games/*-banner-960.jpg` for JPG re-encode artifacts.

## Files touched
- R0.1: docs/CHANGES_PLAN.md (new), docs/CHANGES_PROGRESS.md (new),
  docs/ASSETS.md (appended).
- R1.1: tools/prepare-assets/{prepare_assets.py,requirements.txt,
  README.md} (new). No app/website code changed yet (R1.2/R1.3).
