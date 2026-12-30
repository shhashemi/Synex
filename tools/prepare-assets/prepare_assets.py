#!/usr/bin/env python3
"""Synex asset pipeline (R1.1).

Turns the raw brand/game images the designer supplies (SynexIcon.png,
CS2Icon.png, CS2Banner.png, CS2Text.png, R6Icon.png, R6Banner.png,
R6Text.png) into every processed file the app and website need: a
transparent, mask-cropped app icon in several sizes plus .ico packs, an
Open Graph image, square game icons, responsive game banners (WebP+JPG),
and trimmed game-name wordmarks at 1x/2x.

Nothing here redraws or recolors a logo or banner — every step is a crop,
resize, format conversion, or a dark scrim overlay, per docs/ASSETS.md.

Usage:
    pip install -r requirements.txt
    python3 prepare_assets.py --src assets-src/Synex --out build/assets-ready

--src must contain the 7 source PNGs listed above, named exactly as
above (case-sensitive). --out is created fresh (not deleted if it
already exists; files are overwritten). The output tree is laid out
with the same relative paths the files have in the repository itself —
see the printed summary, or docs/ASSETS.md, for where each one lands.

Why Pillow instead of SkiaSharp/ImageMagick: this step only needs basic
2D raster ops (crop, mask, resize, format convert), Pillow (HPND
license — permissive, same spirit as MIT) does all of them without any
native toolchain or extra install beyond `pip install pillow`, and it is
easy for any future contributor to re-run on Windows, macOS or Linux.
"""
from __future__ import annotations

import argparse
import sys
from dataclasses import dataclass
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

# ---------------------------------------------------------------------------
# Shared helpers
# ---------------------------------------------------------------------------

BLACK_TOL = 4  # max channel value still considered "pure black background"


def _is_black(pixel: tuple[int, int, int], tol: int = BLACK_TOL) -> bool:
    r, g, b = pixel[:3]
    return r <= tol and g <= tol and b <= tol


@dataclass
class Bounds:
    left: int
    top: int
    right: int
    bottom: int
    radius: int

    @property
    def width(self) -> int:
        return self.right - self.left + 1

    @property
    def height(self) -> int:
        return self.bottom - self.top + 1


