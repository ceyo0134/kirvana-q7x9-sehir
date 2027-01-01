"""Ic mekan araci: ters modeller, yanlis saydamlar, acilan camlar, verici ic mekan, ayri direksiyon, logosuz gobek, kapali tavan ici, goz noktasi"""
from don2 import *
import kio,bul,subprocess,shutil
SRC=os.environ.get('SRC','/home/claude/ic/kaynak');OUT='/home/claude/ic/cikti';os.makedirs(OUT,exist_ok=True)
TERS='k_s_malibu k_s_rx7 k_w_3fa89e6b k_w_505241c8 k_w_8ebbd203 k_w_8f9c9f63 k_w_4016c97b sehir_otobus'.split()
CAM=dict(bavaro_m=[7],g_dominator=[8],g_dominator_kit=[1],k_s_countach=[2],k_s_s13=[16],k_w_030d2d75=[7],k_w_192011ef=[8],k_w_4016c97b=[4],t_suv=[10],g_alpha_kit=[2],k_w_b4e5a4c5=[1])
SIL=dict(k_w_b9b69099=[7,5])
OPAK=dict(k_w_091551ed=('hepsi',[16,27,26,2,3]),k_s_gt40=('hepsi',[3,22,2,27,15,25,26]))   # dokudaki alfa saydamlik degil
GLASS=re.compile('glass|window|vetro|cristal|light|lamp|lens|cam_|shadow',re.I)
# hedef: (verici, gercek boy m)
VER=dict(bavaro_m=('64160316',4.79),g_dominator=('3c29e5ee',5.02),k_s_countach=('0f61141f',4.14),k_s_s13=('b37cea6e',4.5),k_w_030d2d75=('a7a865ac',4.96),k_w_192011ef=('3c28f3d1',5.11),k_w_4016c97b=('166d8219',5.33),k_w_675e7831=('c1715ab2',4.64),k_w_b9b69099=('4c3c05da',4.68),t_suv=('3db45bf3',4.6),g_alpha=('ec9fc578',4.43),g_alpha_kit=('ec9fc578',4.43),k_w_1cc15628=('ec9fc578',4.43),k_w_b4e5a4c5=('9ed5d043',4.5),t_sedan=('8ac8d31f',5.18),k_w_83bcb308=('ee5f8e44',4.14))
DIREK=dict(k_w_0ede9426=([-.307,.636,.549],[0,.2,-.98],.178),k_w_374890e6=([-.393,.736,.649],[0,.12,-.993],.176),t_arazi=([-.357,1.588,-.202],[0,.33,-.944],.19))
B=json.load(open('bul.json'));DV=json.load(open('donv.json'))
def duz(v):return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-12)
def yn(W):return np.cross(W[:,1]-W[:,0],W[:,2]-W[:,0])
def cevir(P):
    """180 derece: tekerler capraz yer degistirir"""
    ad={'wheel-front-left':'wheel-back-right','wheel-back-right':'wheel-front-left','wheel-front-right':'wheel-back-left','wheel-back-left':'wheel-front-right'}
    k=np.array([-1,1,-1],np.float32)
    for p in P:
        p['ad']=ad.get(p['ad'],p['ad']);p['piv']=p['piv']*k
        for q in p['subs']:q['V']=q['V']*k;q['N']=q['N']*k
    ser='body wheel-front-left wheel-front-right wheel-back-left wheel-back-right'.split();P.sort(key=lambda p:ser.index(p['ad']) if p['ad'] in ser else 9)
def sec(s,m):return {k:v[m] for k,v in s.items()}
def kat(*L):return {k:np.concatenate([l[k] for l in L]) for k in L[0]}
def Tl(s,M,gizli=()):  # ciz() icin
    return [dict(part='body',mi=i,W=s['W'][s['mi']==i],U=s['U'][s['mi']==i],ix=np.nonzero(s['mi']==i)[0]) for i in range(len(M)) if i not in gizli]
def gorunen(s,M,eye,yaw,pitch,fov=92,W=500,H=500,culled=False):
    T=Tl(s,M);_,idb,zb,Bz=ciz(M,T,np.asarray(eye,float),yaw,pitch,fov,W,H);u=np.unique(idb[idb>=0]);r=[]
    for (b0,i) in Bz:
        g=u[(u>=b0)&(u<b0+len(T[i]['W']))]-b0;r.append(T[i]['ix'][g])
    return np.concatenate(r) if r else np.zeros(0,int)
def saydam(key,M,s):
    """saydam sanilan opak ucgenler -> opak kopya malzeme"""
    A=np.linalg.norm(yn(s['W']),axis=1);z=OPAK.get(key)
    for i in range(len(M)):
        m=M[i];q=np.nonzero(s['mi']==i)[0]
        if m['a']!=2 or not len(q):continue
        if z:
            if i in z[1] :continue
            o=q
        else:
            if m['c'][3]<.9 or (GLASS.search(m['ad']) and 'int' not in m['ad'].lower()) or 'vetro' in m['ad']:continue
            t=tex(m['tex'])
            if t is None:
                if re.search('chassiyo|phong|SG1',m['ad']):o=q
                else:continue
            else:
                h,w=t.shape[:2];u=s['U'][q];a=np.mean([t[((1-(u@np.array([0,1]))@b%1)*h).astype(int)%h,((u@np.array([1,0]))@b%1*w).astype(int)%w,3] for b in np.array([[1,1,1],[4,1,1],[1,4,1],[1,1,4]])/np.array([[3],[6],[6],[6]])],0);o=q[a>.85]
                if A[o].sum()<.25*A[q].sum() or A[o].sum()<.02:continue
        n=dict(m,ad=m['ad']+'_opak',a=0 if z else 1,f=m['f'].copy());n['f'][3]=1;n['c']=n['f'][:4];M.append(n);s['mi'][o]=len(M)-1
