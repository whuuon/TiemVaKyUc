"""Cozy-craft UI kit v2: linen sheets, fabric ribbon, stitched fabric buttons, paper cards.
Everything is drawn at 4x and downsampled; all pieces are 9-slice friendly."""
import sys, os, math
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFilter
out = sys.argv[1] if len(sys.argv) > 1 else '/home/claude/art/kit2'
os.makedirs(out, exist_ok=True)
rng = np.random.default_rng(7)
S = 4
INK = (59, 42, 30)
LINEN = np.array([242, 228, 200], np.float32)
HONEY = np.array([236, 182, 78], np.float32)
TERRA = np.array([194, 97, 74], np.float32)
PAPER = np.array([251, 244, 228], np.float32)

def noise(h, w, sigma, amp):
    n = rng.normal(0, 1, (h, w)).astype(np.float32)
    return cv2.GaussianBlur(n, (0, 0), sigma) * amp if sigma > 0 else n * amp

def weave(h, w, amp=5):
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    return (np.sin(x * np.pi / 1.5) * np.sin(y * np.pi / 1.5)) * amp * .5 + noise(h, w, .6, amp * .6) + noise(h, w, 5, amp * .7)

def rr_mask(w, h, r, inset=0.0, wobble=0.0):
    im = Image.new('L', (w * S, h * S), 0); d = ImageDraw.Draw(im)
    d.rounded_rectangle([inset * S, inset * S, (w - inset) * S - 1, (h - inset) * S - 1], radius=r * S, fill=255)
    m = np.asarray(im.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255
    if wobble > 0:  # slightly irregular cloth edge
        dx = cv2.GaussianBlur(rng.normal(0, 1, (h, w)).astype(np.float32), (0, 0), 3) * wobble
        mapx, mapy = np.meshgrid(np.arange(w, dtype=np.float32), np.arange(h, dtype=np.float32))
        m = cv2.remap(m, mapx + dx, mapy + dx, cv2.INTER_LINEAR, borderMode=cv2.BORDER_CONSTANT)
    return m

def dist(m): return cv2.distanceTransform((m > .5).astype(np.uint8), cv2.DIST_L2, 5)

def stitches(w, h, inset, r, dash, gap, width, color, shadow=True):
    """Dashed running stitch along a rounded rectangle, with a tiny shadow under each dash."""
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = inset * S, inset * S, (w - inset) * S, (h - inset) * S
    rr = r * S
    path = []
    def line(ax, ay, bx, by, n=40):
        for i in range(n): path.append((ax + (bx - ax) * i / n, ay + (by - ay) * i / n))
    def arc(cx, cy, a0, a1, n=24):
        for i in range(n):
            a = a0 + (a1 - a0) * i / n; path.append((cx + math.cos(a) * rr, cy + math.sin(a) * rr))
    line(x0 + rr, y0, x1 - rr, y0); arc(x1 - rr, y0 + rr, -math.pi / 2, 0)
    line(x1, y0 + rr, x1, y1 - rr); arc(x1 - rr, y1 - rr, 0, math.pi / 2)
    line(x1 - rr, y1, x0 + rr, y1); arc(x0 + rr, y1 - rr, math.pi / 2, math.pi)
    line(x0, y1 - rr, x0, y0 + rr); arc(x0 + rr, y0 + rr, math.pi, 1.5 * math.pi)
    pts = np.array(path); seg = np.r_[0, np.cumsum(np.hypot(*np.diff(np.vstack([pts, pts[:1]]), axis=0).T))]
    total = seg[-1]; period = (dash + gap) * S
    n = int(total // period); period = total / n
    def at(s):
        i = np.searchsorted(seg, s) - 1; i = max(0, min(i, len(pts) - 1)); j = (i + 1) % len(pts)
        t = (s - seg[i]) / max(seg[i + 1] - seg[i], 1e-6); return pts[i] + (pts[j] - pts[i]) * t
    for k in range(n):
        a = at(k * period); b = at(k * period + period * dash / (dash + gap))
        if shadow: d.line([tuple(a + S * .8), tuple(b + S * .8)], fill=(0, 0, 0, 70), width=int(width * S))
        d.line([tuple(a), tuple(b)], fill=color, width=int(width * S))
    return np.asarray(im.resize((w, h), Image.LANCZOS)).astype(np.float32)

def over(base_rgba, top):
    a = top[..., 3:4] / 255
    base_rgba[..., :3] = base_rgba[..., :3] * (1 - a) + top[..., :3] * a
    base_rgba[..., 3:4] = np.maximum(base_rgba[..., 3:4], top[..., 3:4])
    return base_rgba

def save(arr, name):
    Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(out, name))

def fabric_sheet(w, h, r, color, stitch_color, stitch_inset, weave_amp=6, edge_dark=.22, wobble=0.0, name=None):
    m = rr_mask(w, h, r, 1.5, wobble); dd = dist(m)
    rgb = color + weave(h, w, weave_amp)[..., None]
    rgb = rgb * (1 - edge_dark * np.exp(-dd / 7))[..., None]          # rolled edge
    rgb = rgb + (np.exp(-np.abs(dd - 2) / 1.2) * 10)[..., None]       # tiny highlight on the fold
    arr = np.dstack([rgb, m * 255]).astype(np.float32)
    if stitch_color is not None:
        arr = over(arr, stitches(w, h, stitch_inset, max(2, r - stitch_inset + 2), 7, 5, 2.2, stitch_color))
    if name: save(arr, name)
    return arr

# 1) linen sheet for menu pages (border 64)
fabric_sheet(256, 256, 30, LINEN, (150, 108, 66, 235), 15, 6, .18, .6, 'sheet_linen.png')
# 2) paper card rows (border 40) + highlighted
fabric_sheet(160, 160, 20, PAPER, (196, 160, 118, 200), 9, 2.5, .10, 0, 'card.png')
fabric_sheet(160, 160, 20, np.array([253, 236, 190], np.float32), (214, 150, 52, 255), 9, 2.5, .12, 0, 'card_hi.png')
fabric_sheet(160, 160, 20, np.array([226, 214, 194], np.float32), (170, 150, 128, 160), 9, 2.5, .10, 0, 'card_off.png')

# 3) buttons with a pressable lip (border 44 x 40): body + darker lip underneath
def button(color, lip, stitch, name, w=240, h=100):
    body_h = h - 10
    lipm = rr_mask(w, h, 30, 2); body = np.zeros((h, w), np.float32); body[:body_h] = rr_mask(w, body_h, 30, 2)
    arr = np.zeros((h, w, 4), np.float32)
    arr[..., :3] = lip; arr[..., 3] = lipm * 255
    dd = dist(body)
    rgb = color + weave(h, w, 5)[..., None]
    y = np.mgrid[0:h, 0:w][0].astype(np.float32)
    rgb = rgb * (1.07 - .16 * (y / body_h))[..., None]
    rgb = rgb * (1 - .16 * np.exp(-dd / 5))[..., None]
    gloss = (np.exp(-np.abs(dd - 3) / 1.5) * (y < body_h * .45)) * 30
    rgb = rgb + gloss[..., None]
    b = np.dstack([rgb, body * 255])
    arr = over(arr, b)
    st = np.zeros((h, w, 4), np.float32); st[:body_h] = stitches(w, body_h, 9, 22, 6, 4, 2, stitch)
    arr = over(arr, st)
    save(arr, name)
button(HONEY, (168, 108, 36), (255, 244, 210, 235), 'btn_primary.png')
button(np.array([247, 236, 212], np.float32), (176, 142, 104), (160, 116, 72, 220), 'btn_secondary.png')
button(np.array([150, 183, 128], np.float32), (88, 120, 70), (240, 250, 226, 220), 'btn_sage.png')
button(np.array([205, 196, 182], np.float32), (150, 140, 128), (238, 232, 222, 170), 'btn_disabled.png')

# 4) ribbon title (border 70,0,70,0): terracotta band with swallowtail ends behind
w, h = 420, 110
rib = Image.new('L', (w * S, h * S), 0); d = ImageDraw.Draw(rib)
tail = [(0, 30), (70, 30), (70, 100), (0, 100), (22, 65)]
d.polygon([(x * S, y * S) for x, y in tail], fill=150)
d.polygon([((w - x) * S, y * S) for x, y in tail], fill=150)
d.rounded_rectangle([34 * S, 10 * S, (w - 34) * S, 84 * S], radius=8 * S, fill=255)
ra = np.asarray(rib.resize((w, h), Image.LANCZOS)).astype(np.float32)
alpha = (ra > 0).astype(np.float32) * 255
alpha = cv2.GaussianBlur(alpha, (0, 0), .5)
shade = np.where(ra < 200, .72, 1.0)
shade = cv2.GaussianBlur(shade.astype(np.float32), (0, 0), .6)
y = np.mgrid[0:h, 0:w][0].astype(np.float32)
rgb = TERRA + weave(h, w, 6)[..., None]
rgb = rgb * shade[..., None] * (1.06 - .14 * ((y - 10) / 74).clip(0, 1))[..., None]
arr = np.dstack([rgb, alpha])
st = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(st)
for yy in (19, 75):
    for xx in range(44, w - 52, 11):
        d.line([(xx * S, yy * S), ((xx + 6) * S, yy * S)], fill=(255, 230, 200, 220), width=int(2.2 * S))
arr = over(arr, np.asarray(st.resize((w, h), Image.LANCZOS)).astype(np.float32))
save(arr, 'ribbon.png')

# 5) round close button: cream fabric disc, terracotta X stitched
w = h = 112
im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([4 * S, 10 * S, (w - 4) * S, (h - 2) * S], fill=(150, 110, 70, 255))
d.ellipse([4 * S, 4 * S, (w - 4) * S, (h - 10) * S], fill=(248, 238, 214, 255))
c = (w * S / 2, (h - 6) * S / 2)
for sx in (-1, 1):
    d.line([(c[0] - 18 * S, c[1] - 18 * sx * S), (c[0] + 18 * S, c[1] + 18 * sx * S)], fill=tuple(int(v) for v in TERRA) + (255,), width=9 * S)
close = np.asarray(im.resize((w, h), Image.LANCZOS)).astype(np.float32)
close = over(close, stitches(w, h - 8, 12, 40, 5, 4, 2, (176, 132, 88, 230)).__array__() if False else np.pad(stitches(w, h - 8, 12, 40, 5, 4, 2, (176, 132, 88, 230)), ((0, 8), (0, 0), (0, 0))))
save(close, 'btn_close.png')

# 6) bars on light paper: track (inset tan) + fill (white, tint in code)
w, h = 96, 24
m = rr_mask(w, h, 11, 1); dd = dist(m)
rgb = np.zeros((h, w, 3), np.float32) + np.array([214, 196, 168], np.float32)
rgb = rgb * (1 - .25 * np.exp(-dd / 3))[..., None]
y = np.mgrid[0:h, 0:w][0]; rgb[y < 5] *= .9
save(np.dstack([rgb, m * 255]), 'bar2_track.png')
m = rr_mask(w, h, 9, 3); y = np.mgrid[0:h, 0:w][0].astype(np.float32)
rgb = 240 - (y / h)[..., None] * 50 + np.zeros((h, w, 3), np.float32); rgb[y < h * .4] += 12
save(np.dstack([rgb, m * 255]), 'bar2_fill.png')

# 7) soft vignette shadow for sheets (border 64)
w = h = 256
m = rr_mask(w, h, 40, 24); sh = cv2.GaussianBlur(m, (0, 0), 12)
save(np.dstack([np.zeros((h, w, 3)), sh * 200]), 'sheet_shadow.png')
print('ok')
