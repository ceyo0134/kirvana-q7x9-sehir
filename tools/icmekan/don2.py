from r import *
import json,pickle,bul
DJ=json.load(open('don.json'));AD.update({u:DJ[u]['name'] for u in DJ})
def don(u):
    M,T,lo,hi,tx=pickle.load(open(f'don/{u}.pk','rb'));TX.update(tx)
    A=np.vstack([t['W'].reshape(-1,3) for t in T]);p=np.percentile(A,99.9,0)-np.percentile(A,.1,0)
    if p[1]>4 and u!='3c28f3d1':
        for t in T:t['W']=t['W'][...,[2,0,1]]
        y=np.vstack([t['W'].reshape(-1,3) for t in T])[:,1];tk=[t['W'].reshape(-1,3)[:,1].mean() for t in T if re.search('tire|tyre|wheel|rubber',M[t['mi']]['ad'],re.I)]
        sg=-1 if tk and np.mean(tk)>(y.min()+y.max())/2 else 1
        for t in T:t['W']=t['W']*np.array([sg,sg,1])
        A=np.vstack([t['W'].reshape(-1,3) for t in T]);lo,hi=np.percentile(A,.02,0),np.percentile(A,99.98,0)
        for t in T:t['W']=((t['W']-[(lo[0]+hi[0])/2,lo[1],(lo[2]+hi[2])/2])*(4.5/(hi[2]-lo[2]))).astype(np.float32)
    if sum(len(t['W']) for t in T if M[t['mi']]['a']==2)>.9*sum(len(t['W']) for t in T):
        for m in M:m['a']=2 if 'glass' in m['ad'].lower() else 0
    return M,T
KAP=.55
def rings(M,T):
    A=np.vstack([t['W'].reshape(-1,3) for t in T]);X,tag,lab=bul.bilesen(T,A.min(0),np.array([0,1.5,0]))
    o=np.argsort(lab,kind='stable');L=lab[o];R=[]
    for g in np.split(o,np.flatnonzero(np.diff(L))+1):
        if len(g)<24:continue
        P=X[g].reshape(-1,3);a,b=P.min(0),P.max(0);d=b-a;c=(a+b)/2
        if not(.22<d[0]<.5 and .1<d[1]<.5 and .03<d[2]<.42 and .12<abs(c[0])<.65):continue
        cc,nr,r,kap,kal,ic=bul.halka(P)
        if kap<KAP or kal>.13 or not .12<r<.26 or nr[2]>-.35:continue
        R.append((kap-kal*3-ic,cc,nr,r,len(g),M[T[tag[g[0]][0]]['mi']]['ad']))
    return sorted(R,key=lambda s:-s[0])
if __name__=='__main__':
    V=json.load(open('donv.json'))
    def f(u):
        global KAP
        M,T=don(u)
        al={}
        for t in T:al[M[t['mi']]['a']]=al.get(M[t['mi']]['a'],0)+len(t['W'])
        A=np.vstack([t['W'].reshape(-1,3) for t in T]);R=rings(M,T);print(u,AD[u][:30],al,A.min(0).round(2),A.max(0).round(2),[(r[1].round(2).tolist(),r[2].round(2).tolist(),round(r[3],2),r[4],r[5][:14]) for r in R[:2]],flush=True)
        if not R:
            KAP=.3;R=rings(M,T);KAP=.55;print('   gevsek',[(r[1].round(2).tolist(),r[2].round(2).tolist(),round(r[3],2),r[4],r[5][:14]) for r in R[:3]])
        if not R:return Image.new('RGB',(480,270))
        _,c,n,*_=R[0];s=-1 if n[1]<0 else 1
        V[u]=dict(c=c.tolist(),n=n.tolist(),r=float(R[0][3]),ters=int(s<0))
        import prof;prof.acik(M);return ciz(M,T,c+np.array([0,.3,-.46*s]),0 if s>0 else 180,12,70)[0]
    us=sys.argv[1].split()
    sayfa(us,f,'dy.jpg');json.dump(V,open('donv.json','w'))
