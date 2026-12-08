import numpy as np, math
from PIL import Image, ImageDraw
S=4; W,H=300,190
im=Image.new('RGBA',(W*S,H*S),(0,0,0,0)); d=ImageDraw.Draw(im)
def R(*v): return [p*S for p in v]
# cords
d.line(R(150,10,40,62),fill=(70,36,16,255),width=7*S); d.line(R(150,10,260,62),fill=(70,36,16,255),width=7*S)
d.line(R(150,10,40,62),fill=(196,150,100,255),width=4*S); d.line(R(150,10,260,62),fill=(196,150,100,255),width=4*S)
# plaque shadow + outline + lip
d.rounded_rectangle(R(14,60,286,186),radius=26*S,fill=(40,20,8,110))
d.rounded_rectangle(R(10,52,290,180),radius=26*S,fill=(70,36,16,255))
d.rounded_rectangle(R(13,62,287,177),radius=24*S,fill=(176,142,104,255))
d.rounded_rectangle(R(13,55,287,170),radius=24*S,fill=(236,182,78,255))
d.rounded_rectangle(R(22,63,278,162),radius=18*S,fill=(250,242,224,255))
# stitches
for x in range(40,262,14): d.line(R(x,71,x+8,71),fill=(196,150,100,255),width=2*S); d.line(R(x,154,x+8,154),fill=(196,150,100,255),width=2*S)
# nail
d.ellipse(R(140,0,160,20),fill=(70,36,16,255)); d.ellipse(R(143,3,157,17),fill=(222,170,80,255)); d.ellipse(R(146,5,152,10),fill=(255,230,170,255))
# brass buttons in plaque corners
for cx in (34,266):
    d.ellipse(R(cx-9,58,cx+9,76),fill=(120,76,30,255)); d.ellipse(R(cx-7,60,cx+7,74),fill=(230,180,90,255))
im.resize((W,H),Image.LANCZOS).save('/home/claude/art/kit2/sign.png')
# portrait medallion of the apprentice
src=Image.open('/mnt/user-data/uploads/TiemVaKyUc/Assets/TiemVaCharacters/Sprites/Seamstress.png').convert('RGBA')
print(src.size)
