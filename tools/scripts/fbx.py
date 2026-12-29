"""Read a binary FBX, change it, and save it again, without Blender. Everything you don't touch stays exactly as it was: bones, weights, face shapes, materials.

    import fbx
    root, ver, foot = fbx.load('model.fbx')
    geo = next(o for o in root.get('Objects').kids if o.name == 'Geometry' and o.v(2) == b'Mesh')
    pts = geo.get('Vertices').v().reshape(-1, 3)      # numpy, in the file's own units
    geo.get('Vertices').props[0][1] = (pts * 1.1).ravel()
    fbx.save('bigger.fbx', root, ver, foot)

Unity keeps bone names and weights, so a changed copy still works as a Humanoid with the original's .meta settings.
If you add or remove points, every array that counts them has to change too: polygons, normals, UVs, each Cluster's Indexes and Weights, and each Shape.
fbx_model.py picks those apart. Binary FBX only.
"""
import struct, zlib, numpy as np
A={b'f':'<f4',b'd':'<f8',b'l':'<i8',b'i':'<i4',b'b':'u1'}; S={b'Y':'<h',b'C':'<B',b'I':'<i',b'F':'<f',b'D':'<d',b'L':'<q'}
class Node:
    def __init__(s,name,props,kids,null): s.name,s.props,s.kids,s.null=name,props,kids,null   # props: [type,value]
    def all(s,n): return [k for k in s.kids if k.name==n]
    def get(s,n): return next((k for k in s.kids if k.name==n),None)
    def v(s,i=0): return s.props[i][1]
def load(path):
    b=open(path,'rb').read(); assert b[:18]==b'Kaydara FBX Binary'; ver=struct.unpack('<I',b[23:27])[0]; big=ver>=7500; H='<QQQB' if big else '<IIIB'; hs=struct.calcsize(H)
    def node(p):
        end,n,pl,nl=struct.unpack_from(H,b,p)
        if end==0: return None,p+hs
        p+=hs; name=b[p:p+nl].decode(); p+=nl; props=[]; q=p
        for _ in range(n):
            t=b[q:q+1]; q+=1
            if t in S: s=struct.calcsize(S[t]); props.append([t,struct.unpack_from(S[t],b,q)[0]]); q+=s
            elif t in A:
                c,enc,cl=struct.unpack_from('<III',b,q); q+=12; raw=b[q:q+cl]; q+=cl
                props.append([t,np.frombuffer(zlib.decompress(raw) if enc else raw,A[t]).copy()])
            else: l=struct.unpack_from('<I',b,q)[0]; q+=4; props.append([t,b[q:q+l]]); q+=l
        assert q==p+pl; kids=[]; null=False
        while q<end:
            k,q=node(q)
            if k is None: null=True; break
            kids.append(k)
        assert q==end; return Node(name,props,kids,null),end
    p=27; top=[]
    while True:
        k,p=node(p)
        if k is None: break
        top.append(k)
    return Node('',[],top,True),ver,b[p:]
def save(path,root,ver,foot):
    big=ver>=7500; H='<QQQB' if big else '<IIIB'; hs=struct.calcsize(H); out=bytearray(b'Kaydara FBX Binary  \x00\x1a\x00'+struct.pack('<I',ver))
    def w(n):
        st=len(out); out.extend(bytes(hs)); nm=n.name.encode(); out.extend(nm); a=len(out)
        for t,v in n.props:
            out.extend(t)
            if t in S: out.extend(struct.pack(S[t],v))
            elif t in A:
                raw=np.asarray(v).astype(A[t]).tobytes(); z=zlib.compress(raw) if len(raw)>=128 else raw
                out.extend(struct.pack('<III',len(raw)//np.dtype(A[t]).itemsize,int(z is not raw),len(z))+z)
            else: out.extend(struct.pack('<I',len(v))+v)
        pl=len(out)-a
        for k in n.kids: w(k)
        if n.null: out.extend(bytes(hs))
        out[st:st+hs]=struct.pack(H,len(out),len(n.props),pl,len(nm))
    for k in root.kids: w(k)
    out.extend(bytes(hs))
    # footer: 16 byte id, padding to 16, zeros, version, 120 zeros, magic
    out.extend(foot[:16]+bytes(4)); out.extend(bytes(16-len(out)%16)); out.extend(struct.pack('<I',ver)+bytes(120)+foot[-16:]); open(path,'wb').write(out)
