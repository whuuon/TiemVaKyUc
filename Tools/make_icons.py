"""Simple hand-stitched line icons (brown ink, rounded strokes), 96 px, drawn at 4x."""
import sys, os, math
from PIL import Image, ImageDraw
out = sys.argv[1] if len(sys.argv) > 1 else '/home/claude/art/kit2'
os.makedirs(out, exist_ok=True)
S = 4; N = 96; W = N * S; INK = (96, 62, 38, 255); LW = int(9 * S)
def new(): im = Image.new('RGBA', (W, W), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)
def P(x, y): return (x * S, y * S)
def cap(d, pts, w=LW, col=INK):
    d.line([P(*p) for p in pts], fill=col, width=w, joint='curve')
    for p in (pts[0], pts[-1]): d.ellipse([P(p[0] - w / S / 2, p[1] - w / S / 2), P(p[0] + w / S / 2, p[1] + w / S / 2)], fill=col)
def arc(d, cx, cy, r, a0, a1, w=LW, col=INK, n=40):
    pts = [(cx + r * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + r * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + 1)]
    cap(d, pts, w, col); return pts
def head(d, tip, ang, size=16, col=INK):
    a = math.radians(ang)
    l = (tip[0] - size * math.cos(a - .6), tip[1] - size * math.sin(a - .6)); r = (tip[0] - size * math.cos(a + .6), tip[1] - size * math.sin(a + .6))
    cap(d, [l, tip, r], LW, col)
def save(im, n): im.resize((N, N), Image.LANCZOS).save(os.path.join(out, 'icon_' + n + '.png'))

im, d = new(); pts = arc(d, 48, 50, 26, -200, 60); head(d, pts[-1], 150); save(im, 'rotate')
im, d = new(); d.polygon([P(42, 22), P(42, 74), P(14, 74)], fill=INK); d.polygon([P(54, 22), P(54, 74), P(82, 74)], outline=INK, width=int(6 * S)); cap(d, [(48, 14), (48, 82)], int(4 * S)); save(im, 'flip')
im, d = new(); pts = arc(d, 52, 54, 24, -90, 130); cap(d, [(52, 30), (30, 30)]); head(d, (24, 30), 180); save(im, 'undo')
im, d = new(); cap(d, [(22, 50), (40, 68), (74, 30)]); save(im, 'check')
im, d = new(); arc(d, 42, 42, 22, 0, 360); cap(d, [(58, 58), (78, 78)]); cap(d, [(42, 32), (42, 52)], int(7 * S)); cap(d, [(32, 42), (52, 42)], int(7 * S)); save(im, 'zoom')
im, d = new(); pts = arc(d, 48, 50, 26, -60, 250); head(d, pts[0], -150); save(im, 'restart')
im, d = new(); d.ellipse([P(28, 14), P(68, 54)], outline=INK, width=LW); cap(d, [(40, 62), (56, 62)]); cap(d, [(42, 74), (54, 74)]); cap(d, [(48, 26), (48, 30)], int(6 * S)); save(im, 'hint')
im, d = new(); cap(d, [(36, 24), (36, 72)], int(12 * S)); cap(d, [(60, 24), (60, 72)], int(12 * S)); save(im, 'pause')
im, d = new(); cap(d, [(74, 48), (24, 48)]); head(d, (22, 48), 180, 20); save(im, 'back')
im, d = new(); cap(d, [(58, 22), (34, 48), (58, 74)], int(11 * S), (194, 97, 74, 255)); save(im, 'chev_left')
im, d = new(); cap(d, [(38, 22), (62, 48), (38, 74)], int(11 * S), (194, 97, 74, 255)); save(im, 'chev_right')
# mode icons
im, d = new(); d.rounded_rectangle([P(20, 20), P(76, 76)], radius=8 * S, outline=INK, width=LW); cap(d, [(48, 32), (48, 64)]); cap(d, [(32, 48), (64, 48)]); save(im, 'place')
im, d = new(); cap(d, [(26, 70), (66, 30)], int(12 * S)); d.polygon([P(18, 80), P(22, 64), P(34, 76)], fill=INK); save(im, 'paint')
im, d = new()
for i in range(5): cap(d, [(18 + i * 13, 48), (24 + i * 13, 48)], int(7 * S))
cap(d, [(70, 30), (80, 48), (70, 66)], int(6 * S)); save(im, 'seam')
im, d = new(); d.rounded_rectangle([P(22, 44), P(74, 72)], radius=6 * S, outline=INK, width=LW); cap(d, [(30, 44), (52, 22), (78, 44)], int(7 * S)); save(im, 'erase')
print('ok')

