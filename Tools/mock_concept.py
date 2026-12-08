import numpy as np, cv2
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageEnhance
K='/home/claude/art/kit2/'; CAP='/home/claude/review/cap/'; P='/home/claude/art/play/'
FONT='/mnt/user-data/uploads/TiemVaKyUc/Assets/Resources/Fonts/GameBody.ttf'
INK=(59,42,30); SUB=(122,96,72); CREAM=(255,246,226)
def font(s): return ImageFont.truetype(FONT,s)
def nine(path,w,h,b,scale=1.0):
    im=Image.open(path).convert('RGBA') if isinstance(path,str) else path
    W,H=im.size; bl,bt,br,bb=b if isinstance(b,tuple) else (b,b,b,b)
    s=scale
    out=Image.new('RGBA',(w,h))
    xs=[0,bl,W-br,W]; ys=[0,bt,H-bb,H]
    dx=[0,int(bl*s),w-int(br*s),w]; dy=[0,int(bt*s),h-int(bb*s),h]
    for i in range(3):
        for j in range(3):
            src=im.crop((xs[i],ys[j],xs[i+1],ys[j+1]))
            tw,th=dx[i+1]-dx[i],dy[j+1]-dy[j]
            if tw>0 and th>0 and src.width>0 and src.height>0: out.paste(src.resize((tw,th),Image.LANCZOS),(dx[i],dy[j]))
    return out
def text(d,xy,s,size,fill=INK,anchor='la',bold=False):
    f=font(size)
    if bold: d.text(xy,s,font=f,fill=fill,anchor=anchor,stroke_width=1,stroke_fill=fill)
    else: d.text(xy,s,font=f,fill=fill,anchor=anchor)
def tint(path,color):
    im=Image.open(path).convert('RGBA'); a=np.asarray(im).astype(np.float32)
    a[...,:3]*=np.array(color,np.float32)/255; return Image.fromarray(a.clip(0,255).astype(np.uint8))
def backdrop(cap):
    bg=Image.open(CAP+cap).convert('RGB')
    blur=bg.filter(ImageFilter.GaussianBlur(7)); blur=ImageEnhance.Brightness(blur).enhance(.45)
    out=blur.copy()
    top=bg.crop((0,0,1600,118)); out.paste(top,(0,0))
    nav=bg.crop((0,745,1600,900)); out.paste(nav,(0,745))
    return out.convert('RGBA')
def button(img,x,y,w,h,label,kind='primary',size=26):
    b=nine(K+f'btn_{kind}.png',w,h,(44,40,44,44),scale=min(1,h/100))
    img.alpha_composite(b,(x,y)); d=ImageDraw.Draw(img)
    col=INK if kind in('primary','secondary') else (CREAM if kind=='sage' else (120,110,100))
    text(d,(x+w/2,y+(h-10*min(1,h/100))/2+1),label,size,col,'mm',True)
def sheet(img,x,y,w,h,title):
    sh=nine(K+'sheet_shadow.png',w+48,h+48,64); img.alpha_composite(sh,(x-24,y-14))
    img.alpha_composite(nine(K+'sheet_linen.png',w,h,64),(x,y))
    rw=min(520,max(320,len(title)*24+160))
    img.alpha_composite(nine(K+'ribbon.png',rw,92,(70,0,70,0),scale=.84),(int(x+(w-rw)/2),y-38))
    d=ImageDraw.Draw(img); text(d,(x+w/2,y-38+36),title,34,CREAM,'mm',True)
    img.alpha_composite(Image.open(K+'btn_close.png').resize((72,72),Image.LANCZOS),(x+w-52,y-22))

