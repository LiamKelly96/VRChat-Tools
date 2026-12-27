# his path across the stage, in leg lengths from the middle, measured against the still background
from scipy.ndimage import median_filter as Med
C_=np.load('cam.npy');sh_=[(2.45,19.15,140,1),(22.95,30.27,140,1),(33.32,40.43,145,1),(40.52,46.98,330,0),(47.06,49.7,145,1),(49.76,50.6,400,0),(50.7,52.9,235,0),(52.97,58.55,145,1),(60.3,62.03,190,0),(62.1,64.95,145,1),(69.23,71.67,150,1),(73.33,83.72,145,1),(83.85,90.35,500,0),(90.45,91.55,250,0),(91.95,93.4,560,0),(93.52,97.25,145,1),(98,98.9,330,0),(101.65,105.23,145,1),(105.32,107.9,420,0),(107.98,112.18,145,1),(114.12,115.42,190,0),(115.98,119.66,145,1),(119.72,121.26,360,0),(121.33,128.4,145,1)]
Q_=[]
for a,b,ll,ab in sh_:
    q=C_[(C_[:,0]>=a)&(C_[:,0]<=b)];ox,sc=0.,1.;x=[]
    for r in q:
        s_,tx=(r[5],r[6]) if abs(r[5]-1)<.05 and abs(r[6])<40 else (1,0)
        ox=s_*ox+tx;sc*=s_;x.append((r[1]-ox)/sc if q is not None and r[4]>18 else np.nan)
    x=np.array(x);k=~np.isnan(x)
    ti=np.arange(int(np.ceil(a*30)),int(b*30)+1);y=np.interp(ti/30,q[k,0],G(Med(x[k],19,mode='nearest'),3,mode='nearest'));Q_.append([ti,(y-320)/ll,ab])
for j,(ti,y,ab) in enumerate(Q_):                       # close-ups have no fixed middle: carry on from the shot before
    if not ab: Q_[j][1]=y-y[:8].mean()+Q_[j-1][1][-1]
Y=np.full(N,np.nan);Y[t<9]=0;corr=np.zeros(N)
for ti,y,ab in Q_: Y[ti]=np.where(ti/30<9,0,y)
Y[t>128.4]=Y[ti[-1]]
for j in range(1,len(Q_)):                              # where the edit jumps, share the jump out over the seconds either side
    e,s_=Q_[j-1][0][-1],Q_[j][0][0]
    if s_-e<18:
        d=Q_[j][1][0]-Q_[j-1][1][-1];w=1.7;tc=(e+s_)/60;corr+=np.where(t<tc,d*.5*S((t-tc+w)/w)**1,-d*.5*(1-S((t-tc)/w)))
Y=Y+corr;k=~np.isnan(Y);Y=Pc(t[k],Y[k])(t);Y=np.clip(G(Y,2.5),-1.55,1.55);Y*=S((t-11)/3)
# the moonwalk really travels backwards, all the way: he starts it from further left and it carries him across
km=np.array([(66.6,np.nan),(69.15,-.80),(70.04,-.80),(70.30,-.62),(72.80,1.02),(73.4,1.0),(78.2,np.nan)]);km[0,1]=np.interp(66.6,t,Y);km[-1,1]=np.interp(78.2,t,Y);m_=(t>=66.6)&(t<=78.2);own=Y.copy();Y[m_]=Pc(km[:,0],km[:,1])(t[m_]);u_=S((t-73.4)/4.6);Y=np.where((t>73.4)&(t<78.2),(1-u_)*(own+1.0-np.interp(73.4,t,own))+u_*own,Y);Y=np.where(m_,np.clip(G(Y,2.),-1.2,1.55),Y)
# depth: how big he is in the frame says how near he is
Zd=g(tab([(0,0),(27.9,0),(28.3,-.1),(30.1,-1.05),(30.6,-1.05),(32.9,0),(40.4,-.25),(47,0),(53,.3),(57.5,-.45),(60.4,.35),(62,-.1),(65.9,0),(69.2,0),(73.3,-.2),(76.5,-.4),(82,.35),(86,0),(93.5,0),(97.2,.25),(101.6,0),(107.6,0),(112,-.15),(115.9,0),(119.7,0),(121.2,-.45),(124.9,.55),(127.6,.55),(128.5,.45),(E,.45)])[:,0],4)
sp__=np.abs(np.gradient(Y))*fps;print('stage path x %.2f to %.2f, z %.2f to %.2f leg lengths, travels %.1f in all, fastest %.1f a second at %.1f'%(Y.min(),Y.max(),Zd.min(),Zd.max(),np.abs(np.diff(Y)).sum(),sp__.max(),t[sp__.argmax()]))
