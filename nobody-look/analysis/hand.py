# the giant rubber hand: right hand, wrist at the origin, fingers along +x, palm facing -y, thumb towards +z. metres
import numpy as np,json,cv2
from skimage.measure import marching_cubes
h=.0036;x=np.arange(-.050,.345,h);y=np.arange(-.105,.062,h);z=np.arange(-.125,.175,h);P=np.stack(np.meshgrid(x,y,z,indexing='ij'),-1).astype('f4')
def cap(p,a,b,r0,r1,sq=1.):   # rounded cone, optionally flattened in y
    a,b=np.array(a,'f4'),np.array(b,'f4');q=p-a;d=b-a;u=np.clip((q@d)/(d@d),0,1);w=q-u[...,None]*d;w=w*np.array([1,1/sq,1],'f4');return np.linalg.norm(w,axis=-1)-(r0+(r1-r0)*u)
def smin(a,b,k): e=np.clip(.5+.5*(b-a)/k,0,1);return b*(1-e)+a*e-k*e*(1-e)
def box(p,c,s,r): q=np.abs(p-np.array(c,'f4'))-(np.array(s,'f4')-r);return np.linalg.norm(np.maximum(q,0),axis=-1)+np.minimum(q.max(-1),0)-r
fing=[]                       # chains of joints: index, middle, ring, little, gently curled the way a dead rubber hand is
for z0,x0,l,r,sp in((.054,.158,(.056,.038,.032),.0205,7),(.018,.165,(.062,.043,.034),.0212,2),(-.018,.160,(.057,.040,.032),.0203,-4),(-.051,.146,(.045,.031,.027),.0180,-10)):
    p=np.array([x0,.004-.10*abs(z0)*.6,z0]);J=[p.copy()];a=8.
    for ln,da in zip(l,(10,17,13)):
        a+=da;d=np.array([np.cos(np.radians(a))*np.cos(np.radians(sp)),-np.sin(np.radians(a)),np.cos(np.radians(a))*np.sin(np.radians(sp))]);p=p+d*ln;J.append(p.copy())
    fing.append((J,r))
T=[np.array(q) for q in((.030,-.012,.040),(.078,-.026,.088),(.122,-.036,.112),(.156,-.043,.122))];
f=box(P,(.092,0,.001),(.086,.029,.070),.028);f=smin(f,cap(P,(.02,0,0),(.13,.002,0),.044,.058,.62),.03);f=smin(f,cap(P,(-.06,0,0),(.03,0,0),.040,.046,.80),.03)
f=smin(f,cap(P,(.035,-.014,.040),(.085,-.022,.066),.030,.024),.022);f=smin(f,cap(P,(.04,-.012,-.046),(.105,-.010,-.050),.025,.020),.02)      # ball of the thumb, heel
for J,r in fing:
    k=np.minimum.reduce([cap(P,J[i],J[i+1],r*(1-.07*i),r*(1-.07*(i+1))) for i in range(3)])
    for i in(1,2): k=smin(k,np.linalg.norm(P-(J[i]+np.array([0,.0015,0],'f4')),axis=-1)-r*(1.07-.07*i),.006)
    f=smin(f,cap(P,(.10,.010,J[0][2]*.8),J[0],.012,r*1.04),.014);f=smin(f,k,.007)
k=np.minimum.reduce([cap(P,T[i],T[i+1],(.026,.0235,.0225)[i],(.0235,.0225,.0185)[i]) for i in range(3)]);f=smin(f,k,.014)
def out(p):  # nail beds etc need surface normals later
    return p
nails=[]
for J,r in fing+[(T,.0225)]:
    d=J[3]-J[2];d=d/np.linalg.norm(d);up=np.array([0,1.,0]);up=up-d*(up@d);up/=np.linalg.norm(up)
    if J is T: up=np.array([-.25,.72,.62]);up=up-d*(up@d);up/=np.linalg.norm(up)
    c=J[3]-d*r*.02+up*r*.72;nails.append((c,d,up,r));q=P-c.astype('f4');s_=np.cross(d,up);e=np.sqrt(((q@d)/(r*.74))**2+((q@up)/(r*.24))**2+((q@s_)/(r*.60))**2);f=smin(f,((e-1)*r*.20).astype('f4'),.0012)
