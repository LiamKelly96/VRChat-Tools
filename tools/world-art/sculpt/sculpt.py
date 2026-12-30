"""Sculpts one continuous skin over simple volumes, then unwraps, paints and rigs it.
Volumes melt together into a single surface (marching cubes), which is thinned, unwrapped into charts and baked: colour, bumps, shine and glow."""
import numpy as np, ctypes, os, struct
from skimage import measure
from PIL import Image
_d=os.path.dirname(os.path.abspath(__file__)); _so=os.path.join(_d,'core.so')
if not os.path.exists(_so): import subprocess; subprocess.check_call(['g++','-O3','-march=native','-ffast-math','-fopenmp','-shared','-fPIC','-w',os.path.join(_d,'core.cpp'),'-o',_so])
L=ctypes.CDLL(_so)
def P(a): return a.ctypes.data_as(ctypes.c_void_p)
def hx(h):
    h=h.lstrip('#'); return np.array([int(h[i:i+2],16)/255 for i in (0,2,4)])
def rot(x=0,y=0,z=0):
    x,y,z=np.radians([x,y,z]); cx,sx,cy,sy,cz,sz=np.cos(x),np.sin(x),np.cos(y),np.sin(y),np.cos(z),np.sin(z)
    X=np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]]); Y=np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]]); Z=np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]]); return Y@X@Z
# ---- smooth 3D noise
_r=np.random.RandomState(5).rand(32,32,32).astype(np.float32)
def noise(p,f):
    q=p*f+100; i=np.floor(q).astype(int); t=q-i; t=t*t*(3-2*t); o=0
    for a in (0,1):
        for b in (0,1):
            for c in (0,1):
                o=o+_r[(i[:,0]+a)&31,(i[:,1]+b)&31,(i[:,2]+c)&31]*(t[:,0] if a else 1-t[:,0])*(t[:,1] if b else 1-t[:,1])*(t[:,2] if c else 1-t[:,2])
    return o*2-1