def detect_rounded_square_bounds(im: Image.Image) -> Bounds:
    """Find a rounded square's bounding box and corner radius inside an
    otherwise pure-black square canvas, by scanning inward from each edge
    until the first non-black pixel (the shape's own glow). This never
    flood-fills, so it cannot leak through the near-black pixels deep
    inside the shape's own gradient — it only ever looks at the four
    straight scanlines through the center, then a second pass to find
    where the rounded corner starts.
    """
    rgb = im.convert("RGB")
    w, h = rgb.size
    px = rgb.load()

    def first_non_black(coords):
        for c in coords:
            if not _is_black(px[c]):
                return c
        return None

    mid_y, mid_x = h // 2, w // 2
    left_pt = first_non_black((x, mid_y) for x in range(w))
    right_pt = first_non_black((x, mid_y) for x in range(w - 1, -1, -1))
    top_pt = first_non_black((mid_x, y) for y in range(h))
    bottom_pt = first_non_black((mid_x, y) for y in range(h - 1, -1, -1))
    if None in (left_pt, right_pt, top_pt, bottom_pt):
        raise ValueError("could not find a non-black shape through the center scanlines")

    left, right = left_pt[0], right_pt[0]
    top, bottom = top_pt[1], bottom_pt[1]

    def row_left_bound(y: int) -> int | None:
        for x in range(left, right + 1):
            if not _is_black(px[x, y]):
                return x
        return None

    radius = 0
    for y in range(top, min(top + (bottom - top) // 2, h)):
        lb = row_left_bound(y)
        if lb is not None and lb <= left + 1:
            radius = y - top
            break

    return Bounds(left=left, top=top, right=right, bottom=bottom, radius=max(radius, 1))


def rounded_mask(size: tuple[int, int], radius: float, supersample: int = 4) -> Image.Image:
    """An anti-aliased 'L' mode mask: white inside a rounded rect, black
    (transparent once applied) outside. Drawn at `supersample`x and
    downscaled with Lanczos for smooth, non-jagged edges."""
    big_w, big_h = size[0] * supersample, size[1] * supersample
    big_radius = radius * supersample
    mask = Image.new("L", (big_w, big_h), 0)
    draw = ImageDraw.Draw(mask)
    draw.rounded_rectangle([0, 0, big_w - 1, big_h - 1], radius=big_radius, fill=255)
    return mask.resize(size, Image.LANCZOS)


def crop_and_mask_icon(src_path: Path) -> Image.Image:
    """Load the Synex brand icon, crop away the opaque black margin, and
    apply a measured rounded-rectangle alpha mask so the result is a
    clean transparent-cornered square, suitable at any size."""
    im = Image.open(src_path).convert("RGBA")
    bounds = detect_rounded_square_bounds(im)
    cropped = im.crop((bounds.left, bounds.top, bounds.right + 1, bounds.bottom + 1))
    # the crop may be a pixel or two off a perfect square (glow is not
    # perfectly symmetric) — pad to a square canvas rather than stretch,
    # so the mark is never distorted.
    side = max(cropped.width, cropped.height)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(cropped, ((side - cropped.width) // 2, (side - cropped.height) // 2))
    radius = bounds.radius * (side / max(bounds.width, bounds.height))
    mask = rounded_mask((side, side), radius)
    r, g, b, a = square.split()
    # combine the shape's own alpha (normally fully opaque here) with the mask
    new_alpha = Image.composite(a, Image.new("L", (side, side), 0), mask)
    square.putalpha(new_alpha)
    return square


def save_png_sizes(master: Image.Image, sizes: list[int], out_dir: Path, name_fmt: str) -> list[Path]:
    out_dir.mkdir(parents=True, exist_ok=True)
    written = []
    for size in sizes:
        resized = master.resize((size, size), Image.LANCZOS)
        path = out_dir / name_fmt.format(size=size)
        resized.save(path)
        written.append(path)
    return written


def save_ico(master: Image.Image, sizes: list[int], out_path: Path) -> Path:
    out_path.parent.mkdir(parents=True, exist_ok=True)
    master.save(out_path, format="ICO", sizes=[(s, s) for s in sizes])
    return out_path


def make_og_image(icon_master: Image.Image, font_path: Path, out_path: Path) -> Path:
    """1200x630 Open Graph card: near-black background, the brand icon,
    and the Latin wordmark 'Synex' (R5 — the brand is never transliterated)."""
    w, h = 1200, 630
    bg = Image.new("RGBA", (w, h), (8, 6, 6, 255))
    # a soft black-to-red radial glow behind the icon, echoing the mark's own motif
    glow_size = 900
    glow = Image.new("RGBA", (glow_size, glow_size), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    cx = cy = glow_size // 2
    max_r = glow_size // 2
    for i in range(max_r, 0, -2):
        t = i / max_r
        alpha = int(90 * (1 - t) ** 2)
        color = (210, 24, 24, alpha)
        gd.ellipse([cx - i, cy - i, cx + i, cy + i], fill=color)
    bg.alpha_composite(glow, (-120, (h - glow_size) // 2))

    icon_size = 360
    icon = icon_master.resize((icon_size, icon_size), Image.LANCZOS)
    icon_pos = (100, (h - icon_size) // 2)
    bg.alpha_composite(icon, icon_pos)

    draw = ImageDraw.Draw(bg)
    font = ImageFont.truetype(str(font_path), 150)
    text = "Synex"
    text_x = icon_pos[0] + icon_size + 60
    bbox = draw.textbbox((0, 0), text, font=font)
    text_h = bbox[3] - bbox[1]
    text_y = (h - text_h) // 2 - bbox[1]
    draw.text((text_x, text_y), text, font=font, fill=(255, 255, 255, 255))

    out_path.parent.mkdir(parents=True, exist_ok=True)
    bg.convert("RGB").save(out_path, quality=92)
    return out_path


def fit_square(im: Image.Image, size: int) -> Image.Image:
    """Resize preserving aspect ratio so the longer side == size, centered
    on a size x size canvas. Used for non-square game glyphs (e.g. the R6
    shield) so every icon size ships as a uniform square asset."""
    im = im.convert("RGBA")
    w, h = im.size
    scale = size / max(w, h)
    new_w, new_h = max(1, round(w * scale)), max(1, round(h * scale))
    resized = im.resize((new_w, new_h), Image.LANCZOS)
    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    canvas.paste(resized, ((size - new_w) // 2, (size - new_h) // 2), resized)
    return canvas


def process_game_icon(src_path: Path, out_dir: Path, prefix: str, sizes: list[int], trim: bool) -> list[Path]:
    im = Image.open(src_path).convert("RGBA")
    if trim:
        bbox = im.getbbox()
        if bbox:
            im = im.crop(bbox)
    out_dir.mkdir(parents=True, exist_ok=True)
    written = []
    for size in sizes:
        squared = fit_square(im, size)
        path = out_dir / f"{prefix}-icon-{size}.png"
        squared.save(path)
        written.append(path)
    return written


def process_banner(src_path: Path, out_dir: Path, prefix: str, widths: list[int]) -> list[Path]:
    im = Image.open(src_path).convert("RGB")
    w, h = im.size
    out_dir.mkdir(parents=True, exist_ok=True)
    written = []
    for width in widths:
        scale = width / w
        resized = im.resize((width, max(1, round(h * scale))), Image.LANCZOS)
        webp_path = out_dir / f"{prefix}-banner-{width}.webp"
        jpg_path = out_dir / f"{prefix}-banner-{width}.jpg"
        resized.save(webp_path, quality=82, method=6)
        resized.save(jpg_path, quality=82, optimize=True)
        written += [webp_path, jpg_path]
    return written


def process_name_image(src_path: Path, out_dir: Path, prefix: str) -> list[Path]:
    """Trim the transparent padding around a wordmark, then emit it at the
    source's own resolution (the sharp @2x copy) and at half that size
    (the 1x copy for non-retina/the smaller card breakpoint)."""
    im = Image.open(src_path).convert("RGBA")
    bbox = im.getbbox()
    if bbox:
        im = im.crop(bbox)
    out_dir.mkdir(parents=True, exist_ok=True)
    at2x = out_dir / f"{prefix}-name@2x.png"
    at1x = out_dir / f"{prefix}-name.png"
    im.save(at2x)
    half = im.resize((max(1, im.width // 2), max(1, im.height // 2)), Image.LANCZOS)
    half.save(at1x)
    return [at1x, at2x]


# ---------------------------------------------------------------------------
# Main pipeline
# ---------------------------------------------------------------------------

def run(src: Path, out: Path) -> None:
    required = [
        "SynexIcon.png", "CS2Icon.png", "CS2Banner.png", "CS2Text.png",
        "R6Icon.png", "R6Banner.png", "R6Text.png",
    ]
    missing = [name for name in required if not (src / name).exists()]
    if missing:
        sys.exit(f"Missing source file(s) in {src}: {', '.join(missing)}")

    repo_root = Path(__file__).resolve().parents[2]
    vazir_bold = repo_root / "src/Synex.Client/Assets/Fonts/Vazir-Bold.ttf"

    written: list[Path] = []

    # --- R1: Synex brand icon ------------------------------------------------
    icon_master = crop_and_mask_icon(src / "SynexIcon.png")
    icon_master_1024 = icon_master.resize((1024, 1024), Image.LANCZOS)

    written += save_png_sizes(
        icon_master_1024, [16, 32, 180, 256, 512, 1024],
        out / "docs/assets", "synex-icon-{size}.png",
    )
    # website-named PWA/touch icons (existing naming convention in docs/ASSETS.md)
    web_img = out / "src/Synex.Server/wwwroot/img"
    web_img.mkdir(parents=True, exist_ok=True)
    icon_master_1024.resize((32, 32), Image.LANCZOS).save(web_img / "synex-32.png")
    icon_master_1024.resize((192, 192), Image.LANCZOS).save(web_img / "synex-192.png")
    icon_master_1024.resize((512, 512), Image.LANCZOS).save(web_img / "synex-512.png")
    icon_master_1024.resize((180, 180), Image.LANCZOS).save(web_img / "synex-apple-touch.png")
    written += [web_img / n for n in ("synex-32.png", "synex-192.png", "synex-512.png", "synex-apple-touch.png")]

    written.append(save_ico(icon_master_1024, [16, 32, 48], out / "src/Synex.Server/wwwroot/favicon.ico"))
    written.append(save_ico(icon_master_1024, [16, 32, 48, 256], out / "src/Synex.Client/Assets/synex.ico"))

    if vazir_bold.exists():
        written.append(make_og_image(icon_master_1024, vazir_bold, web_img / "og-image.png"))
    else:
        print(f"WARNING: {vazir_bold} not found, skipping OG image", file=sys.stderr)

    # --- R3: game icons --------------------------------------------------------
    client_games = out / "src/Synex.Client/Assets/Games"
    written += process_game_icon(src / "CS2Icon.png", client_games, "cs2", [16, 24, 32, 48, 64], trim=False)
    written += process_game_icon(src / "R6Icon.png", client_games, "r6", [16, 24, 32, 48, 64], trim=True)

    # --- R3: website game cards -------------------------------------------------
    web_games = out / "src/Synex.Server/wwwroot/img/games"
    written += process_banner(src / "CS2Banner.png", web_games, "cs2", [480, 960, 1600])
    written += process_banner(src / "R6Banner.png", web_games, "r6", [480, 960, 1600])
    written += process_name_image(src / "CS2Text.png", web_games, "cs2")
    written += process_name_image(src / "R6Text.png", web_games, "r6")

    print(f"Wrote {len(written)} files under {out}:")
    for p in sorted(written):
        print(" ", p.relative_to(out))


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--src", type=Path, default=Path("assets-src/Synex"), help="folder with the 7 source PNGs")
    parser.add_argument("--out", type=Path, default=Path("build/assets-ready"), help="output folder (repo-relative tree)")
    args = parser.parse_args()
    run(args.src, args.out)


if __name__ == "__main__":
    main()
