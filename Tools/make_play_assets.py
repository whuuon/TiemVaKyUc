"""Builds clean gameplay sprites from the approved Screen02 mockup.
Usage: python3 make_play_assets.py <Screen02.png> <out_dir>
Coordinates are in mockup pixels (1671 x 941)."""
import sys, os
import numpy as np
import cv2
from PIL import Image, ImageDraw, ImageFilter

src_path, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
src = Image.open(src_path).convert("RGB")
A = np.asarray(src).astype(np.float32)
rng = np.random.default_rng(7)


def save(img, name):
    img.save(os.path.join(out, name))


def inpaint(arr, boxes, radius=9):
    mask = np.zeros(arr.shape[:2], np.uint8)
    for x0, y0, x1, y1 in boxes:
        mask[y0:y1, x0:x1] = 255
    res = cv2.inpaint(arr.astype(np.uint8), mask, radius, cv2.INPAINT_TELEA).astype(np.float32)
    return res, mask


def plank_fill(arr, box, donor_rows=None):
    """Fill a rectangle on the wooden table: horizontal grain, so blend each row's left/right
    boundary colours and add grain copied from a clean donor strip of the same rows."""
    x0, y0, x1, y1 = box
    left = arr[y0:y1, max(x0 - 6, 0):x0].mean(axis=1)
    right = arr[y0:y1, x1:x1 + 6].mean(axis=1)
    t = np.linspace(0, 1, x1 - x0)[None, :, None]
    base = left[:, None, :] * (1 - t) + right[:, None, :] * t
    # Grain: high-pass of a donor area, tiled horizontally with random shifts.
    if donor_rows is not None:
        dx0, dx1 = donor_rows
        donor = arr[y0:y1, dx0:dx1]
        blur = cv2.GaussianBlur(donor, (0, 0), 6)
        hp = donor - blur
        w = x1 - x0
        reps = int(np.ceil(w / hp.shape[1])) + 1
        tiles = []
        for i in range(reps):
            piece = hp[:, ::-1] if i % 2 else hp
            tiles.append(piece)
        grain = np.concatenate(tiles, axis=1)[:, :w]
        base = base + grain * .9
    arr[y0:y1, x0:x1] = base
    # Feather the seam.
    m = np.zeros(arr.shape[:2], np.float32)
    m[y0:y1, x0:x1] = 1
    return arr


def feather_paste(dst, patch, x0, y0, feather=6):
    h, w = patch.shape[:2]
    m = np.ones((h, w), np.float32)
    m = cv2.GaussianBlur(np.pad(m, feather, constant_values=0), (0, 0), feather / 2)[feather:-feather, feather:-feather]
    m = np.clip(m * 1.15, 0, 1)[..., None]
    dst[y0:y0 + h, x0:x0 + w] = dst[y0:y0 + h, x0:x0 + w] * (1 - m) + patch * m


