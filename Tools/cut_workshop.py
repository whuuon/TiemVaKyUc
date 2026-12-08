import numpy as np, cv2, sys, os, json
from PIL import Image
src = Image.open(sys.argv[1]).convert('RGB'); out = sys.argv[2]; os.makedirs(out, exist_ok=True)
A = np.asarray(src).copy()
S = A.shape[1] / 1600.0
# design-space boxes (x0,y0,x1,y1); generous padding so grabcut sees background.
items = {
  'sign_quest':  (150,160,395,290),
  'sign_char':   (585,120,840,250),
  'sign_shop':   (1215,130,1470,250),
  'title':       (575,12,1000,108),
  'hud':         (104,4,422,112),
  'btn_back':    (6,8,108,108),
  'btn_settings':(1362,14,1478,112),
  'btn_sound':   (1477,14,1590,112),
  'nav_orders':  (390,752,545,865),
  'nav_quilt':   (592,752,780,865),
  'nav_bag':     (818,752,998,865),
  'nav_help':    (1032,752,1213,865),
}
meta = {}
allmask = np.zeros(A.shape[:2], np.uint8)
for name, (x0,y0,x1,y1) in items.items():
    X0,Y0,X1,Y1 = [int(round(v*S)) for v in (x0,y0,x1,y1)]
    roi = A[Y0:Y1, X0:X1].copy()
    mask = np.zeros(roi.shape[:2], np.uint8)
    rect = (4, 4, roi.shape[1]-8, roi.shape[0]-8)
    bgd = np.zeros((1,65), np.float64); fgd = np.zeros((1,65), np.float64)
    cv2.grabCut(cv2.cvtColor(roi, cv2.COLOR_RGB2BGR), mask, rect, bgd, fgd, 8, cv2.GC_INIT_WITH_RECT)
    m = np.where((mask==1)|(mask==3), 255, 0).astype(np.uint8)
    # keep largest components (sign + its badge/arrow), fill holes
    n, lab, stats, _ = cv2.connectedComponentsWithStats(m)
    keep = np.zeros_like(m)
    areas = sorted([(stats[i, cv2.CC_STAT_AREA], i) for i in range(1, n)], reverse=True)
    for a, i in areas:
        if a > 0.02 * m.size: keep[lab == i] = 255
    m = keep
    m = cv2.morphologyEx(m, cv2.MORPH_CLOSE, np.ones((9,9), np.uint8))
    inv = m.copy(); ff = np.zeros((m.shape[0]+2, m.shape[1]+2), np.uint8)
    cv2.floodFill(inv, ff, (0,0), 255); m = m | cv2.bitwise_not(inv)
    if name == 'hud':
        # grabcut misses the dark name plaque: add it as a chamfered box (design 196..418 x 20..100)
        px0,py0,px1,py1=[int(round(v*S)) for v in (196,20,418,100)]
        px0-=X0; px1-=X0; py0-=Y0; py1-=Y0
        poly=np.array([[px0+12,py0],[px1-6,py0],[px1,py0+8],[px1,py1-8],[px1-6,py1],[px0+12,py1],[px0,py1-12],[px0,py0+12]],np.int32)
        cv2.fillPoly(m,[poly],255)
    m = cv2.erode(m, np.ones((3,3), np.uint8))
    alpha = cv2.GaussianBlur(m.astype(np.float32), (0,0), 1.2)
    rgba = np.dstack([roi, np.clip(alpha,0,255).astype(np.uint8)])
    Image.fromarray(rgba, 'RGBA').save(f'{out}/{name}.png')
    meta[name] = [x0,y0,x1-x0,y1-y0]
    allmask[Y0:Y1, X0:X1] |= cv2.dilate(m, np.ones((41,41), np.uint8))
json.dump(meta, open(f'{out}/layout.json','w'), indent=1)
bx0,by0,bx1,by1=[int(round(v*S)) for v in (168,70,226,118)]
allmask[by0:by1,bx0:bx1]=255
Image.fromarray(allmask).save('/tmp/allmask.png')
clean = cv2.inpaint(cv2.cvtColor(A, cv2.COLOR_RGB2BGR), allmask, 15, cv2.INPAINT_TELEA)
Image.fromarray(cv2.cvtColor(clean, cv2.COLOR_BGR2RGB)).save(f'{out}/WorkshopRoom.png')
print('done')
