"""gosterge, vites, el freni ve pedal yerleri -> ic_parca.txt ; modelin kendi kollarini ayri parca yapar"""
from vites import *
import elfren
V=json.load(open('vites.json'));H=json.load(open('elfren.json'))
# --- elle kontrol edilen secimler (goruntulere bakilarak)
YANLIS='arrow_strale arrow_strale_kit corvallo_rosso corvallo_rosso_kit k_s_fiesta k_s_mp4 k_s_roma k_w_0bafa5fd k_w_0ede9426 k_w_52320661 k_w_52d13d3b k_w_675e7831 k_w_adae2edc k_w_b9b69099 k_w_cf851ecb k_s_vgt'.split()
ELV={'k_s_fiesta':[496],'k_w_52320661':[205],'k_w_b9b69099':[169],'k_w_cf851ecb':[277],'t_coupe_kit':[204],'k_w_40216c29':[99],'g_entity_kit':[712],'k_w_192011ef':[191,192,226-0]}
ELV['k_w_192011ef']=[191,192]
PEDALLI='arrow_strale arrow_strale_kit corvallo_rosso corvallo_rosso_kit g_carbonizzare k_s_mp4 k_s_roma k_w_0ede9426 k_w_52d13d3b k_w_adae2edc k_w_d805bec0 k_w_b4183ce6 k_s_vgt k_s_c8 k_w_374890e6 k_w_8bae74bd k_w_da2a656b taurino_furia taurino_furia_kit k_w_675e7831 k_w_7655ffbe k_w_0bafa5fd g_baller k_w_030d2d75 t_suv merk_kurier g_interceptor g_interceptor_sivil g_stanier_polis sehir_otobus'.split()
HBOK='g_granger_polis k_s_fiesta k_s_r32 k_w_11db2d5c k_w_52d13d3b k_w_82fd2008 k_w_b4e5a4c5 k_w_cf851ecb k_w_d0c64b49 k_w_e1486bac k_w_ee082e41 nisora_kaze'.split()
ELH={'k_w_b9b69099':[166,172]};KUTUH={'k_w_26b6b60c':([-.125,.42,-.02],[-.05,.62,.36]),'k_w_83bcb308':([-.05,.5,-.3],[.05,.72,.23])}
KLASIK='k_w_4223fcc8 k_w_505241c8 k_w_8e29bc3f k_w_2935f8fa k_w_3fa89e6b k_w_4016c97b k_w_8f9c9f63 k_w_83bcb308 k_w_0d154803 k_s_malibu k_w_e06683c2 k_s_gt40 k_w_7a246b18 g_dominator_gtx g_granger k_w_c9b36bc8'.split()
DIJITAL='k_s_c8 k_s_roma k_w_b4183ce6 k_w_da2a656b k_w_8bae74bd k_w_a6a35613 k_w_374890e6 k_w_8ebbd203 k_w_675e7831 k_w_7e359874 k_w_2da5059c k_s_vgt k_w_0ede9426 k_w_adae2edc k_w_d805bec0 taurino_furia taurino_furia_kit k_w_b4e5a4c5 arrow_strale arrow_strale_kit k_s_mp4 g_entity g_entity_kit bavaro_m bavaro_m_kit t_suv nisora_kaze_kit k_w_2236d2d7 k_w_5708f2ac g_baller k_w_504ce391'.split()
# gosterge elle ince ayar: (saga, yukari, genislik ya da 0, derinlik farki)
GA={'g_entity':(0,-.035,.2,0),'g_entity_kit':(0,-.035,.22,0),'k_s_apollo':(0,-.015,.24,0),'k_s_countach':(0,-.04,.24,0),'k_s_gt40':(0,0,.26,0),'k_s_mp4':(0,0,.22,0),'k_s_roma':(0,-.02,0,0),'k_w_0bafa5fd':(0,0,.3,-.035),'k_w_0d154803':(0,0,.2,-.05),'k_w_374890e6':(0,-.04,.2,0),'k_w_52320661':(0,0,.2,-.02),'t_coupe_kit':(0,0,.2,-.02),'k_w_5708f2ac':(0,0,.24,0),'k_w_82fd2008':(0,-.02,.24,0),'k_w_83bcb308':(0,-.005,.26,0),'k_w_8bae74bd':(0,-.03,.17,-10.03),'k_w_a6a35613':(0,0,.19,-10.035),'k_w_a2f62937':(0,0,.26,-.04),'k_w_b6a04764':(0,.045,.3,-.02),'k_w_fa3fd5ee':(0,0,.28,-.035),'k_w_56c780a9':(0,.015,.3,0),'g_granger':(0,0,.28,-.03),'k_w_96e6bef8':(0,-.012,0,0),'k_w_66b93b79':(0,-.012,0,0)}
nz=lambda v:np.array(v)/np.linalg.norm(v)
def isinlar(W,o,D):
    """cok isin (gruplu), en yakin mesafe"""
    E1=W[:,1]-W[:,0];E2=W[:,2]-W[:,0];T=o-W[:,0];q=np.cross(T,E1);e2q=(E2*q).sum(1);R=np.full(len(D),9.)
    for i,d in enumerate(D):
        p=np.cross(d,E2);De=(E1*p).sum(1);ok=abs(De)>1e-12;De=np.where(ok,De,1);u=(T*p).sum(1)/De;v=(q@d)/De;t=e2q/De;h=ok&(u>=0)&(v>=0)&(u+v<=1)&(t>1e-4)
        if h.any():R[i]=t[h].min()
    return R
