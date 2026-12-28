"""Draws simple shaded pictures of 3D meshes without Unity, for checking props and how they fit an avatar before building. Needs numpy, numba and OpenCV.
  from render import view, load, norms
  view([(V, T, colour, normals or None), ...], camera position, look at, field of view)   Unity axes, returns a BGR picture
  load("surface.bin") reads what tools/unity/AvatarSurface.cs writes: [(name, vertices, triangles), ...]"""
import numpy as np, struct, cv2
from numba import njit
@njit(fastmath=True)
def raster(P,T,C,N,W,H,img,zb):
    for k in range(T.shape[0]):
        a,b,c=T[k];x0,y0,z0=P[a];x1,y1,z1=P[b];x2,y2,z2=P[c]
        if z0<=.02 or z1<=.02 or z2<=.02: continue
        d=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0)
        if abs(d)<1e-9: continue
        for y in range(max(0,int(min(y0,y1,y2))),min(H-1,int(max(y0,y1,y2))+1)+1):
            for x in range(max(0,int(min(x0,x1,x2))),min(W-1,int(max(x0,x1,x2))+1)+1):
                w1=((x-x0)*(y2-y0)-(x2-x0)*(y-y0))/d;w2=((x1-x0)*(y-y0)-(x-x0)*(y1-y0))/d;w0=1-w1-w2
                if w0<0 or w1<0 or w2<0: continue
                iz=w0/z0+w1/z1+w2/z2
                if iz>zb[y,x]:
                    zb[y,x]=iz
                    for i in range(3): img[y,x,i]=(w0*C[a,i]/z0+w1*C[b,i]/z1+w2*C[c,i]/z2)/iz
def norms(V,T):
    n=np.zeros_like(V);f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]])
    for i in range(3): np.add.at(n,T[:,i],f)
    return n/np.maximum(np.linalg.norm(n,axis=1),1e-12)[:,None]
def view(items,eye,at,fov,W=600,H=600,bg=(150,140,130),ss=2):
    """items: (V,T,colour Nx3 or 3, N or None). Unity axes; x right when looking along +z, so a camera in front sees +x on the left."""
    W*=ss;H*=ss;eye=np.array(eye,float);f=np.array(at,float)-eye;f/=np.linalg.norm(f);r=np.cross([0,1,0],f);r/=np.linalg.norm(r);u=np.cross(f,r);s=H/2/np.tan(np.radians(fov)/2)
    img=np.zeros((H,W,3));img[:]=bg;zb=np.zeros((H,W));L=np.array([.35,.8,.55]);L/=np.linalg.norm(L)
    for V,T,C,N in items:
        V=np.asarray(V,float);q=V-eye;z=q@f;P=np.stack([W/2+q@r*s/np.where(z>.02,z,1),H/2-q@u*s/np.where(z>.02,z,1),z],1)
        if N is None: N=norms(V,T)
        C=np.broadcast_to(np.asarray(C,float),(len(V),3)).copy();fl=np.where((N*(eye-V)).sum(1)<0,-1,1)[:,None];sh=.50+.50*np.clip((N*fl)@L,0,1)+.12*np.clip(N[:,1]*fl[:,0],0,1);C*=sh[:,None]
        raster(P,np.asarray(T,np.int64),C,N,W,H,img,zb)
    return cv2.resize(np.clip(img,0,255).astype('u1'),(W//ss,H//ss),interpolation=cv2.INTER_AREA)
def load(p):
    d=open(p,'rb').read();o=0;out=[]
    while o<len(d):
        n=0;s=0
        while True:
            b=d[o];o+=1;n|=(b&127)<<s;s+=7
            if b<128: break
        name=d[o:o+n].decode();o+=n;a,b=struct.unpack_from('<ii',d,o);o+=8
        V=np.frombuffer(d,'<f4',a*3,o).reshape(-1,3).astype(float);o+=a*12;T=np.frombuffer(d,'<i4',b,o).reshape(-1,3).astype(np.int64);o+=b*4;out.append((name,V,T))
    return out
