import numpy as np, cv2, math
from PIL import Image, ImageDraw
S=4; N=128
im=Image.new('RGBA',(N*S,N*S),(0,0,0,0)); d=ImageDraw.Draw(im)
d.ellipse([4*S,12*S,124*S,126*S],fill=(70,36,16,255))            # outline + lip shadow
d.ellipse([6*S,14*S,122*S,122*S],fill=(176,142,104,255))          # lip
d.ellipse([4*S,4*S,124*S,118*S],fill=(70,36,16,255))
d.ellipse([7*S,7*S,121*S,115*S],fill=(236,182,78,255))            # honey rim
d.ellipse([15*S,15*S,113*S,107*S],fill=(250,242,224,255))         # cream face
a=np.asarray(im).astype(np.float32)
y,x=np.mgrid[0:N*S,0:N*S].astype(np.float32)
face=(np.hypot(x-64*S,(y-61*S)*1.05)<49*S)
shade=1.06-.14*((y/S-15)/92).clip(0,1)
a[...,:3]=np.where(face[...,None],a[...,:3]*shade[...,None],a[...,:3])
im=Image.fromarray(a.clip(0,255).astype(np.uint8)); d=ImageDraw.Draw(im)
# stitches around the face
for k in range(28):
    a0=k*2*math.pi/28; a1=a0+math.pi/28*1.1
    d.line([(64*S+44*S*math.cos(a0),61*S+44*S*math.sin(a0)),(64*S+44*S*math.cos(a1),61*S+44*S*math.sin(a1))],fill=(196,150,100,255),width=int(2.2*S))
d.arc([22*S,18*S,106*S,80*S],200,330,fill=(255,255,255,140),width=4*S)
im.resize((N,N),Image.LANCZOS).save('/home/claude/art/kit2/btn_round.png')
print('ok')