def hesap(k):
    M,P,son,s=yukle2(k);W=s['W'].astype(float);g=G[k];e=np.array(g[:3]);c=np.array(g[3:6]);n=nz(g[6:9]);r=g[9]
    al=np.array([m['a'] for m in M])[s['mi']];kati=al!=2;l=ada(W);O={}
    sag=nz(np.array([1,0,0])-n*n[0]);yuk=np.cross(sag,n);yuk=yuk*np.sign(yuk[1])
    Wy=W[kati&(np.abs(W.mean(1)-e)<1.9).all(1)]
    # ---- gosterge: simidin ust acikligindan gorulen gogus
    m0=nz(c+yuk*r*.60-e);cw=float((c+yuk*r*.6-e)@m0)
    F=m0;X=nz(np.cross([0,1,0],F));Y=np.cross(F,X)
    xs=np.linspace(-.17,.17,15);ys=np.linspace(-.065,.065,7);D0=cw+.17
    def olc(D):
        t=np.array([F*D+X*x+Y*y for y in ys for x in xs]);L=np.linalg.norm(t,axis=1);return (isinlar(Wy,e,t/L[:,None])*(t/L[:,None]@F)).reshape(len(ys),len(xs))
    d=olc(D0);ic=d[1:6,3:12];med=np.median(ic)
    D=med-.014
    if med>cw+.48:D=cw+.2         # onunde gogus yok: simidin az arkasina
    D=max(D,cw+.045)
    d=olc(D);acik=d>D-.02
    # acik genislik / yukseklik
    gx=acik[2:5].mean(0)>.5;w=.0
    for j in range(8):
        if gx[7-j] and gx[7+j]:w=xs[7+j]*2
        else:break
    w=float(np.clip(w+.02,.2,.33))
    gt=[i for i,m in enumerate(M) if m['ad']=='ic_gosterge'];O['sil']=np.zeros(len(W),bool)
    if k in GA:
        a=GA[k];print(k,'med',round(med,3),'cw',round(cw,3)) if a[3]<-1 else 0;D=max(D+a[3],cw+.05) if a[3]>-1 else cw+a[3]+10;P0=e+F*D+X*a[0]+Y*a[1];w=a[2] or w
    else:P0=e+F*D
    if gt:
        gs=np.isin(s['mi'],gt);q=W[gs];O['sil']=gs;p=np.unique(q.reshape(-1,3).round(5),axis=0);P0=p.mean(0);nn=nz(np.cross(q[0,1]-q[0,0],q[0,2]-q[0,0]));nn*=np.sign(nn@(e-P0));X2=nz(np.cross([0,1,0],-nn));w=float(np.ptp(p@X2));F=-nn;P0=P0+nn*.006
        if k=='k_w_4016c97b':P0=P0+nn*.05
        if k=='sehir_otobus':P0=P0+np.array([0,.14,.0])+nn*.07;w=.27
    O['gos']=[*P0,*(-F),w,0 if k in KLASIK else 2 if k in DIJITAL else 1];O['acik']=float(acik.mean());O['cw']=cw;O['D']=D
    # ---- vites
    u=ELV.get(k) or ([] if k in YANLIS or not V[k] or V[k][0][1]<=.035 else V[k][0][2]);cx=cx0(e);sy=1. if cx>e[0] else -1.
    kol=np.isin(l,u) if u else np.zeros(len(W),bool)
    def yuzey(x,z,ust):return ust-isin(Wy,np.array([x,ust,z]),np.array([0,-1.,0]))
    if u:
        q=W[kol].reshape(-1,3);lo,hi=q.min(0),q.max(0);b=q[q[:,1]<lo[1]+.25*(hi[1]-lo[1])];t=q[q[:,1]>hi[1]-min(.05,.3*(hi[1]-lo[1]))]
        taban=np.array([(b[:,0].min()+b[:,0].max())/2,lo[1],(b[:,2].min()+b[:,2].max())/2]);top=(t.min(0)+t.max(0))/2;O['vit']=[0,*top,*taban]
    elif k in PEDALLI:O['vit']=[1,cx,e[1]-.5,e[2]+.3,cx,e[1]-.6,e[2]+.3]
    else:
        best=None
        for z in np.arange(.24,.44,.04):
            y=max(yuzey(cx+dx,e[2]+z,e[1]-.26) for dx in(-.02,0,.02));sc=-abs(y-(e[1]-.55))-abs(z-.34)*.3
            if y>e[1]-.95 and (best is None or sc>best[0]):best=(sc,y,e[2]+z)
        if best is None:best=(0,e[1]-.85,e[2]+.34)
        y=best[1];L=float(np.clip(e[1]-.43-y,.115,.42));O['vit']=[2,cx,y+L,best[2]-.02,cx,y,best[2]]
    vx,vz=O['vit'][1],O['vit'][6]
    # ---- el freni
    uh=ELH.get(k) or (H[k][0] if k in HBOK else [])
    if k in KUTUH:
        a,b_=map(np.array,KUTUH[k]);lo,hi,nn=kutu(W,l);uh=np.nonzero((lo>=a).all(1)&(hi<=b_).all(1))[0].tolist()
    hk=np.isin(l,uh)&~kol if len(uh) else np.zeros(len(W),bool)
    if hk.any():
        q=W[hk].reshape(-1,3);lo,hi=q.min(0),q.max(0);S=hi-lo;on=q[q[:,2]>hi[2]-.3*S[2]];ar=q[q[:,2]<lo[2]+.15*S[2]];O['hb']=[0,*((on.min(0)+on.max(0))/2),(ar[:,0].min()+ar[:,0].max())/2,ar[:,1].min(),lo[2]]
    else:
        best=None
        for dx in(-.075,.075,-.05,.05,0.):      # surucu tarafi once
            x=cx+dx*sy*1.;z0=min(vz-.34,e[2]+.04) if O['vit'][0]!=1 else e[2]+.02
            yy=[yuzey(x+a,z0+b,e[1]-.3) for b in(0,.07,.14,.21,.27) for a in(-.015,.015)];y=max(yy);sc=-max(0,max(yy)-min(yy)-.04)*1.5-max(0,y-(e[1]-.5))*2-abs(dx)*.1-(.1 if y<e[1]-.9 else 0)
            if best is None or sc>best[0]:best=(sc,x,y,z0)
        _,x,y,z0=best;y=max(y,e[1]-.8);O['hb']=[1,x,y+.055,z0+.235,x,y+.012,z0]
    # ---- pedallar
    zs=e[2]+np.array([.5,.6,.7]);fy=np.median([yuzey(e[0]+dx,z,e[1]-.55) for dx in(-.1,0,.1) for z in zs]);fy=float(np.clip(fy,e[1]-1.08,e[1]-.72))
    ileri=min(isin(Wy,np.array([e[0]+dx,fy+.14,e[2]+.42]),np.array([0,0,1.])) for dx in(-.11,0,.11));pz=e[2]+float(np.clip(.42+ileri-.07,.62,.92))
    O['ped']=[e[0],fy+.13,pz];O['kol'],O['hk']=kol,hk;return O,M,P,son,s,e,c,n,r
