"""Follows mouths through a clip and lays them out in strips, so lip shapes can be read off the picture instead of guessed from the sound.
  python3 mouths.py clip.mp4 shots.txt strips        writes strips0.jpg, strips1.jpg ... one row per stretch, 24 pictures 1/8 s apart, with times
shots.txt has one line for each face in each shot, in the clip's own seconds and pixels:   start end who x y size
  x y is the middle of the mouth on the first picture of the shot, size is about half the width of the mouth and cheeks (30 to 80 in a 720p close-up)
Then write one letter a picture, by eye:  A wide open  a half open  o round  u puckered  e spread  t teeth  i just parted  . shut  S grin  s smile  f frown  ? can't see it
Lines for lips.txt are:   who start letters        and face.py turns them into curves, using the sound only for the ? parts.
Fast head turns can lose the mouth. Give that part its own line with a new start, or mark it by eye from sheet.py. Needs OpenCV."""
import cv2,sys,numpy as np
if len(sys.argv)<4: raise SystemExit(__doc__)
c=cv2.VideoCapture(sys.argv[1]);assert c.isOpened(),'cannot open '+sys.argv[1];fps=c.get(cv2.CAP_PROP_FPS);every=max(1,round(fps/8));rows=[]
for l in open(sys.argv[2]):
    q=l.split('#')[0].split()
    if not q: continue
    a,b,who,x,y,s=float(q[0]),float(q[1]),q[2],*map(float,q[3:6]);i0,i1=int(np.ceil(a*fps)),int(b*fps);c.set(cv2.CAP_PROP_POS_FRAMES,i0);ok,f=c.read();assert ok,'no picture at %s'%a
    B=(max(0,int(x-1.7*s)),max(0,int(y-2.3*s)),int(3.4*s),int(3.6*s));t=cv2.TrackerCSRT_create();t.init(f,B);bx=B;row=[]
    for i in range(i0,i1+1):
        if i>i0:
            ok,f=c.read()
            if not ok: break
            g,n=t.update(f);bx=n if g else bx
        if (i-i0)%every: continue
        h=1.5*s*bx[2]/B[2];cx,cy=bx[0]+bx[2]*.5,bx[1]+bx[3]*2.3/3.6;k=40/h;im=cv2.warpAffine(f,np.float32([[k,0,40-cx*k],[0,k,40-cy*k]]),(80,80));im=np.clip(im*(115/max(im[20:60,20:60].mean(),20)),0,255).astype('u1')
        if len(row)%4==0: cv2.putText(im,f'{who[0]}{i/fps:.1f}',(1,10),0,.34,(0,0,0),3);cv2.putText(im,f'{who[0]}{i/fps:.1f}',(1,10),0,.34,(0,255,255),1)
        row.append(im)
    for j in range(0,len(row),24): r=row[j:j+24];rows.append(np.hstack(r+[r[0]*0]*(24-len(r))))
for k in range(0,len(rows),21): cv2.imwrite(f'{sys.argv[3]}{k//21}.jpg',np.vstack(rows[k:k+21]),[1,88])
print(len(rows),'rows in',(len(rows)+20)//21,'pictures')