# ---------------------------------------------------------------- quests mock
img=backdrop('00_quests.png'); X,Y,W,H=300,150,1000,580
sheet(img,X,Y,W,H,'Nhiệm vụ hôm nay')
d=ImageDraw.Draw(img); text(d,(X+48,Y+52),'Làm mới mỗi ngày · 24/11/2026',20,SUB)
src=Image.open(CAP+'00_quests.png').convert('RGBA')
icons=[Image.open('/mnt/user-data/uploads/TiemVaKyUc/Assets/Resources/Gck/Items/quilt.png').convert('RGBA') for _ in [0]]+[Image.open('/mnt/user-data/uploads/TiemVaKyUc/Assets/Resources/Gck/Items/scissors.png').convert('RGBA'),Image.open('/mnt/user-data/uploads/TiemVaKyUc/Assets/Resources/Gck/Items/embroidery_hoop.png').convert('RGBA'),Image.open('/mnt/user-data/uploads/TiemVaKyUc/Assets/Resources/Gck/Items/sewing_box.png').convert('RGBA')]
rows=[('Vá xong 2 đơn may',.5,'1/2','+30','ĐANG LÀM','off'),('Vá xong 1 đơn không hoàn tác',1,'1/1','+30','NHẬN','hi'),('Dùng Tô ô tạo 1 mảnh vải',0,'0/1','+20','ĐANG LÀM','off')]
coin=Image.open('/mnt/user-data/uploads/TiemVaKyUc/Assets/Resources/Gck/Items/coins.png').convert('RGBA')
for i,(name,ratio,cnt,rew,act,kind) in enumerate(rows):
    ry=Y+88+i*104
    img.alpha_composite(nine(K+('card_hi.png' if kind=='hi' else 'card.png'),W-96,92,40),(X+48,ry))
    ic=icons[i].copy(); ic.thumbnail((68,68),Image.LANCZOS); img.alpha_composite(ic,(X+70,ry+14))
    d=ImageDraw.Draw(img); text(d,(X+152,ry+16),name,26,INK,'la',True)
    img.alpha_composite(nine(K+'bar2_track.png',360,18,(11,0,11,0)),(X+152,ry+58))
    if ratio>0: img.alpha_composite(nine(tint(K+'bar2_fill.png',(141,176,122)),max(18,int(360*ratio)),18,(11,0,11,0)),(X+152,ry+58))
    text(d,(X+524,ry+67),cnt,20,SUB,'lm')
    text(d,(X+640,ry+46),'🪙' if False else '',22)
    cc=coin.copy(); cc.thumbnail((38,38)); img.alpha_composite(cc,(X+598,ry+27)); text(d,(X+640,ry+46),rew,26,(176,112,30),'lm',True)
    button(img,X+W-250,ry+18,180,58,act,'primary' if kind=='hi' else 'disabled',22)
ry=Y+88+3*104
img.alpha_composite(nine(K+'card.png',W-96,92,40),(X+48,ry)); ic=icons[3].copy(); ic.thumbnail((68,68)); img.alpha_composite(ic,(X+70,ry+12))
d=ImageDraw.Draw(img); text(d,(X+152,ry+14),'Đơn chính',26,INK,'la',True); text(d,(X+152,ry+52),'Đơn 03 · Lần theo đường viền · Anh Tùng',20,SUB)
button(img,X+W-250,ry+18,180,58,'NHẬN ĐƠN','sage',22)
button(img,X+48,Y+H-84,250,64,'Sổ đơn','secondary',26); button(img,X+W-298,Y+H-84,250,64,'Thành tựu','secondary',26)
img.convert('RGB').save('/home/claude/review/mock_quests.png')

# ---------------------------------------------------------------- before/after strip
b=Image.open(CAP+'00_quests.png').convert('RGB'); a=Image.open('/home/claude/review/mock_quests.png')
strip=Image.new('RGB',(1600,470),(30,22,16)); strip.paste(b.resize((790,444)),(0,26)); strip.paste(a.resize((790,444)),(810,26))
d=ImageDraw.Draw(strip); text(d,(8,2),'HIỆN TẠI',20,(240,220,190)); text(d,(818,2),'Ý TƯỞNG MỚI',20,(255,200,110))
strip.save('/home/claude/review/compare_quests.png')
print('ok')
