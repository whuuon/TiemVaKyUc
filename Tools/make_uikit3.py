"""Dear Threads UI kit v3: carved-wood embroidery frame with linen inset, quilted lining, brass corner buttons,
fancy ribbon banner, start button, emote bubbles. Drawn at 4x, 9-slice friendly."""
import math, os, sys
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFilter
out = sys.argv[1] if len(sys.argv) > 1 else '/home/claude/art/kit3'
os.makedirs(out, exist_ok=True)
rng = np.random.default_rng(21)
S = 4

def noise(h, w, sx, sy, amp):
    n = rng.normal(0, 1, (h, w)).astype(np.float32)
    return cv2.GaussianBlur(n, (0, 0), sigmaX=sx, sigmaY=sy) * amp

def rr(w, h, r, inset=0.0):
    im = Image.new('L', (w * S, h * S), 0)
    ImageDraw.Draw(im).rounded_rectangle([inset * S, inset * S, (w - inset) * S - 1, (h - inset) * S - 1], radius=max(1, r) * S, fill=255)
    return np.asarray(im.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255

def dist(m): return cv2.distanceTransform((m > .5).astype(np.uint8), cv2.DIST_L2, 5)

def over(base, top):
    a = top[..., 3:4] / 255
    base[..., :3] = base[..., :3] * (1 - a) + top[..., :3] * a
    base[..., 3:4] = np.maximum(base[..., 3:4], top[..., 3:4]); return base

def layer(w, h): return np.zeros((h, w, 4), np.float32)

def stitch_path(w, h, inset, r, dash, gap, width, color, shadow=True):
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = inset * S, inset * S, (w - inset) * S, (h - inset) * S; R = r * S
    pts = []
    def line(ax, ay, bx, by, n=60): pts.extend([(ax + (bx - ax) * i / n, ay + (by - ay) * i / n) for i in range(n)])
    def arc(cx, cy, a0, a1, n=30): pts.extend([(cx + math.cos(a0 + (a1 - a0) * i / n) * R, cy + math.sin(a0 + (a1 - a0) * i / n) * R) for i in range(n)])
    line(x0 + R, y0, x1 - R, y0); arc(x1 - R, y0 + R, -math.pi / 2, 0); line(x1, y0 + R, x1, y1 - R); arc(x1 - R, y1 - R, 0, math.pi / 2)
    line(x1 - R, y1, x0 + R, y1); arc(x0 + R, y1 - R, math.pi / 2, math.pi); line(x0, y1 - R, x0, y0 + R); arc(x0 + R, y0 + R, math.pi, 1.5 * math.pi)
    P = np.array(pts); seg = np.r_[0, np.cumsum(np.hypot(*np.diff(np.vstack([P, P[:1]]), axis=0).T))]
    n = int(seg[-1] // ((dash + gap) * S)); per = seg[-1] / n
    def at(s):
        i = min(max(np.searchsorted(seg, s) - 1, 0), len(P) - 1); j = (i + 1) % len(P)
        t = (s - seg[i]) / max(seg[i + 1] - seg[i], 1e-6); return P[i] + (P[j] - P[i]) * t
    for k in range(n):
        a = at(k * per); b = at(k * per + per * dash / (dash + gap))
        if shadow: d.line([tuple(a + S), tuple(b + S)], fill=(0, 0, 0, 90), width=int(width * S))
        d.line([tuple(a), tuple(b)], fill=color, width=int(width * S))
        d.line([tuple(a - S * .4), tuple(b - S * .4)], fill=(255, 255, 255, 70), width=max(1, int(width * S * .35)))
    return np.asarray(im.resize((w, h), Image.LANCZOS)).astype(np.float32)

def brass_button(size):
    im = Image.new('RGBA', (size * S, size * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); c = size * S / 2
    d.ellipse([S, 3 * S, size * S - S, size * S - S], fill=(40, 22, 10, 140))
    d.ellipse([S, S, size * S - 3 * S, size * S - 3 * S], fill=(120, 76, 30, 255))
    d.ellipse([3 * S, 3 * S, size * S - 5 * S, size * S - 5 * S], fill=(222, 170, 80, 255))
    d.ellipse([6 * S, 5 * S, size * S - 12 * S, size * S * .45], fill=(250, 220, 150, 255))
    for dx, dy in [(-1, -1), (1, -1), (-1, 1), (1, 1)]:
        hx, hy = c - S + dx * size * S * .13, c - S + dy * size * S * .13
        d.ellipse([hx - 1.6 * S, hy - 1.6 * S, hx + 1.6 * S, hy + 1.6 * S], fill=(90, 56, 22, 255))
    d.line([(c - S - size * S * .13, c - S - size * S * .13), (c - S + size * S * .13, c - S + size * S * .13)], fill=(196, 58, 50, 255), width=2 * S)
    d.line([(c - S + size * S * .13, c - S - size * S * .13), (c - S - size * S * .13, c - S + size * S * .13)], fill=(196, 58, 50, 255), width=2 * S)
    return np.asarray(im.resize((size, size), Image.LANCZOS)).astype(np.float32)

def save(arr, name): Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(out, name))

# ------------------------------------------------------------------ main frame (border 96)
W = H = 320; RIM = 30
outer = rr(W, H, 34, 2); dd = dist(outer)
y, x = np.mgrid[0:H, 0:W].astype(np.float32)
# carved honey wood rim: grain along the rim direction + bevel
grain_h = noise(H, W, 30, .9, 12) + noise(H, W, 4, .5, 6)
grain_v = noise(H, W, .9, 30, 12) + noise(H, W, .5, 4, 6)
horiz = (np.minimum(y, H - y) < np.minimum(x, W - x)).astype(np.float32)
grain = grain_h * horiz + grain_v * (1 - horiz)
wood = np.array([176, 112, 62], np.float32) + grain[..., None]
bevel = np.clip(1 - np.abs(dd - RIM / 2) / (RIM / 2), 0, 1)
wood = wood * (.72 + .38 * bevel)[..., None]
light = ((y < H / 2) * (dd < 8)).astype(np.float32)[..., None] * 28
wood = wood + light
frame = layer(W, H); frame[..., :3] = wood; frame[..., 3] = outer * 255
# dark groove + gold bead line on the rim
groove = (np.abs(dd - RIM + 3) < 1.6).astype(np.float32)
frame[..., :3] = frame[..., :3] * (1 - .55 * groove[..., None])
bead = np.clip(1 - np.abs(dd - 9) / 1.4, 0, 1)
frame[..., :3] = frame[..., :3] * (1 - bead[..., None]) + np.array([240, 196, 110]) * bead[..., None] * .9 + frame[..., :3] * bead[..., None] * .1
# linen inset with quilted diamond lining + inner shadow
inner = rr(W, H, 18, RIM); di = dist(inner)
lin = np.array([244, 232, 206], np.float32) + (np.sin(x * np.pi / 1.6) * np.sin(y * np.pi / 1.6) * 3 + noise(H, W, .6, .6, 4) + noise(H, W, 8, 8, 4))[..., None]
q = ((np.abs(((x + y) % 48) - 24) < .7) | (np.abs(((x - y) % 48) - 24) < .7)).astype(np.float32)
lin = lin - q[..., None] * 10
lin = lin * (1 - .3 * np.exp(-di / 7))[..., None]
L = layer(W, H); L[..., :3] = lin; L[..., 3] = inner * 255
frame = over(frame, L)
frame = over(frame, stitch_path(W, H, RIM + 12, 12, 8, 5, 2.4, (176, 72, 58, 235)))
# brass corner buttons (stay in the 9-slice corners)
bb = brass_button(30)
for cx, cy in [(4, 4), (W - 34, 4), (4, H - 34), (W - 34, H - 34)]:
    frame[cy:cy + 30, cx:cx + 30] = over(frame[cy:cy + 30, cx:cx + 30].copy(), bb)
save(frame, 'frame.png')

# soft drop shadow (border 96)
sh = cv2.GaussianBlur(rr(W, H, 40, 26), (0, 0), 14)
save(np.dstack([np.zeros((H, W, 3)), sh * 210]), 'frame_shadow.png')

# ------------------------------------------------------------------ banner (border 110,0,110,0)
BW, BH = 520, 128
im = Image.new('RGBA', (BW * S, BH * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
def P(pts): return [(px * S, py * S) for px, py in pts]
dark, mid, gold = (126, 46, 36, 255), (196, 86, 66, 255), (246, 200, 112, 255)
# tails
for flip in (1, -1):
    def fx(v): return v if flip == 1 else BW - v
    d.polygon(P([(fx(4), 44), (fx(84), 44), (fx(84), 116), (fx(4), 116), (fx(32), 80)]), fill=dark)
    d.polygon(P([(fx(60), 30), (fx(92), 44), (fx(92), 116), (fx(60), 104)]), fill=(90, 30, 24, 255))
# body with slight arch
body = [(60, 18), (BW / 2, 8), (BW - 60, 18), (BW - 60, 98), (BW / 2, 90), (60, 98)]
d.polygon(P(body), fill=mid)
bim = np.asarray(im).astype(np.float32)
h_, w_ = bim.shape[:2]
yy, xx = np.mgrid[0:h_, 0:w_].astype(np.float32) / S
shade = 1.08 - .2 * np.clip((yy - 14) / 84, 0, 1)
weave = (np.sin(xx * np.pi / 1.5) * np.sin(yy * np.pi / 1.5))[..., None] * 5
bim[..., :3] = np.clip(bim[..., :3] * shade[..., None] + weave, 0, 255)
im = Image.fromarray(bim.astype(np.uint8)); d = ImageDraw.Draw(im)
# gold piping + stitches
d.line(P([(60, 22), (BW / 2, 12), (BW - 60, 22)]), fill=gold, width=3 * S)
d.line(P([(60, 94), (BW / 2, 86), (BW - 60, 94)]), fill=gold, width=3 * S)
for ypair in [((60, 30), (BW / 2, 20), (BW - 60, 30)), ((60, 86), (BW / 2, 78), (BW - 60, 86))]:
    a, m_, b = ypair
    for k in range(0, 60):
        t0, t1 = k / 60, (k + .55) / 60
        def pt(t):
            if t < .5: u = t / .5; return (a[0] + (m_[0] - a[0]) * u, a[1] + (m_[1] - a[1]) * u)
            u = (t - .5) / .5; return (m_[0] + (b[0] - m_[0]) * u, m_[1] + (b[1] - m_[1]) * u)
        if k % 2 == 0: d.line(P([pt(t0), pt(t1)]), fill=(255, 236, 206, 230), width=2 * S)
im = im.resize((BW, BH), Image.LANCZOS)
ban = np.asarray(im).astype(np.float32)
shb = cv2.GaussianBlur(ban[..., 3], (0, 0), 4)
base = layer(BW, BH); base[..., 3] = np.roll(shb, 5, 0) * .5
save(over(base, ban), 'banner.png')

# ------------------------------------------------------------------ start button (border 70,0,70,0) honey fabric pill
SW, SH = 460, 132
body = rr(SW, SH - 12, 56, 4); lip = rr(SW, SH, 58, 4)
bt = layer(SW, SH)
bt[..., :3] = np.array([150, 84, 22], np.float32); bt[..., 3] = lip * 255
face = layer(SW, SH); fm = np.zeros((SH, SW), np.float32); fm[:SH - 12] = body
yy, xx = np.mgrid[0:SH, 0:SW].astype(np.float32)
col = np.array([255, 206, 96], np.float32) * (1 - (yy / SH)[..., None] * .25) + (np.sin(xx * np.pi / 1.6) * np.sin(yy * np.pi / 1.6))[..., None] * 5
df = dist(fm); col = col * (1 - .18 * np.exp(-df / 6))[..., None] + (np.exp(-np.abs(df - 4) / 2) * (yy < SH * .4) * 40)[..., None]
face[..., :3] = col; face[..., 3] = fm * 255
bt = over(bt, face)
st = np.zeros((SH, SW, 4), np.float32); st[:SH - 12] = stitch_path(SW, SH - 12, 14, 42, 8, 5, 2.6, (150, 84, 22, 230))
bt = over(bt, st)
# outer dark outline for contrast on any background
ol = cv2.dilate((lip > .5).astype(np.uint8), np.ones((7, 7), np.uint8)).astype(np.float32)
o = layer(SW, SH); o[..., :3] = (70, 36, 16); o[..., 3] = cv2.GaussianBlur(ol, (0, 0), 1) * 255
save(over(o, bt), 'btn_start.png')

# ------------------------------------------------------------------ card v3 (border 44): paper with deckle shadow + corner stitches
CW = CH = 180
m = rr(CW, CH, 20, 3); dc = dist(m)
yy, xx = np.mgrid[0:CH, 0:CW].astype(np.float32)
col = np.array([253, 246, 230], np.float32) + noise(CH, CW, .7, .7, 3)[..., None] + noise(CH, CW, 10, 10, 3)[..., None]
col = col * (1 - .12 * np.exp(-dc / 5))[..., None]
c = layer(CW, CH); c[..., :3] = col; c[..., 3] = m * 255
shd = layer(CW, CH); shd[..., 3] = np.roll(cv2.GaussianBlur(m, (0, 0), 3), 3, 0) * 90
c = over(shd, c)
c = over(c, stitch_path(CW, CH, 10, 12, 6, 4, 2, (200, 160, 112, 220)))
for (cx, cy, sx, sy) in [(18, 18, 1, 1), (CW - 18, 18, -1, 1), (18, CH - 18, 1, -1), (CW - 18, CH - 18, -1, -1)]:
    imc = Image.new('RGBA', (CW * S, CH * S), (0, 0, 0, 0)); dd2 = ImageDraw.Draw(imc)
    for k in range(3):
        dd2.line([((cx + sx * 4 * k) * S, cy * S), (cx * S, (cy + sy * 4 * k) * S)], fill=(196, 86, 66, 220), width=2 * S)
    c = over(c, np.asarray(imc.resize((CW, CH), Image.LANCZOS)).astype(np.float32))
save(c, 'card.png')
c2 = c.copy(); c2[..., :3] = c2[..., :3] * np.array([1.0, .95, .78]); c2 = over(c2, stitch_path(CW, CH, 10, 12, 6, 4, 2.4, (226, 150, 40, 255)))
save(c2, 'card_hi.png')

# ------------------------------------------------------------------ emotes (96 px): speech puff + glyph
def emote(name, draw_glyph, color=(255, 255, 255)):
    N = 96; im = Image.new('RGBA', (N * S, N * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse([6 * S, 6 * S, 88 * S, 80 * S], fill=(70, 36, 16, 255))
    d.polygon([(30 * S, 70 * S), (22 * S, 92 * S), (48 * S, 74 * S)], fill=(70, 36, 16, 255))
    d.ellipse([10 * S, 9 * S, 84 * S, 76 * S], fill=(253, 246, 230, 255))
    d.polygon([(32 * S, 68 * S), (27 * S, 86 * S), (46 * S, 72 * S)], fill=(253, 246, 230, 255))
    draw_glyph(d)
    im.resize((N, N), Image.LANCZOS).save(os.path.join(out, 'emote_' + name + '.png'))
def heart(d):
    r = 11 * S; cy = 36 * S
    d.ellipse([36 * S - r, cy - r, 36 * S + r, cy + r], fill=(214, 60, 70, 255)); d.ellipse([58 * S - r, cy - r, 58 * S + r, cy + r], fill=(214, 60, 70, 255))
    d.polygon([(26 * S, 41 * S), (68 * S, 41 * S), (47 * S, 64 * S)], fill=(214, 60, 70, 255))
    d.ellipse([30 * S, 30 * S, 38 * S, 38 * S], fill=(255, 170, 170, 255))
def bang(d):
    d.rounded_rectangle([42 * S, 18 * S, 52 * S, 50 * S], radius=5 * S, fill=(226, 120, 40, 255)); d.ellipse([41 * S, 55 * S, 53 * S, 67 * S], fill=(226, 120, 40, 255))
def note(d):
    c = (110, 80, 180, 255)
    d.ellipse([28 * S, 46 * S, 44 * S, 60 * S], fill=c); d.ellipse([52 * S, 40 * S, 68 * S, 54 * S], fill=c)
    d.line([(42 * S, 52 * S), (42 * S, 22 * S)], fill=c, width=4 * S); d.line([(66 * S, 46 * S), (66 * S, 16 * S)], fill=c, width=4 * S)
    d.polygon([(42 * S, 20 * S), (68 * S, 14 * S), (68 * S, 22 * S), (42 * S, 28 * S)], fill=c)
def ques(d):
    c = (60, 120, 190, 255)
    d.arc([32 * S, 16 * S, 62 * S, 44 * S], 180, 400, fill=c, width=6 * S)
    d.line([(51 * S, 42 * S), (47 * S, 50 * S)], fill=c, width=6 * S); d.ellipse([42 * S, 55 * S, 53 * S, 66 * S], fill=c)
def spark(d):
    c = (236, 176, 40, 255)
    for (cx, cy, r) in [(46, 40, 16), (66, 24, 7), (28, 58, 6)]:
        d.polygon([(cx * S, (cy - r) * S), ((cx + r * .28) * S, (cy - r * .28) * S), ((cx + r) * S, cy * S), ((cx + r * .28) * S, (cy + r * .28) * S),
                   (cx * S, (cy + r) * S), ((cx - r * .28) * S, (cy + r * .28) * S), ((cx - r) * S, cy * S), ((cx - r * .28) * S, (cy - r * .28) * S)], fill=c)
def coin(d):
    d.ellipse([28 * S, 22 * S, 66 * S, 60 * S], fill=(176, 112, 30, 255)); d.ellipse([31 * S, 24 * S, 63 * S, 56 * S], fill=(246, 196, 80, 255))
    d.rounded_rectangle([44 * S, 31 * S, 50 * S, 49 * S], radius=2 * S, fill=(196, 130, 40, 255))
for n, g in [('heart', heart), ('bang', bang), ('note', note), ('question', ques), ('sparkle', spark), ('coin', coin)]: emote(n, g)
print('ok')
