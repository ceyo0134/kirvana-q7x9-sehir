import sys,os,struct,types,re,numpy as np
from PIL import Image,ImageDraw
from numba import njit
K='/home/claude/play/'
fw=types.ModuleType('fw');exec(open(K+'tools/fix_wheels_kcr2.py').read().split('def main():')[0],fw.__dict__)
D=os.environ.get('ICD',K+'Assets/CarData');TD=K+'Assets/CarData'
def mats(path):
    b=open(path,'rb').read();o=4;nm=struct.unpack_from('<i',b,o)[0];o+=4;R=[]
    for i in range(nm):
        n=struct.unpack_from('<i',b,o)[0];name=b[o+4:o+4+n].decode('utf8','replace');o+=4+n
        f=struct.unpack_from('<9f',b,o);o+=36;a=struct.unpack_from('<i',b,o)[0];o+=4
        n=struct.unpack_from('<i',b,o)[0];t=b[o+4:o+4+n].decode();o+=4+n;R.append(dict(ad=name,c=f[:4],a=a,tex=t,em=f[6:9]))
    return R
TX={}
def tex(nm):
    if not nm:return None
    if nm in TX:return TX[nm]
    t=None
    for e in('.png','.jpg'):
        f=os.path.join(TD,nm+e)
        if os.path.exists(f):im=Image.open(f).convert('RGBA');im.thumbnail((512,512));t=(np.asarray(im)).astype(np.float32)/255;break
    TX[nm]=t;return t
@njit(cache=True)
def ras(S,UV,sh,tx,hast,col,al,img,zb,idb,idv):
    H,W=zb.shape;th,tw=tx.shape[0],tx.shape[1]
    for t in range(len(S)):
        ax,ay,az=S[t,0];bx,by,bz=S[t,1];cx,cy,cz=S[t,2]
        x0=max(0,int(np.floor(min(ax,bx,cx))));x1=min(W-1,int(np.ceil(max(ax,bx,cx))));y0=max(0,int(np.floor(min(ay,by,cy))));y1=min(H-1,int(np.ceil(max(ay,by,cy))))
        if x1<x0 or y1<y0:continue
        den=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy)
        if abs(den)<1e-9:continue
        for y in range(y0,y1+1):
            for x in range(x0,x1+1):
                px=x+.5;py=y+.5
                a=((by-cy)*(px-cx)+(cx-bx)*(py-cy))/den;b=((cy-ay)*(px-cx)+(ax-cx)*(py-cy))/den;c=1-a-b
                if a<-1e-5 or b<-1e-5 or c<-1e-5:continue
                iz=a*az+b*bz+c*cz
                if iz<=zb[y,x]:continue
                r,g,bb=col[0],col[1],col[2]
                if hast:
                    u=(a*az*UV[t,0,0]+b*bz*UV[t,1,0]+c*cz*UV[t,2,0])/iz;v=(a*az*UV[t,0,1]+b*bz*UV[t,1,1]+c*cz*UV[t,2,1])/iz
                    i=int((u%1.)*tw)%tw;j=int((1-(v%1.))*th)%th
                    if al and tx[j,i,3]<.5:continue
                    r*=tx[j,i,0];g*=tx[j,i,1];bb*=tx[j,i,2]
                zb[y,x]=iz;idb[y,x]=idv[t];img[y,x,0]=r*sh[t];img[y,x,1]=g*sh[t];img[y,x,2]=bb*sh[t]
def yukle(key,d=None):
    p=os.path.join(d or D,key+'.bytes');h,parts=fw.load(p);M=mats(p);T=[]
    for pi,(nm,piv,subs) in enumerate(parts):
        for si,(mi,P,N,U,I) in enumerate(subs):T.append(dict(part=nm,mi=mi,W=(P[I]+piv).astype(np.float32),U=U[I],pi=pi,si=si))
    b=np.vstack([t['W'].reshape(-1,3) for t in T if t['part']=='body']);return M,T,b.min(0),b.max(0),h,parts
