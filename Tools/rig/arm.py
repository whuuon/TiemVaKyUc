import numpy as np, cv2, sys
from PIL import Image, ImageDraw
def arm_mask(im, poly, skinbox):
    H,W=im.shape[:2]; a=im[...,3]>20
    pm=Image.new('L',(W,H),0); ImageDraw.Draw(pm).polygon(poly,fill=255); pm=np.array(pm)>0
    rgb=im[...,:3].astype(int); r,g,b=rgb[...,0],rgb[...,1],rgb[...,2]
    skin=(r>150)&(g>95)&(b>65)&(r-b>40)&(r-g>15)&(r-g<85)
    x0,y0,x1,y1=skinbox; box=np.zeros_like(a); box[y0:y1,x0:x1]=True
    m=np.where(box, skin&a, pm&a).astype(np.uint8)
    m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((7,7),np.uint8))
    m=cv2.morphologyEx(m,cv2.MORPH_OPEN,np.ones((3,3),np.uint8))
    n,lab,st,_=cv2.connectedComponentsWithStats(m)
    k=1+np.argmax(st[1:,4]); return (lab==k).astype(np.uint8)
def preview(im,m,crop,out):
    vis=im.copy(); vis[m>0]=(vis[m>0]*0.4+np.array([255,0,255,255])*0.6).astype(np.uint8)
    H,W=im.shape[:2]; bg=Image.new('RGBA',(W,H),(70,120,70,255)); bg.alpha_composite(Image.fromarray(vis)); bg.crop(crop).save(out)

def rot_layer(layer, pivot, ang, shift=(0,0), canvas=None):
    H,W=layer.shape[:2]
    M=cv2.getRotationMatrix2D(pivot, ang, 1.0); M[0,2]+=shift[0]; M[1,2]+=shift[1]
    cw,ch=canvas if canvas else (W,H)
    return cv2.warpAffine(layer,M,(cw,ch),flags=cv2.INTER_LINEAR,borderMode=cv2.BORDER_CONSTANT,borderValue=(0,0,0,0)), M

def apply(M,p): return (M[0,0]*p[0]+M[0,1]*p[1]+M[0,2], M[1,0]*p[0]+M[1,1]*p[1]+M[1,2])

def pose_arm(im, m, body_edge, shoulder, elbow, a_upper, a_fore, pad=(0,0,0,0), elbow_cut=None, inpaint_r=7, clone=None):
    """Remove arm (inpainting what it covered on the body), redraw it rotated in two segments.
    body_edge(y)->x: arm pixels left of this are over the body. elbow_cut(x,y)->bool: True = forearm pixel."""
    H,W=im.shape[:2]
    L,T,R,B=pad
    base=np.zeros((H+T+B,W+L+R,4),np.uint8); base[T:T+H,L:L+W]=im
    mm=np.zeros(base.shape[:2],np.uint8); mm[T:T+H,L:L+W]=m
    ys,xs=np.nonzero(mm)
    over=np.zeros_like(mm)
    for y,x in zip(ys,xs):
        if x-L < body_edge(y-T): over[y,x]=1
    arm=base.copy(); arm[mm==0]=0
    # fringe: soften arm alpha
    a=cv2.GaussianBlur((mm*255).astype(np.uint8),(3,3),0); arm[...,3]=np.minimum(arm[...,3],a)
    body=base.copy()
    body[(mm>0)&(over==0),3]=0
    ip=cv2.dilate(over,np.ones((5,5),np.uint8))
    bgr=cv2.cvtColor(body[...,:3],cv2.COLOR_RGB2BGR)
    fill=cv2.cvtColor(cv2.inpaint(bgr,ip,inpaint_r,cv2.INPAINT_TELEA),cv2.COLOR_BGR2RGB).astype(np.float32)
    if clone is not None:
        # texture: copy the body from an offset, keep the inpainted low frequencies
        dx,dy=clone
        src=np.roll(np.roll(base[...,:3].astype(np.float32),-dy,0),-dx,1)
        hi=src-cv2.GaussianBlur(src,(0,0),4)
        fill=fill+hi*.9
    w=cv2.GaussianBlur(ip.astype(np.float32),(0,0),1.5)[...,None]
    body[...,:3]=np.clip(body[...,:3]*(1-w)+fill*w,0,255).astype(np.uint8); body[over>0,3]=255
    # split
    sh=(shoulder[0]+L,shoulder[1]+T); el=(elbow[0]+L,elbow[1]+T)
    fore=np.zeros(mm.shape,bool)
    for y,x in zip(ys,xs): fore[y,x]=elbow_cut(x-L,y-T)
    up=arm.copy(); up[fore]=0; fo=arm.copy(); fo[~fore]=0
    upR,M1=rot_layer(up,sh,a_upper)
    el2=apply(M1,el)
    foR,_=rot_layer(fo,el,a_upper+a_fore,(el2[0]-el[0],el2[1]-el[1]))
    # rotate around el then translate: emulate by rotating around el then shift
    M2=cv2.getRotationMatrix2D(el,a_upper+a_fore,1.0); M2[0,2]+=el2[0]-el[0]; M2[1,2]+=el2[1]-el[1]
    foR=cv2.warpAffine(fo,M2,(base.shape[1],base.shape[0]),flags=cv2.INTER_LINEAR,borderValue=(0,0,0,0))
    out=Image.fromarray(body); out.alpha_composite(Image.fromarray(foR)); out.alpha_composite(Image.fromarray(upR))
    return out
