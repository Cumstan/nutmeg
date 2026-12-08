import sys, math
from PIL import Image, ImageFilter, ImageDraw
W = H = 256
im = Image.new("RGB", (W, H))
px = im.load()
for y in range(H):
    v = y / (H - 1)
    for x in range(W):
        u = x / (W - 1)
        # deep red cavity: darkest in the throat (centre), lighter toward the gums at the bottom
        d = math.hypot((u - 0.5) / 0.42, (v - 0.55) / 0.5)
        throat = max(0.0, 1.0 - d)
        base = (0.30, 0.07, 0.08)
        k = 0.75 - 0.55 * throat ** 1.3          # throat darkening
        k *= 0.55 + 0.45 * min(1.0, v / 0.35)    # shadow of the upper teeth
        k *= 0.7 + 0.3 * (1 - abs(u - 0.5) * 2) ** 0.5   # cheeks in shadow
        px[x, y] = tuple(int(255 * c * k) for c in base)
dr = ImageDraw.Draw(im, "RGBA")
# palate ridges near the top, faint
for i in range(5):
    y = 40 + i * 12
    dr.arc((40, y - 30, 216, y + 30), 20, 160, fill=(120, 30, 34, 40), width=3)
# gum line at the bottom with a soft highlight
for y in range(222, H):
    t = (y - 222) / (H - 222)
    dr.line((0, y, W, y), fill=(int(120 - 50 * t), int(28 - 12 * t), int(32 - 12 * t), 255))
dr.line((0, 222, W, 222), fill=(150, 46, 48, 200), width=2)
# glossy highlight streaks
im = im.filter(ImageFilter.GaussianBlur(1.2))
im.save(sys.argv[1])
