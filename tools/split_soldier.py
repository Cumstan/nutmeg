import sys
from PIL import Image
src, out = sys.argv[1], sys.argv[2]
im = Image.open(src).convert("RGBA"); w, h = im.size; px = im.load()
body = Image.new("RGBA", (w, h)); front = Image.new("RGBA", (w, h)); back = Image.new("RGBA", (w, h))
b, f, k = body.load(), front.load(), back.load()
CUT, SPLIT = 575, 255
def coat(p): r, g, bl, a = p; return r > 80 and r > g + 30 and r > bl + 20
for y in range(h):
    for x in range(w):
        p = px[x, y]
        if p[3] == 0: continue
        c = coat(p) and y < 605
        if y < CUT or c: b[x, y] = p
        if y >= CUT - 25 and not c:
            (f if x < SPLIT else k)[x, y] = p
body.save(f"{out}/soldier_body.png"); front.save(f"{out}/soldier_leg_front.png"); back.save(f"{out}/soldier_leg_back.png")
pv = Image.new("RGBA", (w * 3 + 20, h), (255, 0, 255, 255))
for i, im2 in enumerate((body, front, back)): pv.alpha_composite(im2, (i * (w + 10), 0))
pv.thumbnail((900, 500)); pv.convert("RGB").save(f"{out}/split_preview.png")
print(w, h)
