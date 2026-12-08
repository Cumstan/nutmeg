"""Build the mini-game board and the mouse hole from a CC0 plank photo texture.

    python tools/make_props.py

Reads  art_raw/textures/ambientcg_Planks037A.jpg  (ambientCG, CC0)
Writes Krakatuk/Assets/Resources/Sprites/mini_board.png, mini_hole.png, mini_cup.png (cup: own drawing)
"""
import math
import random
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
TEX = ROOT / "art_raw/textures/ambientcg_Planks037A.jpg"
OUT = ROOT / "Krakatuk/Assets/Resources/Sprites"

GOLD = (232, 179, 58)
GOLD_DARK = (150, 100, 25)
GOLD_LIGHT = (255, 230, 150)
OUTLINE = (59, 36, 24)


def warm_wood(size):
    """Tile the texture and grade it toward the game's warm palette (less photo, more toy)."""
    tex = Image.open(TEX).convert("RGB").resize((1024, 1024), Image.LANCZOS)
    w, h = size
    out = Image.new("RGB", size)
    for x in range(0, w, 1024):
        for y in range(0, h, 1024):
            out.paste(tex, (x, y))
    out = ImageEnhance.Brightness(out).enhance(1.45)
    out = ImageEnhance.Contrast(out).enhance(0.8)
    r, g, b = out.split()
    out = Image.merge("RGB", (r.point(lambda v: min(255, int(v * 1.12))),
                              g.point(lambda v: int(v * 0.93)),
                              b.point(lambda v: int(v * 0.72))))
    return out.filter(ImageFilter.SMOOTH_MORE)


def vignette(size, strength):
    w, h = size
    mask = Image.new("L", size, 0)
    d = ImageDraw.Draw(mask)
    d.rounded_rectangle([w * 0.06, h * 0.08, w * 0.94, h * 0.92], radius=int(h * 0.2), fill=255)
    mask = mask.filter(ImageFilter.GaussianBlur(h * 0.12))
    dark = Image.new("L", size, int(255 * (1 - strength)))
    return ImageChops.lighter(mask, dark)


