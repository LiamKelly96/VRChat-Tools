import json,numpy as np
from scipy.ndimage import gaussian_filter1d as G
from scipy.interpolate import PchipInterpolator as Pc
L=134.5;fps=30;n=int(L*fps);t=np.arange(n)/fps
R=np.array([list(map(float,l.split())) for l in open('expr.txt') if l[0]!='#']);ex=np.clip(G(np.stack([Pc(R[:,0],R[:,i])(np.clip(t,R[0,0],R[-1,0])) for i in range(1,10)],1),2.5,axis=0),-1,1);wide,sq,asym,sad,lid,gx,gy,smile,frown=ex.T
rng=np.random.default_rng(11);s=lambda q:np.clip(q,0,1)**2*(3-2*np.clip(q,0,1))
# mouth breather: hangs a little open the whole time, a bit more when he is working hard, never sings along
A=json.load(open('/mnt/user-data/outputs/NapoleonDance/napoleon_motion.json'));M=np.array(A['data']).reshape(-1,A['stride']);sp=np.linalg.norm(np.gradient(M[:,5:11],axis=0),axis=1)*30;work=np.clip(G(sp,25)/6,0,1)
op=.13+.17*work+.035*np.sin(2*np.pi*t*.5+np.sin(t*.7))+.06*G(rng.normal(0,1,n),12)/.15*.3;op=np.clip(G(op,2),.06,.42)
bl=np.zeros(n);q=1.3
while q<L-.6:
    if not(39.9<q<40.5): d=t-q;bl=np.maximum(bl,s((d+.08)/.08)*(1-s((d-.04)/.15)))
    q+=rng.uniform(1.9,4.6)
fl=np.zeros((n,2));u=0
while u<n: v=u+int(rng.uniform(.7,2.2)*fps);fl[u:v]=rng.normal(0,[.07,.04]);u=v
fl=G(fl,1,axis=0);gx=gx+fl[:,0];gy=gy+fl[:,1];o1=1-bl
C={'vrc.v_aa':op*.75,'vrc.v_ih':op*.55,'mouth_Λ_1':np.clip(frown*1.5,0,1)*.6,'eye_brink_1':np.maximum(bl,np.clip(.52*lid+.2*sq,0,.55)),'eye_surprise':wide*o1*.9,'eyelid_middle_up':wide*o1,'eye_small':.2*wide*o1,'eye_angry':.6*sq*o1,'eye_angry_R':.5*asym*o1*(1-sq),'lower_eyelid_up_2':np.clip(.6*sq,0,1)*o1,'eye_sad':.6*sad*o1,'eyebrow_up':wide,'eyebrow_up_L':asym*(1-wide),'eyebrow_angry_1':.5*sq,'eyebrow_sad_1':sad,'eye_look_L':np.clip(gx,0,1),'eye_look_R':np.clip(-gx,0,1),'eye_look_up':.35*np.clip(gy,0,1),'eye_look_down':.45*np.clip(-gy,0,1),'*eye_jitome_3':1-np.clip(wide,0,1),'*eyebrow_down':1-np.clip(np.maximum(wide,.6*sad),0,1)}
w=s((t-(L-.35))/.33)
for k in C: C[k]=C[k]*(1-w)+C[k][0]*w
json.dump({'fps':fps,'length':L,'rows':n,'names':list(C),'data':np.concatenate([np.round(np.clip(v,0,1)*100,1) for v in C.values()]).tolist()},open('/mnt/user-data/outputs/NapoleonDance/napoleon_face.json','w'),separators=(',',':'),ensure_ascii=False);print('face',n,len(C),'mouth',op.min().round(2),op.max().round(2))
