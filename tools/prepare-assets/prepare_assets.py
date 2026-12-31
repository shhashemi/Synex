#!/usr/bin/env python3
"""Turns the designer's source PNGs into the binary assets Synex ships.

    python prepare_assets.py --source <folder with the 7 PNGs> --out <folder> [--zip <file>]

The output folder mirrors the repository layout. See README.md.
"""
import argparse
import zipfile
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

REPO = Path(__file__).resolve().parents[2]
FONT = REPO / "src/Synex.Client/Assets/Fonts/Vazir-Bold.ttf"
LANCZOS = Image.Resampling.LANCZOS

# Shape of the rounded square inside SynexIcon.png (1254x1254), measured on its
# red-lit edges. A colour key or flood fill would leak into the near-black
# interior, so the alpha mask is built from geometry only.
ICON_SOURCE_SIZE = (1254, 1254)
ICON_BOX = (107.0, 97.8, 1146.2, 1132.2)  # left, top, right, bottom
ICON_RADIUS = 258.0
ICON_EXPONENT = 2.15  # superellipse corner; 2.0 would be a circular arc
ICON_INSET = 1.5  # drops the edge pixels that are blended with the black margin

DARK = (13, 7, 9)


def rounded_mask(size, radius, exponent, scale=4):
    """Antialiased superellipse-cornered square, drawn large and downsampled."""
    big, r = size * scale, radius * scale
    curve = []
    for step in range(65):
        t = step / 64 * r
        rest = r * (1 - (1 - ((r - t) / r) ** exponent) ** (1 / exponent))
        curve.append((rest, t))  # top-left corner, from the top edge downwards
    top_left = curve[::-1]  # (x, y) running from the left edge to the top edge
    points = list(top_left)
    points += [(big - x, y) for x, y in reversed(top_left)]
    points += [(big - x, big - y) for x, y in top_left]
    points += [(x, big - y) for x, y in reversed(top_left)]
    mask = Image.new("L", (big, big), 0)
    ImageDraw.Draw(mask).polygon(points, fill=255)
    return mask.resize((size, size), LANCZOS)


def master_icon(source):
    im = Image.open(source).convert("RGB")
    if im.size != ICON_SOURCE_SIZE:
        raise SystemExit(f"{source.name}: expected {ICON_SOURCE_SIZE}, got {im.size}; re-measure ICON_BOX")
    left, top, right, bottom = ICON_BOX
    box = (left + ICON_INSET, top + ICON_INSET, right - ICON_INSET, bottom - ICON_INSET)
    size = 1024
    out = im.resize((size, size), LANCZOS, box=box).convert("RGBA")
    radius = (ICON_RADIUS - ICON_INSET) * size / (box[2] - box[0])
    out.putalpha(rounded_mask(size, radius, ICON_EXPONENT))
    return out


def sized(image, size):
    out = image.resize((size, size), LANCZOS)
    if size <= 48:
        out = out.filter(ImageFilter.UnsharpMask(radius=0.6, percent=60, threshold=0))
    return out


def save_ico(image, path, sizes):
    frames = [sized(image, s) for s in sizes]
    frames[-1].save(path, sizes=[(s, s) for s in sizes], append_images=frames[:-1])