def ciz(M,T,eye,yaw=0,pitch=0,fov=68,W=480,H=270,cam_=True,ek=(),vurgu=None,flipv=True):
    y,p=np.radians(yaw),np.radians(pitch);f=np.array([np.sin(y)*np.cos(p),-np.sin(p),np.cos(y)*np.cos(p)]);r=np.array([np.cos(y),0,-np.sin(y)]);u=np.cross(f,r)
    fl=H/2/np.tan(np.radians(fov/2));img=np.zeros((H,W,3),np.float32);img[:]=(.6,.72,.85);zb=np.zeros((H,W),np.float64);idb=-np.ones((H,W),np.int64);nr=.06;base=0
    L=np.array([.35,.85,-.4]);L/=np.linalg.norm(L);B=[]
    for k,t in enumerate(list(T)+list(ek)):
        m=M[t['mi']] if 'mi' in t else t['m'];w=t['W']
        idv=np.arange(len(w))+base;B.append((base,k));base+=len(w)
        if m['a']==2 and not m['tex'] or (m['a']==2 and cam_):continue
        q=w-eye;X=q@r;Y=q@u;Z=q@f;ok=(Z>nr).all(1)
        # yakin duzlem: kismen arkada kalan ucgenleri kirp
        kis=(Z>nr).any(1)&~ok;P3=np.stack([X,Y,Z],-1);UV=t['U'];S=[P3[ok]];UU=[UV[ok]];ID=[idv[ok]];WN=[w[ok]]
        for a in np.nonzero(kis)[0]:
            v=[(P3[a,i],UV[a,i]) for i in range(3)];o=[]
            for i in range(3):
                c0,c1=v[i],v[(i+1)%3]
                if c0[0][2]>nr:o.append(c0)
                if (c0[0][2]>nr)!=(c1[0][2]>nr):s=(nr-c0[0][2])/(c1[0][2]-c0[0][2]);o.append((c0[0]+s*(c1[0]-c0[0])+np.array([0,0,1e-6]),c0[1]+s*(c1[1]-c0[1])))
            for i in range(1,len(o)-1):S.append(np.array([[o[0][0],o[i][0],o[i+1][0]]]));UU.append(np.array([[o[0][1],o[i][1],o[i+1][1]]]));ID.append(idv[a:a+1]);WN.append(w[a:a+1])
        P3=np.concatenate(S);UV=np.concatenate(UU).astype(np.float64);ID=np.concatenate(ID);w=np.concatenate(WN)
        if not len(P3):continue
        fn=np.cross(w[:,1]-w[:,0],w[:,2]-w[:,0]);fn/=np.maximum(np.linalg.norm(fn,axis=1,keepdims=True),1e-9);sh=.5+.5*np.abs(fn@L)
        sc=np.stack([W/2+fl*P3[...,0]/P3[...,2],H/2-fl*P3[...,1]/P3[...,2],1/P3[...,2]],-1).astype(np.float64)
        tx=tex(m['tex']);h=tx is not None;c=np.array(m['c'][:3])**(1/2.2)
        ras(sc,UV,sh.astype(np.float64),(tx if h else np.zeros((1,1,4),np.float32)),h,c,m['a']==1,img,zb,idb,ID)
    return Image.fromarray((np.clip(img,0,1)*255).astype(np.uint8)),idb,zb,B
def eski(lo,hi):
    w,l,ry=hi[0]-lo[0],hi[2]-lo[2],hi[1];return np.array([-w*.21,np.clip(ry*.66,.7,1.35)+.34,(lo[2]+hi[2])/2+l*.1-.6])
AD=dict(re.findall(r'new CarDef\("([a-z0-9_]+)", "(.*?)"',''.join(open(K+f'Assets/Scripts/Vehicles/{x}.cs').read() for x in('CarLib','KCars','OzelArac'))))
def sayfa(keys,fn,out,sut=5,W=480,H=270):
    S=Image.new('RGB',(W*sut,(H+18)*((len(keys)+sut-1)//sut)),'white');d=ImageDraw.Draw(S)
    for i,k in enumerate(keys):
        x,y=i%sut*W,i//sut*(H+18)
        try:S.paste(fn(k),(x,y+18))
        except Exception as e:print(k,repr(e))
        d.text((x+4,y+3),f'{i} {k} {AD.get(k,"")}',fill='black')
    S.save(out,quality=85)
