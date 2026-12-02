import json, struct, numpy as np
CT={5126:np.float32,5123:np.uint16,5125:np.uint32,5121:np.uint8}
NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def load(path):
    b=open(path,'rb').read()
    jl=struct.unpack('<I',b[12:16])[0]; j=json.loads(b[20:20+jl])
    o=20+jl; bl=struct.unpack('<I',b[o:o+4])[0]; binc=b[o+8:o+8+bl]
    def acc(i):
        a=j['accessors'][i]; bv=j['bufferViews'][a['bufferView']]
        dt=CT[a['componentType']]; n=NC[a['type']]
        off=bv.get('byteOffset',0)+a.get('byteOffset',0)
        stride=bv.get('byteStride',0); isz=np.dtype(dt).itemsize*n
        if stride and stride!=isz:
            raw=np.frombuffer(binc,dtype=np.uint8,count=stride*(a['count']-1)+isz,offset=off)
            out=np.stack([np.frombuffer(raw[k*stride:k*stride+isz].tobytes(),dtype=dt) for k in range(a['count'])])
        else:
            out=np.frombuffer(binc,dtype=dt,count=a['count']*n,offset=off).reshape(a['count'],n) if n>1 else np.frombuffer(binc,dtype=dt,count=a['count'],offset=off)
        return out.astype(np.float64) if dt==np.float32 else out.astype(np.int64)
    return j,acc
def qmat(q):
    x,y,z,w=q
    return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def nodemat(n):
    if 'matrix' in n: return np.array(n['matrix']).reshape(4,4).T
    M=np.eye(4); R=qmat(n.get('rotation',[0,0,0,1])); S=np.diag(n.get('scale',[1,1,1]))
    M[:3,:3]=R@S; M[:3,3]=n.get('translation',[0,0,0]); return M
def walk(j):
    out=[]
    def rec(i,P):
        n=j['nodes'][i]; M=P@nodemat(n)
        if 'mesh' in n: out.append((n.get('name',''),M,n['mesh']))
        for c in n.get('children',[]): rec(c,M)
    for r in j['scenes'][j.get('scene',0)]['nodes']: rec(r,np.eye(4))
    return out
