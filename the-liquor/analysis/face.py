import json,numpy as np
from scipy.ndimage import gaussian_filter1d as G
from scipy.interpolate import PchipInterpolator as Pc
L=59.8;fps=48;n=int(round(L*fps));t=np.arange(n)/fps
A=[a.split() for l in open('mouth.txt') if l[0]!='#' for a in l.strip().split('|') if a.strip()];A=[(float(a),b,float(c)) for a,b,c in A]
say=[]
from scipy.signal import butter,sosfiltfilt
x=sosfiltfilt(butter(3,[280,3600],'bandpass',fs=16000,output='sos'),np.load('aud.npy')).astype('f4');x=np.concatenate([x,np.zeros(32000,'f4')]);k=int(16000*.05);env=np.sqrt(np.convolve(x**2,np.hanning(k)/np.hanning(k).sum(),'same')+1e-9);db=20*np.log10(np.interp(t,np.arange(len(x))/16000,env))
loud=np.convolve(db>np.percentile(db,97)-26,np.ones(9)/9,'same')>.25;say=[(t[i],t[i]+1/fps) for i in np.where(loud&(t<52.55)&((t<14.3)|(t>16.5)))[0]]
sp=np.zeros(n)
for a,b in say: sp[(t>=a-1e-4)&(t<b-1e-4)]=1
lo,hi=np.percentile(db[sp>0],[18,93]);e=np.clip((db-lo)/(hi-lo),0,1.1)*sp
# vowel colour from the sound itself (bright = spread lips, dark = round lips)
fr=np.array([np.abs(np.fft.rfft(x[max(0,int(u*16000)-256):max(0,int(u*16000)-256)+512]*np.hanning(512),1024)) if int(u*16000)+256<len(x) else np.zeros(513) for u in t]);f=np.fft.rfftfreq(1024,1/16000)
b=lambda a,c:np.log(fr[:,(f>=a)&(f<c)].mean(1)+1e-5);f2=b(1500,2600)-b(700,1200);hiss=b(4500,7500)-b(300,2500);opn=b(550,1000)-b(200,450)
z=lambda q:(q-np.mean(q[sp>0]))/np.std(q[sp>0]);f2,hiss,opn=[G(z(q),1.2) for q in(f2,hiss,opn)]
sig=lambda q:1/(1+np.exp(-q*1.8));sh=['aa','E','ih','oh','ou'];M=np.zeros((n,5));o=sig(opn);sprd=sig(f2)
M[:,0]=o*(1-.45*sprd);M[:,1]=o*sprd*.7;M[:,2]=(1-o)*sprd*.75;M[:,3]=o*(1-sprd)*.35;M[:,4]=(1-o)*(1-sprd)*.8;M*=(G(e,.8)**.8)[:,None]*.85;M*=(1-.6*sig(hiss*1.5-1))[:,None]
# where his mouth can be seen, that wins; the sound still supplies the flutter in between
B=np.zeros((n,5));wa=np.zeros(n);tee=np.zeros(n);sm=np.zeros(n);cl=np.zeros(n);wt=np.zeros(n)
for a,s,v in A:
    g=np.exp(-.5*((t-a)/.062)**2);wt=np.maximum(wt,g)
    if s in sh: B[:,sh.index(s)]=np.maximum(B[:,sh.index(s)],v*g)
    elif s=='W': wa=np.maximum(wa,v*np.exp(-.5*((t-a)/.1)**2))
    elif s=='t': tee=np.maximum(tee,v*np.exp(-.5*((t-a)/.085)**2));B[:,2]=np.maximum(B[:,2],.35*v*g)
    elif s=='s': sm=np.maximum(sm,v*np.exp(-.5*((t-a)/.13)**2))
    else: cl=np.maximum(cl,v*g)
