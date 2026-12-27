# every hand he shows in the 720p clip: finger shape, where the fingers point and which way the palm faces (picture directions)
SH={'-':(.15,.1,0),'R':(.10,.22,0),'L':(.55,0,0),'F':(1,0,0),'O':(0,.82,0),'S':(0,1,0),'P':(0,0,1)};PN=dict(f=(0,0,1),b=(0,0,-1),u=(0,1,0),d=(0,-1,0),l=(-1,0,0),r=(1,0,0))
ht=[];hv=[]
for l in open('hands.txt'):
    a_=l.strip().split('|')
    if len(a_)<3: continue
    row=[]
    for q in a_[1:]:
        q=q.split();s_=SH[q[0]]
        if len(q)>1: d_=np.array(list(map(float,q[1:4])));d_/=np.linalg.norm(d_);row+=[*s_,*d_,*PN[q[4]],1.]
        else: row+=[*s_,0,0,0,0,0,0,0.]
    ht.append(float(a_[0]));hv.append(row)
ht=np.array(ht);hv=np.array(hv)
for c0 in(3,13):                      # a hand with no direction of its own keeps its neighbour's, faded out, so nothing swings through nowhere
    ok_=hv[:,c0+6]>0;ix=np.arange(len(ht))
    for k in range(c0,c0+6): hv[:,k]=np.interp(ht,ht[ok_],hv[ok_,k])
HV=np.stack([Pc(ht,hv[:,k])(np.clip(t,ht[0],ht[-1])) for k in range(20)],1);HV=g(HV,1.5);on_=S((t-22.7)/.5)*(1-S((t-128.2)/.3))
HV[:,[9,19]]*=on_[:,None]*(1-rest[:,None])*(1-wrap[:,None])
nf=on_*(1-S((t-107.7)/.15)*(1-S((t-111.6)/.3)));mixh=lambda old,new:old*(1-nf)+new*nf
fistR=mixh(fistR,HV[:,0]);flR=mixh(flR,HV[:,1]);ptR=mixh(ptR,HV[:,2]);fistL=mixh(fistL,HV[:,10]);flL=mixh(flL,HV[:,11]);ptL=mixh(ptL,HV[:,12])
for q in(upR,upL,fcR,fcL,drR,drL): q*=1-on_
HANDS=np.column_stack([-HV[:,3],HV[:,4],HV[:,5],-HV[:,6],HV[:,7],HV[:,8],np.clip(HV[:,9],0,1),-HV[:,13],HV[:,14],HV[:,15],-HV[:,16],HV[:,17],HV[:,18],np.clip(HV[:,19],0,1)])
