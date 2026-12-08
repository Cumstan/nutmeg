"""Recraft PNGs (real transparency) → game sprites.

    python tools/process_recraft.py

Reads  art_raw/recraft/*.png  (Recraft, plus Gemini art cut out by hand: room_bg, mini_gift_*, boost_*)
Writes Krakatuk/Assets/Resources/Sprites/<name>.png  (trimmed, scaled, sides multiple of 4)

Special cases:
- nutcracker_head_B → nutcracker_head + nutcracker_jaw on the SAME canvas, so both share one
  pivot on the mouth line (see SpriteImport.NutcrackerCutPivot). The jaw is only the brown
  block with the lower teeth and the beard; side whiskers stay on the head.
- room_star: the hanging loop above the star is erased.
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parent.parent
RAW = ROOT / "art_raw/recraft"
OUT = ROOT / "Krakatuk/Assets/Resources/Sprites"

MAX_SIDE = {"room_garland": 2048, "room_bg": 2048}
SMALL = ("mini_gift_", "boost_")      # HUD / board icons: 512 is plenty
DEFAULT_MAX = 1024

# nutcracker_head_B.png (1024×1576): straight gap between upper and lower teeth, jaw block x range.
JAW_CUT_Y = 1127
JAW_X = (262, 762)
STAR_LOOP_BOTTOM = 236


def fit(img, max_side):
    """Scale so the longer side ≤ max_side, then pad to multiples of 4."""
    w, h = img.size
    s = min(1.0, max_side / max(w, h))
    w2, h2 = max(4, round(w * s)), max(4, round(h * s))
    img = img.resize((w2, h2), Image.LANCZOS) if s < 1 else img
    pw, ph = (w2 + 3) // 4 * 4, (h2 + 3) // 4 * 4
    if (pw, ph) != (w2, h2):
        canvas = Image.new("RGBA", (pw, ph), (0, 0, 0, 0))
        canvas.paste(img, ((pw - w2) // 2, ph - h2))   # keep the bottom edge (things stand on it)
        img = canvas
    return img


def trim(img, pad=4):
    box = img.getbbox()
    l, t, r, b = box
    return img.crop((max(0, l - pad), max(0, t - pad), min(img.width, r + pad), min(img.height, b + pad)))


def nutcracker():
    src = Image.open(RAW / "nutcracker_head_B.png").convert("RGBA")
    l, t, r, b = src.getbbox()
    l, t, r, b = l - 4, t - 4, r + 4, b + 4
    head = src.copy()
    jaw = Image.new("RGBA", src.size, (0, 0, 0, 0))
    region = (JAW_X[0], JAW_CUT_Y, JAW_X[1], src.height)
    jaw.paste(src.crop(region), region[:2])
    head.paste((0, 0, 0, 0), region)

    scale = 1024 / (b - t)
    size = (round((r - l) * scale) // 4 * 4, 1024)
    for name, img in (("nutcracker_head", head), ("nutcracker_jaw", jaw)):
        img.crop((l, t, r, b)).resize(size, Image.LANCZOS).save(OUT / f"{name}.png")
    pivot = (b - JAW_CUT_Y) / (b - t)
    print(f"nutcracker: {size}, cut pivot y = {pivot:.4f}  (SpriteImport.NutcrackerCutPivot)")


def star():
    img = Image.open(RAW / "room_star.png").convert("RGBA")
    img.paste((0, 0, 0, 0), (0, 0, img.width, STAR_LOOP_BOTTOM))
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    nutcracker()
    for path in sorted(RAW.glob("*.png")):
        name = path.stem
        if name == "nutcracker_head_B":
            continue
        img = star() if name == "room_star" else Image.open(path).convert("RGBA")
        limit = 512 if name.startswith(SMALL) else MAX_SIDE.get(name, DEFAULT_MAX)
        img = fit(trim(img), limit)
        img.save(OUT / f"{name}.png")
        print(f"{name}: {img.size}")


if __name__ == "__main__":
    main()
