from r import *
import io,json
sys.path.insert(0,K+'tools')
import glbread as g
def glb(uid):
    f=f'/home/claude/ic/don/{uid}.glb';j,acc=g.load(f);b=open(f,'rb').read();jl=struct.unpack('<I',b[12:16])[0];bo=20+jl+8
    M=[];
    def img(ti):
        if ti is None:return ''
        s=j['textures'][ti['index']];i=s.get('source',(s.get('extensions',{}).get('EXT_texture_webp')or{}).get('source'));
        if i is None:return ''
        nm=f'{uid}_{i}'
        if nm not in TX:
            bv=j['bufferViews'][j['images'][i]['bufferView']];o=bo+bv.get('byteOffset',0);im=Image.open(io.BytesIO(b[o:o+bv['byteLength']])).convert('RGBA');im.thumbnail((1024,1024));TX[nm]=np.asarray(im).astype(np.float32)/255
        return nm
    for m in j.get('materials',[{}]):
        p=m.get('pbrMetallicRoughness',{});sg=m.get('extensions',{}).get('KHR_materials_pbrSpecularGlossiness')
        c=(sg or {}).get('diffuseFactor') or p.get('baseColorFactor',[1,1,1,1]);t=(sg or {}).get('diffuseTexture') or p.get('baseColorTexture');am=m.get('alphaMode','OPAQUE')
        tr=m.get('extensions',{}).get('KHR_materials_transmission')
        M.append(dict(ad=m.get('name',''),c=c,a=2 if (am=='BLEND' and (c[3]<.95 or t is None)) or tr else (1 if am!='OPAQUE' else 0),tex=img(t),em=m.get('emissiveFactor',[0,0,0]),met=p.get('metallicFactor',1),pur=p.get('roughnessFactor',1)))
    T=[]
    for nm,X,mi in g.walk(j):
        for pr in j['meshes'][mi]['primitives']:
            if pr.get('mode',4)!=4 or 'POSITION' not in pr['attributes']:continue
            if 'KHR_draco_mesh_compression' in pr.get('extensions',{}):raise Exception('draco')
            P=acc(pr['attributes']['POSITION']);P=P@X[:3,:3].T+X[:3,3];U=acc(pr['attributes']['TEXCOORD_0'])[:,:2] if 'TEXCOORD_0' in pr['attributes'] else np.zeros((len(P),2));U=np.stack([U[:,0],1-U[:,1]],1)
            I=(acc(pr['indices']) if 'indices' in pr else np.arange(len(P))).reshape(-1,3).astype(int)
            T.append(dict(part='body',mi=pr.get('material',0),W=P[I].astype(np.float32),U=U[I],dug=nm))
    # glTF (sag el, +z on/arka) -> Unity: x ters
    for t in T:t['W']=t['W'][:,::-1]*np.array([-1,1,1],np.float32);t['U']=t['U'][:,::-1]
    return M,T
def norm(M,T,boy=None,yon=0):
    """uzun eksen z, zemin 0, merkez, boy(m)"""
    A=np.vstack([t['W'].reshape(-1,3) for t in T]);lo,hi=np.percentile(A,.02,0),np.percentile(A,99.98,0);d=hi-lo
    if d[0]>d[2]:
        for t in T:t['W']=t['W'][...,[2,1,0]]*np.array([1,1,-1],np.float32)
    A=np.vstack([t['W'].reshape(-1,3) for t in T]);lo,hi=np.percentile(A,.02,0),np.percentile(A,99.98,0);d=hi-lo
    s=(boy or 4.5)/d[2];c=np.array([(lo[0]+hi[0])/2,lo[1],(lo[2]+hi[2])/2])
    for t in T:
        t['W']=((t['W']-c)*s).astype(np.float32)
        if yon:t['W']=t['W']*np.array([-1,1,-1],np.float32)
    return M,T,(lo-c)*s,(hi-c)*s