wt*=.8;M=M*(1-wt)[:,None]+B*np.maximum(wt/.8,0)[:,None];M*=(1-wa)[:,None]*(1-.92*cl)[:,None]*(1-.75*tee)[:,None]*(1-.6*sm)[:,None];M=G(M,.7,axis=0)
# lips meet for m, b and p: short dips in loudness while he is talking
dip=np.clip((G(e,6)-G(e,.7)-.16)/.2,0,1)*sp*(1-wt/.8*.6);M*=(1-.7*dip)[:,None]
op=np.clip(M.sum(1)+wa,0,1);M/=np.maximum(1,M.sum(1)/1.02)[:,None]
R=np.array([list(map(float,l.split())) for l in open('expr.txt') if l[0]!='#']);ex=np.clip(G(np.stack([Pc(R[:,0],R[:,i])(np.clip(t,R[0,0],R[-1,0])) for i in range(1,10)],1),2,axis=0),-1,1);wide,sq,asym,sad,lid,gx,gy,smile,frown=ex.T
w=np.clip((t-(L-.35))/.33,0,1);w=w*w*(3-2*w)
rng=np.random.default_rng(5);fl=np.zeros((n,2));u=0
while u<n: v=u+int(rng.uniform(.5,1.6)*fps);fl[u:v]=rng.normal(0,[.08,.05]);u=v
fl=G(fl,1,axis=0);gx=gx+fl[:,0];gy=gy+fl[:,1];bl=np.zeros(n);s=lambda q:np.clip(q,0,1)**2*(3-2*np.clip(q,0,1))
for q in [(.5,.12),1.9,3.4,(4.85,.10),6.15,7.3,8.75,(10.3,.06),11.35,12.6,14.05,16.55,17.5,18.55,19.85,20.45,21.5,(22.62,.10),24.45,25.05,26.95,27.8,(28.62,.2),31.55,32.6,33.65,34.9,36.5,37.3,(38.18,.14),39.2,40.2,41.2,43.05,44.15,45.3,(46.5,.05),47.2,48.42,49.15,50.75,51.95,57.45,58.25,59.2]:
    q,h=q if isinstance(q,tuple) else (q,.035);d=t-q;bl=np.maximum(bl,s((d+.075)/.075)*(1-s((d-h)/.13)))
o1=1-bl;idle=1-np.clip(G(e,5)*1.6,0,1);sm=np.maximum(sm,smile*.7*(1-.5*op));Tt=tee*(1-.6*op)
C={'vrc.v_aa':M[:,0],'mouth_wa':wa,'vrc.v_e':M[:,1],'vrc.v_ih':M[:,2],'vrc.v_oh':M[:,3],'vrc.v_ou':M[:,4],'mouth_I_1':np.maximum(Tt,.55*np.clip(sm-.6,0,1)/.4*(1-op)),'mouth_angry':np.clip(.7*tee*(1-smile)+.5*wa+.25*sq,0,1),'mouth_smile_1':sm*(1-.35*tee),'mouth_Λ_1':np.clip(frown*1.6,0,1)*idle*(1-op),
'eye_brink_1':np.maximum(bl,np.clip(.45*lid+.24*sq,0,.6)),'eye_brink_1_R':.28*asym*o1,'eye_surprise':wide*o1*.9,'eye_surprise_L':.5*asym*o1*(1-wide),'eyelid_middle_up':wide*o1,'eyelid_middle_up_L':.8*asym*o1*(1-wide),'lower_eyelid_down_1':.8*wide*o1,'eye_small':.25*wide*o1,'eye_angry':sq*o1,'eye_angry_R':asym*o1*(1-sq),'eyelid_inner_down':.5*sq*o1,'lower_eyelid_up_2':np.clip(.6*sq+.45*smile,0,1)*o1,'eye_sad':.7*sad*o1,'eye_tare_3':.8*sad*o1,
'eyebrow_up':wide*(1-.6*sq),'eyebrow_up_L':asym*(1-wide),'eyebrow_angry_1':sq,'eyebrow_angry_1_R':asym*(1-sq),'eyebrow_sad_1':sad,'eye_look_L':np.clip(gx,0,1),'eye_look_R':np.clip(-gx,0,1),'eye_look_up':.35*np.clip(gy,0,1),'eye_look_down':.45*np.clip(-gy,0,1),'*eye_jitome_3':1-np.clip(np.maximum(wide,.8*asym),0,1),'*eyebrow_down':1-np.clip(np.maximum(wide,.6*sad),0,1)}
for k in C: C[k]=C[k]*(1-w)+C[k][0]*w
json.dump({'fps':fps,'length':L,'rows':n,'names':list(C),'data':np.concatenate([np.round(np.clip(v,0,1)*100,1) for v in C.values()]).tolist()},open('/mnt/user-data/outputs/TheLiquor/liquor_face.json','w'),separators=(',',':'),ensure_ascii=False)
print(n,len(C),'open while speaking %.2f, while silent %.2f'%(op[sp>0].mean(),op[sp==0].mean()));print('loop',L)