def satir(k,O):
    return k+' '+' '.join('%.4f'%x if isinstance(x,float) or isinstance(x,np.floating) else str(x) for x in [*map(float,O['gos'][:7]),O['gos'][7],O['vit'][0],*map(float,O['vit'][1:]),O['hb'][0],*map(float,O['hb'][1:]),*map(float,O['ped'])])
def kutu3(a,b,w,h=None):
    """a->b cubuk"""
    a,b=np.array(a,float),np.array(b,float);z=nz(b-a);x=nz(np.cross([0,1,0] if abs(z[1])<.9 else [1,0,0],z));y=np.cross(z,x);h=h or w;c=[a+x*i*w/2+y*j*h/2+(b-a)*t for t in(0,1) for i,j in((-1,-1),(1,-1),(1,1),(-1,1))]
    f=[(0,1,2),(0,2,3),(4,6,5),(4,7,6)]+[t for i in range(4) for t in((i,(i+1)%4,4+(i+1)%4),(i,4+(i+1)%4,4+i))];return np.array([[c[i] for i in t] for t in f],np.float32)
def ek(O):
    R=[];ren=lambda W,c:R.append(dict(W=np.asarray(W,np.float32),U=np.zeros((len(W),3,2)),m=dict(a=0,tex='',c=(*c,1))))
    g=np.array(O['gos'][:3]);F=-np.array(O['gos'][3:6]);X=nz(np.cross([0,1,0],F));Y=np.cross(F,X);w=O['gos'][6];h=w*.44
    def q(x0,x1,y0,y1,d=0):a=[g+X*x+Y*y-F*d for x,y in((x0,y0),(x1,y0),(x1,y1),(x0,y1))];return [[a[0],a[2],a[1]],[a[0],a[3],a[2]]]
    def disk(x,y,rr,d):return [[g+X*x+Y*y-F*d,g+X*(x+rr*np.cos(a))+Y*(y+rr*np.sin(a))-F*d,g+X*(x+rr*np.cos(a+.4))+Y*(y+rr*np.sin(a+.4))-F*d] for a in np.arange(0,6.3,.3927)]
    ren(q(-w/2,w/2,-h/2,h/2),(.01,.01,.012));st=[(.8,.75,.55),(.8,.8,.8),(.05,.5,.9)][O['gos'][7]];ren(disk(-w*.27,0,h*.44,.002),st);ren(disk(w*.27,0,h*.44,.002),st);ren(disk(0,-h*.2,h*.2,.002),(.9,.4,.1))
    if O['vit'][0]==2:ren(kutu3(O['vit'][4:],O['vit'][1:4],.02),(.9,.1,.1))
    if O['hb'][0]==1:ren(kutu3(O['hb'][4:],O['hb'][1:4],.03),(.1,.8,.1))
    for dx in(-.12,0,.11):p=np.array(O['ped'])+[dx,0,0];ren(kutu3(p-[0,.04,-.01],p+[0,.04,.03],.055,.015),(.7,.7,.75))
    return R
