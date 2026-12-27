# where he is on the stage: follow the curtain and floor to undo the camera, then see how far he has moved against them
import cv2,numpy as np
R=np.load('shirt.npy');FPS=30000/1001
cuts=[2.39,19.2,22.91,30.31,33.28,40.49,47.03,49.73,52.94,58.64,59.9,65.0,66.92,69.19,71.72,73.29,83.77,93.48,97.3,101.62,105.29,107.96,112.23,114.1,115.97,119.7,121.3,128.4,131]
c=cv2.VideoCapture('clip.mp4');cl=cv2.createCLAHE(6,(8,8));k=0;pg=None;out=[]
while 1:
    ok,f=c.read()
    if not ok:break
    t=k/FPS-17;k+=1
    if t<2.3 or t>130:continue
    i=np.argmin(abs(R[:,0]-t));x,y,l,tp,w,h=R[i,1:7] if abs(R[i,0]-t)<.02 else [np.nan]*6
    g=cl.apply(cv2.GaussianBlur(cv2.cvtColor(f,cv2.COLOR_BGR2GRAY),(0,0),1.6));m=np.full(g.shape,255,np.uint8);m[:6]=0;m[-6:]=0
    hs=cv2.cvtColor(f,cv2.COLOR_BGR2HSV);per=((hs[...,2]>70)&~((hs[...,0]>95)&(hs[...,0]<135))).astype(np.uint8);
    if x==x: a=max(0,int(x-max(w,70)*1.25));b=int(x+max(w,70)*1.25);m[max(0,int(tp-90)):,a:b]=0
    s=(1.,0.,0.,0)
    if pg is not None:
        p=cv2.goodFeaturesToTrack(pg,260,.004,9,mask=pm)
        if p is not None and len(p)>12:
            q,st,er=cv2.calcOpticalFlowPyrLK(pg,g,p,None,winSize=(25,25),maxLevel=3);bq,st2,_=cv2.calcOpticalFlowPyrLK(g,pg,q,None,winSize=(25,25),maxLevel=3)
            good=(st[:,0]==1)&(st2[:,0]==1)&(np.linalg.norm(bq-p,axis=2)[:,0]<.6)
            if good.sum()>10:
                A,inl=cv2.estimateAffinePartial2D(p[good],q[good],method=cv2.RANSAC,ransacReprojThreshold=1.0)
                if A is not None: s=(float(np.hypot(A[0,0],A[1,0])),float(A[0,2]),float(A[1,2]),int(inl.sum()))
    out.append((t,x,y,w,h,*s));pg=g;pm=m
np.save('cam.npy',np.array(out))