def profil_(W,lo,hi,sx=(.15,.5),n=220):
    """ust profil y(z) (surucu seridi, iki taraf)"""
    T=W[(np.abs(W[...,0].mean(1))<sx[1]+.25)];z=np.linspace(lo[2],hi[2],n);M0=[dict(c=(1,1,1,1),a=0,tex='',em=0)]
    c=[(lo[0]+hi[0])/2,30,(lo[2]+hi[2])/2];H=hi[2]-lo[2];_,_,zb,_=ciz(M0,[dict(part='body',mi=0,W=T,U=np.zeros((len(T),3,2)))],np.array(c),0,89.99,2*np.degrees(np.arctan(H/2/30)),200,n)
    y=np.where(zb>0,30-1/np.maximum(zb,1e-9),0);s=H/n;ax=(np.arange(200)-99.5)*s;y=np.median(y[:,(np.abs(ax)>sx[0])&(np.abs(ax)<sx[1])],1)[::-1];return z,y
def kabin(W,lo,hi):
    """on cam dibi z,y  ; tavan y,z ; """
    z,y=profil_(W,lo,hi);H=y.max();k=len(z)-1;it=np.argmax(y[int(len(z)*.25):int(len(z)*.8)])+int(len(z)*.25)
    # tavandan one in: egim azalana kadar
    dy=np.gradient(np.convolve(np.pad(y,4,'edge'),np.ones(9)/9,'valid'),z);j=it
    while j<len(z)-3 and y[j]>H*.93:j+=1
    while j<len(z)-3 and dy[j]<-.22:j+=1
    return dict(zc=z[j],yc=y[j],H=H,zt=z[it])
