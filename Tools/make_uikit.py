"""Material UI kit drawn to match the hand-painted workshop: parchment, dark linen, speech bubble,
fabric tag, sewing-button swatch, red badge, progress bar. All 9-slice friendly."""
import sys, os, math
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFilter
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
rng = np.random.default_rng(11)
S = 4

def noise(h, w, sigma, amp):
    n = rng.normal(0, 1, (h, w)).astype(np.float32)
    return cv2.GaussianBlur(n, (0, 0), sigma) * amp

def rounded_mask(w, h, r, inset=0):
    m = Image.new('L', (w * S, h * S), 0)
    ImageDraw.Draw(m).rounded_rectangle([inset * S, inset * S, (w - inset) * S - 1, (h - inset) * S - 1], radius=r * S, fill=255)
    return np.asarray(m.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255

def dist_inside(mask):
    return cv2.distanceTransform((mask > .5).astype(np.uint8), cv2.DIST_L2, 5)

def dashed_rect(w, h, inset, r, dash, gap, width, color):
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = inset * S, inset * S, (w - inset) * S, (h - inset) * S
    pts = []
    # walk the rounded rectangle perimeter
    def seg(ax, ay, bx, by):
        L = math.hypot(bx - ax, by - ay); n = max(1, int(L / ((dash + gap) * S)))
        for i in range(n):
            u0 = i / n; u1 = (i + dash / (dash + gap)) / n
            d.line([(ax + (bx - ax) * u0, ay + (by - ay) * u0), (ax + (bx - ax) * u1, ay + (by - ay) * u1)], fill=color, width=width * S)
    rr = r * S
    seg(x0 + rr, y0, x1 - rr, y0); seg(x1, y0 + rr, x1, y1 - rr); seg(x1 - rr, y1, x0 + rr, y1); seg(x0, y1 - rr, x0, y0 + rr)
    return np.asarray(im.resize((w, h), Image.LANCZOS)).astype(np.float32)

def compose(rgb, alpha, overlay=None):
    img = np.dstack([np.clip(rgb, 0, 255), np.clip(alpha * 255, 0, 255)]).astype(np.float32)
    if overlay is not None:
        oa = overlay[..., 3:4] / 255
        img[..., :3] = img[..., :3] * (1 - oa) + overlay[..., :3] * oa
    return Image.fromarray(img.astype(np.uint8), 'RGBA')

# --- parchment panel 192x192 (9-slice border 48)
w = h = 192
m = rounded_mask(w, h, 22, 2)
dist = dist_inside(m)
base = np.array([238, 224, 192], np.float32)
fib = noise(h, w, .8, 6) + noise(h, w, 6, 7)
burn = np.exp(-dist / 10)[..., None] * np.array([70, 80, 95], np.float32)
rgb = base + fib[..., None] - burn
stitch = dashed_rect(w, h, 12, 14, 7, 5, 2, (150, 112, 70, 220))
compose(rgb, m, stitch).save(f'{out}/panel_paper.png')

# --- dark linen panel 160x160 (border 40)
w = h = 160
m = rounded_mask(w, h, 18, 2)
dist = dist_inside(m)
y, x = np.mgrid[0:h, 0:w].astype(np.float32)
wv = np.sin(x * np.pi / 2) * np.sin(y * np.pi / 2) * 4
base = np.array([58, 40, 30], np.float32)
rgb = base + (wv + noise(h, w, .7, 5) + noise(h, w, 8, 6))[..., None]
rgb = rgb * (1 - .35 * np.exp(-dist / 8))[..., None]
rim = (np.exp(-np.abs(dist - 2.5) / 1.2))[..., None] * np.array([60, 42, 24], np.float32)
rgb = rgb + rim
stitch = dashed_rect(w, h, 9, 12, 6, 4, 2, (216, 170, 104, 210))
compose(rgb, m * .96, stitch).save(f'{out}/panel_dark.png')

# --- highlight variant (gold-brown) for ready/claimable rows
rgbh = rgb * np.array([1.45, 1.25, .95], np.float32) + 18
stitch2 = dashed_rect(w, h, 9, 12, 6, 4, 2, (255, 214, 130, 240))
compose(rgbh, m * .96, stitch2).save(f'{out}/panel_dark_hi.png')

# --- speech bubble (paper, round) 160x120, border 44 + tail 48x36
w, h = 160, 120
m = rounded_mask(w, h, 36, 2); dist = dist_inside(m)
rgb = np.array([248, 238, 214], np.float32) + (noise(h, w, .8, 4) + noise(h, w, 6, 4))[..., None]
rgb = rgb - np.exp(-dist / 6)[..., None] * np.array([55, 62, 70], np.float32)
stitch = dashed_rect(w, h, 9, 28, 6, 4, 2, (176, 132, 84, 200))
compose(rgb, m, stitch).save(f'{out}/bubble.png')
tw, th = 48, 36
tail = Image.new('L', (tw * S, th * S), 0)
ImageDraw.Draw(tail).polygon([(6 * S, 0), (42 * S, 0), (14 * S, 34 * S)], fill=255)
ta = np.asarray(tail.resize((tw, th), Image.LANCZOS)).astype(np.float32) / 255
trgb = np.zeros((th, tw, 3), np.float32) + np.array([248, 238, 214], np.float32) - 10
edge = cv2.GaussianBlur((ta > .5).astype(np.float32), (0, 0), 1.5)
trgb = trgb - ((1 - edge) * (ta > .05))[..., None] * 60
compose(trgb, ta).save(f'{out}/bubble_tail.png')

# --- fabric tag (ribbon with notched right end) 120x40, border 18 (tint by code)
w, h = 120, 40
tag = Image.new('L', (w * S, h * S), 0)
ImageDraw.Draw(tag).polygon([(0, 2 * S), (w * S, 2 * S), ((w - 12) * S, h * S / 2), (w * S, (h - 2) * S), (0, (h - 2) * S)], fill=255)
ta = np.asarray(tag.resize((w, h), Image.LANCZOS)).astype(np.float32) / 255
y, x = np.mgrid[0:h, 0:w].astype(np.float32)
rgb = 232 + (np.sin(x * np.pi / 2) * 3 + noise(h, w, .7, 4))[..., None] + np.zeros((h, w, 3), np.float32)
rgb = rgb - (np.abs(y - h / 2) / (h / 2))[..., None] ** 3 * 40
stitch = np.zeros((h, w, 4), np.float32)
st = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(st)
for yy in (7, h - 7):
    for xx in range(4, w - 16, 9):
        d.line([(xx * S, yy * S), ((xx + 5) * S, yy * S)], fill=(255, 255, 255, 200), width=2 * S)
stitch = np.asarray(st.resize((w, h), Image.LANCZOS)).astype(np.float32)
compose(rgb, ta, stitch).save(f'{out}/tag.png')

# --- sewing button (swatch), 96x96 grayscale-light, tint by code
w = h = 96
im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
c = w * S / 2
d.ellipse([4 * S, 6 * S, (w - 4) * S, (h - 2) * S], fill=(0, 0, 0, 90))
d.ellipse([4 * S, 4 * S, (w - 4) * S, (h - 4) * S], fill=(232, 232, 232, 255))
d.ellipse([14 * S, 14 * S, (w - 14) * S, (h - 14) * S], fill=(206, 206, 206, 255))
d.ellipse([17 * S, 17 * S, (w - 17) * S, (h - 17) * S], fill=(244, 244, 244, 255))
for (dx, dy) in [(-1, -1), (1, -1), (-1, 1), (1, 1)]:
    hx, hy = c + dx * 11 * S, c + dy * 11 * S
    d.ellipse([hx - 5 * S, hy - 5 * S, hx + 5 * S, hy + 5 * S], fill=(120, 120, 120, 255))
d.line([(c - 11 * S, c - 11 * S), (c + 11 * S, c + 11 * S)], fill=(250, 246, 230, 255), width=3 * S)
d.line([(c + 11 * S, c - 11 * S), (c - 11 * S, c + 11 * S)], fill=(250, 246, 230, 255), width=3 * S)
im.resize((w, h), Image.LANCZOS).save(f'{out}/button_swatch.png')
# selection ring
ring = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(ring)
d.ellipse([3 * S, 3 * S, (w - 3) * S, (h - 3) * S], outline=(255, 214, 120, 255), width=5 * S)
ring = ring.resize((w, h), Image.LANCZOS)
glow = ring.filter(ImageFilter.GaussianBlur(4))
Image.alpha_composite(glow, ring).save(f'{out}/swatch_ring.png')

# --- red badge 64x64
w = h = 64
im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
d.ellipse([2 * S, 4 * S, (w - 2) * S, (h) * S - 1], fill=(40, 10, 8, 120))
d.ellipse([2 * S, 2 * S, (w - 2) * S, (h - 2) * S], fill=(250, 236, 206, 255))
d.ellipse([7 * S, 7 * S, (w - 7) * S, (h - 7) * S], fill=(196, 52, 40, 255))
d.ellipse([12 * S, 9 * S, (w - 12) * S, 30 * S], fill=(232, 110, 92, 255))
im.resize((w, h), Image.LANCZOS).filter(ImageFilter.GaussianBlur(.3)).save(f'{out}/badge_red.png')

# --- progress bar track/fill 96x24 (border 12)
w, h = 96, 24
m = rounded_mask(w, h, 11, 1)
rgb = np.zeros((h, w, 3), np.float32) + np.array([34, 24, 18], np.float32)
rgb[:h // 2] += 10
compose(rgb, m).save(f'{out}/bar_track.png')
m = rounded_mask(w, h, 9, 3)
y = np.mgrid[0:h, 0:w][0].astype(np.float32)
rgb = 236 - (y / h)[..., None] * 60 + np.zeros((h, w, 3), np.float32)
rgb[(y < h * .38)] += 14
compose(rgb, m).save(f'{out}/bar_fill.png')

# preview
prev = Image.new('RGBA', (900, 260), (70, 50, 40, 255)); x = 10
for n in ['panel_paper', 'panel_dark', 'panel_dark_hi', 'bubble', 'bubble_tail', 'tag', 'button_swatch', 'swatch_ring', 'badge_red', 'bar_track', 'bar_fill']:
    i = Image.open(f'{out}/{n}.png'); prev.alpha_composite(i, (x if x + i.width < 900 else 10, 10 if x + i.width < 900 else 220 - i.height)); x += i.width + 8
prev.save('/tmp/uikit.png'); print('ok')
