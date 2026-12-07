"""Turn Gemini raw images (fake checkerboard background, JPEG-quality) into game sprites.

    python tools/process_art.py

Reads  art_raw/*.png (Gemini output, see ART_PROMPTS.md)
Writes Krakatuk/Assets/Resources/Sprites/*.png  (RGBA, trimmed, sides multiple of 4)

Background = low-saturation pixels connected to the image border (both the light and the
dark-grey checkerboard). The outline of every sprite is dark brown, which stops the fill.
"""
from collections import deque
from pathlib import Path

from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
RAW = ROOT / "art_raw"
OUT = ROOT / "Krakatuk/Assets/Resources/Sprites"

NUT_SIZE = 384
NUTCRACKER_HEIGHT = 1024
JAW_CUT_Y = 863 / 2528          # between upper and lower row of teeth in nutcracker_A1.png

SAT_MAX = 14                    # checkerboard is grey; JPEG noise stays under this
VAL_MIN = 70                    # do not eat the dark outline


def is_bg(px):
    r, g, b = px[:3]
    return max(r, g, b) - min(r, g, b) <= SAT_MAX and max(r, g, b) >= VAL_MIN


def background_mask(img):
    w, h = img.size
    px = img.load()
    bg = bytearray(w * h)
    q = deque()
    for x in range(w):
        q.append((x, 0)); q.append((x, h - 1))
    for y in range(h):
        q.append((0, y)); q.append((w - 1, y))
    while q:
        x, y = q.popleft()
        i = y * w + x
        if bg[i] or not is_bg(px[x, y]):
            continue
        bg[i] = 1
        if x > 0: q.append((x - 1, y))
        if x < w - 1: q.append((x + 1, y))
        if y > 0: q.append((x, y - 1))
        if y < h - 1: q.append((x, y + 1))
    return bg


def cut_out(img):
    img = img.convert("RGB")
    w, h = img.size
    bg = background_mask(img)
    alpha = Image.frombytes("L", (w, h), bytes(0 if b else 255 for b in bg))
    # Shrink by 1 px (kills the light JPEG fringe), then soften the edge.
    alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.7))
    out = img.convert("RGBA")
    out.putalpha(alpha)
    return bleed(out)


def bleed(img):
    """Copy edge colours into transparent pixels so bilinear filtering shows no halo."""
    rgb = img.convert("RGB").filter(ImageFilter.MaxFilter(5))
    solid = img.getchannel("A").point(lambda a: 255 if a > 0 else 0)
    base = Image.composite(img.convert("RGB"), rgb, solid)
    base.putalpha(img.getchannel("A"))
    return base


def trim_pad4(img, pad=4):
    box = img.getchannel("A").getbbox()
    img = img.crop(box)
    w = (img.width + 2 * pad + 3) // 4 * 4
    h = (img.height + 2 * pad + 3) // 4 * 4
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.paste(img, ((w - img.width) // 2, (h - img.height) // 2))
    return canvas


def fit(img, max_w, max_h):
    img = img.copy()
    img.thumbnail((max_w, max_h), Image.LANCZOS)
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    for src in sorted(RAW.glob("nut_*.png")):
        sprite = trim_pad4(cut_out(fit(Image.open(src), NUT_SIZE, NUT_SIZE)))
        sprite.save(OUT / src.name)
        print(f"{src.name:28s} -> {sprite.size}")

    raw = Image.open(RAW / "nutcracker_A1.png")
    scale = NUTCRACKER_HEIGHT / raw.height
    body = cut_out(raw.resize((round(raw.width * scale) // 4 * 4, NUTCRACKER_HEIGHT), Image.LANCZOS))
    cut = round(JAW_CUT_Y * body.height)
    # Same width and x-origin for both halves: they line up when jaw offset is 0.
    head = body.crop((0, 0, body.width, cut))
    jaw = body.crop((0, cut, body.width, body.height))
    for name, part in (("nutcracker_head.png", head), ("nutcracker_jaw.png", jaw)):
        h4 = (part.height + 3) // 4 * 4
        canvas = Image.new("RGBA", (part.width, h4), (0, 0, 0, 0))
        canvas.paste(part, (0, 0 if name.endswith("jaw.png") else h4 - part.height))
        canvas.save(OUT / name)
        print(f"{name:28s} -> {canvas.size}")
    print(f"jaw cut at {cut}px of {body.height}px (head bottom / jaw top)")


if __name__ == "__main__":
    main()
