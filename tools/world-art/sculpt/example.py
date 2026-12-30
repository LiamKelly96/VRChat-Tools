"""A small creature, to show how sculpt.py is used.   python3 example.py out_folder
Writes creature.bytes, creature.png and creature_maps.png for Unity (copy them to Assets/WorldArt_Made/Sculpts), and creature_look.png to check it by eye.
Sizes are metres, y is up and z is forwards. k is how softly a part melts into its neighbours."""
import sys, os, numpy as np
from PIL import Image
from sculpt import S

def creature():
    s=S('creature'); s.bone('Body','Root',(0,0,0)).bone('Head','Body',(0,.5,0)).bone('Left arm','Body',(-.15,.42,0),(0,0,-50)).bone('Right arm','Body',(.15,.42,0),(0,0,50))
    B=s.ball; fur='#6FA8B8'; pale='#EADFC8'
    B((0,.3,0),(.17,.2,.15),fur,'fur','Body',.05); [B((sd*.08,.07,.03),(.07,.06,.1),pale,'fur','Root',.03) for sd in(-1,1)]
    B((0,.68,0),(.22,.2,.19),fur,'fur','Head',.05); B((0,.63,.15),(.1,.075,.07),pale,'fur','Head',.03); B((0,.67,.215),(.03,.022,.02),'#2A2226','skin','Head',.006)
    for sd,n in((-1,'Left arm'),(1,'Right arm')):
        s.tube([(sd*.14,.42,0),(sd*.24,.33,.02),(sd*.3,.24,.05)],[.055,.05,.05],fur,'fur',n,.03)
        s.tube([(sd*.12,.82,0),(sd*.16,.98,-.02)],[.06,.025],fur,'fur','Head',.03)
        s.eye((sd*.085,.7,.165),(.026,.036,.018),(sd*.35,0,1),'Head',iris='#5A3A22')
    s.ring((0,.49,0),.12,.03,'#C4553C','cloth','Body',.012)   # a scarf
    s.mark('ell',(0,.28,.14),(.1,.13,.08),pale,.02,only=['fur'])   # paint only, no shape
    return s

if __name__=='__main__':
    out=sys.argv[1]; os.makedirs(out,exist_ok=True); s=creature(); s.build(out,pitch=.011,tris=5000,tex=1024); print(len(s.V),'corners',len(s.F),'triangles')
    Image.fromarray(np.concatenate([np.asarray(s.shot(420,520,yaw=a)) for a in(25,150)],1)).save(os.path.join(out,'creature_look.png'))
