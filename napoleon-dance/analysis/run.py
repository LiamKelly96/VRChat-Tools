# the exit: he bolts, really covers the ground, swings round in a wide turn and jogs back to where he started, ready to go again
from scipy.optimize import least_squares
t0=128.62;Te=L-.55                                                   # sets off / both feet back home
def course(p,full=False):
    tout,hret=p[0],p[1];tt=np.arange(t0,Te+1e-6,1/240);q=tt-t0
    v=p[2]*S((q+.04)/.75)*(1-S((tt-(Te-1.15))/1.1));hd=-90+(hret+90)*S((q-tout)/1.15)
    P=np.cumsum(np.stack([np.sin(np.radians(hd)),np.cos(np.radians(hd))],1)*v[:,None]/240,0)
    return (tt,v,hd,P) if full else P[-1]
sol=min((least_squares(lambda p:np.r_[course([p[0],p[1],4.7])],[a,-288.]) for a in(1.2,1.6,2.0)),key=lambda q:q.cost);tt,v,hd,P=course([*sol.x,4.7],True)
P=P-P[-1]*((tt-t0)/(Te-t0))[:,None];print('run: turns after %.2f s, comes back at %.0f deg, miss %.3f, furthest %.1f leg lengths'%(*sol.x,np.sqrt(sol.cost),np.linalg.norm(P,axis=1).max()))
b0=float(np.interp(t0,t,bx));z0=float(np.interp(t0,t,bz));P[:,0]+=b0*(1-S((tt-t0)/3.));P[:,1]+=z0*(1-S((tt-t0)/3.));pt=lambda q:np.array([np.interp(q,tt,P[:,0]),np.interp(q,tt,P[:,1])]);hv=lambda q:float(np.interp(q,tt,hd))
rn=(t>=t0);w=S((t-t0+.12)/.2)                                        # 0 = dance, 1 = run
hd30=np.interp(t,tt,hd);turn=S((t-(Te-.75))/.8);head=hd30+(-360-hd30)*turn;v30=np.interp(t,tt,v)*(t>=t0);sp_=np.clip(v30/4.7,0,1)
bx=np.where(rn,np.interp(t,tt,P[:,0]),bx);bz=np.where(rn,np.interp(t,tt,P[:,1]),bz)
# footfalls: quick and short at first, long at full speed, short again as he pulls up
falls=[];q=t0+.10;s_=0
while q<Te-.12: falls.append((q,s_));q+=.245+.05*(1-np.interp(q,tt,v)/4.7);s_=1-s_
falls+=[(Te-.02,s_),(Te+.2,1-s_)];W_=[[],[]]
for i,(q,s_) in enumerate(falls):
    sg=-1 if s_==0 else 1;st=.17 if i<len(falls)-2 else 9
    if i>=len(falls)-2: p=np.array([rel[0,s_,0],rel[0,s_,1]]);y=-360.
    else: m=min(q+st/2,Te);y=hv(m);y+=(-360-y)*float(S((m-(Te-.75))/.8));p=pt(m)-.04*np.array([np.sin(np.radians(hv(m))),np.cos(np.radians(hv(m)))])*np.interp(m,tt,v)/4.7+sg*(.075+.05*(1-np.interp(m,tt,v)/4.7))*np.array([np.cos(np.radians(y)),-np.sin(np.radians(y))])
    W_[s_].append((q,min(q+st,L+1),p,y,np.interp(min(q,Te),tt,v)/4.7))
