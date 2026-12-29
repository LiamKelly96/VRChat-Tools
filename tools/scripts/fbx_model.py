"""What's inside a character FBX: points, polygons, which bone moves what, and the face shapes.
    python3 fbx_model.py model.fbx          lists it all
    root,ver,foot,geo,V,P,W,Sh = model(path)
V: points. P: polygons, as (point, corner) pairs. W: bone name -> (weight of every point, its Cluster node). Sh: shape name -> its node."""
import sys; import fbx,numpy as np
np.set_printoptions(suppress=True,precision=3,linewidth=170)
def model(path):
    r,ver,foot=fbx.load(path); O=r.get('Objects'); by={o.v():o for o in O.kids}; con=[(c.v(1),c.v(2)) for c in r.get('Connections').kids]
    g=next(o for o in O.kids if o.name=='Geometry' and o.v(2)==b'Mesh'); V=g.get('Vertices').v().reshape(-1,3); pi=g.get('PolygonVertexIndex').v(); P=[];c=[]
    for k,i in enumerate(pi):
        c.append((int(i) if i>=0 else int(~i),k))
        if i<0: P.append(c); c=[]
    W={}
    for o in O.kids:
        if o.name=='Deformer' and o.v(2)==b'Cluster' and o.get('Indexes'):
            w=np.zeros(len(V)); w[o.get('Indexes').v()]=o.get('Weights').v(); W[o.v(1).split(b'\0')[0].decode()]=(w,o)
    Sh={o.v(1).split(b'\0')[0].decode():o for o in O.kids if o.name=='Geometry' and o.v(2)==b'Shape'}
    return r,ver,foot,g,V,P,W,Sh
if __name__=='__main__':
    r,ver,foot,g,V,P,W,Sh=model(sys.argv[1])
    for l in ('LayerElementNormal','LayerElementUV','LayerElementMaterial'):
        n=g.get(l); print(l,[(k.name,k.props[0][1] if not hasattr(k.props[0][1],'shape') else k.props[0][1].shape) for k in n.kids])
    print(V.min(0),V.max(0)); names=list(W)
    for i in range(len(V)): print(i,V[i],' '.join(f'{n}:{W[n][0][i]:.2f}' for n in names if W[n][0][i]>0))
    print([len(p) for p in P].count(3),[len(p) for p in P].count(4)); print([[a for a,_ in p] for p in P])
    for n in W:
        if n in('Hips','UpperArm_L','LowerArm_L','UpperLeg_L','LowerLeg_L','Chest','Neck','Head','Spine'): print(n,W[n][1].get('TransformLink').v().reshape(4,4)[3])
