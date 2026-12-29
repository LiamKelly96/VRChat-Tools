"""Draws an FBX with its texture, without Unity or Blender. Needs numba and OpenCV.
    python3 fbx_draw.py model.fbx texture.png out.jpg      front, three-quarter, side and back
Magenta is the back of a face: normal on ears, tails and capes, a mistake anywhere else. The FBX has to be z up, as Blender exports."""
import numpy as np,cv2
from numba import njit
@njit
def ras(P,T,UV,N,tex,W,H,img,zb,L):
    th,tw=tex.shape[:2]
    for k in range(len(T)):
        x0,y0,z0=P[T[k,0]];x1,y1,z1=P[T[k,1]];x2,y2,z2=P[T[k,2]];d=(x1-x0)*(y2-y0)-(x2-x0)*(y1-y0)
        if abs(d)<1e-9: continue
        for y in range(max(0,int(min(y0,y1,y2))),min(H-1,int(max(y0,y1,y2))+1)+1):
            for x in range(max(0,int(min(x0,x1,x2))),min(W-1,int(max(x0,x1,x2))+1)+1):
                a=((x-x0)*(y2-y0)-(x2-x0)*(y-y0))/d;b=((x1-x0)*(y-y0)-(x-x0)*(y1-y0))/d;c=1-a-b
                if a<0 or b<0 or c<0: continue
                z=c*z0+a*z1+b*z2
                if z<zb[y,x]:
                    u=c*UV[k,0]+a*UV[k,1]+b*UV[k,2];n=c*N[k,0]+a*N[k,1]+b*N[k,2];n=n/(np.sqrt((n*n).sum())+1e-9)
                    t=tex[min(th-1,max(0,int((1-u[1]%1)*th))),min(tw-1,int((u[0]%1)*tw))]
                    zb[y,x]=z;s=.5+.55*max(0.,(n*L).sum());img[y,x]=t*s if d<0 else np.array([255.,0,255])
def pic(V,T,UV,N,tex,az,at=(0,.0,.6),h=1.3,W=520,H=760,el=0,ss=2):
    """orthographic. mesh space z up, +y front. az 0 = front, 90 = side, 180 = back"""
    W*=ss;H*=ss;a=np.radians(az);e=np.radians(el);f=-np.array([np.sin(a)*np.cos(e),np.cos(a)*np.cos(e),np.sin(e)]);r=np.cross(f,[0,0,1.]);r/=np.linalg.norm(r);u=np.cross(r,f);s=H/h;q=V-np.array(at)
    P=np.stack([W/2+q@r*s,H/2-q@u*s,q@f],1);img=np.full((H,W,3),(120.,110,100));L=-f+.9*u-.5*r;L/=np.linalg.norm(L)
    ras(P,T,UV,N,tex.astype(float),W,H,img,np.full((H,W),1e9),L);return cv2.resize(np.clip(img,0,255).astype('u1'),(W//ss,H//ss),interpolation=cv2.INTER_AREA)
def tris(g,V,P):
    un=g.get('LayerElementUV');uv=un.get('UV').v().reshape(-1,2)[un.get('UVIndex').v()];nn=g.get('LayerElementNormal');ni=nn.get('NormalsIndex');n=nn.get('Normals').v().reshape(-1,3);n=n[ni.v()] if ni else n
    T=[];K=[]
    for p in P:
        for j in range(1,len(p)-1): t=(p[0],p[j],p[j+1]);T.append([a for a,_ in t]);K.append([k for _,k in t])
    K=np.array(K);return np.array(T),uv[K],n[K]
def sheet(path,out,tex,views=((0,0),(40,0),(90,0),(180,0)),**k):
    import fbx_model;m=fbx_model.model(path);V=m[4];T,U,N=tris(m[3],V,m[5]);lo,hi=V.min(0),V.max(0);k={'h':max(hi[2]-lo[2],(hi[0]-lo[0])*760/520)*1.08,'at':tuple((lo+hi)/2),**k};cv2.imwrite(out,np.hstack([pic(V,T,U,N,tex,a,el=e,**k) for a,e in views]))
if __name__=='__main__':
    import sys;t=cv2.imread(sys.argv[2]);assert t is not None,'could not read the texture (try a PNG)';sheet(sys.argv[1],sys.argv[3],t);print('saved',sys.argv[3])