def kutu(W):A=W.reshape(-1,3);return np.percentile(A,.05,0),np.percentile(A,99.95,0)
def verici(key,M,s,lo,hi):
    u,boy=VER[key];DM,DT=don(u)
    if u=='9ed5d043':
        for t in DT:
            c=t['W'].mean(1);m=(np.abs(c[:,0])<1.15)&(np.abs(c[:,2])<2.4);t['W']=t['W'][m];t['U']=t['U'][m]
    dv=DV[u];k=-1 if dv['ters'] else 1;dv=dict(dv)
    if u in KIRP:
        kx,ky,kz=KIRP[u]
        for t in DT:
            c=t['W'].mean(1);m=(np.abs(c[:,0])<kx)&(c[:,1]<ky)&(np.abs(c[:,2])<kz);t['W']=t['W'][m];t['U']=t['U'][m]
    if u in YENI:dv=YENI[u];k=-1 if dv['ters'] else 1
    for t in DT:t['W']=t['W']*np.array([k,1,k],np.float32)
    ds=dict(W=np.concatenate([t['W'] for t in DT]),U=np.concatenate([t['U'] for t in DT]),mi=np.concatenate([np.full(len(t['W']),t['mi']) for t in DT]))
    c=np.array(dv['c'])*[k,1,k];n=np.array(dv['n'])*[k,1,k];
    if n[2]>0:n=-n
    ol=boy/4.5;ds['W']=ds['W']*ol;c=c*ol;dlo,dhi=kutu(ds['W'])
    hk=kabin(s['W'],lo,hi);dk=kabin(ds['W'],dlo,dhi)
    # gorunurluk (camsiz)
    e0=c+np.array([0,.3,-.46]);V=[];camd=[i for i,m in enumerate(DM) if m['a']==2 or re.search('glass|window|vitre|cam$',m['ad'],re.I)]+SAYDAMD.get(u,[])
    boya=[i for i,m in enumerate(DM) if re.search(BOYAD.get(u,'carpaint|carpnt|paint(?!.*int)|body'),m['ad'],re.I)]
    gs=sec(ds,~np.isin(ds['mi'],camd+boya));DM2=[dict(m,a=0 if m['a']==2 else m['a']) for m in DM]
    for ex in (e0,e0+[.05,-.05,.05],e0*np.array([-1,1,1])):
        for yw,pt in ((0,0),(90,0),(180,0),(270,0),(0,80),(0,45),(0,-80)):V.append(gorunen(gs,DM2,ex,yw,pt,95,700,700))
    for yw in range(0,360,45):
        a=np.radians(yw);V.append(gorunen(gs,DM2,np.array([-np.sin(a)*3.2,dk['H']*1.15,c[2]-.3-np.cos(a)*3.2]),yw,9,40,700,700))
    v=np.unique(np.concatenate(V));gs=sec(gs,v)
    # esle: on cam dibi ve tavan
    sy=(hk['H']-hk['yc'])/(dk['H']-dk['yc']);sx=min(1.15,(hi[0]-lo[0])/(dhi[0]-dlo[0]));oz=AYAR.get(key,{})
    if oz.get('ayni'):   # ayni model: kutudan kutuya
        r=(hi-lo)/(dhi-dlo);f=lambda p:(p-dlo)*r+lo
    else:
        sy=np.clip(sy,.8,1.15);f=lambda p:np.stack([p[...,0]*sx,(p[...,1]-dk['yc'])*sy+hk['yc'],p[...,2]-dk['zc']+hk['zc']],-1)
    d_=np.array(oz.get('kay',(0,0,0)));g=lambda p:f(p)+d_
    c2=g(c[None])[0];r2=dv['r']*ol*min(1.1,sx);W=g(gs['W']).astype(np.float32)
    zb=hk['zc']+oz.get('on',.03);cm=W.mean(1);ok=(W[...,2].max(1)<zb)&(W[...,1].min(1)>.1)
    # hedefin dis kabugundan tasanlari at
    ok&=~tasan(s['W'],lo,hi,W)
    if oz.get('ust')!=False and not oz.get('ayni'):ok&=(cm[:,1]<hk['yc']+np.where((cm[:,2]>c2[2]-.6)&(np.abs(cm[:,0])>(hi[0]-lo[0])*.5-.24),.02,.14))|(np.linalg.norm(cm-c2,axis=1)<r2*1.25)|((cm[:,2]<c2[2]-.3)&(np.abs(cm[:,0])<.62)&(cm[:,1]<hk['H']-.2))
    gs=sec(gs,ok);gs['W']=W[ok]
    print(key,AD[u][:26],'hedef',{a:round(float(b),2) for a,b in hk.items()},'verici',{a:round(float(b),2) for a,b in dk.items()},'ucgen',len(ok),ok.sum(),'dir',c2.round(2),flush=True)
    # malzemeler
    mp={}
    for i in np.unique(gs['mi']):
        m=DM[i];tx='';t=tex(m['tex'])
        if t is not None:
            tx=f'ic_{u}_{m["tex"].split("_")[1]}'
            if not os.path.exists(f'{OUT}/{tx}.jpg') and not os.path.exists(f'{OUT}/{tx}.png'):
                im=Image.fromarray((t*255).astype(np.uint8));im.thumbnail((512,512));
                if m['a']==1:im.save(f'{OUT}/{tx}.png')
                else:im.convert('RGB').save(f'{OUT}/{tx}.jpg',quality=88)
            TX[tx]=t
        if t is not None and m['a']!=1:
            uv=gs['U'][gs['mi']==i];yay=(uv.reshape(-1,2).max(0)-uv.reshape(-1,2).min(0)).max();L=t[...,:3].mean(-1)
            if yay>5 and L.std()>.1:
                m=dict(m,c=(*(np.array(m['c'][:3])*t[...,:3].mean((0,1))**2.2*.45),1),tex='');t=None;tx=''
        f9=np.array([*m['c'][:3],1,min(.9,m['met'] if m['met']<1 or t is None else 0)*(0 if 'int' in m['ad'] else 1),max(.1,1-m['pur']),0,0,0],np.float32)
        if f9[4]>.5 and f9[:3].max()<.4:f9[4]=.1
        ren=oz.get('renk',{}).get(m['ad'])
        if ren:f9[:3]=ren
        if max(m['em'])>.05 and t is not None:f9[6:9]=0
        M.append(dict(ad='ic_'+re.sub('[^A-Za-z0-9]','',m['ad'])[:16]+f'_{i}'+('' if not GLASS.search(m['ad']) else ''),f=f9,c=f9[:4],a=1 if m['a']==1 else 0,tex=tx));mp[i]=len(M)-1
        M[-1]['ad']=GLASS.sub('x',M[-1]['ad'])
    N=duz(yn(gs['W']));N=np.repeat(N[:,None],3,1).astype(np.float32)
    gs=dict(W=gs['W'],N=yumusak(gs['W'],gs['mi']),U=gs['U'].astype(np.float32),mi=np.array([mp[i] for i in gs['mi']]),pt=np.zeros(len(gs['mi']),int))
    # isaret: goz tarafina bakan yuz on olsun
    gs=hafif(gs,M,oz.get('ucgen',45000));return gs,(c2,n,r2)
def yumusak(W,mi,ac=40):
    fn=yn(W);q=np.round(W.reshape(-1,3)*5000).astype(np.int64);_,inv=np.unique(q,axis=0,return_inverse=True);inv=inv.reshape(-1);f=np.repeat(duz(fn),3,0);ag=np.repeat(fn,3,0)
    S=np.zeros((inv.max()+1,3));np.add.at(S,inv,ag);n=duz(S[inv]);k=(n*f).sum(1)<np.cos(np.radians(ac));n[k]=f[k];return n.reshape(-1,3,3).astype(np.float32)
def harita(W,lo,hi,eks,isr,n=260):
    """eks ekseni boyunca dis kabuk haritasi: isr=+1 en buyuk deger"""
    o=[a for a in range(3) if a!=eks];g=np.full((n,n),-9.)
    Q=W[...,[o[0],o[1]]];u=(Q-lo[o])/(hi[o]-lo[o])*(n-1);h=W[...,eks]*isr
    S=np.concatenate([u,(h[...,None]+20)],-1).astype(np.float64);img=np.zeros((n,n,3),np.float32);zb=np.zeros((n,n));idb=-np.ones((n,n),np.int64)
    ras(S,np.zeros((len(W),3,2)),np.ones(len(W)),np.zeros((1,1,4),np.float32),False,np.ones(3),False,img,zb,idb,np.arange(len(W)));return zb-20,o
def tasan(W,lo,hi,X,pay=.012):
    k=np.zeros(len(X),bool);n=260
    for eks,isr in((1,1),(0,1),(0,-1)):
        h,o=harita(W,lo,hi,eks,isr,n);p=X.reshape(-1,3);u=np.clip(((p[:,o]-lo[o])/(hi[o]-lo[o])*(n-1)).round().astype(int),0,n-1);d=h[u[:,1],u[:,0]];t=p[:,eks]*isr>d-pay;k|=t.reshape(-1,3).any(1)
    return k
