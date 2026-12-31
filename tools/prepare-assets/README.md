# prepare-assets

Builds every binary asset from the designer's source PNGs (`SynexIcon`,
`CS2Icon`, `R6Icon`, `CS2Banner`, `R6Banner`, `CS2Text`, `R6Text`).
Uses Python 3.10+ and [Pillow](https://python-pillow.org) (MIT-CMU licence).

```
pip install -r tools/prepare-assets/requirements.txt
python tools/prepare-assets/prepare_assets.py --source assets-src --out build/assets --zip build/synex-assets-ready.zip
```

Use an empty `--out` folder. Extract the ZIP into the repository root and commit.

## What it does
- **App icon:** crops to the rounded square and applies a geometric,
  antialiased alpha mask (no flood fill or colour key). The box and corner
  shape are constants; re-measure them if the source image changes.
- **Game icons:** transparent margins trimmed, centred on a square.
- **Banners:** WebP and JPG, never upscaled.
- **Game names:** trimmed, 480 px (`1x`) and 960 px (`@2x`). The dark CS2
  lettering is turned white (approved change); the orange "2" is untouched.