def og_image(icon, path):
    width, height = 1200, 630
    canvas = Image.new("RGB", (width, height), DARK)
    glow = Image.new("L", (width, height), 0)
    ImageDraw.Draw(glow).ellipse((700, 330, 1500, 900), fill=150)
    ImageDraw.Draw(glow).ellipse((-300, -350, 350, 200), fill=90)
    glow = glow.filter(ImageFilter.GaussianBlur(130))
    canvas.paste(Image.new("RGB", canvas.size, (230, 0, 14)), mask=glow)

    font = ImageFont.truetype(str(FONT), 168)
    draw = ImageDraw.Draw(canvas)
    left, top, right, bottom = draw.textbbox((0, 0), "Synex", font=font)
    icon_size, gap = 300, 56
    x = (width - (icon_size + gap + right - left)) // 2
    mark = icon.resize((icon_size, icon_size), LANCZOS)
    canvas.paste(mark, (x, (height - icon_size) // 2), mark)
    draw.text((x + icon_size + gap - left, (height - (bottom - top)) // 2 - top), "Synex", font=font, fill="white")
    canvas.save(path, optimize=True)


def trimmed(image):
    """Crops transparent margins, ignoring near-invisible stray pixels."""
    return image.crop(image.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())


def whiten_dark_lettering(image):
    """Approved change to the CS2 name: navy letters become white, the orange "2" stays."""
    red, _, blue, _ = image.split()
    low_red = red.point(lambda v: 255 if v < 128 else 0)
    bluish = ImageChops.subtract(red, blue).point(lambda v: 255 if v == 0 else 0)
    out = image.copy()
    out.paste(Image.new("RGB", image.size, "white"), mask=ImageChops.darker(low_red, bluish))
    out.putalpha(image.getchannel("A"))
    return out


def game_icon(image, size):
    if image.getchannel("A").getextrema()[0] < 255:
        image = trimmed(image)
    side = max(image.size)
    square = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    square.paste(image, ((side - image.width) // 2, (side - image.height) // 2))
    return sized(square, size)


def banner(image, width, path_without_suffix):
    height = round(image.height * width / image.width)
    out = image.convert("RGB").resize((width, height), LANCZOS)
    out.save(f"{path_without_suffix}.webp", quality=80, method=6)
    out.save(f"{path_without_suffix}.jpg", quality=82, optimize=True, progressive=True)


def build(source, out):
    client = out / "src/Synex.Client/Assets"
    web = out / "src/Synex.Server/wwwroot"
    docs = out / "docs/assets"
    for folder in (client / "Games", web / "img/games", docs):
        folder.mkdir(parents=True, exist_ok=True)

    icon = master_icon(source / "SynexIcon.png")
    for size in (16, 32, 48, 64, 128, 180, 192, 256, 512, 1024):
        sized(icon, size).save(docs / f"synex-icon-{size}.png", optimize=True)
    for size in (32, 192, 512):
        sized(icon, size).save(web / f"img/synex-{size}.png", optimize=True)
    # iOS paints transparency black on its own terms, so give it our dark surface.
    touch = Image.new("RGB", (180, 180), DARK)
    mark = sized(icon, 180)
    touch.paste(mark, mask=mark)
    touch.save(web / "img/synex-apple-touch.png", optimize=True)
    save_ico(icon, client / "synex.ico", (16, 24, 32, 48, 64, 128, 256))
    save_ico(icon, web / "favicon.ico", (16, 32, 48))
    og_image(icon, web / "img/og-image.png")

    for prefix, name in (("cs2", "CS2Icon.png"), ("r6", "R6Icon.png")):
        original = Image.open(source / name).convert("RGBA")
        for size in (16, 24, 32, 48, 64):
            game_icon(original, size).save(client / f"Games/{prefix}-icon-{size}.png", optimize=True)

    # Banners are never upscaled: the R6 source is only 1248 px wide.
    for prefix, name, widths in (("cs2", "CS2Banner.png", (480, 960, 1600)),
                                 ("r6", "R6Banner.png", (480, 960, 1248))):
        original = Image.open(source / name)
        for width in widths:
            banner(original, width, web / f"img/games/{prefix}-banner-{width}")

    for prefix, name in (("cs2", "CS2Text.png"), ("r6", "R6Text.png")):
        text = Image.open(source / name).convert("RGBA")
        if prefix == "cs2":
            text = whiten_dark_lettering(text)
        text = trimmed(text)
        for width, suffix in ((480, ""), (960, "@2x")):
            height = round(text.height * width / text.width)
            text.resize((width, height), LANCZOS).save(web / f"img/games/{prefix}-name{suffix}.png", optimize=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    parser.add_argument("--zip", type=Path)
    args = parser.parse_args()
    build(args.source, args.out)
    if args.zip:
        with zipfile.ZipFile(args.zip, "w", zipfile.ZIP_DEFLATED) as archive:
            for file in sorted(p for p in args.out.rglob("*") if p.is_file()):
                archive.write(file, file.relative_to(args.out).as_posix())


if __name__ == "__main__":
    main()