def hafif(s,M,hedef):
    if len(s['W'])<hedef:return s
    d=f'/tmp/hf{os.getpid()}';shutil.rmtree(d,ignore_errors=True);os.makedirs(d+'/o');kio.yaz(d+'/x.bytes',M,parcala(s,['body'],[np.zeros(3)]))
    t=open(K+'tools/hafiflet.mjs').read();t=re.sub(r'GOVDE = \d+',f'GOVDE = {hedef}',t);t=re.sub(r'HATA_G = [\d.]+','HATA_G = 0.004',t);open(d+'.mjs','w').write(t.replace("if (OUT === DIR) for","if (false) for"))
    subprocess.run(['node',d+'.mjs',d,d+'/o'],env=dict(os.environ,MESHOPT_YOL='/home/claude/ic/m'),stdout=subprocess.DEVNULL,check=True)
    _,P,_=kio.oku(d+'/o/x.bytes');return kio.corba(P)
def parcala(s,adlar,piv):
    P=[]
    for k,a in enumerate(adlar):
        p=dict(ad=a,piv=np.asarray(piv[k],np.float32),subs=[]);q=s['pt']==k
        for i in np.unique(s['mi'][q]):
            j=q&(s['mi']==i);V=(s['W'][j].reshape(-1,3)-p['piv']).astype(np.float32);N=s['N'][j].reshape(-1,3).astype(np.float32);U=s['U'][j].reshape(-1,2).astype(np.float32)
            b=np.concatenate([V,N,U],1);_,ix,inv=np.unique(np.ascontiguousarray(b).view([('',b.dtype)]*8).ravel(),return_index=True,return_inverse=True);p['subs'].append(dict(mi=int(i),V=V[ix],N=N[ix],U=U[ix],I=inv.reshape(-1,3)))
        P.append(p)
    return P
def bil(W,olc=2000):
    q=np.round(W.reshape(-1,3)*olc).astype(np.int64);_,inv=np.unique(q,axis=0,return_inverse=True);inv=inv.reshape(-1,3);n=inv.max()+1
    _,l=bul.connected_components(bul.coo_matrix((np.ones(len(inv)*2),(np.r_[inv[:,0],inv[:,1]],np.r_[inv[:,1],inv[:,2]])),(n,n)),False);return l[inv[:,0]]
def direksiyon(s,c,n,r):
    """direksiyona ait ucgen maskesi"""
    c,n=np.asarray(c),np.asarray(n)/np.linalg.norm(n);d=s['W']-c;h=d@n;ro=np.linalg.norm(d-h[...,None]*n,axis=-1);ic=(ro<r*1.05)&(h>-.085)&(h<.15)&(s['pt'][:,None]==0);t=ic.all(1);yk=np.nonzero(ic.any(1)&(s['pt']==0))[0]
    if not len(yk):return np.zeros(len(t),bool)
    l=bil(s['W'][np.nonzero(np.linalg.norm(s['W'].mean(1)-c,axis=1)<1.2)[0]]);ix=np.nonzero(np.linalg.norm(s['W'].mean(1)-c,axis=1)<1.2)[0]
    top=np.bincount(l);ii=np.bincount(l,t[ix]);o=ii/np.maximum(top,1);m=np.zeros(len(t),bool);m[ix]=(o[l]>.97)
    # kulisler/gosterge: en gerideki noktasi cok asagida olan kucuk parcalar kalsin
    hm=h.min(1);
    halk=(ro.max(1)>r*.8)&t
    if (m&halk).sum()<.5*halk.sum() :m|=halk&(h.min(1)>-.05)   # butun ic mekan tek parca: ucgen bazinda
    k=m&t
    lb=l[np.searchsorted(ix,np.nonzero(k)[0])];kk=np.nonzero(k)[0]
    for g in np.unique(lb):
        j=kk[lb==g]
        if h[j].max()<-.045:k[j]=False     # tamamen arkada: kolon / gosterge
    return k
UCGEN=();YARI={};SONRA={};RENKIC={};GOST={};CAMSEC={};GOZ={};GOBEK={};YAZI={};ONCE={};KIRP={};SAYDAMD={};BOYAD={};AYAR={};YENI={}
exec(open('ayar.py').read())
def icbosalt(key,M,s,lo,hi,w):
    """hedefin disaridan gorunmeyen kabin ici ucgenlerini at (camlar opak sayilir)"""
    gv=sec(s,s['pt']==0);M2=[dict(m,a=0) for m in M];V=[];cz=(lo[2]+hi[2])/2
    for e in (2,18,45,80):
        for yw in range(0,360,30):
            a,b=np.radians(yw),np.radians(e);R=14;V.append(gorunen(gv,M2,[-np.sin(a)*np.cos(b)*R,.6+np.sin(b)*R,cz-np.cos(a)*np.cos(b)*R],yw,e,22,900,500))
    g=np.zeros(len(gv['mi']),bool);g[np.unique(np.concatenate(V))]=True;c=gv['W'].mean(1);hk=kabin(gv['W'],lo,hi);o=AYAR.get(key,{})
    ic=(np.abs(c[:,0])<(hi[0]-lo[0])*.5-.06)&(c[:,1]>.13)&(c[:,2]<w[0][2]+(.95 if o.get('ayni') else .62))&(c[:,2]>w[0][2]-o.get('ark',2.1))
    at=ic&~g;k=np.ones(len(s['mi']),bool);k[np.nonzero(s['pt']==0)[0][at]]=False;print('   ic bosaltildi',at.sum(),'/',len(at));return sec(s,k)
