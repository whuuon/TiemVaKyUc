"""Seamless fabric pattern tiles (light, tint-ready) + stitch/edge sprites for the patch pieces.
Each tile is drawn at 4x and wrapped so motifs crossing an edge continue on the opposite side."""
import sys, os, math
import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFilter
out = sys.argv[1]; os.makedirs(out, exist_ok=True)
N = 128; S = 4; W = N * S
rng = np.random.default_rng(3)

def weave():
    """Fine cotton weave noise shared by all fabrics, seamless by construction (periodic)."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32)
    w = np.sin(x * 2 * np.pi / 4) * np.sin(y * 2 * np.pi / 4) * 4
    noise = rng.normal(0, 1, (N, N)).astype(np.float32)
    noise = cv2.GaussianBlur(np.tile(noise, (3, 3)), (0, 0), .8)[N:2 * N, N:2 * N] * 5
    slub = cv2.GaussianBlur(np.tile(rng.normal(0, 1, (N, N)).astype(np.float32), (3, 3)), (0, 0), sigmaX=6, sigmaY=.7)[N:2 * N, N:2 * N] * 6
    return w + noise + slub

def canvas(bg=238):
    return Image.new('L', (W * 3, W * 3), bg)

def finish(im, name):
    # take the centre of a 3x3 render, so anything crossing the border is wrapped
    im = im.crop((W, W, 2 * W, 2 * W)).resize((N, N), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32) + weave()
    rgb = np.repeat(np.clip(a, 0, 255)[..., None], 3, axis=2).astype(np.uint8)
    Image.fromarray(rgb).save(os.path.join(out, name + '.png'))

def tiled(draw_fn, name, bg=238):
    im = canvas(bg); d = ImageDraw.Draw(im)
    for oy in (0, W, 2 * W):
        for ox in (0, W, 2 * W):
            draw_fn(d, ox, oy)
    finish(im, name)

# 0 gingham
def gingham(d, ox, oy):
    k = W // 4
    for i in range(4):
        d.rectangle([ox + i * k, oy, ox + i * k + k // 2, oy + W], fill=205)
        d.rectangle([ox, oy + i * k, ox + W, oy + i * k + k // 2], fill=205)
        for j in range(4):
            d.rectangle([ox + i * k, oy + j * k, ox + i * k + k // 2, oy + j * k + k // 2], fill=172)
tiled(gingham, 'fabric_p0')

# 1 polka dots (two offset grids)
def dots(d, ox, oy):
    k = W // 2; r = W // 11
    for (cx, cy) in [(k // 2, k // 2), (k // 2 + k, k // 2), (k // 2, k // 2 + k), (k // 2 + k, k // 2 + k), (k, k), (0, k), (k, 0), (0, 0)]:
        d.ellipse([ox + cx - r, oy + cy - r, ox + cx + r, oy + cy + r], fill=168)
tiled(dots, 'fabric_p1')

# 2 diagonal stripes
def stripes(d, ox, oy):
    k = W // 4
    for i in range(-8, 12):
        x0 = ox + i * k
        d.polygon([(x0, oy), (x0 + k // 2, oy), (x0 + k // 2 + W, oy + W), (x0 + W, oy + W)], fill=190)
        d.polygon([(x0 + k * 0.62, oy), (x0 + k * 0.72, oy), (x0 + k * 0.72 + W, oy + W), (x0 + k * 0.62 + W, oy + W)], fill=165)
tiled(stripes, 'fabric_p2')

# 3 small florals
def floral(d, ox, oy):
    k = W // 2
    for (cx, cy, s) in [(k * .5, k * .5, 1), (k * 1.5, k * 1.5, 1), (k * 1.5, k * .5, .7), (k * .5, k * 1.5, .7)]:
        cx += ox; cy += oy; R = W * .07 * s
        for a in range(5):
            ang = a * 2 * math.pi / 5 + .3
            px, py = cx + math.cos(ang) * R, cy + math.sin(ang) * R
            d.ellipse([px - R * .75, py - R * .75, px + R * .75, py + R * .75], fill=172)
        d.ellipse([cx - R * .5, cy - R * .5, cx + R * .5, cy + R * .5], fill=228)
        # leaves
        d.ellipse([cx + R * 1.3, cy + R * .9, cx + R * 2.6, cy + R * 1.6], fill=196)
        d.ellipse([cx - R * 2.6, cy - R * 1.6, cx - R * 1.3, cy - R * .9], fill=196)
tiled(floral, 'fabric_p3')

# 4 tartan plaid
def plaid(d, ox, oy):
    for (pos, wid, val) in [(.1, .16, 200), (.45, .05, 170), (.6, .16, 200), (.85, .02, 150)]:
        d.rectangle([ox + W * pos, oy, ox + W * (pos + wid), oy + W], fill=val)
        d.rectangle([ox, oy + W * pos, ox + W, oy + W * (pos + wid)], fill=val)
    for (pos, wid) in [(.1, .16), (.6, .16)]:
        for (q, w2) in [(.1, .16), (.6, .16)]:
            d.rectangle([ox + W * pos, oy + W * q, ox + W * (pos + wid), oy + W * (q + w2)], fill=172)
tiled(plaid, 'fabric_p4')

# 5 quilted diamonds with stitching
def quilted(d, ox, oy):
    k = W // 2
    for i in range(-2, 4):
        for (a, b) in [((0, i * k), (W, i * k + W)), ((0, i * k + W), (W, i * k))]:
            x0, y0 = ox + a[0], oy + a[1]; x1, y1 = ox + b[0], oy + b[1]
            L = math.hypot(x1 - x0, y1 - y0); n = int(L / (W * .05))
            for t in range(n):
                if t % 2: continue
                u0, u1 = t / n, (t + .6) / n
                d.line([(x0 + (x1 - x0) * u0, y0 + (y1 - y0) * u0), (x0 + (x1 - x0) * u1, y0 + (y1 - y0) * u1)], fill=165, width=S * 2)
tiled(quilted, 'fabric_p5')

# ---- piece edge shade (inner shadow along piece boundary), 64x16: alpha 0.45 -> 0
g = np.zeros((16, 64, 4), np.uint8); g[..., :3] = 40
for y in range(16): g[y, :, 3] = int(115 * (1 - y / 15) ** 1.8)
Image.fromarray(g, 'RGBA').save(os.path.join(out, 'edge_shade.png'))
# ---- stitch dash 24x6 (cream thread with dark core)
st = Image.new('RGBA', (24 * S, 6 * S), (0, 0, 0, 0)); d = ImageDraw.Draw(st)
d.rounded_rectangle([2 * S, 1 * S, 14 * S, 5 * S], radius=2 * S, fill=(250, 240, 214, 255), outline=(120, 90, 60, 255), width=S)
st.resize((24, 6), Image.LANCZOS).save(os.path.join(out, 'stitch.png'))

# preview sheet
sheet = Image.new('RGB', (6 * 136, 3 * 136), (40, 40, 40))
cols = [(145, 170, 140), (215, 160, 151), (136, 169, 178), (213, 187, 121), (180, 161, 188), (201, 128, 94)]
for i in range(6):
    t = np.asarray(Image.open(os.path.join(out, f'fabric_p{i}.png'))).astype(np.float32) / 255
    for j, c in enumerate(cols[i:i + 1] + cols[(i + 2) % 6:(i + 2) % 6 + 1]):
        tinted = (t * np.array(c, np.float32)).astype(np.uint8)
        sheet.paste(Image.fromarray(tinted), (i * 136, j * 136))
    big = np.tile(t, (2, 2, 1)); big = (big * np.array(cols[i], np.float32)).astype(np.uint8)
    sheet.paste(Image.fromarray(big).resize((128, 128)), (i * 136, 272))
sheet.save('/tmp/fabrics.png')
print('ok')
