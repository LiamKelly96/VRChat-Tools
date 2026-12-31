"""Paints every model that's waiting, and puts the results in the Unity project. It stops after about 140 s, so run it again until it says 0 left.
   python3 bake.py "path/to/Unity project" [names...]    names, or the start of names, repaint even if they're done
   python3 bake.py "path/to/Unity project" --respace     moves painted islands further apart, for models that are in a scene already. Copy the old .bytes files to PaintWork/old first. Results go to PaintWork/new with a .move file for each model, and nothing in Assets changes
   Needs g++, numpy and Pillow. BAKESECS changes the time limit, and BAKETMP where it keeps its working files."""
import subprocess,sys,os,time,numpy as np; from PIL import Image; from concurrent.futures import ThreadPoolExecutor
R=os.path.abspath(sys.argv[1]); W=R+'/PaintWork/'; O=R+'/Assets/WorldArt_Made/Painted/'; T=os.environ.get('BAKETMP',os.path.join(__import__('tempfile').gettempdir(),'worldart_bake')); os.makedirs(T,exist_ok=True); os.makedirs(O,exist_ok=True); exe=T+'/bake'; src=os.path.dirname(os.path.abspath(__file__))+'/bake.cpp'
if not os.path.exists(exe) or os.path.getmtime(src)>os.path.getmtime(exe): subprocess.check_call(['g++','-O3','-march=native','-ffast-math','-fopenmp','-w',src,'-o',exe])
respace='--respace' in sys.argv; pick=[a for a in sys.argv[2:] if a[0]!='-']; OLD=W+'old/'
if respace: O=W+'new/'; os.makedirs(O,exist_ok=True)
names=[l.strip() for l in open(W+'todo.txt') if l.strip()]
if pick: names=[n[:-4] for n in sorted(os.listdir(W)) if n.endswith('.raw') and any(n.startswith(p) for p in pick)]
else: names=[n for n in names if not(os.path.exists(T+'/'+n+'.ok') and os.path.getmtime(T+'/'+n+'.ok')>max(os.path.getmtime(W+n+'.raw'),os.path.getmtime(exe)))]
if respace: names=[f[:-6] for f in sorted(os.listdir(OLD),key=lambda f:-os.path.getsize(OLD+f)) if f.endswith('.bytes') and os.path.exists(W+f[:-6]+'.raw') and not os.path.exists(O+f[:-6]+'.move') and (not pick or any(f.startswith(p) for p in pick))]
t0=time.time(); left=len(names)
def save(n):
    k=0
    while os.path.exists(f'{T}/{n}_{k}.px'):
        b=open(f'{T}/{n}_{k}.px','rb').read(); w=int(np.frombuffer(b,'<i4',1)[0]); c=np.frombuffer(b,'u1',w*w*3,4).reshape(w,w,3); m=np.frombuffer(b,'u1',w*w*4,4+w*w*3).reshape(w,w,4)
        if w>512: m=np.asarray(m.reshape(w//2,2,w//2,2,4).mean((1,3))).round().astype('u1')
        Image.fromarray(c).save(f'{O}{n}_{k}.png',compress_level=3); Image.fromarray(m,'RGBA').save(f'{O}{n}_{k}_maps.png',compress_level=3); os.remove(f'{T}/{n}_{k}.px'); k+=1
    open(O+n+'.bytes','wb').write(open(f'{T}/{n}.bytes','rb').read()); open(f'{T}/{n}.ok','w').close()
    if respace and os.path.exists(f'{T}/{n}.move'): open(O+n+'.move','wb').write(open(f'{T}/{n}.move','rb').read()); os.remove(f'{T}/{n}.move')
with ThreadPoolExecutor(3) as ex:
    for n in names:
        if time.time()-t0>float(os.environ.get('BAKESECS','140')): break
        p=subprocess.run([exe,W+n+'.raw',T]+(['1',OLD+n+'.bytes'] if respace else []),capture_output=True,text=True); print(p.stdout.strip() or (n,'failed',p.returncode)); left-=1
        if p.returncode==0: ex.submit(save,n)
print(left,'left',round(time.time()-t0),'s')