def isle(key,yaz=True):
    M,P,son=kio.oku(f'{SRC}/{key}.bytes')
    if key in TERS:cevir(P)
    s=kio.corba(P);adl=[p['ad'] for p in P];piv=[p['piv'] for p in P]
    if key in SIL:s=sec(s,~np.isin(s['mi'],SIL[key]))
    if key in ONCE:s=ONCE[key](M,s)
    gv=s['pt']==0;lo,hi=s['W'][gv].reshape(-1,3).min(0),s['W'][gv].reshape(-1,3).max(0)
    for i in CAM.get(key,[]):
        m=M[i];
        if 'Material' in m['ad'] or 'reflet' in m['ad'] or 'Color' in m['ad'] or m['ad']=='material':m['ad']='Glass_'+m['ad']
        m['a']=2;m['f'][:4]=(.02,.02,.02,.62);m['f'][4:6]=(.1,.92);m['c']=m['f'][:4]
    saydam(key,M,s);w=None
    if key in VER:g,w=verici(key,M,s,lo,hi);s=icbosalt(key,M,s,lo,hi,w);at=ATLA.get(key);s=kat(s if not at else sec(s,~at(s)),g)
    elif key in DIREK:w=DIREK[key]
    elif B[key]['d']:
        b=B[key]['d'][0];w=(b['c'],b['n'],b['r'])
        if key in TERS:w=(np.array(b['c'])*[-1,1,-1],np.array(b['n'])*[1,-1,1],b['r'])
    if w is None:return M,s,adl,piv,None,son
    c,n,r=np.array(w[0],float),np.array(w[1],float),float(w[2]);n/=np.linalg.norm(n)
    return M,s,adl,piv,(c,n,r),son
def camsec(key,M,s):
    """govdeyle ayni malzemede duran camlari ayir"""
    i,ymin,esik=CAMSEC[key];j=[q for q in range(len(M)) if q==i or (M[q]['tex']==M[i]['tex'] and M[q]['ad']==M[i]['ad']+'_opak')];c=s['W'].mean(1);q=np.isin(s['mi'],j)&(s['pt']==0)&(c[:,1]>ymin)
    t=tex(M[i]['tex']);h,w=t.shape[:2];u=s['U'].mean(1);L=t[((1-u[:,1]%1)*h).astype(int)%h,(u[:,0]%1*w).astype(int)%w,:3].max(-1)
    f=np.array([.02,.02,.02,.6,.1,.92,0,0,0],np.float32);M.append(dict(ad='Glass_cam',f=f,c=f[:4],a=2,tex=''));s['mi'][q&(L<esik)]=len(M)-1
def ustu(W,x,y,z):
    """(x,z) uzerinde y'den yukaridaki en alcak yuzey"""
    a=W[:,:,[0,2]]-np.array([x,z]);d=lambda p,q:p[:,0]*q[:,1]-p[:,1]*q[:,0];w0,w1,w2=d(a[:,1],a[:,2]),d(a[:,2],a[:,0]),d(a[:,0],a[:,1]);t=w0+w1+w2;ok=(((w0>=0)&(w1>=0)&(w2>=0))|((w0<=0)&(w1<=0)&(w2<=0)))&(abs(t)>1e-9)
    Y=(w0*W[:,0,1]+w1*W[:,1,1]+w2*W[:,2,1])[ok]/t[ok];Y=Y[Y>y];return Y.min() if len(Y) else 9.
def ekle(s,W,N,mi,pt=0,U=None):
    n=len(W);return kat(s,dict(W=W.astype(np.float32),N=N.astype(np.float32),U=np.zeros((n,3,2),np.float32) if U is None else U,mi=np.full(n,mi) if np.isscalar(mi) else mi,pt=np.full(n,pt)))
def malz(M,ad,c,met=0,pur=.25,tx=''):
    f=np.array([*c,1,met,pur,0,0,0],np.float32);M.append(dict(ad=ad,f=f,c=f[:4],a=0,tex=tx));return len(M)-1
def renk(M,s,q):
    R=np.zeros(3);T=0;A=np.linalg.norm(yn(s['W'][q]),axis=1);mi=s['mi'][q];u=s['U'][q].mean(1)
    for i in np.unique(mi):
        k=mi==i;c=np.tile(M[i]['c'][:3],(k.sum(),1)).astype(float);t=tex(M[i]['tex'])
        if t is not None:h,w=t.shape[:2];c=c*t[((1-u[k,1]%1)*h).astype(int)%h,(u[k,0]%1*w).astype(int)%w,:3]**2.2
        R+=(c*A[k,None]).sum(0);T+=A[k].sum()
    return R/max(T,1e-9)
