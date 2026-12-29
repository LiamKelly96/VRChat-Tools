"""Movement for one or more performers, for the toggle builders. Short rows of poses go in, motion tables come out, 30 a second.
Feet step by themselves when the body moves on. Hands are named shapes. Each scene is smoothed by itself, so a cut stays a cut.
  from acting import *
  N,VT=clip(17,241)                                                     start and end in the clip's own seconds; needs env.npy from env.py
  me=dict(leg=.536,scale=1.,seed=1.1)                                   leg length from the build log, size, and a number to make their drift differ
  M=scene(17,60,body,right,left,me,[(17.2,23.9)])                       a table of 130 channels for that stretch. np.vstack the scenes, then save
Body rows:  t  base(where the body faces)  x  z  lean  bend  twist  head(where it faces)  nod  tilt  knees      '.' repeats the row above, | starts a new row
Hand rows:  t  shape  [dx dy dz]      shapes are in HANDS, written for either hand: out, up, forwards in arm lengths from the shoulder
Directions: x + = picture right, y up, z + = towards the viewer; angles + = turned to picture right."""
import numpy as np
from scipy.ndimage import gaussian_filter1d as G
from scipy.interpolate import PchipInterpolator as Pc
fps=30.;T0=END=0.;N=0;VT=ENV=None
def clip(start,end,env='env.npy'):                                                          # the stretch of the clip to use, in its own seconds, and how loud it is (from env.py)
    global T0,END,N,VT,ENV
    T0,END=start,end;N=int(round((END-T0)*fps));VT=T0+np.arange(N)/fps;A=np.load(env);ENV=np.interp(VT-T0,A[0],A[1],right=0);return N,VT
S=lambda x:(lambda u:u*u*(3-2*u))(np.clip(x,0,1));unit=lambda x:x/np.maximum(np.linalg.norm(x,axis=1),1e-9)[:,None]
#          wrist out,up,fwd     fingers        palm        open fist point bent-round
HANDS=dict(D=(.24,-.84,.14, -.05,-1,.20, -.90,0,-.35, 0,0,0),U=(.16,-.58,.54, -.10,.02,1, -.15,.95,.10, .8,0,0),UO=(.42,-.46,.54, .35,.12,.95, 0,.95,.2, 1,0,0),C=(-.10,-.40,.44, -1,.25,.25, 0,-.1,-1, .4,0,0),P=(.10,-.52,.50, -.25,.25,1, -.7,-.6,0, 0,0,1),
 PF=(.06,-.20,.84, -.10,.05,1, -.5,-.85,0, 0,0,1),FU=(.34,-.06,.46, .05,1,.12, -.15,-.05,1, 0,0,1),HU=(.40,.74,.34, .15,1,.10, 0,-.1,1, 1,0,0),BR=(.14,.27,.36, -1,.20,-.05, 0,-.75,.6, .3,0,0),BI=(.0,.08,.40, -.6,.7,.35, -.75,-.1,-.6, 0,.45,0),FD=(.20,-.68,.48, -.1,.05,1, 0,-1,0, .7,0,0),
 W=(.46,-.68,.24, .45,-.80,.35, -.1,-.45,.85, .8,0,0),T=(.22,-.80,.30, -.08,-.85,.50, -.45,0,-.88, 0,0,0),X=(-.60,-.04,.76, -.75,.05,.66, -.15,-.95,.1, .3,0,1),K=(.04,-.62,.54, -.35,-.12,1, -.1,-1,0, 0,0,0),G=(.06,-.34,.62, -.3,.5,.8, -.75,.15,-.4, .6,0,0),B=(.30,-.78,-.22, .0,-1,-.1, -.2,0,-.9, 0,0,0),L=(.52,-.10,.66, .5,.2,.85, -.1,.7,.6, 1,0,0),F=(.62,.42,.42, .30,.95,.15, 0,-.05,1, 1,0,0),EY=(.02,.20,.42, -.5,.8,-.1, -.75,0,-.5, 0,.5,0))
def rows(txt,n):
    o=[];last=None
    for l in txt.strip().splitlines():
        for q in l.split('|'):
            q=q.split('#')[0].split()
            if not q: continue
            r=[last[i] if x=='.' else float(x) for i,x in enumerate(q)];r+=last[len(r):] if last else [0]*(n-len(r));o.append(r);last=r
    a=np.array(sorted(o));assert (np.diff(a[:,0])>0).all(),('same time twice',a[1:][np.diff(a[:,0])<=0,0]);return a
def hrows(txt,side):
    o=[]
    for q in txt.replace('\n','|').split('|'):
        q=q.split()
        if not q: continue
        h=np.array(HANDS[q[1]],float);h[:len(q)-2]+=[float(x) for x in q[2:]];m=np.ones(12);m[[0,3,6]]=side;o.append(np.r_[float(q[0]),h*m])
    a=np.array(sorted(o,key=lambda r:r[0]));assert (np.diff(a[:,0])>0).all(),a[1:][np.diff(a[:,0])<=0,0];return a
