import sys, numpy as np
from PIL import Image
src, out = sys.argv[1], sys.argv[2]
im = np.asarray(Image.open(src).convert("RGBA")).astype(np.float32)
plate = Image.fromarray(im[0:96, 218:602].astype(np.uint8), "RGBA")
plate.save(out + "/plate.png")
fr = im.copy()
donor = list(range(110, 216))
for i, x in enumerate(range(218, 602)):
    k = (i // len(donor)) % 2
    j = i % len(donor)
    sx = donor[j] if k == 0 else donor[len(donor) - 1 - j]
    fr[0:96, x] = im[0:96, sx]
Image.fromarray(fr.astype(np.uint8), "RGBA").save(out + "/frame.png")
