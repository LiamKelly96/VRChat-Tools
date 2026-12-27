exec(open('stage.py').read())
# feet: each one is planted on the floor until he really steps. The marks give each foot relative to his middle, so when a planted
# foot "moves" in the marks it is his body that travelled. A search finds the calmest set of steps that still matches every pose.
F=np.array(rd('keys_feet.txt'));F=F[F[:,0]<=128.44]
for a_,b_,m_ in((111.65,112.2,.84),(112.35,116.1,.74),(122.3,123.35,.80),(103.1,105.2,.86)): q_=(F[:,0]>=a_)&(F[:,0]<=b_);F[q_,1]=np.clip(F[q_,1],-m_,m_);F[q_,3]=np.clip(F[q_,3],-m_,m_)   # as wide as these legs can stand
ft=F[:,0];at=lambda x,q:np.interp(q,t,x)
hk=np.radians(at(hip,ft));lat=np.stack([np.cos(hk),-np.sin(hk)],1)            # his own left-right line on the floor (x right, z to the viewer)
rel=np.zeros((len(F),2,2));rel[:,0,0]=F[:,1];rel[:,1,0]=F[:,3];rel[:,0,1]=np.sin(hk)*.17;rel[:,1,1]=-np.sin(hk)*.17;Yk=at(Y,ft);Zk=at(Zd,ft)
H_=np.where(F[:,[2,4]]<.045,0,F[:,[2,4]])
for i in range(len(F)):                                                         # two feet cannot stand in the same spot
    d=rel[i,1]-rel[i,0];n=np.linalg.norm(d)
    if n<.24 and not 107.7<ft[i]<111.8: q=lat[i]*.24;m=rel[i].mean(0);rel[i,0]=m-q/2;rel[i,1]=m+q/2
lock=(ft>107.7)&(ft<111.6)|(ft<9)|(ft>126)
beam=[(0.,rel[0,0]*1.,rel[0,1]*1.,0.,(0,0),None)];hist=[]
for k in range(1,len(F)):
    new={};dt=ft[k]-ft[k-1];r_=rel[k]
    for bi,(c,wR,wL,b,mv,_) in enumerate(beam):
        w=[wR,wL];yk=Yk[k];cR=wR[0]-r_[0,0];cL=wL[0]-r_[1,0];bs={yk} if lock[k] else set(np.round([cR,cL,(cR+cL)/2,yk,(cR+yk)/2,(cL+yk)/2,b+yk-Yk[k-1]],2))
        for nb in bs:
            if not lock[k] and (abs(nb-yk)>.42 or abs(nb-b-(yk-Yk[k-1]))>max(.30,1.5*dt)): continue
            for a in range(4):
                m=[a&1,a>>1];cc=c+.45*(nb-yk)**2+.16*(nb-b-(yk-Yk[k-1]))**2;nw=[]
                for s_ in(0,1):
                    want=np.array([nb+r_[s_,0],Zk[k]+r_[s_,1]]);up=H_[k,s_]>0
                    if up or lock[k] and np.linalg.norm(want-w[s_])>.02: nw.append(want);m[s_]=1
                    elif m[s_]: nw.append(want);cc+=.024+.030*(mv[s_] and H_[k-1,s_]==0)*(dt<.3)
                    else: e=want-w[s_];nw.append(w[s_]);cc+=1.5*e[0]**2+.8*e[1]**2
                if a==3 and not lock[k]: cc+=.03
                key_=(round(nw[0][0],1),round(nw[1][0],1),round(nb,1),round(nw[0][1]*4),round(nw[1][1]*4),m[0],m[1]);
                if key_ not in new or new[key_][0]>cc: new[key_]=(cc,nw[0],nw[1],nb,tuple(m),bi)
    hist.append(beam);beam=sorted(new.values(),key=lambda x:x[0])[:220]
hist.append(beam);i=0;path=[]
for k in range(len(F)-1,-1,-1): q=hist[k][i];path.append(q);i=q[5]
path=path[::-1];W=np.array([[p[1],p[2]] for p in path]);Bm=np.array([p[3] for p in path]);MV=np.array([p[4] for p in path])
bx=g(Pc(ft,Bm)(np.clip(t,ft[0],ft[-1])),2.9+1.6*(0));bz=Zd.copy();feet=[];hts=[];yws=[];land=np.zeros(N);air=[];cnt=0
for s_ in(0,1):
    pos=np.zeros((N,2));h=np.zeros(N);yw=np.zeros(N);cur=W[0,s_];cy=0.;pos[:]=cur;last=0.;gone=False
    for k in range(1,len(F)):
        if MV[k,s_] or H_[k,s_]>0 or H_[k-1,s_]>0:
            a,b=ft[k-1],ft[k]
            if b-a>.3 and H_[k,s_]==0: m=(a+b)/2;a,b=m-.14,m+.14
            elif H_[k-1,s_]==0 and not MV[k-1,s_]: a=max(last,a-.08)           # room to take the step a little earlier rather than snapping
            m=(t>a)&(t<b);u=(t[m]-a)/(b-a);A,Bp=W[k-1,s_],W[k,s_];d=np.linalg.norm(Bp-A);ny=float(at(hip,b))
            pos[m]=A+(Bp-A)*S(u)[:,None];up=0 if lock[k] and 107<b<112 else min(.15,.045+.16*d)
            h[m]=H_[k-1,s_]+(H_[k,s_]-H_[k-1,s_])*S(u)+up*np.sin(np.pi*u)**.8*(1 if H_[k-1,s_]+H_[k,s_]<.12 else .3);yw[m]=cy+(ny-cy)*S(u)
            m=t>=b;pos[m]=Bp;h[m]=H_[k,s_];yw[m]=ny;cy=ny;last=b;cnt+=1
            if H_[k,s_]==0: land+=np.where(t>=b,np.clip(d,.1,.6)*np.exp(-(t-b)/.09)*np.minimum(1,(t-b)/.04),0)
        elif abs(cy-at(hip,ft[k]))>30:                                           # turning on the spot: the planted foot pivots
            ny=float(at(hip,ft[k]));m=(t>=ft[k-1])&(t<ft[k]);yw[m]=cy+(ny-cy)*S((t[m]-ft[k-1])/(ft[k]-ft[k-1]));m=t>=ft[k];yw[m]=ny;cy=ny
    feet.append(pos);hts.append(h);yws.append(yw)
print('steps',cnt,'was',int(sum((np.abs(np.diff(F[:,c]))>.01).sum() for c in(1,3))),'body travels',bx.min().round(2),bx.max().round(2),'match error',np.sqrt(np.mean([(Bm[k]+rel[k,s_,0]-W[k,s_,0])**2 for k in range(len(F)) for s_ in(0,1)])).round(3))
(rx,rz),(lx,lz)=feet[0].T.copy(),feet[1].T.copy();rh,lh=hts;fyR,fyL=yws
# his weight goes over the foot that is down, and his knees give a little on every landing
up_=lambda h:np.clip(h/.08,0,1);mid=(rx+lx)/2;stand=np.where(rh<lh,rx,lx);wt=g(np.abs(up_(rh)-up_(lh)),2.5)
fl_=1-ramp(107.5,107.8,111.7,112);bx+=g((stand-mid)*wt*.3,2)*fl_;cr=cr+g(np.clip(land,0,.6)*.075,1)*fl_*(t<128.3)