f=np.maximum(f,-(P[...,0]+.040));hole=cap(P,(-.09,0,0),(.004,0,0),.034,.033,.80);f=np.maximum(f,-hole)
V,F,_,_=marching_cubes(f,0,spacing=(h,)*3);V=V+np.array([x[0],y[0],z[0]])
print('raw',len(V),len(F))
# simplify by collapsing short edges in the flat parts (vertex clustering guided by curvature is enough here): quadric-lite
def normals(V,F): n=np.zeros_like(V);c=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]);[np.add.at(n,F[:,i],c) for i in range(3)];return n/np.maximum(np.linalg.norm(n,axis=1),1e-12)[:,None]
import heapq
def decimate(V,F,target):
    V=[v.copy() for v in V];Q=[np.zeros((4,4)) for _ in V];tri=[list(map(int,q)) for q in F];alive=[True]*len(tri);vt=[set() for _ in V]
    for i,q in enumerate(tri):
        a,b,c=(V[k] for k in q);n=np.cross(b-a,c-a);ar=np.linalg.norm(n)
        for k in q: vt[k].add(i)
        if ar<1e-14: continue
        n=n/ar;p=np.append(n,-n@a);K=np.outer(p,p)*ar
        for k in q: Q[k]+=K
    ver=[0]*len(V);H=[]
    def push(a,b):
        K=Q[a]+Q[b];m=(V[a]+V[b])/2
        try: s=np.linalg.solve(K[:3,:3]+np.eye(3)*1e-9,-K[:3,3]+m*1e-9)
        except Exception: s=m
        if np.linalg.norm(s-m)>np.linalg.norm(V[a]-V[b]): s=m
        p=np.append(s,1);heapq.heappush(H,(float(p@K@p)+1e-10*np.linalg.norm(V[a]-V[b])**2,a,b,ver[a],ver[b],tuple(s)))
    E={tuple(sorted((q[i],q[(i+1)%3]))) for q in tri for i in range(3)}
    for a,b in E: push(a,b)
    n=len(tri)
    while n>target and H:
        c,a,b,va,vb,s=heapq.heappop(H)
        if ver[a]!=va or ver[b]!=vb: continue
        s=np.array(s);bad=False;na={k for i in vt[a] for k in tri[i]};nb={k for i in vt[b] for k in tri[i]}
        if len((na&nb)-{a,b})!=2: continue
        for w,o in((a,b),(b,a)):
            for i in vt[w]:
                q=tri[i]
                if o in q: continue
                p0=[V[k] for k in q];p1=[s if k==w else V[k] for k in q];n0=np.cross(p0[1]-p0[0],p0[2]-p0[0]);n1=np.cross(p1[1]-p1[0],p1[2]-p1[0])
                if n0@n1<.2*np.linalg.norm(n0)*np.linalg.norm(n1): bad=True;break
            if bad: break
        if bad: continue
        V[a]=s;Q[a]=Q[a]+Q[b]
        for i in list(vt[b]):
            q=tri[i]
            if a in q:
                alive[i]=False;n-=1
                for k in q: vt[k].discard(i)
            else: tri[i]=[a if k==b else k for k in q];vt[a].add(i)
        vt[b]=set();ver[a]+=1;ver[b]+=1
        for k in {k for i in vt[a] for k in tri[i]}-{a}: push(a,k)
    T_=np.array([q for q,k in zip(tri,alive) if k]);u,inv=np.unique(T_,return_inverse=True);return np.array([V[k] for k in u]),inv.reshape(-1,3)
V,F=decimate(V,F,4600);n=normals(V,F)
if (n*(V-V.mean(0))).sum()<0: F=F[:,::-1];n=-n
print('final',len(V),len(F),'size',np.ptp(V,axis=0).round(3))
# painted skin: the picture is the hand seen from above (left half) and from below (right half)
W=1024;x0,x1,z0,z1=-.05,.345,-.125,.175;sc=W/(x1-x0);Hh=int((z1-z0)*sc)+1;H2=1024
px=lambda p:np.array([(p[0]-x0)*sc,(p[2]-z0)*sc])
rng=np.random.default_rng(2);noise=lambda s:(lambda q:(q-q.mean())/q.std())(cv2.GaussianBlur(rng.normal(0,1,(H2,W)).astype('f4'),(0,0),s))
def skin(b): 
    im=np.ones((H2,W,3),'f4')*np.array(b,'f4');im+=noise(28)[...,None]*np.array([5,4,3.]);im+=noise(6)[...,None]*np.array([2.5,3,2.]);im+=noise(1.2)[...,None]*2.2;return im
top,bot=skin((150,184,226)),skin((158,186,234))
def dab(im,p,r,col,a,ry=None,ang=0):
    m=np.zeros((H2,W),'f4');cv2.ellipse(m,tuple(int(v) for v in p),(int(r),int(ry or r)),ang,0,360,1,-1,cv2.LINE_AA);m=cv2.GaussianBlur(m,(0,0),max(1,r*.45))[...,None]*a;im[:]=im*(1-m)+np.array(col,'f4')*m
def line(im,pts,w,col,a,blur=1.):
    m=np.zeros((H2,W),'f4');pp=np.array([px(p) for p in pts]);u=np.linspace(0,1,40);k=np.linspace(0,1,len(pp));deg=min(2,len(pp)-1);c=np.stack([np.polyval(np.polyfit(k,pp[:,i],deg),u) for i in(0,1)],1);cv2.polylines(m,[np.round(c*8).astype(np.int32)],False,1,max(1,int(w)),cv2.LINE_AA,3);m=cv2.GaussianBlur(m,(0,0),blur)[...,None]*a;im[:]=im*(1-np.clip(m,0,1))+np.array(col,'f4')*np.clip(m,0,1)