def son(key):
    M,s,adl,piv,w,kuyruk=isle(key)
    if key in CAMSEC:camsec(key,M,s)
    if w is None:return key,None,M,s,adl,piv,kuyruk
    c,n,r=w;r=YARI.get(key,r);dm=direksiyon(s,c,n,r);s['pt'][dm]=9
    if key in YAZI:YAZI[key](M,s,c,n,r)
    g=GOZ.get(key,(0,.30,-.46));op=np.array([m['a']!=2 for m in M])[s['mi']]&(s['pt']==0)
    yk=s['W'][op];yk=yk[(np.abs(yk.mean(1)-c).max(1)<1.3)];e=c+np.array(g,float)
    if key not in GOZ:
        t=min(ustu(yk,e[0]+dx,c[1]+.1,e[2]+dz) for dx in(-.07,0,.07) for dz in (-.06,0,.1,.2));e[1]=max(min(e[1],t-.085),c[1]+.15)
    # gobek
    gl=GOBEK.get(key,[]);gl=[gl] if np.isscalar(gl) else gl
    for g_ in gl:
        rc,ou,ov,rk=(g_,0,0,None) if np.isscalar(g_) else (list(g_)+[0,0,None][len(g_)-1:])[:4]
        sag=np.array([1.,0,0]);yuk=np.cross(n,sag);yuk*=np.sign(yuk[1]);p=c+sag*ou+yuk*ov;q=np.nonzero(s['pt']==9)[0];d=s['W'][q]-p;h=d@n;ro=np.linalg.norm(d-h[...,None]*n,axis=-1);ic=ro.min(1)<rc*.9
        d2=s['W']-p;h2=d2@n;r2_=np.linalg.norm(d2-h2[...,None]*n,axis=-1);yk2=(r2_.max(1)<rc*1.6)&(h2.min(1)>-.07)&(h2.max(1)<.17)&np.isin(s['pt'],(0,9));s['pt'][yk2&(s['pt']==0)]=9;q=np.nonzero(s['pt']==9)[0];d=s['W'][q]-p;h=d@n;ro=np.linalg.norm(d-h[...,None]*n,axis=-1)
        bd=[]
        for t_ in range(len(q)):
            if ro[t_].min()<rc*1.6:bd.append(t_)
        bd=np.array(bd,int);A_=np.concatenate([s['W'][q][bd]@np.array(w_).T for w_ in ()]) if 0 else None
        an_=np.linspace(0,2*np.pi,12,endpoint=False);nok=[(0,0)]+[(x_*rc*np.cos(a_),x_*rc*np.sin(a_)) for x_ in (.35,.7,.97) for a_ in an_];h0=-.06
        ux,uy=(d[bd]@sag),(d[bd]@yuk);hz=h[bd]
        for X_,Y_ in nok:
            x_,y_=ux-X_,uy-Y_;w0=x_[:,1]*y_[:,2]-x_[:,2]*y_[:,1];w1=x_[:,2]*y_[:,0]-x_[:,0]*y_[:,2];w2=x_[:,0]*y_[:,1]-x_[:,1]*y_[:,0];tt=w0+w1+w2;k_=(((w0>=0)&(w1>=0)&(w2>=0))|((w0<=0)&(w1<=0)&(w2<=0)))&(abs(tt)>1e-12)
            if k_.any():h0=max(h0,((w0*hz[:,0]+w1*hz[:,1]+w2*hz[:,2])[k_]/tt[k_]).max())
        ic=ro.min(1)<0;h0=h0;hal=q[(ro.mean(1)>rc*1.0)&(ro.mean(1)<rc*1.7)&(h.max(1)>h0-.03)];ck=np.clip(renk(M,s,hal),.012,.2) if rk is None and len(hal) else np.array(rk if rk else (.03,)*3)
        R=[(0,.006),(.55,.0052),(.85,.0032),(1,0.0005),(1.02,-.012)];S=28;an=np.arange(S)*2*np.pi/S;X=[];
        pt=lambda k,a:p+n*(h0+R[k][1])+(sag*np.cos(an[a%S])+yuk*np.sin(an[a%S]))*R[k][0]*rc
        for a in range(S):
            X.append([pt(0,a),pt(1,a),pt(1,a+1)])
            for k in range(1,4):X+= [[pt(k,a),pt(k+1,a),pt(k+1,a+1)],[pt(k,a),pt(k+1,a+1),pt(k,a+1)]]
        X=np.array(X);k=yn(X)@n<0;X[k]=X[k][:,::-1];mi=malz(M,'ic_gobek',ck,0,.3);s=ekle(s,X,yumusak(X,0,80),mi,9)
    # goz cevresinden gorunenler
    V=[]
    for ex in (e,e+[.05,.02,.06],e+[-.05,-.03,-.04]):
        for yw,pt_ in((0,0),(90,0),(180,0),(270,0),(0,80),(0,45),(0,-80)):V.append(gorunen(s,M,ex,yw,pt_,95,640,640))
    v=np.unique(np.concatenate(V));v=v[op_(M,s,v)]
    # siyahi ac
    ek={}
    for i in np.unique(s['mi'][v]):
        m=M[i]
        if m['c'][:3].max()<.022 and 'ic_' !=m['ad'][:3] and (np.abs(s['W'][v][s['mi'][v]==i].mean(1)-e).max(1)<1.4).any():ek[i]=malz(M,'ic_'+GLASS.sub('x',re.sub('[^A-Za-z0-9]','',m['ad']))[:14]+f'_k{i}',(.04,.04,.043),0,min(.45,float(m['f'][5])))
        elif m['ad'][:3]=='ic_' and m['c'][:3].max()<.03:m['f'][:3]=(.035,.035,.037);m['c']=m['f'][:4];m['tex']=''
    yak=np.abs(s['W'][v].mean(1)-e).max(1)<1.4
    for i,j in ek.items():q=v[yak&(s['mi'][v]==i)];s['mi'][q]=j
    vy=v[np.abs(s['W'][v].mean(1)-e).max(1)<1.25]
    for i in np.unique(s['mi'][vy]):
        m=M[i];t=tex(m['tex']);q=vy[s['mi'][vy]==i]
        if t is None or not len(q):continue
        uu=s['U'][q].mean(1);h_,w_=t.shape[:2];Lt=t[((1-uu[:,1]%1)*h_).astype(int)%h_,(uu[:,0]%1*w_).astype(int)%w_,:3].mean(-1)*(m['c'][:3].mean()**(1/2.2));kq=Lt<.2
        if kq.mean()<(.05 if key in UCGEN else .6):continue
        L=Lt[kq].mean();q=q[kq] if key in UCGEN else q
        if L<.17:
            kk=min(.15,.21-L);tn='icp_'+m['tex'];T2=t.copy();gr=T2[...,:3].mean(-1,keepdims=True);T2[...,:3]=np.clip((T2[...,:3]*.6+gr*.4)*(1-kk)+kk,0,1);TX[tn]=T2
            u_='png' if m['a']==1 else 'jpg'
            if not os.path.exists(f'{OUT}/{tn}.{u_}'):im=Image.fromarray((T2*255).astype(np.uint8));(im if u_=='png' else im.convert('RGB')).save(f'{OUT}/{tn}.{u_}')
            f=m['f'].copy();M.append(dict(ad='ic_'+GLASS.sub('x',re.sub('[^A-Za-z0-9]','',m['ad']))[:14]+f'_p{i}',f=f,c=f[:4],a=m['a'],tex=tn));s['mi'][q]=len(M)-1
    if key in SONRA:SONRA[key](M,s)
    if key in RENKIC:
        ust,alt,dr=RENKIC[key];a_=malz(M,'ic_ust',ust,0,.22);b_=malz(M,'ic_alt',alt,0,.22);d_=malz(M,'ic_dir',dr,0,.35);co=np.array([m['c'][:3].max() for m in M])[s['mi'][vy]];tk=np.array([m['tex']=='' for m in M])[s['mi'][vy]];q=vy[(co>.12)&tk&(s['W'][vy].mean(1)[:,2]<c[2]+.75)&(s['mi'][vy]!=BOYA.get(key))]
        yk_=s['W'][q].mean(1);s['mi'][q]=np.where(s['pt'][q]==9,d_,np.where(yk_[:,1]>c[1]-.06,a_,b_))
    if key in VER and key in BOYA:
        cb=s['W'][vy].mean(1);q=vy[(s['mi'][vy]==BOYA[key])&(cb[:,1]<c[1]-.1)&(np.abs(cb[:,0]-0)<.72)&(cb[:,2]<c[2]+.6)]
        if len(q):s['mi'][q]=malz(M,'ic_doseme',(.03,.03,.032),0,.1)
    if key in GOST:s=gosterge(M,s,e,c,n,r,GOST[key])
    # ters yuzleri kapat (motor arka yuzu cizmez)
    fn=duz(yn(s['W'][v]));cm=s['W'][v].mean(1);ters=((fn*(e-cm)).sum(1)<0)&(np.abs(cm-e).max(1)<2.6)&(s['pt'][v]==0);q=v[ters]
    if len(q):
        ka=malz(M,'ic_kaplama',(.05,.05,.054),0,.12);mi=s['mi'][q].copy()
        for i in np.unique(mi):
            if M[i]['c'][:3].max()>.22 and not M[i]['tex'] or i==BOYA.get(key):mi[mi==i]=ka
        W=s['W'][q][:,::-1];N=duz(yn(W))[:,None].repeat(3,1);s=ekle(s,W,N,mi,0,s['U'][q][:,::-1])
    return key,(e,c,n,r),M,s,adl,piv,kuyruk
