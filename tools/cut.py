import sys
from collections import deque
from PIL import Image, ImageFilter
SAT_MAX, VAL_MIN = 28, 150
def is_bg(p):
    r,g,b = p[:3]
    return max(r,g,b)-min(r,g,b) <= SAT_MAX and max(r,g,b) >= VAL_MIN
src, dst = sys.argv[1], sys.argv[2]
img = Image.open(src).convert("RGB")
w,h = img.size; px = img.load()
bg = bytearray(w*h); q = deque()
for x in range(w): q.append((x,0)); q.append((x,h-1))
for y in range(h): q.append((0,y)); q.append((w-1,y))
while q:
    x,y = q.popleft(); i = y*w+x
    if bg[i] or not is_bg(px[x,y]): continue
    bg[i] = 1
    if x>0: q.append((x-1,y))
    if x<w-1: q.append((x+1,y))
    if y>0: q.append((x,y-1))
    if y<h-1: q.append((x,y+1))
# second pass: enclosed regions matching the corner bg colour
import statistics
br,bgc,bb = [statistics.median(px[x,y][k] for x,y in [(2,2),(w-3,2),(2,h-3),(w-3,h-3)]) for k in range(3)]
def near(p): return abs(p[0]-br)<=16 and abs(p[1]-bgc)<=16 and abs(p[2]-bb)<=16
seen = bytearray(w*h)
edge_only = len(sys.argv) > 3 and sys.argv[3] == 'edge'   # keep enclosed white (ice highlights, snow)
for sy in range(0,h,2) if not edge_only else []:
    for sx in range(0,w,2):
        i0=sy*w+sx
        if bg[i0] or seen[i0] or not near(px[sx,sy]): continue
        comp=[]; q2=deque([(sx,sy)])
        while q2:
            x,y=q2.popleft(); i=y*w+x
            if seen[i] or bg[i] or not near(px[x,y]): continue
            seen[i]=1; comp.append(i)
            if x>0: q2.append((x-1,y))
            if x<w-1: q2.append((x+1,y))
            if y>0: q2.append((x,y-1))
            if y<h-1: q2.append((x,y+1))
        if len(comp) >= 400:
            for i in comp: bg[i]=1
alpha = Image.frombytes("L",(w,h),bytes(0 if b else 255 for b in bg))
alpha = alpha.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
out = img.convert("RGBA"); out.putalpha(alpha)
bbox = alpha.getbbox()
m = 24
out = out.crop((max(0,bbox[0]-m),max(0,bbox[1]-m),min(w,bbox[2]+m),min(h,bbox[3]+m)))
out.save(dst)
a = out.getchannel("A")
print(dst, out.size, [out.getpixel(p)[3] for p in [(0,0),(out.width-1,0),(0,out.height-1),(out.width-1,out.height-1)]])
# preview on magenta
pv = Image.new("RGBA", out.size, (255,0,255,255)); pv.alpha_composite(out); pv.thumbnail((600,600)); pv.save(dst.replace('.png','_preview.png') if 'preview' not in dst else dst)