def burlap(w, h, sample):
    """Image quilting from real burlap: clean interiors of empty cells in the mockup, colour-matched,
    placed on a jittered grid with feathered overlaps so no seams or repeats are visible."""
    cols=[340,430,520,612,702,793,883]; rows=[169,256,343,431,521,608,700]
    cells=[(0,0),(0,3),(0,4),(0,5),(1,3),(1,4),(1,5),(2,3),(2,4),(2,5),(3,3),(3,4),(4,0),(5,0),(5,1),(5,3),(5,4),(5,5)]
    ref = sample.reshape(-1, 3).mean(axis=0)
    pool = []
    for r, c in cells:
        p = A[rows[r]+10:rows[r+1]-8, cols[c]+10:cols[c+1]-8].copy()
        lum = p.mean(axis=2)
        if lum.max() > lum.mean() + 45 or lum.min() < lum.mean() - 60: continue  # arrows / dashed ghost marks
        p = p - p.reshape(-1, 3).mean(0) + ref
        pool.append(p)
    print('burlap patches', len(pool))
    P = min(min(p.shape[0] for p in pool), min(p.shape[1] for p in pool))
    step = P - 16
    acc = np.zeros((h + P, w + P, 3), np.float32); wsum = np.zeros((h + P, w + P, 1), np.float32)
    ramp = np.minimum(np.minimum(np.arange(P), P - 1 - np.arange(P)) / 10.0, 1.0).astype(np.float32)
    weight = (ramp[:, None] * ramp[None, :])[..., None] + 1e-3
    for y in range(-8, h, step):
        for x in range(-8, w, step):
            p = pool[rng.integers(len(pool))]
            oy, ox = rng.integers(0, p.shape[0] - P + 1), rng.integers(0, p.shape[1] - P + 1)
            q = p[oy:oy + P, ox:ox + P]
            if rng.random() < .5: q = q[:, ::-1]
            if rng.random() < .5: q = q[::-1]
            yy, xx = y + 8, x + 8
            acc[yy:yy + P, xx:xx + P] += q * weight
            wsum[yy:yy + P, xx:xx + P] += weight
    out = (acc / wsum)[8:8 + h, 8:8 + w]
    low = cv2.resize(rng.normal(0, 1, (5, 5)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC)
    return np.clip(out * (1 + low[..., None] * .02), 0, 255)


def burlap_procedural(w, h, sample):
    mean = sample.reshape(-1, 3).mean(axis=0)
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    jx = cv2.resize(rng.normal(0, 1, (h // 8 + 1, w // 8 + 1)).astype(np.float32), (w, h)) * .6
    jy = cv2.resize(rng.normal(0, 1, (h // 8 + 1, w // 8 + 1)).astype(np.float32), (w, h)) * .6
    weave = np.sin((xx + jx) * np.pi / 2.1) * np.sin((yy + jy) * np.pi / 2.1)
    noise = cv2.GaussianBlur(rng.normal(0, 1, (h, w)).astype(np.float32), (0, 0), .7)
    slub = cv2.GaussianBlur(rng.normal(0, 1, (h, w)).astype(np.float32), (0, 0), sigmaX=6, sigmaY=.6) * 2.2
    slub2 = cv2.GaussianBlur(rng.normal(0, 1, (h, w)).astype(np.float32), (0, 0), sigmaX=.6, sigmaY=6) * 2.2
    low = cv2.resize(rng.normal(0, 1, (5, 5)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC)
    v = weave * 9 + noise * 8 + slub + slub2 + low * 4
    return np.clip(mean[None, None, :] + v[..., None] * np.array([1, .95, .85]), 0, 255)


def burlap_old(w, h, sample):
    """Tileable-looking burlap from the clean margin strip of the mockup."""
    mean = sample.reshape(-1, 3).mean(axis=0)
    hp = sample - cv2.GaussianBlur(sample, (0, 0), 4)
    sh, sw = hp.shape[:2]
    canvas = np.zeros((h, w, 3), np.float32)
    for y in range(0, h, sh):
        for x in range(0, w, sw):
            ox = rng.integers(0, 4)
            piece = hp
            if rng.random() < .5: piece = piece[:, ::-1]
            if rng.random() < .5: piece = piece[::-1]
            ph, pw = min(sh, h - y), min(sw, w - x)
            canvas[y:y + ph, x:x + pw] = piece[:ph, :pw]
    # Low-frequency variation so it does not look flat.
    low = cv2.resize(rng.normal(0, 1, (6, 6)).astype(np.float32), (w, h), interpolation=cv2.INTER_CUBIC)
    base = mean[None, None, :] * (1 + low[..., None] * .025)
    return np.clip(base + canvas * 1.0, 0, 255)


# ---------------------------------------------------------------- background
bg = A.copy()

# 1) Board interior -> clean burlap (keeps the wooden frame from the mockup).
BX0, BY0, BX1, BY1 = 312, 152, 912, 712
margin = A[300:690, 314:336]  # clean burlap strip between frame and grid
board = burlap(BX1 - BX0, BY1 - BY0, margin)
# Soft inner shadow under the frame.
yy, xx = np.mgrid[0:BY1 - BY0, 0:BX1 - BX0].astype(np.float32)
d = np.minimum.reduce([xx, yy, (BX1 - BX0 - 1) - xx, (BY1 - BY0 - 1) - yy])
shade = 1 - .28 * np.exp(-d / 9)
board *= shade[..., None]
feather_paste(bg, board, BX0, BY0, feather=3)

# 2) Tray interior -> clean dark backing.
TX0, TY0, TX1, TY1 = 1050, 158, 1449, 764
tray_sample = A[352:370, 1050:1440]  # dark band between slot rows
tmean = np.median(tray_sample.reshape(-1, 3), axis=0)
tray = np.ones((TY1 - TY0, TX1 - TX0, 3), np.float32) * tmean
tray += rng.normal(0, 3.2, tray.shape[:2])[..., None]
tray = cv2.GaussianBlur(tray, (0, 0), .7)
yy, xx = np.mgrid[0:TY1 - TY0, 0:TX1 - TX0].astype(np.float32)
d = np.minimum.reduce([xx, yy, (TX1 - TX0 - 1) - xx, (TY1 - TY0 - 1) - yy])
tray *= (1 - .35 * np.exp(-d / 12))[..., None]
feather_paste(bg, tray, TX0, TY0, feather=4)

# 3) Remove baked HUD and buttons; they become real, animated controls.
hud_boxes = [
    (8, 8, 156, 114),        # back
    (1540, 6, 1666, 114),    # pause
]
bg, _ = inpaint(bg, hud_boxes, 14)
# Bottom row: rebuild continuous horizontal planks from a clean wood donor (right of the tray).
def band_fill(arr, box, donor):
    x0, y0, x1, y1 = box
    dx0, dy0, dx1, dy1 = donor
    d = A[dy0:dy0 + (y1 - y0), dx0:dx1]
    tiles = []
    i = 0
    while sum(t.shape[1] for t in tiles) < (x1 - x0):
        tiles.append(d[:, ::-1] if i % 2 else d); i += 1
    band = np.concatenate(tiles, axis=1)[:, :x1 - x0]
    hp = band - cv2.GaussianBlur(band, (0, 0), 8)
    left = arr[y0:y1, x0 - 8:x0].mean(axis=1)
    right = arr[y0:y1, x1:x1 + 8].mean(axis=1)
    t = np.linspace(0, 1, x1 - x0)[None, :, None]
    base = left[:, None, :] * (1 - t) + right[:, None, :] * t
    # Vertical profile from the donor (plank seams), normalised.
    prof = cv2.GaussianBlur(band, (0, 0), 8).mean(axis=(1, 2))
    prof = (prof / prof.mean())[:, None, None]
    patch = base * (.65 + .35 * prof) + hp
    feather_paste(arr, patch, x0, y0, feather=10)

band_fill(bg, (318, 798, 1336, 926), (1494, 520, 1558, 0))

# 4) Title / counter / instruction plaques: erase text, keep the plaque.
def clean_plaque(arr, box, keep_left=0):
    x0, y0, x1, y1 = box
    region = arr[y0:y1, x0:x1].astype(np.uint8)
    lum = region.astype(np.float32).mean(axis=2)
    local = cv2.GaussianBlur(lum, (0, 0), 9)
    mask = (np.abs(lum - local) > 14).astype(np.uint8) * 255
    mask[:, :keep_left] = 0
    mask = cv2.dilate(mask, np.ones((5, 5), np.uint8))
    out = cv2.inpaint(region, mask, 7, cv2.INPAINT_TELEA).astype(np.float32)
    arr[y0:y1, x0:x1] = out
    return

def clean_plaque_old(arr, box, keep_left=0):
    x0, y0, x1, y1 = box
    region = arr[y0:y1, x0:x1].copy()
    # Each row: replace with its median (plaque face is horizontally uniform), keep grain.
    med = np.median(region, axis=1, keepdims=True)
    blur = cv2.GaussianBlur(region, (0, 0), 3)
    hp = np.clip(region - blur, -6, 6)
    filled = med + hp * .4
    filled[:, :keep_left] = region[:, :keep_left]
    feather_paste(arr, filled, x0, y0, feather=4)

clean_plaque(bg, (394, 18, 816, 92))       # title text area
clean_plaque(bg, (1130, 34, 1375, 82))     # counter text (keeps grid icon at left)
clean_plaque(bg, (430, 750, 835, 785))     # instruction text

bgimg = Image.fromarray(np.clip(bg, 0, 255).astype(np.uint8))
save(bgimg, "PlayTable.png")

# ---------------------------------------------------------------- sprites
def crop(box):
    return A[box[1]:box[3], box[0]:box[2]].copy()


def to_rgba(arr, alpha):
    rgba = np.dstack([np.clip(arr, 0, 255), np.clip(alpha, 0, 255)]).astype(np.uint8)
    return Image.fromarray(rgba, "RGBA")


def wood_alpha(arr, bgref):
    """Alpha by difference from the surrounding table, for cut-outs of plaques/buttons."""
    diff = np.abs(arr - bgref).sum(axis=2)
    a = np.clip((diff - 18) * 6, 0, 255)
    a = cv2.morphologyEx(a.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((5, 5), np.uint8))
    # Fill holes
    h, w = a.shape
    ff = (a > 128).astype(np.uint8) * 255
    mask = np.zeros((h + 2, w + 2), np.uint8)
    inv = ff.copy()
    cv2.floodFill(inv, mask, (0, 0), 255)
    holes = cv2.bitwise_not(inv)
    a = np.maximum(a, holes)
    a = cv2.GaussianBlur(a.astype(np.float32), (0, 0), .8)
    return a


# Buttons: crop from mockup, chamfered-rect alpha, erase label with inpaint, keep icon.
def chamfer_alpha(w, h, inset=2, cut=13):
    m = Image.new("L", (w * 4, h * 4), 0)
    d = ImageDraw.Draw(m)
    i, c = inset * 4, cut * 4
    W, H = w * 4, h * 4
    d.polygon([(i + c, i), (W - i - c, i), (W - i, i + c), (W - i, H - i - c), (W - i - c, H - i), (i + c, H - i), (i, H - i - c), (i, i + c)], fill=255)
    return np.asarray(m.resize((w, h), Image.LANCZOS)).astype(np.float32)

def erase_label(piece, x_from, x_to):
    region = piece.astype(np.uint8)
    lum = region.astype(np.float32).mean(axis=2)
    mask = np.zeros(lum.shape, np.uint8)
    local = cv2.GaussianBlur(lum, (0, 0), 7)
    hsv = cv2.cvtColor(region, cv2.COLOR_RGB2HSV).astype(np.float32)
    sub = (np.abs(lum - local) > 12) | (hsv[..., 1] > 110)
    mask[20:-20, x_from:x_to] = (sub[20:-20, x_from:x_to] * 255).astype(np.uint8)
    mask = cv2.dilate(mask, np.ones((7, 7), np.uint8))
    return cv2.inpaint(region, mask, 9, cv2.INPAINT_TELEA).astype(np.float32)

buttons = {
    "btn_rotate": ((345, 815, 621, 913), 135),   # label starts at this x inside the crop
    "btn_undo": ((674, 815, 966, 913), 120),
    "btn_hint": ((1014, 815, 1312, 913), 120),
}
for name, (box, lx) in buttons.items():
    piece = crop(box)
    h, w = piece.shape[:2]
    face = erase_label(piece, lx, w - (22 if name == "btn_hint" else 34))
    save(to_rgba(face, chamfer_alpha(w, h)), name + ".png")

# Blank button + procedural flip icon.
piece = crop(buttons["btn_rotate"][0])
h, w = piece.shape[:2]
blank = erase_label(piece, 40, w - 34)
icon_col = np.array([236, 226, 196], np.float32)
S = 4
canvas = Image.new("L", (w * S, h * S), 0)
dr = ImageDraw.Draw(canvas)
cx, cy = 88 * S, (h // 2) * S
dr.polygon([(cx - 7 * S, cy - 22 * S), (cx - 7 * S, cy + 20 * S), (cx - 36 * S, cy + 20 * S)], fill=255)
dr.polygon([(cx + 7 * S, cy - 22 * S), (cx + 7 * S, cy + 20 * S), (cx + 36 * S, cy + 20 * S)], outline=255, width=5 * S)
for yy0 in range(cy - 28 * S, cy + 26 * S, 10 * S):
    dr.rectangle([(cx - 1.5 * S, yy0), (cx + 1.5 * S, yy0 + 5 * S)], fill=255)
canvas = canvas.resize((w, h), Image.LANCZOS)
ic = np.asarray(canvas).astype(np.float32)[..., None] / 255
shadow = np.roll(np.asarray(canvas.filter(ImageFilter.GaussianBlur(2))).astype(np.float32)[..., None] / 255, 2, axis=0)
blank = blank * (1 - shadow * .35)
blank = blank * (1 - ic) + icon_col * ic
save(to_rgba(blank, chamfer_alpha(w, h)), "btn_flip.png")

# Pause button
box = (1547, 14, 1660, 108)
piece = crop(box)
save(to_rgba(piece, chamfer_alpha(piece.shape[1], piece.shape[0], 2, 18)), "btn_pause.png")

# Hint count badge: orange hexagon with dark outline.
S = 4; B = 64
im = Image.new("RGBA", (B * S, B * S), (0, 0, 0, 0))
d = ImageDraw.Draw(im)
import math
def hexpts(r):
    c = B * S / 2
    return [(c + r * math.cos(math.radians(a)), c + r * math.sin(math.radians(a))) for a in range(0, 360, 60)]
d.polygon(hexpts(30 * S), fill=(48, 30, 18, 255))
d.polygon(hexpts(25 * S), fill=(242, 160, 40, 255))
d.polygon([(p[0], p[1] - 3 * S) for p in hexpts(19 * S)], fill=(250, 190, 70, 255))
im = im.resize((B, B), Image.LANCZOS)
save(im, "badge.png")

# Board target cell (empty burlap with stitched border) and fabric tile base.
empty = crop((612, 169, 702, 256))
save(Image.fromarray(np.clip(empty, 0, 255).astype(np.uint8)), "cell_empty.png")

beige = crop((432, 258, 518, 341)).astype(np.float32)
lum = beige.mean(axis=2, keepdims=True)
detail = (lum - lum.mean()) / max(lum.std(), 1)
size = 96
tile = np.ones((size, size, 3), np.float32) * 236
det = cv2.resize(detail, (size, size))[..., None] if detail.ndim == 3 else cv2.resize(detail, (size, size))[..., None]
tile += det * 9
# Bevel: light top-left, dark bottom-right.
yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
edge = np.minimum.reduce([xx, yy, size - 1 - xx, size - 1 - yy])
bevel = np.where((xx + yy) < size, 1, -1)
tile += (np.exp(-edge / 3) * 26 * bevel)[..., None]
tile *= (1 - .12 * np.exp(-edge / 6))[..., None]
# Dashed stitch inset
st = Image.new("L", (size, size), 0)
sd = ImageDraw.Draw(st)
i0, i1 = 9, size - 10
for p in range(i0, i1, 9):
    sd.line([(p, i0), (min(p + 5, i1), i0)], fill=255, width=2)
    sd.line([(p, i1), (min(p + 5, i1), i1)], fill=255, width=2)
    sd.line([(i0, p), (i0, min(p + 5, i1))], fill=255, width=2)
    sd.line([(i1, p), (i1, min(p + 5, i1))], fill=255, width=2)
sm = np.asarray(st.filter(ImageFilter.GaussianBlur(.5))).astype(np.float32)[..., None] / 255
tile = tile * (1 - sm * .55) + 255 * sm * .55
# Rounded corners alpha
alpha = np.full((size, size), 255, np.float32)
r = 7
for (cxr, cyr) in [(r, r), (size - 1 - r, r), (r, size - 1 - r), (size - 1 - r, size - 1 - r)]:
    region = ((xx < r) if cxr == r else (xx > size - 1 - r)) & ((yy < r) if cyr == r else (yy > size - 1 - r))
    dist = np.sqrt((xx - cxr) ** 2 + (yy - cyr) ** 2)
    alpha[region] = np.clip((r + .5 - dist[region]) * 255, 0, 255)
save(to_rgba(tile, alpha), "fabric_tile.png")

# Tray slot: clean dark burlap slot with bolts (from the top-left slot).
sx0, sy0, sx1, sy1 = 1052, 172, 1238, 352
slot = crop((sx0, sy0, sx1, sy1))
sref = np.median(crop((1046, 356, 1240, 366)).reshape(-1, 3), axis=0)
salpha = np.clip((np.abs(slot - sref).sum(axis=2) - 10) * 8, 0, 255)
salpha = cv2.morphologyEx(salpha.astype(np.uint8), cv2.MORPH_CLOSE, np.ones((9, 9), np.uint8)).astype(np.float32)
hh, ww = salpha.shape
inv = (salpha > 128).astype(np.uint8) * 255
m2 = np.zeros((hh + 2, ww + 2), np.uint8)
cv2.floodFill(inv, m2, (0, 0), 255)
salpha = np.maximum(salpha, cv2.bitwise_not(inv).astype(np.float32))
face = np.median(slot[60:120, 15:35].reshape(-1, 3), axis=0)
inner = slot[22:-22, 22:-22]
hp = np.clip(inner - cv2.GaussianBlur(inner, (0, 0), 2.5), -8, 8)
# Replace everything inside (the piece) with face + texture borrowed from a clean margin.
clean = slot[22:-22, 6:20]
tex = np.concatenate([clean] * (inner.shape[1] // clean.shape[1] + 1), axis=1)[:, :inner.shape[1]]
tex = tex - cv2.GaussianBlur(tex, (0, 0), 2.5)
slot[22:-22, 22:-22] = face + np.clip(tex, -8, 8)
save(to_rgba(slot, cv2.GaussianBlur(salpha, (0, 0), .8)), "slot.png")

# Selected slot glow ring (gold), matches slot chamfer.
gh, gw = slot.shape[:2]
pad = 14
S = 4
m = Image.new("L", ((gw + pad * 2) * S, (gh + pad * 2) * S), 0)
d = ImageDraw.Draw(m)
i, c = pad * S, 22 * S
W, H = (gw + pad * 2) * S, (gh + pad * 2) * S
pts = [(i + c, i), (W - i - c, i), (W - i, i + c), (W - i, H - i - c), (W - i - c, H - i), (i + c, H - i), (i, H - i - c), (i, i + c)]
d.line(pts + [pts[0]], fill=255, width=5 * S, joint="curve")
m = m.resize((gw + pad * 2, gh + pad * 2), Image.LANCZOS)
core = np.asarray(m).astype(np.float32)
glow = np.clip(core + cv2.GaussianBlur(core, (0, 0), 6) * 1.6, 0, 255)
gold = np.ones((gh + pad * 2, gw + pad * 2, 3), np.float32) * np.array([255, 196, 84], np.float32)
gold = gold * (1 - core[..., None] / 255 * .0) 
save(to_rgba(gold, glow), "slot_glow.png")
print("ok")

# Back button (chamfered), used on the table screen.
box = (14, 16, 148, 106)
piece = crop(box)
save(to_rgba(piece, chamfer_alpha(piece.shape[1], piece.shape[0], 2, 16)), "btn_back.png")
print("back ok")