red,dk,vein=(118,132,214),(92,118,172),(158,164,186)
for J,r in fing:
    dab(top,px(J[0]),r*sc*.9,red,.42);dab(bot,px(J[3]),r*sc*.9,red,.30)
    for i in(1,2):
        dab(top,px(J[i]),r*sc*.75,red,.45);w=np.array([0,0,r*.62])
        for o in(-.005,0,.005): line(top,[J[i]+[o*1.5,0,0]-w,J[i]+[o,0,0],J[i]+[o*1.5,0,0]+w],2,dk,.55)
        line(bot,[J[i]-w*1.2,J[i]+[.002,0,0],J[i]+w*1.2],3,dk,.6)
    line(bot,[J[0]+[.012,0,-r*.8],J[0]+[.012,0,r*.8]],3,dk,.6);line(top,[(.03,0,J[0][2]*.45),(.09,0,J[0][2]*.8),tuple(J[0])],7,(168,200,238),.35,4)
line(bot,[(.135,0,-.066),(.128,0,-.02),(.150,0,.040)],4,dk,.6,1.3);line(bot,[(.095,0,-.060),(.108,0,.0),(.112,0,.068)],4,dk,.6,1.3);line(bot,[(.012,0,.006),(.055,0,.018),(.108,0,.066)],4,dk,.65,1.3)
line(top,[(.0,0,.02),(.05,0,.030),(.085,0,.012),(.125,0,.034)],5,vein,.55,2.2);line(top,[(.01,0,-.02),(.06,0,-.018),(.12,0,-.034)],5,vein,.5,2.2);line(top,[(.05,0,.0),(.09,0,-.006),(.14,0,.0)],4,vein,.4,2.)
for i,w_ in((1,.6),(2,.8)): dab(top,px(T[i]),13,red,.35)
for c,d,up,r in nails:
    a=np.degrees(np.arctan2(d[2],d[0]));p=px(c);rx,ry=r*.78*sc,r*.60*sc
    if up[1]>.5:
        cv2.ellipse(top,tuple(int(v) for v in p),(int(rx+3),int(ry+3)),a,0,360,(120,146,196),-1,cv2.LINE_AA);cv2.ellipse(top,tuple(int(v) for v in p),(int(rx),int(ry)),a,0,360,(182,196,240),-1,cv2.LINE_AA)
        q=p+np.array([d[0],d[2]])*rx*.62;cv2.ellipse(top,tuple(int(v) for v in q),(int(rx*.36),int(ry*.78)),a,-90,90,(222,234,246),-1,cv2.LINE_AA);q=p-np.array([d[0],d[2]])*rx*.60;cv2.ellipse(top,tuple(int(v) for v in q),(int(rx*.26),int(ry*.52)),a,0,360,(206,216,246),-1,cv2.LINE_AA)
tex=np.zeros((1024,2048,3),'f4');tex[:,:W]=top;tex[:,W:]=bot;tex[1000:,:]=(40,50,78);cv2.imwrite('/mnt/user-data/outputs/NobodyLook/hand_skin.png',cv2.resize(np.clip(tex,0,255).astype(np.uint8),(1024,512),interpolation=cv2.INTER_AREA))
fn=np.cross(V[F[:,1]]-V[F[:,0]],V[F[:,2]]-V[F[:,0]]);fn/=np.maximum(np.linalg.norm(fn,axis=1),1e-12)[:,None];c=V[F].mean(1);rad=np.hypot(c[:,2],c[:,1]/.8);inside=(c[:,0]<.045)&(rad<.0385)&((fn[:,2]*c[:,2]+fn[:,1]*c[:,1])<=.002)&(np.abs(c[:,0]+.04)>.0006)
Vo,No,Uo,Fo,m=[],[],[],[],{}
for q,s,i_ in zip(F,fn[:,1]>=-.12,inside):
    r=[]
    for k in q:
        key=(int(k),2 if i_ else int(s))
        if key not in m:
            m[key]=len(Vo);Vo.append(V[k]);No.append(n[k]);p=px(V[k])
            Uo.append((.5,1-1012/1024) if i_ else ((p[0]+(0 if s else W))/2048,1-p[1]/1024))
        r.append(m[key])
    Fo+=r
json.dump(dict(v=np.round(np.array(Vo),5).ravel().tolist(),n=np.round(np.array(No),4).ravel().tolist(),u=np.round(np.array(Uo),5).ravel().tolist(),f=[int(q) for q in Fo]),open('/mnt/user-data/outputs/NobodyLook/hand_mesh.json','w'));np.savez('hand.npz',V=np.array(Vo),N=np.array(No),U=np.array(Uo),F=np.array(Fo).reshape(-1,3));print('written',len(Vo),len(Fo)//3,'inside faces',inside.sum())
