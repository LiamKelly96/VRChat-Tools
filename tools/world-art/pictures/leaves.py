"""Cut-out sprites for foliage, on one 1024 sheet: oak leaves, fir branch, grass tuft, blossom, fern/palm, broad glow leaf. Grey, tinted by the mesh."""
import numpy as np, sys; from PIL import Image; from scipy.ndimage import distance_transform_edt as edt, gaussian_filter as gf
S=512; W=S; y,x=np.mgrid[0:S,0:S]/S; 
def blank(): return np.full((S,S),.5),np.zeros((S,S)),np.zeros((S,S))
def leaf(I,cx,cy,an,L,w,val,vein=True,shape=1,fold=.05):
    v,a,h=I; r=int((L+.02)*S); X0,Y0=int(cx*S),int(cy*S); xs=slice(max(0,X0-r),min(S,X0+r)); ys=slice(max(0,Y0-r),min(S,Y0+r)); dx=x[ys,xs]-cx; dy=y[ys,xs]-cy; s=(dx*np.cos(an)+dy*np.sin(an))/L; b=(-dx*np.sin(an)+dy*np.cos(an)); t=np.clip(s,0,1); wd=w*np.sin(np.pi*t**(.75*shape))**.8; m=(s>0)&(s<1)&(np.abs(b)<wd); vv=val+(t-.4)*.12+np.where(b>0,fold,-fold); 
    if vein: vv=vv-.09*np.exp(-(b/.0022)**2)-.04*np.exp(-((np.abs(b)*1.2-s*L+.0)%(.022)/.003)**2)
    v[ys,xs]=np.where(m,vv,v[ys,xs]); a[ys,xs]=np.where(m,1,a[ys,xs]); h[ys,xs]=np.where(m,1-np.abs(b)/(wd+1e-6)+val*3,h[ys,xs])
rs=np.random.RandomState(4); out=[]
I=blank() # oak clump
for q in range(120):
    k=q/120; r=.36*(1-k*.8)*np.sqrt(rs.uniform(.0,1)); a=rs.rand()*6.28; cx,cy=.5+r*np.cos(a),.5+r*np.sin(a); leaf(I,cx,cy,a+rs.normal(0,.6),rs.uniform(.10,.15),rs.uniform(.026,.038),.3+.3*k)
out.append(I)
I=blank() # fir branch, stem from bottom to top
for side in(-1,1):
    for k in np.linspace(0,1,17):
        yy=.96-k*.86; L=.42*(1-k*.86)+.03; an=-np.pi/2+side*(1.02-.25*k)
        for t in np.linspace(0,1,int(9+L*50)): px=.5+np.cos(an)*L*t; py=yy+np.sin(an)*L*t+t*t*.05; 
        for t in np.linspace(.04,1,int(6+L*44)):
            px=.5+np.cos(an)*L*t; py=yy+np.sin(an)*L*t+t*t*.05
            for s2 in(-1,1): leaf(I,px,py,an+s2*.62,.042*(1.15-t*.5),.0055,.32+.22*rs.rand()+.1*t,False)
for t in np.linspace(0,1,40): leaf(I,.5,.97-t*.9,-np.pi/2,.05,.006*(1.2-t),.2,False)
for t in np.linspace(.5,1,18): 
    for s2 in(-1,1): leaf(I,.5,.95-t*.88,-np.pi/2+s2*.5,.05,.006,.5,False)
out.append(I)
I=blank() # grass tuft
for q in range(70):
    k=q/70; x0=.5+rs.normal(0,.13); L=rs.uniform(.45,.95)*(1-.2*k); bend=(x0-.5)*1.1+rs.normal(0,.16); n=90
    for j in range(n):
        t=j/n; px=x0+bend*t*t; py=.99-L*t; r=.013*(1-t)**.7+.0015; X0,Y0=int(px*S),int(py*S); R=int(r*S)+2; ys=slice(max(0,Y0-R-9),min(S,Y0+R+9)); xs=slice(max(0,X0-R),min(S,X0+R)); d=np.abs(x[ys,xs]-px); m=(d<r)&(np.abs(y[ys,xs]-py)<L/n); I[0][ys,xs]=np.where(m,.2+t*.35+k*.12+np.where(x[ys,xs]>px,.03,-.03),I[0][ys,xs]); I[1][ys,xs]=np.where(m,1,I[1][ys,xs]); I[2][ys,xs]=np.where(m,1-d/r+k,I[2][ys,xs])
out.append(I)
I=blank() # blossom / soft round leaves
for q in range(150):
    k=q/150; r=.38*(1-k*.7)*np.sqrt(rs.uniform(0,1)); a=rs.rand()*6.28; cx,cy=.5+r*np.cos(a),.5+r*np.sin(a); b=rs.rand()*6.28
    for p in range(5): leaf(I,cx,cy,b+p*1.257,.045,.017,.36+.26*k,False,.8,.02)
    leaf(I,cx-.007,cy,0,.014,.007,.3,False)
out.append(I)
I=blank() # fern or palm frond
for side in(-1,1):
    for k in np.linspace(0,1,30): yy=.95-k*.76; L=.36*np.sin(np.pi*(.12+k*.83))**.8+.03; leaf(I,.5,yy,-np.pi/2+side*(1.15-.55*k),L,.017,.34+.2*k+.05*rs.rand())
for t in np.linspace(0,1,40): leaf(I,.5,.98-t*.93,-np.pi/2,.05,.008*(1.2-t),.55,False)
out.append(I)
I=blank() # round pads, for the magic trees
for q in range(60):
    k=q/60; r=.36*(1-k)**.6*np.sqrt(rs.uniform(.4,1)); a=rs.rand()*6.28; cx,cy=.5+r*np.cos(a),.5+r*np.sin(a); leaf(I,cx-.06*np.cos(a),cy-.06*np.sin(a),a+rs.normal(0,.4),rs.uniform(.13,.19),rs.uniform(.05,.075),.3+.3*k,True,.62)
out.append(I)
sh=np.zeros((S*2,S*3,4)); bu=np.zeros((S*2,S*3,3))
for i,(v,a,h) in enumerate(out):
    _,ix=edt(a<.5,return_indices=True); v=v[ix[0],ix[1]]; h=gf(h[ix[0],ix[1]],.8)*3; v=np.clip(v/ v[a>.5].mean()*.5,0,1); gx=(np.roll(h,-1,1)-np.roll(h,1,1))*.35; gy=-(np.roll(h,-1,0)-np.roll(h,1,0))*.35; z=1/np.sqrt(1+gx*gx+gy*gy); r,c=divmod(i,3); e=6; a[:e]=a[-1:]=a[:,:e]=a[:,-e:]=0; al=gf(a,.7); sh[r*S:(r+1)*S,c*S:(c+1)*S]=np.dstack([v,v,v,al]); bu[r*S:(r+1)*S,c*S:(c+1)*S]=np.dstack([-gx*z*.5+.5,-gy*z*.5+.5,v])
O=sys.argv[1]; f=lambda q:(np.clip(q,0,1)*255).round().astype(np.uint8); Image.fromarray(f(sh),'RGBA').resize((1536,1024)).save(O+'/Leaves.png'); Image.fromarray(f(bu)).save(O+'/Leaves_b.png'); p=np.array([.35,.55,.3]); Image.fromarray(f(sh[...,:3]*2*p*sh[...,3:]+(1-sh[...,3:])*.85)).resize((900,600)).save('leaves.png')