# ---- v3 additions: gear, close, checklist, quilt, bag, book, profile, shop, sound
im, d = new()
cx = cy = 48
pts = []
for k in range(16):
    a = k * math.pi / 8; r = 34 if k % 2 == 0 else 26
    for j in (-1, 1):
        aa = a + j * .17; pts.append((cx + r * math.cos(aa), cy + r * math.sin(aa)))
d.polygon([P(*p) for p in pts], fill=INK)
d.ellipse([P(36, 36), P(60, 60)], fill=(0, 0, 0, 0))
save(im, 'gear')
im, d = new(); RED = (194, 74, 58, 255)
cap(d, [(28, 28), (68, 68)], int(12 * S), RED); cap(d, [(68, 28), (28, 68)], int(12 * S), RED); save(im, 'close')
im, d = new(); d.rounded_rectangle([P(22, 14), P(74, 84)], radius=8 * S, outline=INK, width=LW)
d.rounded_rectangle([P(36, 8), P(60, 20)], radius=4 * S, fill=INK)
for y in (38, 54, 70): cap(d, [(32, y), (38, y + 5), (46, y - 4)], int(5 * S)); cap(d, [(52, y), (64, y)], int(5 * S))
save(im, 'checklist')
im, d = new()
for i in range(3):
    for j in range(3):
        col = [(194, 97, 74, 255), (141, 176, 122, 255), (236, 182, 78, 255), (111, 160, 200, 255)][(i + j * 2) % 4]
        d.rectangle([P(18 + i * 20, 18 + j * 20), P(36 + i * 20, 36 + j * 20)], fill=col)
d.rounded_rectangle([P(16, 16), P(80, 80)], radius=6 * S, outline=INK, width=int(6 * S))
for t in (37, 57): d.line([P(t, 18), P(t, 78)], fill=(255, 246, 226, 255), width=int(2 * S)); d.line([P(18, t), P(78, t)], fill=(255, 246, 226, 255), width=int(2 * S))
save(im, 'quilt')
im, d = new(); d.rounded_rectangle([P(16, 34), P(80, 82)], radius=10 * S, outline=INK, width=LW)
arc(d, 48, 34, 14, 180, 360); cap(d, [(16, 52), (80, 52)], int(6 * S)); d.rounded_rectangle([P(42, 46), P(54, 60)], radius=3 * S, fill=INK); save(im, 'bag')
im, d = new(); d.polygon([P(48, 26), P(14, 18), P(14, 76), P(48, 84)], outline=INK, width=int(8 * S)); d.polygon([P(48, 26), P(82, 18), P(82, 76), P(48, 84)], outline=INK, width=int(8 * S))
cap(d, [(48, 26), (48, 84)], int(6 * S)); cap(d, [(24, 38), (40, 42)], int(4 * S)); cap(d, [(24, 52), (40, 56)], int(4 * S)); cap(d, [(56, 42), (72, 38)], int(4 * S)); save(im, 'book')
im, d = new(); d.ellipse([P(32, 14), P(64, 46)], outline=INK, width=LW); arc(d, 48, 86, 30, 200, 340); save(im, 'profile')
im, d = new(); d.polygon([P(14, 40), P(82, 40), P(74, 20), P(22, 20)], fill=INK)
for k in range(4): d.ellipse([P(14 + k * 17, 32), P(31 + k * 17, 48)], fill=(236, 182, 78, 255) if k % 2 else (194, 97, 74, 255))
d.rounded_rectangle([P(20, 48), P(76, 82)], radius=4 * S, outline=INK, width=LW); d.rectangle([P(40, 60), P(56, 82)], fill=INK); save(im, 'shop')
