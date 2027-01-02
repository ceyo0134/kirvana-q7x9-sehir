"""vites / el freni / pedal bolgesi gorunumleri"""
from r import *
import json,kio,sys
G={l.split()[0]:list(map(float,l.split()[1:])) for l in open(K+'Assets/Resources/ic_goz.txt') if l.strip()}
def sahne(k,e):
    M,P,_=kio.oku(f'{K}Assets/CarData/{k}.bytes');s=kio.corba([p for p in P if not p['ad'].startswith('wheel')]);W=s['W']
    F=(np.cross(W[:,1]-W[:,0],W[:,2]-W[:,0])*(e-W.mean(1))).sum(1)>0
    return M,[dict(part='body',mi=i,W=W[F&(s['mi']==i)],U=s['U'][F&(s['mi']==i)]) for i in range(len(M))]
if __name__=='__main__':
    ks=sorted(G);n=int(sys.argv[1]);b=ks[n*30:(n+1)*30]
    def f(k):
        e=np.array(G[k][:3]);M,T=sahne(k,e);s=1 if e[0]<.05 else -1
        return ciz(M,T,e+[0,0,0],s*28,36,75,400,300)[0]
    sayfa(b,f,f'/tmp/v{n}.jpg',5,400,300)
