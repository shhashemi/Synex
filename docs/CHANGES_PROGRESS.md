# Changes — progress

Branch: `changes-v3` (from `main` @ 0448aae). Phase PRs target `main`.

## Status
- R0.1: done.
- R1.1: done. Tool in `tools/prepare-assets`; `synex-assets-ready.zip` (43 files)
  handed to the user to extract and commit.
- Next: R1.2 (wire icon, align design tokens).

## Decisions
- `main` checked: contains all of `dev` and `ui-redesign`.
- Old `changes-v2` branch is ignored and left untouched.
- Assets ZIP: 7 PNGs, no notes file, all purposes clear (docs/ASSETS.md).
- CS2 name image: dark lettering becomes white, orange "2" unchanged.
- Tool is Python + Pillow (permissive licence; no .NET in the sandbox).
- R6 banner stops at 1248 px (source width).

## VERIFY
- (none yet)

## VISUAL CHECK
- R1.1: icon checked on light/dark at 16-1024 px; user to check the 16 px
  `synex.ico` frame on a real taskbar (after R1.2).

## Files touched
- R0.1: docs/CHANGES_PLAN.md, docs/CHANGES_PROGRESS.md, docs/ASSETS.md.
- R1.1: tools/prepare-assets/{prepare_assets.py,requirements.txt,README.md}.
