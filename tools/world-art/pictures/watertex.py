# Makes the pictures the water uses: ripples (normal, height, lacy foam), falling streaks, and a soft puff for spray.
import numpy as np, sys
from PIL import Image
out=sys.argv[1]; rng=np.random.default_rng(5)
def fld(n,pw,lo,hi,ani=None,seed=0):
    r=np.random.default_rng(seed); k=np.fft.fftfreq(n)*n; kx,ky=np.meshgrid(k,k); f=np.hypot(kx,ky); f[0,0]=1
    a=f**-pw*((f>=lo)&(f<=hi))
    if ani: a=a*ani(kx,ky)
    z=np.fft.ifft2(a*np.exp(2j*np.pi*r.random((n,n)))).real; return z/z.std()
n=512
def dirs(kx,ky):
    t=np.arctan2(ky,kx); return .35+np.cos(t-.6)**2
h=fld(n,1.9,4,56,dirs,1)
# sharpen the tops a little, as real ripples are
h=h+.12*(h*h-1); h=(h-h.mean())/h.std()
gx=(np.roll(h,-1,1)-np.roll(h,1,1))/2; gy=(np.roll(h,-1,0)-np.roll(h,1,0))/2; s=1/max(np.percentile(abs(gx),99.5),np.percentile(abs(gy),99.5))
def lace(n,cells,seed):
    r=np.random.default_rng(seed); g=r.random((cells,cells,2)); y,x=np.mgrid[0:n,0:n]/n*cells; w=fld(n,1.6,2,30,None,seed+9)*.22; w2=fld(n,1.6,2,30,None,seed+10)*.22; x=x+w;y=y+w2
    d1=np.full((n,n),9.);d2=d1.copy(); ix=np.floor(x).astype(int); iy=np.floor(y).astype(int)
    for a in(-1,0,1):
        for b in(-1,0,1):
            cx=ix+a;cy=iy+b;p=g[cy%cells,cx%cells];d=np.hypot(cx+p[...,0]-x,cy+p[...,1]-y);m=d<d1;d2=np.where(m,d1,np.minimum(d2,d));d1=np.where(m,d,d1)
    return np.clip(1-(d2-d1)/.42,0,1)
f=np.clip(lace(n,9,3)**1.5*.75+lace(n,21,4)**1.6*.5,0,1)*np.clip(.65+.35*fld(n,1.5,1,8,None,12),0.1,1.2)
A=np.stack([np.clip(gx*s*.5+.5,0,1),np.clip(gy*s*.5+.5,0,1),np.clip(h/6+.5,0,1),np.clip(f,0,1)],-1)
Image.fromarray((A*255+.5).astype('uint8')).save(out+'/Waves.png')
# falling water: long threads that part and join. R threads, G broken foam, B slow thick and thin
def streak(seed,sx,sy,pw=1.3):
    return fld(n,pw,1,200,lambda kx,ky:np.exp(-(kx/sx)**2-(ky/sy)**2),seed)
u=np.clip(.5+.23*streak(20,70,7,.6),0,1); v=np.clip(.5+.22*(streak(21,120,26,.5)),0,1); w=np.clip(.5+.25*streak(22,9,3,.8),0,1)
Image.fromarray((np.stack([u,v,w],-1)*255).astype('uint8')).save(out+'/Falls.png')
# four soft puffs of spray in a 2 by 2 sheet
m=256; sheet=np.zeros((m*2,m*2)); y,x=np.mgrid[0:m,0:m]/(m-1)*2-1
for q in range(4):
    z=fld(m,2.1,1,40,None,30+q); r=np.hypot(x,y)+.16*z; b=np.clip(1-r,0,1)**1.1*np.clip(.75+.3*fld(m,1.9,2,60,None,40+q),0,1.3)*np.clip((1-np.hypot(x,y))*6,0,1); sheet[(q//2)*m:(q//2+1)*m,(q%2)*m:(q%2+1)*m]=b/max(b.max(),1e-6)
a=(np.clip(sheet,0,1)*255).astype('uint8'); Image.fromarray(np.stack([np.full_like(a,255)]*3+[a],-1)).save(out+'/Spray.png')

# four tongues of flame
sheet=np.zeros((m*2,m*2))
for q in range(4):
    w1=fld(m,2.0,1,24,None,60+q); up=(1-y)/2; yy=np.clip(up,0,1); wd=(.50*np.sin(np.clip(yy*1.06,0,1)**.62*np.pi)**.9)*(1-.35*yy); xx=x+w1*.10*yy**1.3+.12*np.sin(yy*5+q*1.7)*yy
    b=np.clip(1-np.abs(xx)/np.maximum(wd,1e-3),0,1)**.8*np.clip(yy*7,0,1)*np.clip((1-yy)*3.2,0,1)*np.clip(.82+.22*fld(m,1.8,2,40,None,70+q),0,1.3); sheet[(q//2)*m:(q//2+1)*m,(q%2)*m:(q%2+1)*m]=np.clip(b,0,1)
a=(sheet*255).astype('uint8'); Image.fromarray(np.stack([np.full_like(a,255)]*3+[a],-1)).save(out+'/Flame.png')
