import numpy as np,json
from scipy.ndimage import gaussian_filter1d as G
from scipy.interpolate import PchipInterpolator as Pc
fps=30.;L=134.5;N=int(L*fps);t=np.arange(N)/fps;E=t[-1]
S=lambda x:(lambda u:u*u*(3-2*u))(np.clip(x,0,1));ramp=lambda a,b,c,e:S((t-a)/(b-a))*(1-S((t-c)/(e-c)))
def tab(a): a=np.array(a,float);a=a[np.argsort(a[:,0],kind='stable')];assert (np.diff(a[:,0])>0).all(),a[1:][np.diff(a[:,0])<=0];return np.stack([Pc(a[:,0],a[:,j])(np.clip(t,a[0,0],a[-1,0])) for j in range(1,a.shape[1])],1)
rd=lambda f:[list(map(float,l.split())) for l in open(f) if l.strip() and l[0]!='#']
g=lambda x,s:G(x,s,axis=0,mode='nearest')
def key(T,V,tol,gap=.17,big=2.6):
    # keep only the poses that matter: anything closer than tol to the line between its neighbours was reading noise
    n=len(T);k={0,n-1};st=[(0,n-1)]
    while st:
        a,b=st.pop()
        if b-a<2: continue
        u=(T[a+1:b]-T[a])/(T[b]-T[a]);e=np.linalg.norm((V[a+1:b]-(V[a]+(V[b]-V[a])*u[:,None]))/tol,axis=1);i=int(e.argmax())
        if e[i]>1: k.add(a+1+i);st+=[(a,a+1+i),(a+1+i,b)]
    k=sorted(k);ch=True
    while ch:                      # a pose that is only passed through for an instant goes, unless it is a big accent
        ch=False
        for j in range(1,len(k)-1):
            a,b,c=k[j-1:j+2]
            if T[c]-T[a]<2*gap:
                u=(T[b]-T[a])/(T[c]-T[a]);e=np.linalg.norm((V[b]-(V[a]+(V[c]-V[a])*u))/tol)
                if e<big: k.pop(j);ch=True;break
    return np.stack([Pc(T[k],V[k,j])(np.clip(t,T[0],T[-1])) for j in range(V.shape[1])],1),len(k)
def arc(T,V,tol):
    # a hand swings round the shoulder, it does not cut straight across: ease the direction and the reach separately, coming round the front
    x,n=key(T,V,tol,.15,3.0);ln,_=key(T,np.linalg.norm(V,axis=1)[:,None],.09,.15,3.0);m=np.linalg.norm(x,axis=1);x=x.copy();x[:,2]+=np.clip(ln[:,0]-m,0,1)*.55
    return x*(np.clip(ln[:,0]/np.maximum(np.linalg.norm(x,axis=1),.25),.6,1.5))[:,None],n
