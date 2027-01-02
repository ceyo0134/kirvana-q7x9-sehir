"""modelin kendi vites kolunu ve el frenini bul (ayrik ucgen adalari)"""
from r import *
import json,kio,sys
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
G={l.split()[0]:list(map(float,l.split()[1:])) for l in open(K+'Assets/Resources/ic_goz.txt') if l.strip()}
CD=K+'Assets/CarData/'
def yukle2(k):
    M,P,son=kio.oku(CD+k+'.bytes');s=kio.corba([p for p in P if p['ad']=='body']);return M,P,son,s
def ada(W,tol=4e-4):
    q=np.round(W.reshape(-1,3)/tol).astype(np.int64);_,iv=np.unique(q,axis=0,return_inverse=True);iv=iv.reshape(-1,3)
    n=iv.max()+1;g=coo_matrix((np.ones(len(iv)*2),(np.r_[iv[:,0],iv[:,1]],np.r_[iv[:,1],iv[:,2]])),(n,n));c,l=connected_components(g,directed=False);return l[iv[:,0]]
def kutu(W,l):
    n=l.max()+1;lo=np.full((n,3),9.);hi=np.full((n,3),-9.)
    for a in range(3):np.minimum.at(lo[:,a],l,W[...,a].min(1));np.maximum.at(hi[:,a],l,W[...,a].max(1))
    return lo,hi,np.bincount(l,minlength=n)
def alan(W):return np.linalg.norm(np.cross(W[:,1]-W[:,0],W[:,2]-W[:,0]),axis=1)/2
def isin(W,o,d):
    E1=W[:,1]-W[:,0];E2=W[:,2]-W[:,0];p=np.cross(d,E2);D=(E1*p).sum(1);ok=abs(D)>1e-12;D=np.where(ok,D,1);T=o-W[:,0];u=(T*p).sum(1)/D;q=np.cross(T,E1);v=(q@d)/D;t=(E2*q).sum(1)/D;h=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-4);return t[h].min() if h.any() else 9
def cx0(e):return 0. if abs(e[0])>.15 else .35
def bul(k):
    M,P,son,s=yukle2(k);W=s['W'].astype(float);e=np.array(G[k][:3]);cx=0. if abs(e[0])>.15 else .35
    a=np.array([m['a'] for m in M])[s['mi']]
    l=ada(W);lo,hi,n=kutu(W,l);sz=hi-lo;ce=(lo+hi)/2
    # vites: dar, dik ada
    ok=(abs(ce[:,0]-cx)<.17)&(lo[:,2]>e[2]+.1)&(hi[:,2]<e[2]+.85)&(hi[:,1]>e[1]-.68)&(hi[:,1]<e[1]-.18)&(sz[:,0]<.15)&(sz[:,2]<.17)&(sz[:,1]>.018)&(sz[:,1]<.32)
    i=np.nonzero(ok)[0];return W,s,l,lo,hi,sz,ce,n,i,e,M,P,son,a
def grup(k):
    """en olasi vites: dikey uzun cekirdek + ona degen kucuk adalar"""
    W,s,l,lo,hi,sz,ce,n,i,e,M,P,son,a=bul(k)
    if not len(i):return None
    # birbirine degenleri birlestir
    par={j:j for j in i}
    def f(x):
        while par[x]!=x:x=par[x]
        return x
    for p in i:
        for q in i:
            if p<q and (lo[p]-.006<hi[q]).all() and (lo[q]-.006<hi[p]).all():par[f(p)]=f(q)
    R=[]
    for r in {f(x) for x in i}:
        u=[x for x in i if f(x)==r];L=lo[u].min(0);H=hi[u].max(0);S=H-L;t=int(n[u].sum())
        if S[1]<.055 or S[0]>.17 or S[2]>.2 or t<16:continue
        # cevresindeki konsol yuzeyi: yandan ve altindan olcum -> ne kadar cikinti
        C=(L+H)/2;di=~np.isin(l,u);V=W[di];ys=[]
        for aa in np.arange(8)*np.pi/4:
            o=np.array([C[0]+np.cos(aa)*(S[0]/2+.03),H[1]+.03,C[2]+np.sin(aa)*(S[2]/2+.03)]);d=isin(V,o,np.array([0,-1.,0]))
            if d<1.2:ys.append(o[1]-d)
        y=np.median(ys) if len(ys)>2 else L[1]
        cik=H[1]-max(y,L[1]);R.append((min(cik,.2)-abs(C[0]-cx0(e))*.35-abs(C[2]-e[2]-.45)*.15,cik,u,L,H,t))
    R.sort(key=lambda x:-x[0]);return R
if __name__=='__main__':
    ks=sorted(G);J={}
    for k in ks:
        R=grup(k) or []
        J[k]=[(round(float(x[0]),3),round(float(x[1]),3),[int(q) for q in x[2]],x[3].round(3).tolist(),x[4].round(3).tolist(),x[5]) for x in R[:4]]
        print(k,len(R),J[k][0][:2] if R else None,J[k][0][3:] if R else '',flush=True)
    json.dump(J,open('vites.json','w'))

    import json as _j
    sec=[k for k in ks if J[k] and J[k][0][1]>.035];print(len(sec))
    def f(k):
        M,P,son,s=yukle2(k);W=s['W'];e=np.array(G[k][:3]);l=ada(W.astype(float));u=J[k][0][2];g=np.isin(l,u);F=(np.cross(W[:,1]-W[:,0],W[:,2]-W[:,0])*(e-W.mean(1))).sum(1)>0
        T=[dict(part='body',mi=i,W=W[F&~g&(s['mi']==i)],U=s['U'][F&~g&(s['mi']==i)]) for i in range(len(M))]
        C=(np.array(J[k][0][3])+J[k][0][4])/2;g2=e+(C-e)*.25+[0,.05,0];d=C-g2;yw=np.degrees(np.arctan2(d[0],d[2]));pt=np.degrees(np.arctan2(-d[1],np.hypot(d[0],d[2])))
        return ciz(M,T,g2,yw,pt,60,300,240,ek=[dict(W=W[g],U=s['U'][g],m=dict(a=0,tex='',c=(1,0,.8,1)))])[0]
    for q in range(0,len(sec),35):sayfa(sec[q:q+35],f,f'/tmp/w{q//35}.jpg',7,300,240)
