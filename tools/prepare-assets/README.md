# prepare-assets

Turns the designer's raw brand/game PNGs into every processed binary the
app and website need, per `docs/ASSETS.md`'s "Changes v2" manifest:
the Synex icon (mask-cropped, several sizes, `.ico` packs, OG image),
game icons, responsive game banners (WebP+JPG), and trimmed game-name
wordmarks at 1x/2x.

It only crops, resizes, converts format, or overlays a dark scrim —
never redraws or recolors a logo or banner, per the asset rules in
`docs/CHANGES_PLAN.md`.

## Install

```bash
cd tools/prepare-assets
pip install -r requirements.txt   # or: pip install --break-system-packages -r requirements.txt
```

Pillow (HPND license, permissive) is the only dependency — pure Python,
no ImageMagick/SkiaSharp native toolchain to install. See
`docs/CHANGES_PROGRESS.md` for why Pillow was picked over those two.

## Run

```bash
python3 prepare_assets.py --src /path/to/assets-src/Synex --out /path/to/build/assets-ready
```

`--src` must contain the 7 source files, named exactly:
`SynexIcon.png`, `CS2Icon.png`, `CS2Banner.png`, `CS2Text.png`,
`R6Icon.png`, `R6Banner.png`, `R6Text.png` (these are the designer's
originals; they are not committed to the repository — see
`docs/ASSETS.md`).

The script prints every file it wrote, as a path relative to `--out`.
That tree mirrors the repository layout 1:1 — e.g.
`src/Synex.Client/Assets/synex.ico` in the output goes to
`src/Synex.Client/Assets/synex.ico` in the repo. Extract/copy it over
the matching repo folders and commit the binaries with `git` directly
(the GitHub tools used elsewhere in this project only commit text).

## How the icon mask works

`SynexIcon.png` is a rounded square on an **opaque** black canvas, and
the shape's own red-to-black glow fades close to black right at its own
edge — so a naive "replace black with transparent" color-key would eat
into the mark itself. Instead:

1. `detect_rounded_square_bounds` scans inward along the four
   center scanlines only (not a flood fill) until it hits the first
   non-black pixel, giving the shape's bounding box without ever
   touching the near-black pixels deeper inside the shape.
2. The same scan, repeated row-by-row near a corner, finds where the
   rounded corner's radius ends — i.e. it measures the corner radius
   from the shape itself rather than guessing one.
3. The image is cropped to that bounding box, and a fresh
   rounded-rectangle alpha mask (drawn at 4x and downsampled for
   anti-aliasing) is applied, so the corners outside the rounded rect
   become cleanly transparent while the interior glow is untouched.

Re-check the result visually at a small size (16–32px) and a large one
(512–1024px) on both a light and a dark background before shipping —
if the edges look chewed up or the glow looks clipped, stop and say so
rather than shipping it (per `docs/CHANGES_PLAN.md`).
