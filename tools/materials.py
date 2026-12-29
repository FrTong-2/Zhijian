"""Bake seamless cork, paper grain, and the Windows icon. Optional, assets are checked in."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
import numpy as np

root = Path(__file__).resolve().parents[1] / 'assets'
rng = np.random.default_rng(827)
n = 1024
y, x = np.mgrid[:n, :n].astype(np.float32)

def noise(k):
    k = int(k)
    a = rng.normal(size=(k,k)).astype(np.float32)
    a = np.pad(a, 2, mode='wrap')
    return np.asarray(Image.fromarray(a).resize((n,n),Image.Resampling.BICUBIC,box=(2,2,k+2,k+2)))

def chips(count):
    u = (x + 2*noise(75) + 1.25*noise(240) + .55*noise(630)) * (count/n)
    v = (y + 2*noise(75) + 1.25*noise(240) + .55*noise(630)) * (count/n)
    ix,iy = np.floor(u).astype(int), np.floor(v).astype(int)
    off = rng.uniform(.05,.95,(2,count,count))
    color = rng.normal(size=(count,count)).clip(-2.5,2)
    best = np.full_like(x,100)
    val = np.zeros_like(best)
    for j in range(-1,2):
        for i in range(-1,2):
            xx,yy=(ix+i)%count,(iy+j)%count
            d = ((ix+i+off[0,xx,yy]-u)**2+(iy+j+off[1,xx,yy]-v)**2)
            c = d < best
            val[c] = color[xx,yy][c]
            best[c] = d[c]
    return val

fine = noise(1024)
small = noise(480)
coarse = noise(206)
pits = np.maximum(0,-(small*.51+coarse*.48+fine*.36+noise(72)*.2)-.96)
t = chips(97)*5 + chips(187)*4 + noise(30)*2 + noise(6)*1.4 + coarse*4 + small*5 + fine*6
t -= pits*58
t += np.roll(pits,1,axis=0)*20
rgb = np.stack([215+t*.92, 169+t*1.13+noise(85)*1.9, 121+t*1.22+noise(95)*2], axis=-1)
Image.fromarray(rgb.clip(0,255).astype('uint8')).save(root/'cork.jpg', quality=91, subsampling=0)
a=(fine+coarse*.49+noise(55)*.34)[:256,:256]
Image.fromarray(np.clip(a*43+155,0,255).astype('uint8')).save(root/'grain.png')
# Scalable sticky note icon with a ruby pin.
s=4
im=Image.new('RGBA',(256*s,256*s))
def patch(poly,color,ctx=None):
    (ctx or ImageDraw.Draw(im)).polygon([(int(u*s),int(v*s)) for u,v in poly],color)
def shadow(im,dx,dy,r,opacity):
    out=Image.new('RGBA',im.size)
    a=im.getchannel('A').filter(ImageFilter.GaussianBlur(r*s)).point(lambda p:p*opacity)
    out.paste((68,30,9), (dx*s,dy*s,im.width+dx*s,im.height+dy*s),a)
    return Image.alpha_composite(out,im)
patch([(26,53),(214,32),(230,201),(47,232)],'#da7c21')
patch([(16,56),(209,26),(226,202),(44,231)],'#ffb32f')
patch([(19,37),(227,51),(214,230),(6,218)],'#ffcf51')
patch([(19,37),(227,51),(214,226),(6,215)],'#ffea86')
im=shadow(im,2,6,4,.36)
pin=Image.new('RGBA',im.size)
d=ImageDraw.Draw(pin)
d.line([(125*s,73*s),(147*s,37*s)],'#553328',width=9*s)
for r in range(35*s,0,-1):
    k=1-r/(35*s)
    cx,cy=(145-10*k)*s,(40-14*k)*s
    d.ellipse((cx-r,cy-r,cx+r,cy+r), fill=(int(165+90*min(1,k*3)),int(32+61*k),int(24+46*k)))
d.ellipse((128*s,17*s,144*s,28*s),fill='#fff3e5')
im=Image.alpha_composite(im,shadow(pin,5,11,5,.44))
im.resize((256,256),Image.Resampling.LANCZOS).save(root/'app.ico',sizes=[(i,i) for i in [16,20,24,32,40,48,64,128,256]])
