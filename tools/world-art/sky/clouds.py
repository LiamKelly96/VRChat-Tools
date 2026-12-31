"""Makes the sky's pictures: Clouds_fair.png and Clouds_deck.png (see clouds.cpp), and Clouds_high.png, thin streaks for high up that tile.
   python3 clouds.py <out folder> [quick]"""
import sys,os,subprocess,numpy as np
from PIL import Image
O=sys.argv[1]; q=4 if len(sys.argv)>2 else 1; D=os.path.dirname(os.path.abspath(__file__)); os.makedirs(O,exist_ok=True); X='/tmp/clouds'
subprocess.check_call(['g++','-O3','-march=native','-ffast-math','-fopenmp','-w',D+'/clouds.cpp','-o',X])
for n,w,h in(('fair',4096//q,1024//q),('deck',2048//q,512//q)):
    subprocess.check_call([X,n,str(w),str(h),'/tmp/c.rgba']); a=np.fromfile('/tmp/c.rgba','u1').reshape(h,w,4).astype(np.float32)
    if n=='deck': a[...,:3]=np.stack([((c-np.percentile(c,1))/(np.percentile(c,99)-np.percentile(c,1))).clip(0,1)*255 for c in np.moveaxis(a[...,:3],-1,0)],-1) # the full range from thick to thin
    # carry the light out past the edges, so nothing dark shows where a cloud thins out
    from scipy.ndimage import distance_transform_edt as edt, gaussian_filter as gf
    b=np.concatenate([a[:,-64:],a,a[:,:64]],1); ix=edt(b[...,3]<10,return_distances=False,return_indices=True); f=b[ix[0],ix[1]]; k=(b[...,3:]/40).clip(0,1); s=np.stack([gf(f[...,c],2) for c in range(3)],-1); b[...,:3]=b[...,:3]*k+s*(1-k); a=b[:,64:-64]; Image.fromarray(a.round().clip(0,255).astype('u1'),'RGBA').save(f'{O}/Clouds_{n}.png')
N=1024; r=np.random.RandomState(4); fy,fx=np.meshgrid(np.fft.fftfreq(N)*N,np.fft.fftfreq(N)*N,indexing='ij')
def wisps(sx,sy,p,turn): c,s=np.cos(turn),np.sin(turn); u,v=(fx*c+fy*s)*sx,(-fx*s+fy*c)*sy; k=np.hypot(u,v); k[0,0]=1; A=np.fft.fft2(r.randn(N,N))*k**-p*np.exp(-(k/220)**2); A[0,0]=0; z=np.fft.ifft2(A).real; return z/z.std()
a=wisps(1,.22,1.55,.35)+.35*wisps(1,.12,1.2,.5); patch=wisps(1,1,2.4,0); hi=(np.clip((a*.5+patch*.75-.35)/2.2,0,1)**1.15)
puffs=wisps(1,.8,1.9,.2); mack=np.clip((puffs*.6+patch*.5+.2)/2,0,1)
Image.fromarray((np.stack([hi,mack,np.zeros_like(hi)],-1)*255).astype('u1')).save(O+'/Clouds_high.png')