def ev(a,t): return np.stack([Pc(a[:,0],a[:,j])(np.clip(t,a[0,0],a[-1,0])) for j in range(1,a.shape[1])],1) if len(a)>1 else np.tile(a[0,1:],(len(t),1))
def swing(x,f,z=.74,lead=.04):
    n=len(x);w=2*np.pi*f;sub=8;dt=1/fps/sub;t=np.arange(n)/fps;tq=np.arange(n*sub)*dt+lead;T_=np.stack([np.interp(tq,t,x[:,i]) for i in range(x.shape[1])],1);p=x[0].copy();v=np.zeros(x.shape[1]);o=np.zeros_like(x)
    for i in range(n*sub):
        if i%sub==0:o[i//sub]=p
        v=v+(w*w*(T_[i]-p)-2*z*w*v)*dt;p=p+v*dt
    return o
g=lambda x,s:G(np.asarray(x,float),s,axis=0,mode='nearest')
def rot(x,deg): c,s=np.cos(np.radians(deg)),np.sin(np.radians(deg));return np.stack([x[:,0]*c+x[:,2]*s,x[:,1],-x[:,0]*s+x[:,2]*c],1)
def steps(px,pz,yaw,wide,split,trig=.085):                                                       # feet stay put until the body has moved on, then take a real step to where it is going
    n=len(px);out=[]
    want=lambda s,i:(lambda a:np.array([px[i]+s*wide*np.cos(a)+split*s*np.sin(a),pz[i]-s*wide*np.sin(a)+split*s*np.cos(a),yaw[i]+s*8]))(np.radians(yaw[i]))
    pos={s:want(s,0) for s in(-1,1)};F={s:np.zeros((n,4)) for s in(-1,1)};sw={-1:None,1:None};rest=0
    for i in range(n):
        for s in(-1,1):
            if sw[s] is None: F[s][i]=[pos[s][0],pos[s][1],0,pos[s][2]]
            else:
                a,b,i0,d,h=sw[s];u=min(1,(i-i0)/d);w=S(u);q=a+(b-a)*w;F[s][i]=[q[0],q[1],h*np.sin(np.pi*u**.8)**1.15,q[2]]
                if u>=1: pos[s]=b;sw[s]=None;rest=i+1
        if sw[-1] is None and sw[1] is None and i>=rest:
            er={}
            for s in(-1,1): w=want(s,min(n-1,i+4));er[s]=np.hypot(w[0]-pos[s][0],w[1]-pos[s][1])/trig+abs(w[2]-pos[s][2])/26
            s=max(er,key=er.get)
            if er[s]>1:
                sp=np.hypot(px[min(n-1,i+9)]-px[i],pz[min(n-1,i+9)]-pz[i])/.3;d=int(np.clip(10-sp*4,6,10));sw[s]=(pos[s].copy(),want(s,min(n-1,i+d+int(d*.6))),i,d,.022+.03*min(1,er[s]-1))
    return F
def scene(a,b,body,right,left,who,talk=(),sit=None,touch=None,wide=.066,split=.02,float_=None):
    """sit: rows t, height of the hips above their usual height as a factor, then for each leg (right, left) foot out,up,fwd and knee out,up,fwd. touch: {'R'|'L': rows t x y z  fingers3 palm3 weight}"""
    m=(VT>=a-1e-6)&(VT<b-1e-6);t=VT[m];n=len(t);LEG=who['leg'];k=who['scale'];B=ev(rows(body,11),t);base,px,pz,lean,fwd,tw,hy,pit,tilt,cr=B.T.copy();sd=who['seed']
    sp=np.zeros(n)
    for x,y in talk: sp=np.maximum(sp,S((t-x)/.12)*(1-S((t-y)/.12)))
    en=ENV[m]*sp;nod=g(np.maximum(0,en-g(en,8)),1.5);pit=pit+nod*13;fwd=fwd+nod*4.5
    hy=hy+2.2*np.sin(2*np.pi*.31*t+sd)+1.2*sp*np.sin(2*np.pi*.83*t+sd);lean=lean+.9*np.sin(2*np.pi*.23*t+sd);tilt=tilt+1.6*np.sin(2*np.pi*.27*t+2+sd)+2.2*sp*np.sin(2*np.pi*.61*t+sd*2);pit=pit+1.0*np.sin(2*np.pi*.37*t+sd)
    base=swing(g(base,2)[:,None],3.4,.85,.05)[:,0];q=swing(np.stack([g(tw,1.3),g(lean,1.5),g(fwd,1.3)],1),4.6,.76,.04);tw,lean,fwd=q.T;q=swing(np.stack([g(hy,1.2),g(pit,1.2),g(tilt,1.4)],1),4.6,.74,.045);hy,pit,tilt=q.T;px,pz=g(px,3),g(pz,3)
    yaw=base+tw;hy=np.clip(hy-yaw,-66,66)+yaw;hip=base+g(tw,6)*.4
    HR,HL=ev(hrows(right,-1),t),ev(hrows(left,1),t);ph=np.array([0,1.3])+sd
    W=[]
    for i,H in enumerate((HR,HL)): w=g(H[:,:3],.8);w[:,1]+=nod*.10;w[:,2]+=nod*.05;w+=.018*np.stack([np.sin(2*np.pi*.33*t+ph[i]),np.sin(2*np.pi*.41*t+ph[i]*2),np.sin(2*np.pi*.29*t+ph[i]*3)],1);W.append(swing(w,5.4,.74,.035))
    M=np.zeros((n,130));R_,L_=[rot(w,tw) for w in W]
    for q in(R_,L_): q*=np.minimum(1,.97/np.linalg.norm(q,axis=1))[:,None]
    M[:,5:8]=R_;M[:,8:11]=L_
    for c,H in((73,HR),(80,HL)): f=unit(g(H[:,3:6],1));p=unit(g(H[:,6:9],1));p=unit(p-(p*f).sum(1)[:,None]*f);f,p=rot(f,tw),rot(p,tw);M[:,c:c+7]=np.column_stack([-f[:,0],f[:,1:],-p[:,0],p[:,1:],np.ones(n)])
    M[:,39],M[:,40]=g(HR[:,9],1.5),g(HL[:,9],1.5);M[:,17],M[:,18]=g(HR[:,10],1.5),g(HL[:,10],1.5);M[:,16],M[:,37]=g(HR[:,11],1.5),g(HL[:,11],1.5)
    K=k*LEG;F=steps(px,pz,base,wide*k if k!=1 else wide*1.6,split)
    M[:,41:44]=np.column_stack([F[-1][:,0]/K,F[-1][:,2]/K,F[-1][:,1]/K]);M[:,44:47]=np.column_stack([F[1][:,0]/K,F[1][:,2]/K,F[1][:,1]/K]);M[:,54]=F[-1][:,3]-base;M[:,55]=F[1][:,3]-base
    M[:,0]=tw;M[:,22]=base;M[:,1]=lean;M[:,2]=fwd;M[:,3]=hy-base;M[:,4]=pit;M[:,11]=hip-base;M[:,19]=np.sin(2*np.pi*.27*t+sd);M[:,20]=1;M[:,47]=np.clip(cr,0,.6);M[:,52]=px/K;M[:,53]=pz/K;M[:,87]=tilt;M[:,68]=M[:,69]=g(8*nod,2)
    cx=(F[-1][:,0]+F[1][:,0])/2;cz=(F[-1][:,1]+F[1][:,1])/2;la=(px-cx)*np.cos(np.radians(base))-(pz-cz)*np.sin(np.radians(base));ld=g(np.clip(la/.08,-1,1),3);sw=g(np.clip((F[-1][:,2]>.01)*1.-(F[1][:,2]>.01)*1.,-1,1),1.4);M[:,71]=g(-2.6*ld-3.5*sw,1.5);M[:,67]=g(2.4*ld,2)
    M[:,28:34]=[-.05,-.97,-.05,.05,-.97,-.05];M[:,57:63]=[0,0,1,0,0,1]
    if sit is not None:
        q=g(ev(rows(sit,15),t),2.5);M[:,20]=q[:,0];M[:,38]=1;M[:,27]=1;fl=np.array([-1,1,1.])                                      # legs hang from the hips and go where they are told
        M[:,31:34]=q[:,1:4]*fl;M[:,28:31]=q[:,4:7]*fl;M[:,60:63]=q[:,7:10]*fl;M[:,57:60]=q[:,10:13]*fl;M[:,36]=q[:,13];M[:,71]=M[:,67]=0
    if float_ is not None: q=g(ev(rows(float_,3),t),6);M[:,21]=q[:,0];M[:,23]=q[:,1]
    if touch:
        for h,c,o in(('L',112,107),('R',121,106)):
            if h not in touch: continue
            q=ev(rows(touch[h],11),t);p=g(q[:,:3],1.5)/k;f=unit(g(q[:,3:6],1.5));z=unit(g(q[:,6:9],1.5));M[:,c:c+3]=p*[-1,1,1];M[:,c+3:c+6]=f*[-1,1,1];M[:,c+6:c+9]=z*[-1,1,1];M[:,o]=np.clip(g(q[:,9],2),0,1)
    return M