def gosterge(M,s,e,c,n,r,g):
    tip,dx,dy,en=(list(g)+[0,.07,.27][len(g)-1:])[:4] if not isinstance(g,str) else (g,0,.07,.27)
    tn='ic_gosterge_'+tip;im=Image.open(f'/home/claude/ic/gos/{tip}.png').convert('RGB');TX[tn]=np.dstack([np.asarray(im).astype(np.float32)/255,np.ones(im.size[::-1],np.float32)]);im.save(f'{OUT}/{tn}.jpg',quality=92);h=en*im.size[1]/im.size[0]
    hed=c+np.array([dx,dy,0]);d=duz(hed-e);q=s['pt']==0;W=s['W'][q&op_(M,s,np.arange(len(q)))];W=W[np.abs(W.mean(1)-c).max(1)<1.0].astype(float)
    sag=np.array([1.,0,0]);yuk=np.array([0,.94,.34]);t_=[]
    for a in(-.5,-.25,0,.25,.5):
        for b in(-.5,0,.5):
            y=hed+sag*a*en+yuk*b*h-e;E1=W[:,1]-W[:,0];E2=W[:,2]-W[:,0];P=np.cross(y,E2);D_=(E1*P).sum(1);ok=abs(D_)>1e-12;D_=np.where(ok,D_,1);T=e-W[:,0];u=(T*P).sum(1)/D_;Q=np.cross(T,E1);v=(Q@y)/D_;tt=(E2*Q).sum(1)/D_;k=ok&(u>=0)&(v>=0)&(u+v<=1)&(tt>.9)
            if k.any():t_.append(tt[k].min())
    o=min(1.6,max(1.02,min(t_)*.985)) if t_ else 1.25;f=lambda p:e+(p-e)*o
    kk=[f(hed-sag*en/2-yuk*h/2),f(hed+sag*en/2-yuk*h/2),f(hed+sag*en/2+yuk*h/2),f(hed-sag*en/2+yuk*h/2)];m=sum(kk)/4;uv=[(0,0),(1,0),(1,1),(0,1)]
    X=np.array([[kk[0],kk[3],kk[2]],[kk[0],kk[2],kk[1]]]);U=np.array([[uv[0],uv[3],uv[2]],[uv[0],uv[2],uv[1]]],np.float32)
    if yn(X)[0]@(e-m)<0:X=X[:,::-1];U=U[:,::-1]
    mi=malz(M,'ic_gosterge',(1,1,1),0,.3,tn);M[mi]['f'][6:9]=0;return ekle(s,X,np.repeat(duz(yn(X))[:,None],3,1),mi,0,U)