def board():
    W, H = 1920, 1024
    frame, rim = 40, 10
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    radius = 36
    d.rounded_rectangle([0, 0, W - 1, H - 1], radius=radius, fill=OUTLINE)
    d.rounded_rectangle([rim, rim, W - 1 - rim, H - 1 - rim], radius=radius - 6, fill=GOLD_DARK)
    d.rounded_rectangle([rim + 4, rim + 4, W - 1 - rim - 6, H - 1 - rim - 6], radius=radius - 8, fill=GOLD)
    d.line([(radius, rim + 6), (W - radius, rim + 6)], fill=GOLD_LIGHT, width=4)

    inner = (W - 2 * frame, H - 2 * frame)
    wood = warm_wood(inner)
    black = Image.new("RGB", inner, (20, 10, 5))
    wood = Image.composite(wood, black, vignette(inner, 0.45))
    mask = Image.new("L", inner, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, inner[0] - 1, inner[1] - 1], radius=18, fill=255)
    img.paste(OUTLINE, (frame - 4, frame - 4, W - frame + 4, H - frame + 4))
    img.paste(wood, (frame, frame), mask)

    # Gold nails with a highlight in the corners and along the frame.
    for nx, ny in [(70, 70), (W - 70, 70), (70, H - 70), (W - 70, H - 70), (W // 2, 70), (W // 2, H - 70)]:
        d.ellipse([nx - 16, ny - 16, nx + 16, ny + 16], fill=OUTLINE)
        d.ellipse([nx - 12, ny - 12, nx + 12, ny + 12], fill=GOLD)
        d.ellipse([nx - 7, ny - 8, nx + 1, ny], fill=GOLD_LIGHT)
    img.save(OUT / "mini_board.png")


def hole():
    W, H = 512, 256
    cx, cy, rx, ry = W / 2, H / 2, 210, 92
    rnd = random.Random(7)
    jag = [1 + rnd.uniform(-0.06, 0.06) for _ in range(48)]

    def ragged(scale):
        pts = []
        for i in range(96):
            a = i / 96 * 2 * math.pi
            j = jag[i // 2] if i % 2 == 0 else (jag[i // 2] + jag[(i // 2 + 1) % 48]) / 2
            pts.append((cx + math.cos(a) * rx * scale * j, cy + math.sin(a) * ry * scale * j))
        return pts

    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.polygon(ragged(1.12), fill=OUTLINE)                      # outline
    rim = warm_wood((W, H)).convert("RGBA")
    rim = ImageEnhance.Brightness(rim).enhance(1.15)
    rim_mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(rim_mask).polygon(ragged(1.06), fill=255)
    img.paste(rim, (0, 0), rim_mask)                           # splintered lighter rim
    d.polygon(ragged(0.9), fill=OUTLINE)
    # Dark pit with a soft gradient: lighter at the bottom lip, black deep inside.
    pit = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    pd = ImageDraw.Draw(pit)
    for k in range(30, 0, -1):
        t = k / 30
        c = int(10 + 45 * (1 - t) ** 2)
        pd.ellipse([cx - rx * 0.86 * t, cy - ry * 0.8 * t + (1 - t) * 18,
                    cx + rx * 0.86 * t, cy + ry * 0.86 * t + (1 - t) * 18], fill=(c, c // 2, c // 3, 255))
    pit_mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(pit_mask).polygon(ragged(0.86), fill=255)
    img.paste(pit, (0, 0), pit_mask)
    # Shadow under the top edge.
    sh = Image.new("L", (W, H), 0)
    ImageDraw.Draw(sh).ellipse([cx - rx * 0.8, cy - ry * 0.85, cx + rx * 0.8, cy - ry * 0.25], fill=120)
    sh = ImageChops.multiply(sh.filter(ImageFilter.GaussianBlur(10)), pit_mask)
    img.paste((0, 0, 0, 255), (0, 0), sh)
    img.save(OUT / "mini_hole.png")


def cup():
    """Festive upside-down cup for the shell game: red, gold bands, snow dots. Drawn at 2x, then halved."""
    S = 2
    W, H = 400 * S, 440 * S
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    top_w, bot_w, top_y, bot_y = 230 * S, 360 * S, 30 * S, 420 * S
    cx = W / 2

    def body(inset, top=top_y, bot=bot_y):
        tw, bw = top_w / 2 - inset, bot_w / 2 - inset
        return [(cx - tw, top + inset), (cx + tw, top + inset), (cx + bw, bot - inset), (cx - bw, bot - inset)]

    d.polygon(body(0), fill=OUTLINE)
    d.ellipse([cx - top_w / 2, top_y - 22 * S, cx + top_w / 2, top_y + 30 * S], fill=OUTLINE)
    d.polygon(body(9 * S), fill=(179, 32, 42))
    d.ellipse([cx - top_w / 2 + 9 * S, top_y - 14 * S, cx + top_w / 2 - 9 * S, top_y + 22 * S], fill=(140, 22, 32))
    # Shadow side and highlight stripe for a cel-shaded look.
    d.polygon([(cx + 40 * S, top_y + 20 * S), (cx + top_w / 2 - 12 * S, top_y + 20 * S),
               (cx + bot_w / 2 - 12 * S, bot_y - 12 * S), (cx + 70 * S, bot_y - 12 * S)], fill=(140, 22, 32))
    d.polygon([(cx - 80 * S, top_y + 30 * S), (cx - 55 * S, top_y + 30 * S),
               (cx - 85 * S, bot_y - 40 * S), (cx - 115 * S, bot_y - 40 * S)], fill=(225, 90, 90))
    # Gold bands.
    for y0 in (120 * S, 330 * S):
        f = (y0 - top_y) / (bot_y - top_y)
        half = top_w / 2 + (bot_w - top_w) / 2 * f - 9 * S
        d.rectangle([cx - half, y0, cx + half, y0 + 26 * S], fill=GOLD)
        d.rectangle([cx - half, y0, cx + half, y0 + 7 * S], fill=GOLD_LIGHT)
        d.line([(cx - half, y0 + 26 * S), (cx + half, y0 + 26 * S)], fill=GOLD_DARK, width=4 * S)
    # Snow dots between the bands.
    rnd = random.Random(3)
    for _ in range(9):
        y = rnd.uniform(170, 300) * S
        f = (y - top_y) / (bot_y - top_y)
        half = top_w / 2 + (bot_w - top_w) / 2 * f - 40 * S
        x = cx + rnd.uniform(-half, half)
        r = rnd.uniform(6, 11) * S
        d.ellipse([x - r, y - r, x + r, y + r], fill=(243, 230, 200))
    # Bottom rim.
    d.rectangle([cx - bot_w / 2, bot_y - 30 * S, cx + bot_w / 2, bot_y], fill=OUTLINE)
    d.rectangle([cx - bot_w / 2 + 9 * S, bot_y - 26 * S, cx + bot_w / 2 - 9 * S, bot_y - 8 * S], fill=GOLD)
    img = img.resize((W // S, H // S), Image.LANCZOS)
    img.save(OUT / "mini_cup.png")


def tooth(lost):
    """HUD life icon: a molar drawn at 4x and downsampled. Lost = dark socket with a crack."""
    S = 4
    W, H = 128, 160
    img = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    def shape(inset, fill, outline=None, width=0):
        i = inset * S
        # crown
        d.rounded_rectangle((14 * S + i, 8 * S + i, 114 * S - i, 96 * S - i), radius=34 * S, fill=fill,
                            outline=outline, width=width)
        # two roots
        for x0, x1 in ((22, 58), (70, 106)):
            d.rounded_rectangle((x0 * S + i, 70 * S + i, x1 * S - i, 150 * S - i), radius=18 * S, fill=fill,
                                outline=outline, width=width)

    if lost:
        shape(0, OUTLINE + (200,))
        shape(7, (95, 60, 45, 230))
        d.line([(64 * S, 18 * S), (52 * S, 48 * S), (72 * S, 70 * S), (58 * S, 100 * S)], fill=OUTLINE + (255,), width=6 * S)
    else:
        shape(0, OUTLINE + (255,))
        shape(7, (250, 244, 228, 255))
        d.rounded_rectangle((70 * S, 18 * S, 100 * S, 60 * S), radius=14 * S, fill=(255, 255, 255, 255))   # shine
    img = img.resize((W, H), Image.LANCZOS)
    img.save(OUT / ("ui_tooth_lost.png" if lost else "ui_tooth.png"))


def coin():
    S = 4
    N = 128
    img = Image.new("RGBA", (N * S, N * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.ellipse((4 * S, 4 * S, 124 * S, 124 * S), fill=OUTLINE + (255,))
    d.ellipse((10 * S, 10 * S, 118 * S, 118 * S), fill=(232, 179, 58, 255))
    d.ellipse((22 * S, 22 * S, 106 * S, 106 * S), fill=(201, 140, 34, 255))
    d.ellipse((26 * S, 26 * S, 102 * S, 102 * S), fill=(240, 196, 80, 255))
    # a little walnut emboss
    d.ellipse((44 * S, 38 * S, 84 * S, 90 * S), fill=(201, 140, 34, 255))
    d.line([(64 * S, 40 * S), (64 * S, 88 * S)], fill=(160, 105, 25, 255), width=4 * S)
    d.ellipse((30 * S, 20 * S, 54 * S, 40 * S), fill=(255, 236, 170, 255))   # shine
    img.resize((N, N), Image.LANCZOS).save(OUT / "ui_coin.png")


def star(empty):
    S = 4
    N = 256
    img = Image.new("RGBA", (N * S, N * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cx = cy = N * S / 2

    def pts(r_out, r_in):
        out = []
        for k in range(10):
            r = r_out if k % 2 == 0 else r_in
            a = -math.pi / 2 + k * math.pi / 5
            out.append((cx + r * math.cos(a), cy + 12 * S + r * math.sin(a)))
        return out

    d.polygon(pts(124 * S, 56 * S), fill=OUTLINE + (255,))
    if empty:
        d.polygon(pts(104 * S, 44 * S), fill=(95, 60, 45, 255))
    else:
        d.polygon(pts(104 * S, 44 * S), fill=(232, 179, 58, 255))
        d.polygon(pts(70 * S, 30 * S), fill=(246, 206, 96, 255))
        d.ellipse((92 * S, 52 * S, 124 * S, 76 * S), fill=(255, 240, 190, 255))
    img.resize((N, N), Image.LANCZOS).save(OUT / ("ui_star_empty.png" if empty else "ui_star.png"))


if __name__ == "__main__":
    board()
    hole()
    cup()
    tooth(False)
    tooth(True)
    coin()
    star(False)
    star(True)
    print("ok")