for s_,(x,z,h,yw) in enumerate(((rx,rz,rh,fyR),(lx,lz,lh,fyL))):
    k0=np.searchsorted(t,t0-.12 if s_==0 else t0+.12);A=np.array([x[k0],z[k0]]);ta=t[k0];ya=yw[k0];first=True
    for q0,q1,p,y,vv in W_[s_]:
        q0=max(q0,ta+.06);m=(t>=ta)&(t<q0);u=(t[m]-ta)/(q0-ta);e=u+.10*np.sin(2*np.pi*u)*-1;x[m]=A[0]+(p[0]-A[0])*np.clip(e,0,1);z[m]=A[1]+(p[1]-A[1])*np.clip(e,0,1)
        h[m]=(.10+.32*vv*(not first)+.06*first)*np.sin(np.pi*u**.75)**1.2;yw[m]=ya+(y-ya)*S(u);m=(t>=q0);x[m]=p[0];z[m]=p[1];h[m]=0;yw[m]=y;A=p;ta=q1;ya=y;first=False
        m=(t>q0+.1)&(t<=q1)
        if q1<L: h[m]=.05*vv*S((t[m]-q0-.1)/(q1-q0-.1))                         # heel comes up as he pushes off
# swings start from the pushed-off height
    h[:]=np.where(rn,g(h,.6),h)
fq=np.array([q for q,_ in falls[:-2]]);ph_=np.interp(t,fq,np.arange(len(fq)));sw=np.cos(np.pi*(ph_-.35));amp=sp_*S((t-t0-.05)/.25)       # +1 right foot down
mix=lambda a,b,w:a*(1-w)+b*w
yaw=np.where(t>t0-.4,mix(yaw,head+9*sw*amp,w),yaw);hip=np.where(t>t0-.4,mix(hip,head-5*sw*amp,w),hip);look=g(head+(-22*S((t-t0-.3)/.5)*(1-turn))*(sp_>.2),4);hy=np.where(t>t0-.4,mix(hy,look,w),hy);pit=mix(pit,6+2*sp_,w*(t>t0-.4))
lead=np.gradient(v30)*fps;fl=27*sp_+14*np.clip(G(lead,3)/8,-1,1.2);fwd=mix(fwd,fl,w);lean=mix(lean,-9*sp_*np.sin(np.pi*np.clip((t-t0-sol.x[0])/1.15,0,1))*np.cos(np.radians(head)),w)
cr=mix(cr,.02+.05*sp_,w);bounce=np.cos(2*np.pi*(ph_-.85))
RHr=.93-.05*sp_+.028*bounce*sp_;RH=mix(RH,RHr,S((t-t0)/.2)*(1-S((t-Te+.35)/.4)));expl=np.maximum(expl,S((t-t0)/.2)*(1-S((t-Te+.35)/.4)))
yr_=np.radians(head);fx,fz=np.sin(yr_),np.cos(yr_);sx,sz=np.cos(yr_),-np.sin(yr_);back=S((t-(Te-.7))/.8)
for A_,sg,k in((R,-1,-1),(Lh,1,1)):
    q=k*sw*amp;f=.10+.52*q;y=-.60+.30*np.abs(q)*(q>0)+.06*(q<0)*np.abs(q);la=sg*(.30-.26*S(np.clip(q,0,1)))
    hd_=np.stack([f*fx+la*sx,y,f*fz+la*sz],1);home=np.array([sg*.06,-.84,.12])*np.ones((N,1));ww=(w*(t>t0-.4))[:,None];b_=back[:,None]
    A_[:]=A_*(1-ww)+(hd_*(1-b_)+home*b_)*ww
R=np.where(rn[:,None],g(R,1.2),R);Lh=np.where(rn[:,None],g(Lh,1.2),Lh);rf=g(ramp(t0-.05,t0+.15,Te-.8,Te-.5),1);fistR=np.maximum(fistR*(1-w),rf);fistL=np.maximum(fistL*(1-w),rf);elR=elR*(1-w);elL=elL*(1-w)
reach=[np.hypot(np.hypot(x-bx-sg*.15*np.cos(np.radians(head)),z-bz+sg*.15*np.sin(np.radians(head))),RH-h)[rn&(h<.02)&(t<Te-.3)].max().round(3) for x,z,h,sg in((rx,rz,rh,-1),(lx,lz,lh,1))];print('longest planted leg in the run',reach,'footfalls',len(falls))
