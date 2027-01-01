import sys,json;sys.path.insert(0,'/home/claude/ic')
from r import *
import kio
J=json.load(open('/home/claude/ic/ic.json'));R=[]
for k,g in J.items():
    M,P,_=kio.oku(f'/home/claude/play/Assets/CarData/{k}.bytes');s=kio.corba([p for p in P if not p['ad'].startswith('wheel') and p['ad']!='direksiyon']);W=s['W'].astype(float);e=np.array(g[0])
    a=np.array([m['a'] for m in M])[s['mi']]
    def ray(o,d,tek=False):
        E1=W[:,1]-W[:,0];E2=W[:,2]-W[:,0];p=np.cross(d,E2);D=(E1*p).sum(1);ok=abs(D)>1e-12;D=np.where(ok,D,1);T=o-W[:,0];u=(T*p).sum(1)/D;q=np.cross(T,E1);v=(q@d)/D;t=(E2*q).sum(1)/D;h=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-4);return t[h].min() if h.any() else 9
    up=min(ray(e+np.array([dx,0,dz]),np.array([0,1.,0])) for dx in(-.08,0,.08) for dz in(-.05,0,.1,.2))
    f=min(ray(e,np.array([np.sin(y)*np.cos(p),-np.sin(p),np.cos(y)*np.cos(p)])) for y in np.radians([-50,-30,-15,0,15,30,50]) for p in np.radians([-20,-10,0,8,20,35]))
    # en yakin nokta
    c=W.reshape(-1,3);r=[round(x,3) for x in(up,f,W[...,1].max()-e[1],e[1]-g[1][1],g[1][2]-e[2])];R.append((k,*r))
R.sort(key=lambda x:min(x[1],x[2]+.1))
print('model tavan onengel cati-goz goz-dir ileri')
for r in R:print(*r)
