"""Paints animals, people and objects from soft blobs, with shading, an ink outline and a mottled coat. For original posters, charts and signs on props, with no drawing by hand. Needs numpy and OpenCV.
  from paint import paint, dot
  img = np.zeros((900, 1200, 3)); img[:] = (200, 220, 230)              # a float BGR picture
  body = [('l', [(-.4, 0, .08), (.1, 0, .16), (.4, 0, .06)], .05), ('e', (.5, -.05), .12, .09, 0, .05)]
  paint(img, (600, 450), 300, [(body, (70, 110, 160), 1, (180, 200, 220))]); dot(img, (600, 450), 300, (.54, -.08), .018)
A part is a line of (x, y, radius) points, ('l', points, blend), or an oval, ('e', centre, x radius, y radius, degrees, blend). Blend is how softly it joins the part before it.
Layers go back to front, so give the far legs and arms their own darker layer. 1 unit = size pixels, y down."""
import numpy as np, cv2
def smin(a,b,k): h=np.clip(.5+.5*(b-a)/k,0,1);return b*(1-h)+a*h-k*h*(1-h)
def seg(P,a,b,ra,rb):
    a=np.array(a,float);b=np.array(b,float);d=b-a;h=np.clip(((P-a)@d)/(d@d+1e-9),0,1);return np.linalg.norm(P-a-h[...,None]*d,axis=-1)-(ra+(rb-ra)*h)
def ell(P,c,rx,ry,deg=0):
    q=P-np.array(c,float);a=np.radians(deg);q=np.stack([q[...,0]*np.cos(a)+q[...,1]*np.sin(a),-q[...,0]*np.sin(a)+q[...,1]*np.cos(a)],-1);r=np.array([rx,ry],float);l=np.linalg.norm(q/r,axis=-1);g=np.linalg.norm(q/r**2,axis=-1);return l*(l-1)/np.maximum(g,1e-6)
def shape(P,parts):
    d=None
    for p in parts:
        k=p[-1]
        if p[0]=='e': q=ell(P,p[1],p[2],p[3],p[4])
        else:                                   # a limb or a body: points (x, y, radius)
            pts=p[1];q=None
            for a,b in zip(pts[:-1],pts[1:]): s=seg(P,a[:2],b[:2],a[2],b[2]);q=s if q is None else np.minimum(q,s)
        d=q if d is None else smin(d,q,k)
    return d
def paint(img,at,size,layers,flip=False,round_=.10):
    """layers: (parts, colour BGR, mottling, belly colour or None). Local units: 1 = size pixels, y down, origin at `at`"""
    H,W=img.shape[:2];x0,y0=at;m=int(size*1.35);X0,X1=max(0,x0-m),min(W,x0+m);Y0,Y1=max(0,y0-m),min(H,y0+m);yy,xx=np.mgrid[Y0:Y1,X0:X1].astype(float);P=np.stack([(xx-x0)/size*(-1 if flip else 1),(yy-y0)/size],-1);reg=img[Y0:Y1,X0:X1]
    rng=np.random.default_rng(3);nz=cv2.GaussianBlur(rng.normal(0,1,P.shape[:2]),(0,0),size*.012);nz/=nz.std();n2=cv2.GaussianBlur(rng.normal(0,1,P.shape[:2]),(0,0),1.6);n2/=n2.std()
    for parts,col,mot,belly in layers:
        d=shape(P,parts);a=np.clip(.5-d*size,0,1);ink=np.clip(.5-(d*size-2.2),0,1);h=np.sqrt(np.clip(1-(1-np.clip(-d/round_,0,1))**2,0,1))*round_
        gy,gx=np.gradient(cv2.GaussianBlur(h,(0,0),1.5)*size);n=np.stack([-gx,-gy,np.ones_like(gx)],-1);n/=np.linalg.norm(n,axis=-1)[...,None];L=np.array([-.40*(-1 if flip else 1)*(-1 if flip else 1),-.65,.65]);L/=np.linalg.norm(L);sh=np.clip(n@L,0,1)
        c=np.ones(P.shape)[...,:1]*np.array(col,float)
        if belly is not None: w=np.clip(gy*.9-.05,0,1)[...,None];c=c*(1-w)+np.array(belly,float)*w
        c=c*(1+mot*.10*np.clip(nz,-2,2)[...,None]+mot*.05*n2[...,None])*(.42+.78*sh)[...,None]
        reg[:]=reg*(1-ink[...,None]*.85)+np.array([28,34,40])*ink[...,None]*.85;reg[:]=reg*(1-a[...,None])+np.clip(c,0,255)*a[...,None]
def dot(img,at,size,p,r,flip=False,col=(20,24,30)):
    c=(int(at[0]+p[0]*size*(-1 if flip else 1)),int(at[1]+p[1]*size));cv2.circle(img,c,int(r*size)+2,(200,215,222),-1,16);cv2.circle(img,c,int(r*size),col,-1,16)
