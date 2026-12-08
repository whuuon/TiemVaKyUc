import numpy as np, cv2; from PIL import Image, ImageDraw
from arm import *
def build(im, poly, handbox, vmin=110, fore_y=0, smin=110):
    H,W=im.shape[:2]; a=im[...,3]>20
    pm=Image.new('L',(W,H),0); ImageDraw.Draw(pm).polygon(poly,fill=255); pm=np.array(pm)>0
    hsv=cv2.cvtColor(im[...,:3],cv2.COLOR_RGB2HSV)
    skin=(hsv[...,0]<22)&(hsv[...,2]>vmin)&(hsv[...,1]>60)
    x0,y0,x1,y1=handbox; box=np.zeros_like(a); box[y0:y1,x0:x1]=True
    m=np.where(box, skin&a, pm&a).astype(np.uint8)
    m=cv2.morphologyEx(m,cv2.MORPH_CLOSE,np.ones((5,5),np.uint8))
    n,lab,st,_=cv2.connectedComponentsWithStats(m); k=1+np.argmax(st[1:,4]); m=(lab==k).astype(np.uint8)
    sk=((hsv[...,1]>=smin)&(hsv[...,0]<22)&(hsv[...,2]>95)&(m>0)).astype(np.uint8); sk[:fore_y]=0
    sk=cv2.morphologyEx(sk,cv2.MORPH_CLOSE,np.ones((9,9),np.uint8)); sk=cv2.morphologyEx(sk,cv2.MORPH_OPEN,np.ones((7,7),np.uint8))
    n,lab,st,_=cv2.connectedComponentsWithStats(sk); k=1+np.argmax(st[1:,4]); sk=(lab==k).astype(np.uint8)
    ff=sk.copy(); h,w=ff.shape; mk=np.zeros((h+2,w+2),np.uint8); cv2.floodFill(ff,mk,(0,0),1); sk=(sk|(1-ff))&m
    up=(m&(1-sk)).astype(np.uint8)
    n,lab,st,_=cv2.connectedComponentsWithStats(up); k=1+np.argmax(st[1:,4]); up=(lab==k)
    m=(up|(sk>0)).astype(np.uint8)
    return m, sk
def trim(img):
    a=np.array(img)[...,3]; ys,xs=np.where(a>8)
    return img.crop((xs.min(),0,xs.max()+1,img.height)), xs.min()
