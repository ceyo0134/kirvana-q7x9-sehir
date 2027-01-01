"""Eller.cs'teki elin aynisi: gozle kontrol"""
from r import *
import json
def boru(p,r,yas=1,eks=None,K_=10):
    p=[np.array(q,float) for q in p];nz=lambda v:v/np.linalg.norm(v);P=[];R=[];b=nz(p[0]-p[1]);s=nz(p[-1]-p[-2])
    for i in range(4):a=(1-i/4)*np.pi/2;P.append(p[0]+b*r[0]*np.sin(a));R.append(max(.0004,r[0]*np.cos(a)))
    P+=p;R+=list(r)
    for i in range(1,5):a=i/4*np.pi/2;P.append(p[-1]+s*r[-1]*np.sin(a));R.append(max(.0004,r[-1]*np.cos(a)))
    V=[];u=None
    for i in range(len(P)):
        t=nz(P[min(i+1,len(P)-1)]-P[max(i-1,0)]);u=nz(np.cross(t,[0,1,0] if abs(t[1])<.9 else [1,0,0])) if u is None else nz(u-t*(u@t));w=np.cross(t,u)
        for j in range(K_+1):
            a=j/K_*2*np.pi;d=u*np.cos(a)+w*np.sin(a)
            if yas!=1:e=np.array(eks);d=d+e*(d@e)*(yas-1)
            V.append(P[i]+d*R[i])
    V=np.array(V);T=[]
    for i in range(len(P)-1):
        for j in range(K_):a=i*(K_+1)+j;c=a+K_+1;T+=[[a,c,a+1],[a+1,c,c+1]]
    return V[np.array(T)]
def el():
    ic=.0255;boy=[1,1.08,1.02,.86];kal=[.0094,.0098,.0094,.0082];G=[]
    for f in range(4):
        y=.031-f*.0198;p=[(ic+.013,y*.94,-.021)];r=[kal[f]*1.12];son=-205*boy[f]
        for i in range(10):a=np.radians(8+(son-8)*i/9);p.append((np.cos(a)*ic,y-.002*i/9,-np.sin(a)*ic));r.append(kal[f]*(1.06+(.84-1.06)*i/9))
        G.append(boru(p,r))
    G.append(boru([(.030,.004,-.012),(.040,0,-.036),(.046,-.008,-.062),(.048,-.016,-.086)],[.036,.040,.035,.026],.5,(.93,0,.36)))
    G.append(boru([(.030,.010,-.046),(.016,.030,-.036),(.006,.050,-.029),(.001,.068,-.0265)],[.0155,.0125,.0108,.0092]));return np.concatenate(G)
def eller(c,n,r,goz,aci=0):
    nz=lambda v:v/np.linalg.norm(v);c,n,goz=map(np.array,(c,n,goz));n=nz(n);sag=nz(np.array([1,0,0])-n*n[0]);yuk=nz(np.cross(sag,n));yuk=yuk*np.sign(yuk[1]);E=el();kol=boru([(0,0,0),(0,0,.1),(0,0,.45),(0,0,.8),(0,0,1)],[.034,.038,.046,.054,.054]);S=[];Ko=[]
    for yon in(-1,1):
        t=np.radians((168 if yon<0 else 12)-aci);dis=sag*np.cos(t)+yuk*np.sin(t);boyu=(yuk*np.cos(t)-sag*np.sin(t))*yon;B=np.stack([dis,boyu,-n]);o=c+dis*(r-.016);S.append(E@B+o);b=o+np.array([.048,-.016,-.084])@B;d=goz+[yon*.27,-.5,.02]-b;L=np.linalg.norm(d);z=d/L;x=nz(np.cross([0,1,0],z));y=np.cross(z,x);Q=np.stack([x,y,z])
        S.append((kol*[.74,.74,L*.4])@Q+b-z*.01);Ko.append((kol*[1,1,L-.055])@Q+b+z*.055)
    f=lambda W,c_:dict(W=np.concatenate(W).astype(np.float32),U=np.zeros((sum(map(len,W)),3,2)),m=dict(a=0,tex='',c=(*[(q/255)**2.2 for q in c_],1)))
    return [f(S,(226,176,142)),f(Ko,(52,62,84))]
if __name__=='__main__':
    def f(k):
        import kio
        k,a=(k.split('@')+['0'])[:2];g=json.load(open('ic.json'))[k] if os.path.exists('ic.json') else J[k];M,P,_=kio.oku(f'/home/claude/play/Assets/CarData/{k}.bytes');s=kio.corba([p for p in P if not p['ad'].startswith('wheel')]);e=np.array(g[0]);F=(np.cross(s['W'][:,1]-s['W'][:,0],s['W'][:,2]-s['W'][:,0])*(e-s['W'].mean(1))).sum(1)>0
        T=[dict(part='body',mi=i,W=s['W'][F&(s['mi']==i)],U=s['U'][F&(s['mi']==i)]) for i in range(len(M))]
        return ciz(M,T,e,0,8,68,800,450,ek=eller(g[1],g[2],g[3],e,float(a)))[0]
    sayfa(sys.argv[1].split(),f,'el.jpg',3,800,450)
