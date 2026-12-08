import sys
from collections import deque
from PIL import Image, ImageFilter
src_dir, out_dir = sys.argv[1], sys.argv[2]
JAW_HALF = {"ice": 112, "gingerbread": 135, "gold": 126}
CUTS = {"ice": 806, "gingerbread": 1017, "gold": 1086}
CW, CH, PIVOT = 568, 1024, 0.264          # original canvas and mouth-line pivot (from the bottom)
MOUTH_Y = round(CH * (1 - PIVOT))          # mouth line, px from the top
def mask(img):
    w, h = img.size; px = img.load(); bg = bytearray(w * h); q = deque()
    def is_bg(p): return max(p) - min(p) <= 20 and min(p) >= 236   # near-pure white only
    for x in range(w): q.extend([(x, 0), (x, h - 1)])
    for y in range(h): q.extend([(0, y), (w - 1, y)])
    while q:
        x, y = q.popleft(); i = y * w + x
        if bg[i] or not is_bg(px[x, y]): continue
        bg[i] = 1
        if x > 0: q.append((x - 1, y))
        if x < w - 1: q.append((x + 1, y))
        if y > 0: q.append((x, y - 1))
        if y < h - 1: q.append((x, y + 1))
    a = Image.frombytes("L", (w, h), bytes(0 if b else 255 for b in bg))
    return a.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.7))
sheet = []
for sid, cut in CUTS.items():
    img = Image.open(f"{src_dir}/skin_{sid}.png").convert("RGB")
    rgba = img.convert("RGBA"); rgba.putalpha(mask(img))
    x0, y0, x1, y1 = rgba.getbbox()
    above, below, width = cut - y0, y1 - cut, x1 - x0
    s = min((CW - 16) / width, (MOUTH_Y - 8) / above, (CH - MOUTH_Y - 8) / below)
    part = rgba.crop((x0, y0, x1, y1)).resize((round(width * s), round((y1 - y0) * s)), Image.LANCZOS)
    canvas = Image.new("RGBA", (CW, CH))
    px_ = (CW - part.width) // 2; py_ = MOUTH_Y - round(above * s)
    canvas.alpha_composite(part, (px_, py_))
    # The jaw is only the middle column below the mouth line (teeth, jaw block, beard); hair at the sides stays on the head.
    half = JAW_HALF[sid]; x0j, x1j = CW // 2 - half, CW // 2 + half
    head = canvas.copy(); jaw = Image.new("RGBA", (CW, CH))
    jaw.paste(canvas.crop((x0j, MOUTH_Y, x1j, CH)), (x0j, MOUTH_Y))
    head.paste((0, 0, 0, 0), (x0j, MOUTH_Y, x1j, CH))
    head.save(f"{out_dir}/nutcracker_head_{sid}.png"); jaw.save(f"{out_dir}/nutcracker_jaw_{sid}.png")
    pv = Image.new("RGBA", (CW, CH + 60), (90, 40, 30, 255)); pv.alpha_composite(jaw, (0, 60)); pv.alpha_composite(head, (0, 0))
    sheet.append(pv); print(sid, round(s, 3))
out = Image.new("RGBA", (CW * 3, CH + 60)); [out.alpha_composite(p, (i * CW, 0)) for i, p in enumerate(sheet)]
out.thumbnail((1200, 800)); out.convert("RGB").save(f"{out_dir}/skins_preview.jpg")