def swing(x,f=3.9,z=.62,lead=.050):  # weight: the arm arrives a touch past the pose and settles back, instead of stopping dead
    w=2*np.pi*f;sub=8;dt=1/fps/sub;tq=np.arange(N*sub)*dt+lead;T_=np.stack([np.interp(tq,t,x[:,i]) for i in range(x.shape[1])],1);p=x[0].copy();v=np.zeros(x.shape[1]);o=np.zeros_like(x)
    for i in range(N*sub):
        if i%sub==0:o[i//sub]=p
        v=v+(w*w*(T_[i]-p)-2*z*w*v)*dt;p=p+v*dt
    return o
def soft(x,k=.86,top=.955):          # arms are never locked straight: ease off over the last bit of reach
    n=np.linalg.norm(x,axis=1);m=np.where(n>k,k+(top-k)*(1-np.exp(-(n-k)/(top-k))),n);return x*(m/np.maximum(n,1e-6))[:,None]
def calm(x,cap,it=60):              # ease anything still faster than cap
    for _ in range(it):
        v=np.linalg.norm(np.gradient(x,axis=0),axis=1)*fps;m=np.clip((v-cap)/cap*3,0,1)
        if m.max()<=.02: break
        m=np.clip(G(m,3)*1.6,0,1)[:,None];x=x*(1-m)+G(x,2.2,axis=0)*m
    return x
BK=np.array(rd('keys_body.txt'));AK=np.array(rd('keys_arms.txt'))
# the avatar is narrower across the shoulders for her arm length than he is, so a hand that crosses the body has less far to go
for c_,sg_ in((1,1),(4,-1)):
    q_=((AK[:,0]>33.2)&(AK[:,0]<49.7)|(AK[:,0]>52.9)&(AK[:,0]<56.5));i_=AK[:,c_]*sg_;AK[q_,c_]=(sg_*(i_-.17*S((i_-.02)/.32)*(1-S((i_-.62)/.24))))[q_]
o=[]
for c,tol in(([1],7.),([2,3],2.6),([4],9.),([5],6.),([6],.035)): q,n_=key(BK[:,0],BK[:,c],tol,.16,3.5);o.append(q)
yaw,lean,fwd,hy,pit,cr=np.hstack(o).T.copy();R,nr=arc(AK[:,0],AK[:,1:4],.10);Lh,nl=arc(AK[:,0],AK[:,4:7],.10);print('arm poses',len(AK),'->',nr,nl)
BT=.4494;P0=.22;ph=(t-P0)/BT;beat=lambda p=0:np.sin(2*np.pi*ph+p)
# while he stands with his hands in his pockets he only lives a little; the groove creeps in before the dance starts
quiet=1-S((t-9)/3)+ramp(124.8,125.3,128,128.4);groove=.35*ramp(8,12,18.3,18.6)+.5*ramp(30.3,30.6,32.7,33.1)+.35*ramp(62.7,63,65.8,66)+.4*ramp(118.6,118.8,119.6,119.8)+.2*ramp(28.2,28.4,29.4,29.6)
hy+=quiet*(1.6*np.sin(2*np.pi*.13*t)+.8*np.sin(2*np.pi*.31*t+1));pit+=quiet*1.0*np.sin(2*np.pi*.19*t+2)+groove*5*np.maximum(0,beat(1.2))
upright=1-ramp(107.95,108.15,111.2,111.5);lean=lean*1.28;fwd=fwd*(1+.25*upright);cr=cr*(1.3-.95*ramp(101.4,101.7,105.2,105.4)-.6*ramp(128.4,128.6,140,141))
cr=cr+groove*.03*(1+beat(-.4))/2;br=np.sin(2*np.pi*33*t/L)
yaw=g(yaw,1.5);lean=g(lean,1.7);fwd=g(fwd,1.6);hy=g(hy,1.7);pit=g(pit,1.7);cr=g(cr,1.3)
for q in(R,Lh): q*=np.minimum(1,.985/np.linalg.norm(q,axis=1))[:,None]
wm=ramp(101.7,101.9,105.2,105.4);R=soft(swing(calm(g(R,1.25)*(1-wm[:,None])+g(R,.8)*wm[:,None],7.5+3.5*wm)));Lh=soft(swing(calm(g(Lh,1.25),7.5)))
def hang(x,sg):                      # a hanging hand sits at the side of the thigh, not in front of the crotch
    y_=np.radians(g(yaw,1.5));sx,sz=sg*np.cos(y_),-sg*np.sin(y_);la=x[:,0]*sx+x[:,2]*sz;w=S((-.55-x[:,1])/.22)*S((la+.20)/.16)*(1-S((np.abs(x[:,2]*np.cos(y_)+x[:,0]*np.sin(y_))-.30)/.14))
    d=g(w*np.log1p(np.exp((.20-la)/.04))*.04,1.5);x=x.copy();x[:,0]+=d*sx;x[:,2]+=d*sz;return x
R=hang(R,-1);Lh=hang(Lh,1)
pit=np.where(pit<0,pit*1.55,pit);pit=np.clip(pit+ramp(42.95,43.25,43.4,43.75)*-12+ramp(51.2,51.48,51.58,51.9)*-20+ramp(84.45,84.68,84.95,85.2)*-16+ramp(92.25,92.4,92.8,93.1)*-8,-42,80);pit=g(pit,1.6);hy=np.clip(hy-yaw,-68,68)+yaw;yaw0=yaw.copy();q_=swing(np.stack([yaw,lean,fwd],1),4.2,.62,.032);yaw,lean,fwd=q_.T;q_=swing(np.stack([hy,pit],1),3.4,.62,.036);hy,pit=q_.T
# the hips turn less than the chest for quick twists, but follow all the way for real turns
slow=g(yaw0,9);hip=slow+np.clip((yaw0-slow),-60,60)*.45;hip=g(yaw0+np.clip(hip-yaw0,-32,32),1.5)
mw=S((t-69.0)/.3)*(1-S((t-72.95)/.35));hip=hip*(1-mw)+(-84)*mw                       # moonwalk: legs side on, chest opened towards the front
exec(open('steps.py').read())
exec(open('moon.py').read())
# floor section: hips off the ground, tipping right over into a forward roll, then sitting, turning and getting up
f0=tab([(0,1,0,0),(107.6,1,0,0),(107.9,1,0,-.4),(108.1,.97,8,-.4),(108.25,.86,52,-.34),(108.4,.86,112,-.18),(108.55,.80,140,-.02),(108.7,.66,176,.12),(108.85,.27,254,.30),(109,.165,318,.36),(109.15,.16,350,.34),(109.3,.17,360,.30),(109.75,.17,360,.24),(109.9,.18,360,.22),(110.05,.17,360,.2),(110.35,.165,360,.12),(110.5,.165,360,.08),(110.65,.2,360,.04),(110.8,.3,360,0),(110.95,.42,360,-.04),(111.1,.5,360,-.04),(111.25,.6,360,0),(111.4,.86,360,0),(111.55,.97,360,0),(E,1,360,0)])
RH,RP,RZ=g(f0,.9).T;expl=ramp(107.85,108.05,111.45,111.65)
free=g(ramp(108.18,108.38,108.92,109.32),1);sit=g(ramp(109.0,109.15,110.7,110.95),.8);out=g(ramp(109.0,109.15,110.3,110.5),1)
# legs through the roll, from each hip joint, body upright: across, down, forward
lg=tab([(0,-.05,-.97,-.05,.05,-.97,-.05),(108.25,-.05,-.97,-.05,.05,-.9,.15),(108.4,-.04,-.84,.0,.1,-.5,.4),(108.55,-.04,-.74,.2,.1,-.42,.48),(108.7,-.05,-.62,.42,.1,-.4,.52),(108.85,-.1,-.42,.62,.08,-.5,.78),(109,-.24,-.22,.46,.12,.1,.94),(109.15,-.24,-.12,.4,.2,-.1,.6),(E,-.24,-.12,.4,.2,-.1,.6)])
# crouches in the side lunges come from the bent leg: he sinks over it
sway=tab([(0,0),(101.5,0),(101.95,.1),(102.4,.2),(102.7,.08),(103,.12),(103.2,.02),(103.45,.08),(103.75,.1),(104.1,.02),(104.35,.05),(104.65,.06),(104.95,.02),(105.3,0),(111.6,0),(111.75,.05),(111.95,.12),(112.15,0),(112.45,-.2),(112.6,0),(112.8,.16),(112.95,.16),(113.05,0),(113.2,-.16),(113.4,-.16),(113.5,0),(113.65,.16),(113.85,.16),(113.95,0),(114.25,-.12),(114.4,-.1),(114.55,0),(114.7,.1),(114.85,0),(115.15,-.12),(115.3,-.12),(115.45,0),(115.75,.14),(115.9,.14),(116.05,0),(122.1,0),(122.35,.05),(122.5,0),(122.8,-.05),(122.95,0),(123.15,.06),(123.4,0),(E,0)])[:,0]
low=tab([(0,0),(111.55,0),(111.75,.16),(111.95,.26),(112.15,.3),(112.3,.12),(112.45,.2),(112.6,.24),(112.8,.24),(112.95,.22),(113.05,.22),(113.25,.24),(113.5,.23),(113.75,.24),(113.95,.22),(114.1,.16),(114.25,.12),(114.4,.14),(114.55,.2),(114.7,.1),(114.85,.18),(115,.18),(115.15,.14),(115.3,.18),(115.45,.24),(115.75,.2),(115.9,.22),(116.05,.32),(116.2,.16),(116.35,.01),(E,0)])[:,0]
low=low*(1-.5*ramp(112.35,112.6,115.75,115.98))*(1-.55*ramp(111.5,111.75,115.4,115.8)-.2*ramp(115.4,115.8,116.3,116.4));cr=np.clip(cr+g(low,2.6),0,.6)*(1-.28*ramp(61.9,62.1,62.8,63.2))
exec(open('floor.py').read())
RR=lambda *a:g(np.clip(sum(ramp(*q) for q in a),0,1),.8);I=lambda a,b:(a-.07,a+.05,b-.05,b+.07)
fistR=RR(I(37.6,37.85),I(38.55,38.75),I(33.9,34.6),I(34.7,36.6),I(71.35,71.7),I(40.4,40.55),I(43.1,46.9),I(50.95,53.0),I(77.6,77.75),I(63.5,63.7),I(35.3,35.45),I(36.2,37.1),I(27.7,28.1),I(33.85,33.95),I(34.3,34.7),I(39.95,40.4),I(43.7,45),I(47.8,48.2),I(50.95,51.65),I(52.9,54.4),I(55.0,55.1),I(60.7,61.2),I(62.65,62.9),I(66.05,66.2),I(71.3,72.9),I(81.5,82.3),I(82.8,84),I(88,88.2),I(90.35,91),I(95.15,95.25),I(105.6,106.2),I(106.7,107),I(108.05,108.15),I(117.2,118.2),I(119,119.7),I(121.25,121.8),I(128.8,129.6))
fistL=RR(I(37.6,37.85),I(38.55,38.75),I(33.6,33.7),I(46.4,47.1),I(71.35,71.7),I(43.1,46.3),I(51.5,52.7),I(35.7,36.5),I(79.4,79.6),I(27.7,28.1),I(33.5,34.6),I(39.95,40.7),I(46.4,46.9),I(47.8,48.2),I(52.9,54.5),I(56.2,56.3),I(60.0,60.05),I(62.65,62.9),I(66.4,66.5),I(71.3,72.9),I(76.1,76.6),I(79.4,79.7),I(81.5,82.5),I(83.4,84.1),I(85.4,86.3),I(90.35,90.9),I(96.35,96.65),I(98,98.1),I(105.4,106.1),I(117.35,118.3),I(119,119.7),I(121.25,121.8),I(128.8,129.6))
ptR=RR(I(34.0,34.25),I(35.5,35.65));ptL=RR(I(35.05,35.15),I(35.95,36.05),I(66.55,66.65),I(73.1,74.75),I(109.08,109.84))
flR=RR(I(26.2,27.4),I(28.2,30.2),I(33.72,33.78),I(38.05,38.2),I(47.4,47.7),I(48.4,50.8),I(63.8,65.6),I(69.3,71.2),I(75.05,75.12),I(77.8,78.3),I(80.3,80.55),I(88.5,89.85),I(94,94.4),I(95.3,95.9),I(98.5,99),I(99.2,101.3),I(108.2,108.8),I(116.15,117.1),I(118.7,118.95),I(119.8,120.2),I(120.6,120.9))
flL=RR(I(26.2,27.4),I(28.2,30.2),I(38.05,38.2),I(40.75,41.15),I(47.4,47.7),I(50.2,50.7),I(52.15,52.45),I(58.9,59),I(61.6,61.9),I(69.3,71.2),I(78.2,78.6),I(78.8,79.05),I(80.6,80.7),I(88.5,89.85),I(94,94.4),I(98.15,98.25),I(101.6,105.3),I(108.2,108.8),I(118.7,118.95),I(120.2,120.3),I(120.6,120.9))
upR=RR(I(28.2,30.2),I(33.72,33.78),I(47.5,47.72),I(78.5,78.6),I(80.35,80.55),I(95.85,96),I(98.45,98.55),I(118.72,119.7));upL=RR(I(28.2,30.2),I(40.75,40.85),I(47.5,47.72),I(50.2,50.45),I(52.15,52.45),I(61.62,61.7),I(98.15,98.25),I(118.72,119.7))
fcR=RR(I(88.5,89.9),I(94,94.4));fcL=fcR
# elbows lifted out to the side: hands on hips, chicken wings, arms framing the head
I0=I;I=lambda a,b:(a-.16,a+.06,b-.06,b+.16)
elR=RR(I(43.7,44.0),I(47.2,47.4),I(55.15,55.55),I(34.3,34.55),I(43.75,44),I(46.05,46.7),I(47.2,47.45),I(57.85,58.25),I(59.5,59.9),I(62.8,63.1),I(64.15,64.25),I(65.5,65.6),I(77.6,77.85),I(78.2,78.45),I(78.8,79.05),I(80.6,80.7),I(82.8,83.7),I(85,88.05),I(90.95,91.2),I(93.65,93.9),I(98.05,98.4),I(101.85,101.97),I(102.75,102.87),I(103.65,103.77),I(104.55,104.67),I(116.75,117.05),I(118.4,118.5),I(119.75,119.95))
elL=RR(I(33.3,33.4),I(54.55,54.7),I(55.75,55.85),I(47.15,47.35),I(33.25,33.6),I(52,52.08),I(55.6,56),I(56.65,56.75),I(59.5,59.9),I(62.8,66.05),I(75.95,76.05),I(78.2,78.45),I(80.6,81.45),I(82.7,82.95),I(83.45,83.7),I(84.95,85.3),I(86.6,87.1),I(87.6,88.05),I(93.65,93.9),I(105.4,105.45),I(112.4,116.0),I(116.0,117.2),I(118.4,118.5),I(119.75,120),I(120.95,121.2),I(123,123.3),I(124,124.2))
elR=g(elR,3);elL=g(elL,3)
exec(open('shoulders.py').read())
wrap=win((35.74,35.88,1),(36.2,36.48,.8),(36.58,36.86,1),(41.38,42.36,1),(47.78,47.98,1))   # hugging himself: the hands lie flat round his sides
Te=L-.55
# hands resting on the tops of his thighs whenever he is just standing there
rest=g(np.clip(ramp(-2,-1,18.35,18.62)+ramp(20.9,21.4,25.55,25.85)+ramp(Te-.45,Te+.1,200,201),0,1),1.5)
exec(open('hands_apply.py').read())
exec(open('head.py').read())
exec(open('run.py').read())
M=np.column_stack([yaw,lean,fwd,hy,pit,R,Lh,hip,np.zeros(N),upR,upL,np.zeros(N),ptR,fistR,fistL,br*np.clip(quiet,0,1),RH,RP,np.zeros(N),np.zeros(N),g(sway,2.6),RZ,np.zeros(N),free,-lg[:,3],lg[:,4],lg[:,5],-lg[:,0],lg[:,1],lg[:,2],sit,out,(45*free*(1-S((t-108.95)/.15))+8*free)+20*np.clip(lh+rh,0,.3)/.3*0,ptL,expl,flR,flL,rx,rh,rz,lx,lh,lz,cr,fcR,fcL,elR,elL,bx,bz,fyR,fyL,rest,-Lk[:,0],Lk[:,1],Lk[:,2],-Rk[:,0],Rk[:,1],Rk[:,2],drR,drL,heR,heL,croll*(1-S((t-128.4)/.3)),shR,shL,wrap,hroll*(1-S((t-128.3)/.3)),hpit*(1-S((t-128.3)/.3)),HANDS,hroll_*(1-S((t-128.2)/.3))])
m0=M[0].copy();m0[21]+=360;m0[[0,3,11,54,55]]-=360;q=S((t-(E-.3))/.3)[:,None];M=M*(1-q)+m0*q
json.dump({'fps':fps,'stride':M.shape[1],'length':L,'data':[round(float(x),4) for x in M.ravel()]},open('/mnt/user-data/outputs/NapoleonDance/napoleon_motion.json','w'));print(M.shape,np.isnan(M).any())
v=np.linalg.norm(np.diff(R,axis=0),axis=1)*fps;print('fastest right hand',np.round(np.sort(v)[-5:],1),'arm lengths a second at',np.round(t[np.argsort(v)[-5:]],1))