def fbm(p,f): return noise(p,f)*.55+noise(p,f*2.1)*.3+noise(p,f*4.3)*.15
# material: bump size, bump kind, shine
MATS={'fur':.16,'skin':.5,'cloth':.12,'wool':.08,'metal':.78,'leather':.38,'wood':.25,'scale':.55,'feather':.2,'glass':.9,'glow':.4,'paper':.1,'candy':.75,'shell':.55,'fin':.45,'eye':.95,'stone':.15,'chrome':.92}
class S:
    auto=True
    def __init__(s,name): s.n=name; s.v=[]; s.paint=[]; s.bones=[('Root',-1,(0,0,0),(0,0,0))]; s.eyes=[]; s.shapes={}; s.after=[]; s.parts=[]
    def bone(s,name,parent,at,bind=(0,0,0)): s.bones.append((name,[b[0] for b in s.bones].index(parent),at,bind)); return s
    def _add(s,kind,d,col,mat,bone,k,cut=False,part=None,**e):
        # thin hard things (glasses, buckles, claws, whiskers, horns) are made as clean separate pieces, not melted into the skin where they would come out ragged
        if part is None and not cut and mat in('metal','shell','glass','glow'): part=(kind=='tor' and d[2]<.0145) or (kind=='ell' and d[1].max()<.05) or (kind=='box' and d[1].max()<.06)
        if part and not cut: s.parts.append((kind,d,hx(col) if isinstance(col,str) else col,mat,bone,e.get('lift',True))); return
        e.pop('lift',None); s.v.append(dict(kind=kind,d=d,col=hx(col) if isinstance(col,str) else col,mat=mat,bone=bone,k=k,cut=cut,**e))
    def ball(s,c,r,col,mat='fur',bone='Root',k=.03,turn=(0,0,0),**e):
        r=np.array(r if hasattr(r,'__len__') else (r,r,r),float); s._add('ell',(np.array(c,float),r,rot(*turn)),col,mat,bone,k,**e)
    def tube(s,pts,rad,col,mat='fur',bone='Root',k=.03,flat=1,**e):
        """a chain of round cones. flat <1 squashes along local z"""
        part=e.pop('part',None)
        if part or (part is None and mat in('metal','shell','glass') and max(rad)<.043 and s.auto): s.parts.append(('tube',(np.array(pts,float),np.array(rad,float)),hx(col[0] if isinstance(col,(list,tuple)) else col),mat,bone,False)); return
        for i in range(len(pts)-1):
            cc=col[i] if isinstance(col,(list,tuple)) else col; bb=bone[i] if isinstance(bone,(list,tuple)) else bone
            s._add('cone',(np.array(pts[i],float),np.array(pts[i+1],float),rad[i],rad[i+1]),cc,mat,bb,k if i==0 else max(k,min(rad[i],.03)),**e)
    def box(s,c,h,col,mat='cloth',bone='Root',k=.008,turn=(0,0,0),r=.01,**e): s._add('box',(np.array(c,float),np.array(h,float),rot(*turn),r),col,mat,bone,k,**e)
    def ring(s,c,R,r,col,mat='cloth',bone='Root',k=.008,turn=(0,0,0),sq=(1,1,1),**e): s._add('tor',(np.array(c,float),R,r,rot(*turn),np.array(sq,float)),col,mat,bone,k,**e)
    def fan(s,pts,t,col,mat='fin',bone='Root',k=.012,**e):
        """a thin sheet through a flat outline (list of points in order)"""
        o=np.array(pts,float)
        for _ in range(2): n=np.roll(o,-1,0); o=np.stack([o*.75+n*.25,o*.25+n*.75],1).reshape(-1,3) # rounds the corners
        s._add('fan',(o,t),col,mat,bone,k,**e)
    def mark(s,kind,c,r,col,soft=.004,turn=(0,0,0),only=None,mat=None,fn=None):
        """paint only: colours the skin inside this shape"""
        s.paint.append(dict(kind=kind,c=np.array(c,float),r=np.array(r if hasattr(r,'__len__') else (r,r,r),float),m=rot(*turn),col=hx(col) if isinstance(col,str) else col,soft=soft,only=only,mat=mat,fn=fn))
    def eye(s,c,r,look=(0,0,1),bone='Head',iris=None,white=None,shut='#2A2230'): s.eyes.append((np.array(c,float),r,np.array(look,float)/np.linalg.norm(look),bone,iris,white,shut))
    def names(s): return [b[0] for b in s.bones]
    # ---- distance
    def dist(s,v,p):
        k,d=v['kind'],v['d']
        if k=='ell':
            q=(p-d[0])@d[2]; a=np.linalg.norm(q/d[1],axis=1); b=np.linalg.norm(q/d[1]**2,axis=1); return np.where(a<1e-6,-d[1].min(),a*(a-1)/np.maximum(b,1e-9))
        if k=='cone':
            a,b,r1,r2=d; ba=b-a; l2=ba@ba; t=np.clip(((p-a)@ba)/max(l2,1e-12),0,1); return np.linalg.norm(p-a-t[:,None]*ba,axis=1)-(r1+(r2-r1)*t)
        if k=='box':
            q=np.abs((p-d[0])@d[2])-(d[1]-d[3]); return np.linalg.norm(np.maximum(q,0),axis=1)+np.minimum(q.max(1),0)-d[3]
        if k=='tor':
            q=((p-d[0])@d[3])/d[4]; return (np.hypot(np.hypot(q[:,0],q[:,2])-d[1],q[:,1])-d[2])*d[4].min()
        if k=='prof':
            X,H,W,Y=d; x=p[:,0]; xc=np.clip(x,X[0],X[-1]); h=np.interp(xc,X,H); w=np.interp(xc,X,W); y0=np.interp(xc,X,Y); q=np.sqrt(((p[:,1]-y0)/h)**2+(p[:,2]/w)**2); dd=(q-1)*np.minimum(h,w)*np.where(q>1,1+.6*(np.maximum(h,w)/np.minimum(h,w)-1)*np.abs(p[:,1]-y0)/(np.abs(p[:,1]-y0)+np.abs(p[:,2])+1e-6),1); return np.where(x==xc,dd,np.hypot(np.maximum(dd,0),x-xc))
        if k=='fn':
            f=d[0]; g=f(p); e=.004; n=np.sqrt(sum((f(p+np.eye(3)[i]*e)-g)**2 for i in range(3)))/e; return g/np.maximum(n,d[3])
        if k=='fan':
            o,t=d; c=o.mean(0); n=np.zeros(3)
            for i in range(len(o)): n+=np.cross(o[i]-c,o[(i+1)%len(o)]-c)
            n/=np.linalg.norm(n); u=o[0]-c; u-=n*(u@n); u/=np.linalg.norm(u); w=np.cross(n,u); f=np.stack([(o-c)@u,(o-c)@w],1); q=np.stack([(p-c)@u,(p-c)@w],1); hgt=np.zeros(len(p))
            best=np.full(len(p),1e9); ins=np.zeros(len(p),bool); wt=0; hh=0; oh=(o-c)@n
            for i in range(len(f)):
                a,b=f[i],f[(i+1)%len(f)]; e=b-a; tt=np.clip(((q-a)@e)/(e@e),0,1); dd=np.linalg.norm(q-a-tt[:,None]*e,axis=1); best=np.minimum(best,dd); cr=((a[1]>q[:,1])!=(b[1]>q[:,1]))&(q[:,0]<(b[0]-a[0])*(q[:,1]-a[1])/((b[1]-a[1]) if abs(b[1]-a[1])>1e-9 else 1e-9)+a[0]); ins^=cr
                di=1/((q-a)**2).sum(1).clip(1e-6); wt=wt+di; hh=hh+di*oh[i]
            flat=np.where(ins,-best,best); h=np.abs((p-c)@n-hh/wt); th=t*np.clip(.35+best*ins*6,0.35,1); return np.hypot(np.maximum(flat+t,0),np.maximum(h-th*.3,0))-th*.7
    def field(s,p):
        out=np.full(len(p),1e3)
        for v in s.v:
            d=s.dist(v,p); k=v['k']
            if v['cut']: h=np.clip(.5-.5*(out+d)/k,0,1); out=out*(1-h)-d*h+k*h*(1-h)
            else: h=np.clip(.5+.5*(d-out)/k,0,1); out=d*(1-h)+out*h-k*h*(1-h)
        return out
    def grad(s,p,e=.0015):
        g=np.stack([s.field(p+np.eye(3)[i]*e)-s.field(p-np.eye(3)[i]*e) for i in range(3)],1); return g/np.maximum(np.linalg.norm(g,axis=1,keepdims=True),1e-9)
    def look(s,p,sharp=.0025):
        """colour, material name index, and bone weights at skin points"""
        A=[v for v in s.v if not v['cut']]; D=np.stack([s.dist(v,p) for v in A],1); W=np.exp(-(D-D.min(1,keepdims=True))/sharp); W/=W.sum(1,keepdims=True)
        col=W@np.stack([v['col'] for v in A]); names=list(MATS); mi=np.array([names.index(v['mat']) for v in A]); mat=mi[D.argmin(1)]
        for q in s.paint:
            if q['only'] and True: ok=np.isin(mat,[names.index(o) for o in q['only']])
            else: ok=np.ones(len(p),bool)
            l=(p-q['c'])@q['m']
            if q['fn'] is not None: d=q['fn'](p,l)
            elif q['kind']=='ell': a=np.linalg.norm(l/q['r'],axis=1); d=(a-1)*q['r'].min()
            else: d=(np.abs(l)-q['r']).max(1)
            w=np.clip(.5-d/q['soft'],0,1)*ok; col=col*(1-w[:,None])+q['col']*w[:,None]
            if q['mat']: mat=np.where(w>.5,names.index(q['mat']),mat)
        return col,mat,D,A
    def weights(s,p,soft=.018):
        if getattr(s,'weightfn',None): return s.weightfn(p)
        A=[v for v in s.v if not v['cut']]; nb=len(s.bones); N=s.names(); D=np.stack([s.dist(v,p) for v in A],1); W=np.exp(-(D-D.min(1,keepdims=True)).clip(0,1)/soft); B=np.zeros((len(p),nb))
        for i,v in enumerate(A): B[:,N.index(v['bone'])]+=W[:,i]
        return B/B.sum(1,keepdims=True)
    def _hard(s,p):
        r=np.zeros(len(p),bool)
        for v in s.v:
            if v['mat'] in('metal','glass','candy') and not v['cut']: r|=s.dist(v,p)<.017
        return r
    # ---- make
    def build(s,out,pitch=.012,tris=4500,tex=512,ao=.05,detail=1.0):
        tiny=[v for v in s.v if v['kind']=='ell' and not v['cut'] and v['d'][1].max()<.036 and v['mat'] in('metal','candy','glass')]
        for v in tiny: v['d'][1][:]=np.maximum(v['d'][1]*1.3,(.0,.0,v['d'][1].max()*.62))
        for v in tiny: # buttons and studs sit on the surface, never under it
            keep=s.v; s.v=[q for q in keep if q is not v and not any(q is z for z in tiny)]; c=v['d'][0][None]; d=s.field(c)[0]; g=s.grad(c)[0]; s.v=keep
            if d<-.15*v['d'][1].min(): v['d'][0][:]=v['d'][0]+g*(-d)
        lo=np.full(3,1e9); hi=-lo
        for v in s.v:
            d=v['d']; k=v['kind']
            if k=='ell': e=np.sqrt(((d[2]*d[1])**2).sum(1)); a,b=d[0]-e,d[0]+e
            elif k=='cone': r=max(d[2],d[3]); a,b=np.minimum(d[0],d[1])-r,np.maximum(d[0],d[1])+r
            elif k=='box': r=np.abs(d[2])@d[1]; a,b=d[0]-r,d[0]+r
            elif k=='fn': a,b=np.array(d[1],float),np.array(d[2],float)
            elif k=='prof': a,b=np.array([d[0][0],(d[3]-d[1]).min(),-d[2].max()]),np.array([d[0][-1],(d[3]+d[1]).max(),d[2].max()])
            elif k=='tor': r=(d[1]+d[2])*d[4].max(); a,b=d[0]-r,d[0]+r
            else: a,b=d[0].min(0)-d[1],d[0].max(0)+d[1]
            lo=np.minimum(lo,a); hi=np.maximum(hi,b)
        lo-=pitch*2.5; hi+=pitch*2.5; n=np.ceil((hi-lo)/pitch).astype(int)+1; ax=[lo[i]+np.arange(n[i])*pitch for i in range(3)]; g=np.stack(np.meshgrid(*ax,indexing='ij'),-1).reshape(-1,3)
        f=np.concatenate([s.field(g[i:i+200000]) for i in range(0,len(g),200000)]).reshape(n); V,F,_,_=measure.marching_cubes(f,0,spacing=(pitch,)*3); V=V+lo; F=F[:,::-1].astype(np.int32)
        # drop crumbs
        from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
        E=np.concatenate([F[:,[0,1]],F[:,[1,2]]]); _,lab=connected_components(coo_matrix((np.ones(len(E)),(E[:,0],E[:,1])),shape=(len(V),)*2),directed=False); cnt=np.bincount(lab); F=F[cnt[lab[F[:,0]]]>45]
        for _ in range(3): V=V-s.grad(V)*np.clip(s.field(V),-pitch,pitch)[:,None]*.9
        # keep the outward side outward
        nn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); G=s.grad(V[F].mean(1)); 
        if (nn*G).sum(1).mean()<0: F=F[:,::-1].copy()
        V=np.ascontiguousarray(V,np.float64); F=np.ascontiguousarray(F,np.int32); imp=np.ones(len(V))
        if s.after: 
            for fn in s.after: imp*=fn(V)
        q=s.grad(V); cv=np.zeros(len(V)); nn=np.bincount(F.ravel(),minlength=len(V)).clip(1); 
        for a,b in((0,1),(1,2),(2,0)): np.add.at(cv,F[:,a],1-(q[F[:,a]]*q[F[:,b]]).sum(1))
        imp*=1+np.clip(cv/nn*30,0,9)
        for v in tiny: imp*=np.where(s.dist(v,V)<.004,14,1)
        if getattr(s,'face',None) is not None: imp*=1+2.5*np.exp(-(np.linalg.norm(V-s.face,axis=1)/.14)**2)
        k=L.simplify(P(V),len(V),P(F),len(F),tris,P(imp)); F=F[:k]; used=np.unique(F); mp=np.zeros(len(V),int); mp[used]=np.arange(len(used)); V=V[used]; F=mp[F]
        V=V-s.grad(V)*np.clip(s.field(V),-pitch*.5,pitch*.5)[:,None]*.8; N=s.grad(V); s.V,s.F,s.N=V,F,N
        s._unwrap(tex); s._bake(tex,ao,detail); s._eyes(); s._save(out); return s
    def _unwrap(s,tex):
        V,F=s.V,s.F; fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); area=np.linalg.norm(fn,axis=1)/2; fn/=np.maximum(np.linalg.norm(fn,axis=1,keepdims=True),1e-12); edge={}
        for i,t in enumerate(F):
            for a,b in ((t[0],t[1]),(t[1],t[2]),(t[2],t[0])): edge.setdefault((min(a,b),max(a,b)),[]).append(i)
        nb=[[] for _ in F]
        for l in edge.values():
            for i in l:
                for j in l:
                    if i!=j: nb[i].append(j)
        dirs=np.array([(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)],float); lab=(fn@dirs.T*np.array([1,1,.92,.92,1.12,1.05])).argmax(1)
        for _ in range(6): # tidy the borders
            for i in range(len(F)):
                l=[lab[j] for j in nb[i]]
                for c in set(l):
                    if l.count(c)>=2 and lab[i]!=c and fn[i]@dirs[c]>.2: lab[i]=c
        chart=np.full(len(F),-1); charts=[]
        for i in range(len(F)):
            if chart[i]>=0: continue
            st=[i]; chart[i]=len(charts); me=[]
            while st:
                a=st.pop(); me.append(a)
                for b in nb[a]:
                    if chart[b]<0 and lab[b]==lab[i]: chart[b]=chart[i]; st.append(b)
            charts.append(me)
        tot=area.sum(); order=sorted(range(len(charts)),key=lambda c: area[charts[c]].sum())
        for c in order:
            me=charts[c]
            if not me or area[me].sum()>tot*.004: continue
            m=(fn[me]*area[me][:,None]).sum(0); m/=max(np.linalg.norm(m),1e-9); best=None; sc=.05
            for o in {chart[j] for i in me for j in nb[i]}-{c}:
                d=dirs[lab[charts[o][0]]]; q=(fn[me]@d).min()
                if q>sc: sc,best=q,o
            if best is not None:
                for i in me: chart[i]=best; lab[i]=lab[charts[best][0]]
                charts[best]+=me; charts[c]=[]
        charts=[c for c in charts if c]
        # nothing in a piece may lie on top of something else in it, or they'd share paint (glasses over a face, wings over a sleeve)
        ctr=V[F].mean(1); todo=charts; charts=[]
        for turn_ in range(5):
            again=[]
            for me in todo:
                d=dirs[lab[me[0]]]; m=(fn[me]*area[me][:,None]).sum(0); m/=max(np.linalg.norm(m),1e-9); m=m*.5+d*.5; m/=np.linalg.norm(m); up=np.array([0,1,0.]) if abs(m[1])<.8 else np.array([0,0,1.]); u=np.cross(up,m); u/=np.linalg.norm(u); w=np.cross(m,u); G=512
                q=np.stack([V@u,V@w],1); lo_=q[F[me]].reshape(-1,2).min(0); sc_=.98/max(np.ptp(q[F[me]].reshape(-1,2),axis=0).max(),1e-6); q=np.ascontiguousarray((q-lo_)*sc_+.01,np.float32); dep=ctr[me]@m; o=np.argsort(dep); f_=np.ascontiguousarray(F[np.array(me)[o]],np.int32); id=np.zeros((G,G),np.int32); bc=np.zeros((G,G,2),np.float32); L.rast(P(q),P(f_),len(f_),G,G,P(id),P(bc))
                bad=np.zeros(len(me),bool)
                for wt in((1/3,1/3,1/3),(.6,.2,.2),(.2,.6,.2),(.2,.2,.6)):
                    c_=(q[F[me]]*np.array(wt)[None,:,None]).sum(1); k=(c_*G).astype(int).clip(0,G-1); top=id[k[:,1],k[:,0]]-1; hit=top>=0; td=np.where(hit,dep[o][top],-9); bad|=hit&(td>dep+.010)
                if not bad.any(): charts.append(me); continue
                mb=np.array(me)[bad]; mg=np.array(me)[~bad]
                for grp in (mg,mb):
                    left=set(grp.tolist())
                    while left:
                        st=[left.pop()]; comp=[]
                        while st:
                            a_=st.pop(); comp.append(a_)
                            for b_ in nb[a_]:
                                if b_ in left: left.discard(b_); st.append(b_)
                        again.append(comp)
            todo=again
            if not todo: break
        charts+=todo
        nv,nu,nf,src=[],[],np.zeros_like(F),[]; rects=[]; axs=[]
        for ci,me in enumerate(charts):
            d=dirs[lab[me[0]]]; m=(fn[me]*area[me][:,None]).sum(0); m/=max(np.linalg.norm(m),1e-9); m=m*.5+d*.5; m/=np.linalg.norm(m); up=np.array([0,1,0.]) if abs(m[1])<.8 else np.array([0,0,1.]); u=np.cross(up,m); u/=np.linalg.norm(u); w=np.cross(m,u); vs=np.unique(F[me]); q=np.stack([V[vs]@u,V[vs]@w],1); axs.append((len(vs),u,w)); q-=q.min(0); base=len(src); mm={v:base+i for i,v in enumerate(vs)}; src+=list(vs); nu.append(q)
            for f in me: nf[f]=[mm[v] for v in F[f]]
            if getattr(s,'face',None) is not None and lab[me[0]]==4 and np.linalg.norm(V[vs].mean(0)-s.face)<.16: q*=1.5
            nu[-1]=q; rects.append((ci,q.max(0)))
        pad=3.0/tex; lo_,hi_=.05,30.
        def pack(sc):
            x=y=pad; row=0; pos={}
            for ci,(w,h) in sorted(rects,key=lambda r:-r[1][1]):
                w,h=w*sc+pad*2,h*sc+pad*2
                if w>1-pad*2: return None
                if x+w>1-pad: x=pad; y+=row; row=0
                pos[ci]=(x+pad,y+pad); x+=w; row=max(row,h)
            return pos if y+row<1-pad else None
        for _ in range(40):
            mid=(lo_+hi_)/2
            if pack(mid): lo_=mid
            else: hi_=mid
        pos=pack(lo_); s.scale=lo_; UV=np.concatenate([q*lo_+np.array(pos[ci]) for ci,q in enumerate(nu)]); src=np.array(src); s.V=V[src]; s.N=s.N[src]; s.F=nf.astype(np.int32); s.UV=UV; s.TU=np.concatenate([np.tile(u,(k,1)) for k,u,w in axs]); s.TW=np.concatenate([np.tile(w,(k,1)) for k,u,w in axs])
    def _bake(s,tex,ao,detail):
        """Painted at twice the size and shrunk, so every edge is clean. Shape comes from the full sculpt, not the thinned mesh."""
        from scipy.ndimage import distance_transform_edt as edt
        T=tex*2; id=np.zeros((T,T),np.int32); bc=np.zeros((T,T,2),np.float32); uv=np.ascontiguousarray(s.UV,np.float32); L.rast(P(uv),P(s.F),len(s.F),T,T,P(id),P(bc)); on=id>0; F_=s.F[id[on]-1]; b_=bc[on]; N=list(MATS); px=1/(tex*s.scale); out=[]
        for i0 in range(0,len(F_),150000):
            t=F_[i0:i0+150000]; b=b_[i0:i0+150000]; w=np.stack([1-b.sum(1),b[:,0],b[:,1]],1)[:,:,None]; p=(s.V[t]*w).sum(1); nm=(s.N[t]*w).sum(1); nm/=np.maximum(np.linalg.norm(nm,axis=1,keepdims=True),1e-9); p0=p; p=p+nm*.014; go=np.zeros(len(p))
            for _ in range(7): st=np.clip(s.field(p),-.004,.012); st=np.minimum(st,.026-go); p=p-nm*st[:,None]; go+=st
            miss=np.abs(s.field(p))>.003; p[miss]=(p0-nm*np.clip(s.field(p0),-.01,.01)[:,None])[miss]; out.append(s._paint(p,nm,s.TU[t[:,0]],s.TW[t[:,0]],N,ao,detail,px))
        c,tn,sh,gl=[np.concatenate(q) for q in zip(*out)]; _,ix=edt(~on,return_indices=True)
        def sheet(v): A=np.zeros((T,T)+v.shape[1:],np.float32); A[on]=v; A=A[ix[0],ix[1]]; return A.reshape(tex,2,tex,2,-1).mean((1,3))
        C=sheet(c); X=sheet(np.concatenate([tn[:,:2]*.5+.5,sh[:,None],gl[:,None]],1)); s.C=C.clip(0,1); s.X=X.clip(0,1)
    def _paint(s,p,nm,tu,tw,N,ao,detail,px):
        gn=s.grad(p,.0022); fine=fbm(p*np.array([1,.2,1]),120); wob=np.stack([noise(p*np.array([1,.3,1]),130),noise(p+3,60)*.4,noise(p+7,130)],1); fur_edge=.0026
        _,m0,_,_=s.look(p); furry=np.isin(m0,[N.index('fur'),N.index('feather'),N.index('wool')]); pp=p+wob*np.where(furry,fur_edge,0)[:,None]; col,mat,D,A=s.look(pp,.0009); M=lambda k: mat==N.index(k)
        ds=np.sort(D,1)[:,:2]; o=np.argsort(D,1)[:,:2]; cc=np.stack([v['col'] for v in A]); diff=np.abs(cc[o[:,0]]-cc[o[:,1]]).sum(1); line=np.clip(1-(ds[:,1]-ds[:,0])/.0045,0,1)*(diff>.22)
        occ=np.zeros(len(p))
        for st in (.7,1.6,3.2): d=ao*st; occ+=np.clip((d-s.field(p+gn*d))/d,0,1)/3
        occ=np.clip(occ*1.15-.04,0,1); up=gn[:,1]; c=col.clip(.012,1); big=fbm(p,6); mid=fbm(p,17); h=np.zeros(len(p)); sh=np.array(list(MATS.values()))[mat]
        def lum(m,v): 
            k=v[m][:,None]; c[m]=np.where(k>0,c[m]+(1-c[m])*k*.55*c[m]**.35,c[m]**(1-k*1.1)*(1+k*.5))
        a=np.ones(len(p),bool); lum(a,.10*up+.05*big); 
        f=M('fur')|M('feather'); st=fine*.5+fbm(p*np.array([1,.16,1])+5,55)*.5; lum(f,st*.17+mid*.05); h[f]=(st*.0011)[f]
        f=M('skin'); lum(f,mid*.06); f=M('wool'); wl=1-np.abs(noise(p,58)); lum(f,(wl-.72)*.35); h[f]=(wl*.004)[f]
        f=M('cloth'); an=np.arctan2(p[:,0],p[:,2]); fold=fbm(p*np.array([1.4,.45,1.4]),13); lum(f,fold*.10+noise(p,210)*.018); h[f]=(fold*.0016)[f]; gap=ds[:,1]-ds[:,0]; near_hard=s._hard(p); stc=f&(gap>.0085)&(gap<.0118)&(diff>.15)&~near_hard&(np.sin((an+p[:,1]*3)*62)>-.15); c[stc]=c[stc]+(1-c[stc])*.28; h[stc]+=.0008
        f=M('leather'); lum(f,mid*.14+fbm(p,45)*.06); h[f]=(fbm(p,70)*.0006)[f]; f=M('wood'); wd=np.sin(p[:,0]*150+p[:,2]*90+fbm(p*np.array([1,.25,1]),11)*6); lum(f,wd*.09+mid*.08); h[f]=(wd*.0005)[f]
        f=M('metal')|M('chrome'); lum(f,.18*up+mid*.07); f=M('shell')|M('stone'); lum(f,mid*.14+fbm(p,50)*.06); h[f]=(fbm(p,40)*.0008)[f]; f=M('candy'); lum(f,mid*.03); f=M('fin'); ry=np.sin(np.arctan2(p[:,1],np.abs(p[:,0]-.02)*np.sign(p[:,0]-.02))*44+mid*1.4); lum(f,ry*.10+mid*.05); h[f]=(ry*.0011)[f]
        sc=getattr(s,'scales',None)
        if sc: q,g=sc(p); f=M('scale'); lum(f,g*.75); h[f]=(q*.0016)[f]
        for fn in getattr(s,'detailers',[]): fn(p,gn,mat,N,c,h)
        soft=~M('glow'); k=(occ*.85+line*.42)*soft; c=c**(1+k[:,None]*1.0)*(1-k[:,None]*.30)
        # edges that stick out catch the light
        cv=np.clip((s.field(p-gn*.012)+.012)/.012,0,1); hard=M('leather')|M('wood')|M('metal')|M('shell')|M('candy')|M('cloth'); lum(hard,np.clip(cv-.25,0,.5)*.35)
        # small bumps, turned into slopes along the texture
        t=tu-nm*(tu*nm).sum(1,keepdims=True); t/=np.maximum(np.linalg.norm(t,axis=1,keepdims=True),1e-6); q=tw-nm*(tw*nm).sum(1,keepdims=True); q-=t*(q*t).sum(1,keepdims=True); q/=np.maximum(np.linalg.norm(q,axis=1,keepdims=True),1e-6)
        n2=gn.copy(); e=.0012; m=np.abs(h)>0
        if m.any():
            b1=fbm(p[m]*np.array([1,.2,1]),120); 
            for ax in(t,q): d=(fbm((p[m]+ax[m]*e)*np.array([1,.2,1]),120)-b1)/e; n2[m]-=ax[m]*(d*.00055*detail)[:,None]
            if sc is not None and (mat[m]==N.index('scale')).any():
                z=m&(mat==N.index('scale')); g0=sc(p[z])[0]
                for ax in(t,q): n2[z]-=ax[z]*((sc(p[z]+ax[z]*e)[0]-g0)/e*.0011).clip(-.6,.6)[:,None]
        n2/=np.linalg.norm(n2,axis=1,keepdims=True); tn=np.stack([(n2*t).sum(1),(n2*q).sum(1),(n2*nm).sum(1)],1); tn[tn[:,2]<.1]=(0,0,1)
        return c,tn,sh,M('glow').astype(float)
    def _eyes(s):
        """eyes are their own little domes with their own corner of the texture, so they can blink"""
        s.blink=np.zeros_like(s.V); s.W=s.weights(s.V)
        if not s.eyes: s._strip(); return
        tex=len(s.C); q=max(24,tex//9); N=s.names()
        for ei,(c,r,look,bone,iris,white,shut) in enumerate(s.eyes[:2]):
            pass
        c,r,look,bone,iris,white,shut=s.eyes[0]; y,x=np.mgrid[0:q,0:q]; X=(x+.5)/q*2-1; Y=(y+.5)/q*2-1; R=np.hypot(X,Y); img=np.tile(hx('#1E1A24'),(q,q,1)); 
        if white: img[:]=hx(white); m=np.hypot(X,Y*1.0)<.62; img[m]=hx(iris or '#1E1A24'); img[np.hypot(X,Y)<.4]=hx('#17131C')
        elif iris: g=np.clip((.55-Y)*.8,0,1)[...,None]; img=img*(1-g*.85)+hx(iris)*g*.85; img[np.hypot(X,Y)<.42]=hx('#17131C')
        img[np.hypot(X+.3,Y-.36)<.25]=1; img[np.hypot(X-.3,Y+.36)<.12]=.9
        # find room: grow the sheet by a strip at the top
        k=1-q/tex*1.0; s.UV*=k; new=np.zeros_like(s.C); newx=np.zeros_like(s.X); m=int(round(tex*k)); new[:m,:m]=np.asarray(Image.fromarray((s.C*255).astype(np.uint8)).resize((m,m),Image.LANCZOS))/255; newx[:m,:m]=np.stack([np.asarray(Image.fromarray((s.X[:,:,ch]*255).astype(np.uint8)).resize((m,m),Image.LANCZOS)) for ch in range(4)],-1)/255; new[m:]=new[m-1:m]; newx[m:]=[.5,.5,.4,0]; new[-q:,:q]=img; newx[-q:,:q]=[.5,.5,.95,0]; lid=hx(shut); new[-q:,q+2:q*2]=lid; s.C,s.X=new,newx; s._pieces(q,q*2+4)
        for c,r,look,bone,iris,white,shut in s.eyes:
            up=np.array([0,1,0.]); u=np.cross(up,look); u/=np.linalg.norm(u); w=np.cross(look,u); rx,ry,rz=r if hasattr(r,'__len__') else (r*.8,r*1.2,r*.45); vs,uvs,ns,sh=[],[],[],[]; A,B=5,14
            for i in range(A+1):
                a=i/A*np.pi/2
                for j in range(B): b=j/B*2*np.pi; l=np.array([np.sin(a)*np.cos(b),np.sin(a)*np.sin(b),np.cos(a)]); vs.append(c+u*l[0]*rx+w*l[1]*ry+look*l[2]*rz); nn=u*l[0]/rx+w*l[1]/ry+look*l[2]/rz; ns.append(nn/np.linalg.norm(nn)); uvs.append(((l[0]*.46+.5)*q/tex,1-q/tex+(l[1]*.46+.5)*q/tex)); lx=l[0]*1.15; sh.append(c+u*lx*rx+w*(-.25*ry+.35*ry*lx*lx+l[1]*ry*.13)+look*(l[2]*rz*.9+.002))
            b0=len(s.V); fs=[]
            for i in range(A):
                for j in range(B): p0,p1,p2,p3=b0+i*B+j,b0+i*B+(j+1)%B,b0+(i+1)*B+(j+1)%B,b0+(i+1)*B+j; fs+=[(p0,p2,p1),(p0,p3,p2)] if i else [(p0,p3,p2)]
            f=np.array(fs,np.int32); vv=np.array(vs); g=np.cross(vv[f[0][1]-b0]-vv[f[0][0]-b0],vv[f[0][2]-b0]-vv[f[0][0]-b0]); 
            if g@look<0: f=f[:,::-1]
            s.V=np.concatenate([s.V,vv]); s.N=np.concatenate([s.N,ns]); s.UV=np.concatenate([s.UV,uvs]); s.F=np.concatenate([s.F,f]).astype(np.int32); s.blink=np.concatenate([s.blink,np.array(sh)-vv]); ww=np.zeros((len(vv),len(s.bones))); ww[:,N.index(bone)]=1; s.W=np.concatenate([s.W,ww])
    def _strip(s):
        if not s.parts: return
        tex=len(s.C); q=max(16,tex//32); k=1-q/tex; m=int(round(tex*k)); s.UV*=k; rs=lambda a: np.stack([np.asarray(Image.fromarray((a[:,:,c]*255).astype(np.uint8)).resize((m,m),Image.LANCZOS)) for c in range(a.shape[2])],-1)/255; C,X=rs(s.C),rs(s.X); s.C=np.zeros_like(s.C); s.X=np.zeros_like(s.X); s.X[:]=[.5,.5,.4,0]; s.C[:m,:m]=C; s.X[:m,:m]=X; s._pieces(q,2)
    def _pieces(s,q,x0):
        tex=len(s.C); N=s.names(); w=max(8,min(q-4,(tex-x0-4)//max(1,len({(tuple(np.round(p[2],3)),p[3]) for p in s.parts})))) if s.parts else 8; w=min(w,28); at={}
        for kind,d,col,mat,bone,lift in s.parts:
            key=(tuple(np.round(col,3)),mat)
            if key not in at: at[key]=x0+len(at)*w; x=at[key]; s.C[-q:,x:x+w]=col.clip(.02,1); s.X[-q:,x:x+w]=[.5,.5,MATS[mat],1. if mat=='glow' else 0.]
            if kind=='tube':
                p,r=d; 
                if len(p)>2: # a smooth curve through the points
                    t=np.linspace(0,len(p)-1,(len(p)-1)*4+1); i=np.clip(t.astype(int),0,len(p)-2); f=(t-i)[:,None]; P0=p[np.clip(i-1,0,len(p)-1)]; P1=p[i]; P2=p[i+1]; P3=p[np.clip(i+2,0,len(p)-1)]; r=np.interp(t,range(len(p)),r); p=.5*(2*P1+(P2-P0)*f+(2*P0-5*P1+4*P2-P3)*f*f+(3*P1-P0-3*P2+P3)*f**3)
                n=max(8,min(14,int(r.max()*500))); T=np.gradient(p,axis=0); T/=np.linalg.norm(T,axis=1,keepdims=True); u=np.cross(T[0],[0,1,0] if abs(T[0][1])<.9 else [1,0,0]); V=[];M=[]; ring=[(p[0]-T[0]*r[0]*.8,r[0]*.45),]+list(zip(p,r))+[(p[-1]+T[-1]*r[-1]*.8,r[-1]*.45)]; TT=np.concatenate([T[:1],T,T[-1:]])
                for (c,rr),t_ in zip(ring,TT):
                    u=u-t_*(u@t_); u/=np.linalg.norm(u); v=np.cross(t_,u)
                    for j in range(n): a=j/n*2*np.pi; o=u*np.cos(a)+v*np.sin(a); V.append(c+o*rr); M.append(o)
                L_=len(ring); F=[]
                for i in range(L_-1):
                    for j in range(n): a,b,c_,e=i*n+j,i*n+(j+1)%n,(i+1)*n+(j+1)%n,(i+1)*n+j; F+=[(a,b,c_),(a,c_,e)]
                for i,sg in((0,-1),(L_-1,1)): V.append(ring[i][0]+TT[i]*sg*ring[i][1]*.5); M.append(TT[i]*sg); c_=len(V)-1; F+=[(c_,i*n+j,i*n+(j+1)%n) for j in range(n)]
            elif kind=='tor':
                c,R,r,m,sq=d; A,B_=36 if R>.06 else 26,8; V=[];M=[]
                for i in range(A):
                    a=i/A*2*np.pi
                    for j in range(B_): b=j/B_*2*np.pi; o=np.array([np.cos(a)*np.cos(b),np.sin(b),np.sin(a)*np.cos(b)]); V.append(c+m@((np.array([np.cos(a),0,np.sin(a)])*R+o*r)*sq)); q_=m@(o/sq); M.append(q_/np.linalg.norm(q_))
                F=[]
                for i in range(A):
                    for j in range(B_): a,b,c_,e=i*B_+j,i*B_+(j+1)%B_,((i+1)%A)*B_+(j+1)%B_,((i+1)%A)*B_+j; F+=[(a,b,c_),(a,c_,e)]
            else:
                c,h,m=d[0].copy(),d[1],d[2]; g=s.grad(c[None])[0]; f0=s.field(c[None])[0]; thin=h[np.argmax(np.abs(g@m)/h)]
                if lift: c=c+g*(thin*(.35 if kind=='ell' else .25)-f0) # sits on the surface, half sunk, facing out
                if lift and h.min()<h.max()*.75: # turn its thin side to face out
                    ax=int(np.argmin(h)); z=m[:,ax]*np.sign(m[:,ax]@g or 1); v=np.cross(z,g); cs=z@g; K=np.array([[0,-v[2],v[1]],[v[2],0,-v[0]],[-v[1],v[0],0]]); m=(np.eye(3)+K+K@K/(1+cs+1e-9))@m if cs>-.9 else m
                A,B_=(9,16) if h.max()>.02 else (7,11); pw=1. if kind=='ell' else .32; sp=lambda x: np.sign(x)*np.abs(x)**pw; V=[];M=[]
                for i in range(A+1):
                    a=i/A*np.pi-np.pi/2
                    for j in range(B_): b=(j+.5)/B_*2*np.pi; o=np.array([sp(np.cos(a))*sp(np.cos(b)),sp(np.sin(a)),sp(np.cos(a))*sp(np.sin(b))]); n0=np.array([np.sign(np.cos(b))*np.abs(np.cos(b))**(2-pw)*np.cos(a)**(2-pw),np.sign(np.sin(a))*np.abs(np.sin(a))**(2-pw),np.sign(np.sin(b))*np.abs(np.sin(b))**(2-pw)*np.cos(a)**(2-pw)])/h; V.append(c+m@(o*h)); M.append(m@(n0/max(np.linalg.norm(n0),1e-9)))
                F=[]
                for i in range(A):
                    for j in range(B_): a,b,c_,e=i*B_+j,i*B_+(j+1)%B_,(i+1)*B_+(j+1)%B_,(i+1)*B_+j; F+=[(a,b,c_),(a,c_,e)]
            V=np.array(V); M=np.array(M); F=np.array(F); fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]); fl=(fn*M[F].mean(1)).sum(1)<0; F[fl]=F[fl][:,::-1]; F=F[np.linalg.norm(fn,axis=1)>1e-13]
            b0=len(s.V); s.V=np.concatenate([s.V,V]); s.N=np.concatenate([s.N,M]); uv=np.tile([(at[key]+w*.5)/tex,1-q*.5/tex],(len(V),1)); uv[:,0]+=(np.arange(len(V))%7-3)*.3/tex; uv[:,1]+=(np.arange(len(V))%5-2)*.3/tex; s.UV=np.concatenate([s.UV,uv]); s.F=np.concatenate([s.F,F+b0]).astype(np.int32); s.blink=np.concatenate([s.blink,np.zeros_like(V)]); ww=np.zeros((len(V),len(s.bones))); ww[:,N.index(bone)]=1; s.W=np.concatenate([s.W,ww])
    def _save(s,out):
        os.makedirs(out,exist_ok=True); o=np.argsort(-s.W,1)[:,:4]; 
        if o.shape[1]<4: o=np.pad(o,((0,0),(0,4-o.shape[1])))
        w=np.take_along_axis(s.W,o,1); w[:,len(s.bones):]=0; w/=w.sum(1,keepdims=True); Image.fromarray((s.C[::-1]*255).round().astype(np.uint8)).save(f'{out}/{s.n}.png'); Image.fromarray((s.X[::-1]*255).round().astype(np.uint8),'RGBA').save(f'{out}/{s.n}_maps.png')
        with open(f'{out}/{s.n}.bytes','wb') as f:
            shapes=[('Blink',s.blink)] if np.abs(s.blink).max()>0 else []
            for k,fn in s.shapes.items(): shapes.append((k,fn(s.V)))
            f.write(struct.pack('<5i',7,len(s.V),len(s.F),len(s.bones),len(shapes)))
            sc=getattr(s,'out_scale',1.)
            for a in (s.V*sc,s.N,s.UV,w): f.write(a.astype('<f4').tobytes())
            f.write(o.astype('<i4').tobytes()); f.write(s.F.astype('<i4').tobytes())
            for nm,par,at,bind in s.bones: b=nm.encode(); f.write(struct.pack('<i',len(b))+b+struct.pack('<i6f',par,*[q*sc for q in at],*bind))
            for nm,dv in shapes: b=nm.encode(); f.write(struct.pack('<i',len(b))+b+dv.astype('<f4').tobytes())
    def shot(s,W=420,H=520,yaw=25,pitch=8,dist=None,blink=False):
        V=s.V+(s.blink if blink else 0); a=rot(pitch,0,0)@rot(0,-yaw+180,0); q=V@a.T; c=(q.min(0)+q.max(0))/2; sc=min(W/(np.ptp(q[:,0])*1.12),H/(np.ptp(q[:,1])*1.12)); S=np.stack([(q[:,0]-c[0])*-1*sc*-1+W/2,H/2-(q[:,1]-c[1])*sc,q[:,2]],1).astype(np.float32); id=np.zeros((H,W),np.int32); bc=np.zeros((H,W,2),np.float32); z=np.full((H,W),1e9,np.float32); F=s.F; S=np.ascontiguousarray(S); 
        L.view(P(S),P(np.ascontiguousarray(F)),len(F),W,H,P(id),P(bc),P(z)); n1=(id>0).sum(); F2=np.ascontiguousarray(F[:,::-1])
        id2=np.zeros((H,W),np.int32); bc2=np.zeros((H,W,2),np.float32); z2=np.full((H,W),1e9,np.float32); L.view(P(S),P(F2),len(F2),W,H,P(id2),P(bc2),P(z2))
        on1,on2=id>0,id2>0; 
        if np.where(on1&on2,z,0).sum()>np.where(on1&on2,z2,0).sum(): id,bc,F=id2,bc2,F2
        on=id>0; t=F[id[on]-1]; b=bc[on]; w=np.stack([1-b.sum(1),b[:,0],b[:,1]],1)[:,:,None]; uv=(s.UV[t]*w).sum(1); n=(s.N[t]*w).sum(1); T=len(s.C); i=(uv*T).astype(int).clip(0,T-1); c=s.C[i[:,1],i[:,0]]; x=s.X[i[:,1],i[:,0]]; n=n/np.linalg.norm(n,axis=1,keepdims=True); l=a.T@np.array([-.5,.75,-.6]); l/=np.linalg.norm(l); d=np.clip(n@l,0,1)*.75+.42+.1*n[:,1]; bump=((x[:,0]-.5)*-.5+(x[:,1]-.5)*.6); im=np.tile(np.array([.55,.66,.72]),(H,W,1)); im[on]=np.clip(c*np.where(x[:,3:]>.5,1.25,(d+bump*.8)[:,None]),0,1); return Image.fromarray((im**(1/1.0)*255).astype(np.uint8))
