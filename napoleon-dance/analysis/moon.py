# moonwalk: one foot is up on its toes and holds him while the other slides back flat past it; then they swap
heR=np.zeros(N);heL=np.zeros(N);ends=[(70.30,1),(70.70,0),(71.10,1),(71.50,0),(71.92,1),(72.38,0),(72.80,1)];T0,T1=69.25,73.12     # when each slide lands, 1 = left foot
bw=lambda q:float(np.interp(q,t,Y));dX=(bw(72.80)-bw(70.30))/6;X0=bw(70.30)+.20
zb=lambda q:float(np.interp(q,t,Zd))
px=[np.zeros(N),np.zeros(N)];pH=[np.zeros(N),np.zeros(N)];he=[np.zeros(N),np.zeros(N)];TOE=52.;UP=.125
# before it starts: right foot flat, left foot on its toe beside it, then the knee comes up
px[0][:]=X0-dX;px[1][:]=X0-dX-.02
pre=S((t-69.25)/.12)*(1-S((t-70.02)/.24));kick=S((t-69.70)/.16)*(1-S((t-70.02)/.20));he[1]=TOE*pre*(1-.45*kick);pH[1]=UP*pre+.24*kick
st=70.04
for n_,(e_,f_) in enumerate(ends):
    a_=st if n_==0 else ends[n_-1][0]+.05;o_=1-f_;u=S((t-a_)/(e_-a_));x0=px[f_].copy();px[f_]=np.where(t>=a_,x0+(X0+dX*n_-x0)*u,x0)           # slides back flat
    if n_: sw_=S((t-ends[n_-1][0]+.06)/.14);he[f_]=np.where(t>=ends[n_-1][0]-.06,he[f_]*(1-sw_),he[f_]);pH[f_]=np.where(t>=ends[n_-1][0]-.06,pH[f_]*(1-sw_),pH[f_])   # heel drops as it takes over the slide
    pop=S((t-e_+.07)/.14)                                                                                                                       # and up on the toe once it is behind
    if n_<len(ends)-1: he[f_]=np.where(t>=e_-.07,TOE*pop,he[f_]);pH[f_]=np.where(t>=e_-.07,UP*pop,pH[f_])
last=1-ends[-1][1];dn=S((t-72.80)/.16);he[last]*=np.where(t>72.8,1-dn,1);pH[last]*=np.where(t>72.8,1-dn,1)
for s_,(x,z,h,yw,hh) in enumerate(((rx,rz,rh,fyR,heR),(lx,lz,lh,fyL,heL))):
    sg=-1 if s_==0 else 1;k0,k1=np.searchsorted(t,T0-.30-.12*s_),np.searchsorted(t,T1+.34+.14*s_);A=(x[k0],z[k0],yw[k0],h[k0]);B=(x[k1],z[k1],yw[k1],h[k1]);zz=np.interp(t,t,Zd)*0+zb(71)+sg*.105
    a0,b0_=t[k0],T0-.02+.08*s_;a1,b1=T1+.02+.14*s_,t[k1];ui,uo=S((t-a0)/(b0_-a0)),S((t-a1)/(b1-a1));mi=(t>=a0)&(t<=b1)
    ax=-.055*np.sin(np.radians(he[s_]))                                 # up on the toe the ankle comes forward over it
    nx=(A[0]+(px[s_]+ax-A[0])*ui)*(1-uo)+B[0]*uo;nz=(A[1]+(zz-A[1])*ui)*(1-uo)+B[1]*uo;nh=pH[s_]*ui*(1-uo)+.10*np.sin(np.pi*np.clip((t-a0)/(b0_-a0),0,1))*(ui<1)+.11*np.sin(np.pi*np.clip((t-a1)/(b1-a1),0,1))*(uo>0)
    ny=(A[2]+(-84-A[2])*ui)*(1-uo)+B[2]*uo
    x[mi]=nx[mi];z[mi]=nz[mi];h[mi]=nh[mi];yw[mi]=ny[mi];hh[:]=he[s_]*ui*(1-uo)*mi
mz=S((t-68.9)/.4)*(1-S((t-73.2)/.5));bx=bx*(1-mz)+(Y+.02)*mz;bz=bz*(1-mz)+zb(71)*mz
cr=cr*(1-mz)+(.075+.035*np.cos(2*np.pi*(t-70.30)/.41)**2+.08*kick)*mz    # smooth and low, no hopping
