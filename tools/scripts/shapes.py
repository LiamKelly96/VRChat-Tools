"""Models props out of simple shapes in Python, ready for a builder to load. No Blender needed. Needs numpy and OpenCV.
  from shapes import *
  palette(1024, dict(wood=(122,70,40), metal=(150,154,160)))     one shared picture; every colour gets its own square
  m = M(); box(m, middle, half sizes, 'wood'); cyl(m, from, to, radius, 'metal')
  save('../unity/my', dict(Table=m))                              writes my_props.json and my_atlas.png
Unity axes: x = avatar's right, y up, z forwards. Faces always point outwards. room_set.py is a full example."""
import numpy as np,json,cv2,os,sys
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
def norms(V,T):
    n=np.zeros_like(V);f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]])
    for i in range(3): np.add.at(n,T[:,i],f)
    return n/np.maximum(np.linalg.norm(n,axis=1),1e-12)[:,None]
_pal={};atlas=None
def palette(size,colours):                                       # colours fill rows of 64-pixel squares from the bottom up; the rest of the picture is yours, through the array it gives back
    global atlas
    atlas=np.zeros((size,size,3),'u1');per=size//64;_pal.clear()
    for i,(k,c) in enumerate(colours.items()):
        x,y=i%per*64,size-64*(i//per+1);atlas[y:y+64,x:x+64]=c[::-1];_pal[k]=((x+32)/size,1-(y+32)/size)
    return atlas
def cell(k): return _pal[k]
def picture(m,V,x0,y0,x1,y1,n):                                   # a flat picture: V is bottom left, bottom right, top right, top left as you look at it; then its place on the atlas in pixels; n is the way it faces
    S=len(atlas);a,b,c,d=(x0+1)/S,1-(y1-1)/S,(x1-1)/S,1-(y0+1)/S;m.add(V,[(0,1,2),(0,2,3)],None,np.tile(np.array(n,float),(4,1)),np.array([(a,b),(c,b),(c,d),(a,d)]))
class M:
    def __init__(s): s.v=[];s.n=[];s.u=[];s.t=[];s.k=0;s.tag=[]
    def add(s,V,T,col,N=None,uv=None,out=None,tag=0):
        V=np.asarray(V,float);T=np.asarray(T,int).reshape(-1,3).copy()
        if N is None: N=norms(V,T)
        N=np.asarray(N,float);f=np.cross(V[T[:,1]]-V[T[:,0]],V[T[:,2]]-V[T[:,0]]);bad=(f*(N[T].sum(1))).sum(1)<0;T[bad]=T[bad][:,[0,2,1]]   # Unity: clockwise from outside = this order with a left-handed cross product
        ok=np.linalg.norm(f,axis=1)>1e-12;T=T[ok];s.v.append(V);s.n.append(N);s.u.append(np.tile(cell(col),(len(V),1)) if uv is None else np.asarray(uv,float));s.t.append(T+s.k);s.k+=len(V);s.tag.append(np.full(len(V),tag));return s
    def get(s): return np.vstack(s.v),np.vstack(s.n),np.vstack(s.u),np.vstack(s.t)
def rot(ax,deg):
    ax=np.array(ax,float);ax/=np.linalg.norm(ax);a=np.radians(deg);K=np.array([[0,-ax[2],ax[1]],[ax[2],0,-ax[0]],[-ax[1],ax[0],0]]);return np.eye(3)+np.sin(a)*K+(1-np.cos(a))*K@K
def frame(d):
    d=np.array(d,float);d/=np.linalg.norm(d);u=np.array([0,1.,0]) if abs(d[1])<.9 else np.array([1.,0,0]);x=np.cross(u,d);x/=np.linalg.norm(x);return x,np.cross(d,x),d
def turn(m,c,d,prof,col,seg=20,sq=(1,1),tag=0):                # lathe along d: (distance, radius), hard edge wherever a point is given twice
    x,y,z=frame(d);c=np.array(c,float);a=np.linspace(0,2*np.pi,seg+1);prof=np.array(prof,float);runs=[];st=0
    for i in range(1,len(prof)):
        if np.allclose(prof[i],prof[i-1]): runs.append(prof[st:i]);st=i
    runs.append(prof[st:])
    for p in runs:
        if len(p)<2: continue
        tn=np.gradient(p,axis=0);tn/=np.maximum(np.linalg.norm(tn,axis=1),1e-9)[:,None];V=[];N=[]
        for (h,r),(th,tr) in zip(p,tn): ring=np.cos(a)[:,None]*x*sq[0]+np.sin(a)[:,None]*y*sq[1];V.append(c+ring*r+z*h);N.append(ring*th-z*tr)
        V=np.vstack(V);N=np.vstack(N);N/=np.maximum(np.linalg.norm(N,axis=1),1e-9)[:,None];q=seg+1;T=[]
        for j in range(len(p)-1):
            for i in range(seg): A=j*q+i;T+=[(A,A+1,A+q),(A+1,A+q+1,A+q)]
        m.add(V,T,col,N,tag=tag)
def cyl(m,a,b,r,col,r2=None,seg=16,bev=.15,tag=0):
    a=np.array(a,float);b=np.array(b,float);L=np.linalg.norm(b-a);r2=r if r2 is None else r2;e=min(r,r2)*bev;turn(m,a,b-a,[(0,0),(0,r-e),(0,r-e),(e,r),(e,r),(L-e,r2),(L-e,r2),(L,r2-e),(L,r2-e),(L,0)],col,seg,tag=tag)
def box(m,c,h,col,R=np.eye(3),bev=.006,tag=0):                   # box with rounded-looking cut edges
    h=np.array(h,float);bev=min(bev,h.min()*.6);c=np.array(c,float)
    for ax in range(3):
        for sg in(-1,1):
            o=[i for i in range(3) if i!=ax];V=[]
            for a,b in((-1,-1),(1,-1),(1,1),(-1,1)): p=np.zeros(3);p[ax]=sg*h[ax];p[o[0]]=a*(h[o[0]]-bev);p[o[1]]=b*(h[o[1]]-bev);V.append(p)
            n=np.zeros(3);n[ax]=sg;m.add(np.array(V)@R.T+c,[(0,1,2),(0,2,3)],col,np.tile(n@R.T,(4,1)),tag=tag)
    for ax in range(3):
        o=[i for i in range(3) if i!=ax]
        for a in(-1,1):
            for b in(-1,1):
                V=[]
                for e,(x,y) in((-1,(0,1)),(1,(0,1)),(1,(1,0)),(-1,(1,0))): p=np.zeros(3);p[ax]=e*(h[ax]-bev);p[o[0]]=a*(h[o[0]]-bev*x);p[o[1]]=b*(h[o[1]]-bev*y);V.append(p)
                n=np.zeros(3);n[o[0]]=a;n[o[1]]=b;n/=2**.5;m.add(np.array(V)@R.T+c,[(0,1,2),(0,2,3)],col,np.tile(n@R.T,(4,1)),tag=tag)
    for a in(-1,1):
        for b in(-1,1):
            for e in(-1,1): q=np.array([a,b,e]);V=[q*(h-bev*(1-np.eye(3)[i])) for i in range(3)];m.add(np.array(V)@R.T+c,[(0,1,2)],col,np.tile((q/3**.5)@R.T,(3,1)),tag=tag)
def torus(m,c,ax,R,r,col,a0=0,a1=360,seg=36,ring=10,sq=1,tag=0):
    x,y,z=frame(ax);A=np.radians(np.linspace(a0,a1,seg+1));B=np.linspace(0,2*np.pi,ring+1);V=[];N=[]
    for a in A:
        d=np.cos(a)*x+np.sin(a)*y
        for b in B: n=np.cos(b)*d+np.sin(b)*z;V.append(np.array(c)+d*R+(np.cos(b)*d+np.sin(b)*z*sq)*r);N.append(n)
    q=ring+1;T=[]
    for i in range(seg):
        for j in range(ring): k=i*q+j;T+=[(k,k+1,k+q),(k+1,k+q+1,k+q)]
    m.add(V,T,col,N,tag=tag)
# ---- things that bend with a body: tubes along the bones. Every ring says which bones move it, so sleeves and legs bend at the joints. Call skins() after save()
class Skin:                                                      # s=Skin(['Hips','LeftUpperArm',...]); s.ring([(centre, axis across, axis up, radius across, radius up, {bone: weight}), ...],'colour'); s.solid(lambda m: box(m,...),'Chest')
    def __init__(s,names): s.names=names;s.m=M();s.w=[]
    def ring(s,rows,col,seg=14,cap=(True,True)):                                            # rows: centre, axis across, axis up, radius across, radius up, {bone: weight}
        n=len(rows);V=[];N=[];T=[];W=[]
        for c_,a,u,ra,ru,w in rows:
            for j in range(seg+1): q=2*np.pi*j/seg;V.append(np.array(c_)+np.array(a)*np.cos(q)*ra+np.array(u)*np.sin(q)*ru);W.append(w)
        for i in range(n-1):
            for j in range(seg): k=i*(seg+1)+j;T+=[(k,k+1,k+seg+1),(k+1,k+seg+2,k+seg+1)]
        V=np.array(V);C=np.repeat(np.array([r[0] for r in rows],float),seg+1,0);N=norms(V,np.array(T))
        for i in range(n): N[i*(seg+1)]=N[i*(seg+1)+seg]=N[i*(seg+1)]+N[i*(seg+1)+seg]
        N*=np.where((N*(V-C)).sum(1)<0,-1,1)[:,None];s.m.add(V,T,col,N);s.w+=W
        for e,on in((0,cap[0]),(n-1,cap[1])):
            if on: k=e*(seg+1);d=np.array(rows[e][0],float)-np.array(rows[1 if e==0 else n-2][0],float);d/=np.linalg.norm(d)+1e-9;s.m.add(np.vstack([V[k:k+seg+1],[rows[e][0]]]),[(j,j+1,seg+1) for j in range(seg)],col,np.tile(d,(seg+2,1)));s.w+=[rows[e][5]]*(seg+2)
    def solid(s,f,bone): k=s.m.k;f(s.m);s.w+=[{bone:1}]*(s.m.k-k)
def skins(path,worn):                                              # adds {name: Skin} to the file save() wrote, with four bones a point
    o=json.load(open(path+'_props.json'));f=lambda x,n=5:np.round(x,n).ravel().tolist()
    for nm,S in worn.items():
        V,N,U,I=S.m.get();N=N/np.maximum(np.linalg.norm(N,axis=1),1e-9)[:,None];assert len(S.w)==len(V);bi=np.zeros((len(V),4),int);bw=np.zeros((len(V),4))
        for i,w in enumerate(S.w):
            q=sorted(((v,S.names.index(k)) for k,v in w.items() if v>1e-3),reverse=True)[:4];t=sum(v for v,_ in q)
            for j,(v,k) in enumerate(q): bi[i,j]=k;bw[i,j]=v/t
        o['parts'].append(dict(name=nm,v=f(V),n=f(N,3),u=f(U),d=[],w=f(bw,3),b=bi.ravel().tolist(),t=I.ravel().tolist(),shapes=S.names));print(nm,len(I),'triangles',len(S.names),'bones')
    json.dump(o,open(path+'_props.json','w'),separators=(',',':'))
def items(parts,at={}):                                           # for render.view: the parts in their real colours, moved to where "at" says
    S=len(atlas);o=[]
    for nm,m in parts.items(): V,N,U,I=m.get();o.append((V+np.array(at.get(nm,(0,0,0)),float),I,atlas[np.clip(((1-U[:,1])*S).astype(int),0,S-1),np.clip((U[:,0]*S).astype(int),0,S-1)].astype(float),N))
    return o
def save(path,parts):
    o=[];f=lambda x,n=5:np.round(x,n).ravel().tolist()
    for nm,m in parts.items():
        V,N,U,I=m.get();N=N/np.maximum(np.linalg.norm(N,axis=1),1e-9)[:,None];g=np.cross(V[I[:,1]]-V[I[:,0]],V[I[:,2]]-V[I[:,0]]);print(nm,len(I),'triangles,',int(((g*N[I].sum(1)).sum(1)<0).sum()),'facing in, from',V.min(0).round(2),'to',V.max(0).round(2))
        o.append(dict(name=nm,v=f(V),n=f(N,3),u=f(U),d=[],w=[],b=[],t=I.ravel().astype(int).tolist(),shapes=[]))
    json.dump(dict(parts=o),open(path+'_props.json','w'),separators=(',',':'));cv2.imwrite(path+'_atlas.png',atlas)