if __name__=='__main__':
    from el import eller
    ks=sorted(G);sec=sys.argv[1].split() if len(sys.argv)>1 else ks;yaz=len(sys.argv)<2;L=[];J={}
    for k in sec:
        O,M,P,son,s,e,c,n,r=hesap(k);J[k]=O;L.append(satir(k,O));print(k,'acik=%.2f simit=%.2f D=%.2f w=%.2f'%(O['acik'],O['cw'],O['D'],O['gos'][6]),'vites',O['vit'][0],int(O['kol'].sum()),'hb',O['hb'][0],int(O['hk'].sum()),flush=True)
    if yaz:
        os.makedirs('cikti2',exist_ok=True)
        for k in sec:
            O=J[k];M,P,son,s=yukle2(k);kay=0
            yeni={n:dict(ad=n,piv=np.array(O[v][4:7],'<f4'),subs=[]) for n,v in(('vites','vit'),('elfren','hb'))}
            for p in P:
                if p['ad']!='body':continue
                for q in p['subs']:
                    n_=len(q['I']);a,b_,c_=(O[x][kay:kay+n_] for x in('kol','hk','sil'));kay+=n_
                    for n,g in(('vites',a),('elfren',b_&~a)):
                        if g.any():u,iv=np.unique(q['I'][g],return_inverse=True);yeni[n]['subs'].append(dict(mi=q['mi'],V=(q['V'][u]+p['piv']-yeni[n]['piv']).astype('<f4'),N=q['N'][u],U=q['U'][u],I=iv.reshape(-1,3)))
                    q['I']=q['I'][~(a|b_|c_)]
            P=P+[y for y in yeni.values() if y['subs']];kio.yaz(f'cikti2/{k}.bytes',M,P,son)
    if yaz:open('ic_parca.txt','w').write('\n'.join(L)+'\n')
    def f(k,yaw=0,pit=8,fov=68,W_=400,H_=225):
        O,M,P,son,s,e,c,n,r=hesap(k) if k not in J else (J[k],*yukle2(k),*[np.array(G[k][i:j]) for i,j in((0,3),(3,6),(6,9))],G[k][9])
        s=kio.corba([p for p in P if not p['ad'].startswith('wheel')]);W=s['W'];F=(np.cross(W[:,1]-W[:,0],W[:,2]-W[:,0])*(e-W.mean(1))).sum(1)>0
        nb=sum(len(q['I']) for p in P if p['ad']=='body' for q in p['subs']);hl=np.zeros(len(W),bool)
        pb=np.array([p['ad']=='body' for p in P if not p['ad'].startswith('wheel')])[s['pt']];hl[np.nonzero(pb)[0]]=J[k]['kol']|J[k]['hk'];F=F.copy();F[np.nonzero(pb)[0]]&=~J[k]['sil']
        T=[dict(part='body',mi=i,W=W[F&~hl&(s['mi']==i)],U=s['U'][F&~hl&(s['mi']==i)]) for i in range(len(M))]
        sx=1 if e[0]<.05 else -1
        return ciz(M,T,e,yaw*sx,pit,fov,W_,H_,ek=ek(J[k])+[dict(W=W[hl],U=s['U'][hl],m=dict(a=0,tex='',c=(1,0,.8,1)))])[0]
    for q in range(0,len(sec),40):
        sayfa(sec[q:q+40],lambda k:f(k),f'/tmp/y{q//40}.jpg',5,400,225);sayfa(sec[q:q+40],lambda k:f(k,22,44,75),f'/tmp/z{q//40}.jpg',5,400,225)
