from r import *
import json
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from multiprocessing import Pool
def bilesen(T,lo,hi):
    """govdedeki ucgenler -> konuma gore kaynakli baglantili parcalar"""
    X=[];tag=[]
    for k,t in enumerate(T):
        if t['part']!='body':continue
        W=t['W'];c=W.mean(1);m=(np.abs(c[:,0])<.75)&(c[:,1]>.35)&(c[:,1]<1.6 if hi[1]<2.3 else c[:,1]<2.6)
        i=np.nonzero(m)[0];X.append(W[i]);tag.append(np.stack([np.full(len(i),k),i],1))
    X=np.concatenate(X);tag=np.concatenate(tag)
    q=np.round(X.reshape(-1,3)*2000).astype(np.int64);_,inv=np.unique(q,axis=0,return_inverse=True);inv=inv.reshape(-1,3);n=inv.max()+1
    r=np.concatenate([inv[:,0],inv[:,1]]);c=np.concatenate([inv[:,1],inv[:,2]])
    _,lab=connected_components(coo_matrix((np.ones(len(r)),(r,c)),(n,n)),False);return X,tag,lab[inv[:,0]]
def halka(P):
    """noktalara halka: merkez,normal,yaricap,skor"""
    lo,hi=P.min(0),P.max(0);c=(lo+hi)/2;Q=P-c
    w,v=np.linalg.eigh(np.cov(Q.T));nrm=v[:,0]
    if nrm[2]>0:nrm=-nrm
    a=v[:,1];b=v[:,2];x,y=Q@a,Q@b;h=Q@nrm
    for _ in range(3):
        r=np.hypot(x,y);R=np.percentile(r,96);m=r>.7*R
        cx=(x[m].max()+x[m].min())/2;cy=(y[m].max()+y[m].min())/2;x=x-cx;y=y-cy;c=c+a*cx+b*cy
    r=np.hypot(x,y);R=r.max();dis=(r>.8*R);aci=np.unique(((np.arctan2(y,x)[dis]+np.pi)/(2*np.pi)*23.99).astype(int))
    return c,nrm,R,len(aci)/24,(h[dis].max()-h[dis].min()) if dis.any() else 9,(r<.5*R).mean()
def isle(k):
    if 'yol_konisi' in k:return k,[],[0]*3,[1]*3,[]
    M,T,lo,hi,_,_=yukle(k,K+'Assets/CarData')
    if hi[1]<.4:return k,[],lo.tolist(),hi.tolist(),[]
    X,tag,lab=bilesen(T,lo,hi);o=np.argsort(lab,kind='stable');L=lab[o];sp=np.flatnonzero(np.diff(L))+1;R=[]
    for g in np.split(o,sp):
        if len(g)<24:continue
        P=X[g].reshape(-1,3);a,b=P.min(0),P.max(0);d=b-a;c=(a+b)/2
        if not(.24<d[0]<.5 and .12<d[1]<.5 and .03<d[2]<.42 and abs(c[0])>.15 and abs(c[0])<.65):continue
        cc,nr,r,kap,kal,ic=halka(P)
        if kap<.55 or kal>.13 or not .13<r<.26:continue
        if not(-.99<nr[2]<-.35):
            if not nr[2]<-.35:continue
        R.append(dict(c=cc.round(3).tolist(),n=nr.round(3).tolist(),r=round(float(r),3),kap=round(kap,2),kal=round(float(kal),3),ic=round(float(ic),2),nt=len(g),mat=M[T[tag[g[0]][0]]['mi']]['ad'],k0=tag[g[0]].tolist()))
    R.sort(key=lambda s:-(s['kap']-s['kal']*3-s['ic']));return k,R[:6],lo.tolist(),hi.tolist(),sorted({M[t['mi']]['ad'] for t in T if t['part']=='body'})
if __name__=='__main__':
    ks=sorted(f[:-6] for f in os.listdir(D) if f.endswith('.bytes') and '.lod' not in f and not f.startswith('p_'))
    O={}
    with Pool(2) as p:
        for k,R,lo,hi,mm in p.imap_unordered(isle,ks):O[k]=dict(d=R,lo=lo,hi=hi,m=mm)
    json.dump(O,open('bul.json','w'));y=[k for k in ks if not O[k]['d']]
    print('direksiyon bulunan',len(ks)-len(y),'bulunamayan',len(y));print(' '.join(y))
    for k in ks:
        if O[k]['d']:
            s=O[k]['d'][0];print(k,s['c'],s['n'],s['r'],s['kap'],s['kal'],s['ic'],s['mat'],len(O[k]['d']))