def op_(M,s,v):return np.array([m['a']!=2 for m in M])[s['mi'][v]]
BOYA={l.split()[0]:int(l.split()[1]) for l in open('kaynak/boya_secim.txt') if len(l.split())==2}
def yazdir(R):
    key,g,M,s,adl,piv,kuyruk=R;A=list(adl);P=list(piv);s=dict(s);pt=s['pt'].copy()
    if g is not None:pt[pt==9]=len(A);A.append('direksiyon');P.append(g[1])
    s['pt']=pt;kio.yaz(f'{OUT}/{key}.bytes',M,parcala(s,A,P),kuyruk)
    if key in TERS:
        ad={'wheel-front-left':'wheel-back-right','wheel-back-right':'wheel-front-left','wheel-front-right':'wheel-back-left','wheel-back-left':'wheel-front-right'};k3=np.array([-1,1,-1],'<f4')
        b=open(f'{SRC}/{key}.lod.bytes','rb').read();o=8;L=[b[:8]];assert b[:4]==b'KLD2'
        for _ in range(struct.unpack_from('<i',b,4)[0]):
            m=struct.unpack_from('<i',b,o)[0];a=b[o+4:o+4+m].decode();o+=4+m;a=ad.get(a,a).encode();pv=np.frombuffer(b,'<f4',3,o)*k3;o+=12;nv=struct.unpack_from('<i',b,o)[0];o+=4
            p=np.frombuffer(b,'<f4',nv*6,o).reshape(-1,3)*k3;o+=nv*24;mm=b[o:o+nv*4];o+=nv*4;ni=struct.unpack_from('<i',b,o)[0];I=b[o:o+4+ni*4];o+=4+ni*4
            L+=[struct.pack('<i',len(a)),a,pv.astype('<f4').tobytes(),struct.pack('<i',nv),p.astype('<f4').tobytes(),mm,I]
        open(f'{OUT}/{key}.lod.bytes','wb').write(b''.join(L)+b[o:])
        b=bytearray(open(f'{SRC}/{key}.lod2','rb').read());nv=struct.unpack_from('<i',b,0)[0];p=np.frombuffer(bytes(b[4:4+nv*24]),'<f4').reshape(-1,3)*k3;b[4:4+nv*24]=p.astype('<f4').tobytes();open(f'{OUT}/{key}.lod2','wb').write(b)
def oyun(M,s,e,yaw=0,pitch=9,fov=68,W=480,H=270,eks=None):
    """motorun gordugu gibi: arka yuz cizilmez, cam yok"""
    f=(yn(s['W'])*(e-s['W'].mean(1))).sum(1)>0;return ciz(M,Tl(sec(s,f),M),np.asarray(e,float),yaw,pitch,fov,W,H)[0]
def hepsi(k):
    try:
        R=son(k);g=R[1];yazdir(R)
        if g is None:return k,None,None,None
        M,s=R[2],R[3];e,c,n,r=g;a=oyun(M,s,e);yp=np.degrees(np.arcsin(n[1]));ya=np.degrees(np.arctan2(-n[0],-n[2]))
        b=ciz(M,Tl(s,M),c+n*.4,ya,yp,2*np.degrees(np.arctan(r*1.05/.4)),270,270)[0];return k,a,b,[x.tolist() if hasattr(x,'tolist') else x for x in g]
    except Exception as ex:
        import traceback;traceback.print_exc();return k,None,None,None
def main(ks,ad,js='ic.json'):
    from multiprocessing import Pool
    J=json.load(open(js)) if os.path.exists(js) else {};RR={}
    with Pool(2,maxtasksperchild=8) as p:
        for k,a,b,g in p.imap_unordered(hepsi,ks):
            if a is not None:RR[k]=(a,b);J[k]=g
            else:print('YOK',k)
    json.dump(J,open(js,'w'));ks=[k for k in ks if k in RR]
    for i in range(0,len(ks),20):
        b=ks[i:i+20];S=Image.new('RGB',(4*752,((len(b)+3)//4)*290),'white');d=ImageDraw.Draw(S)
        for j,k in enumerate(b):x,y=j%4*752,j//4*290;S.paste(RR[k][0],(x,y+18));S.paste(RR[k][1],(x+480,y+18));d.text((x+4,y+3),f'{k} {AD.get(k,"")} goz {np.subtract(J[k][0],J[k][1]).round(2)}',fill='black')
        S.thumbnail((2400,2400));S.save(f'{ad}{i//20}.jpg',quality=88)
HEP=sorted(f[:-6] for f in os.listdir('kaynak') if f.endswith('.bytes') and '.lod' not in f and f!='yol_konisi.bytes')
if __name__=='__main__':main(HEP if sys.argv[2]=='hepsi' else sys.argv[2].split(),sys.argv[1])
