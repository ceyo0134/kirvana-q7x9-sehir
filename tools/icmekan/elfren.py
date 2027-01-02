from vites import *
def hb(k):
    M,P,son,s=yukle2(k);W=s['W'].astype(float);e=np.array(G[k][:3]);l=ada(W);lo,hi,n=kutu(W,l);sz=hi-lo;ce=(lo+hi)/2;cx=cx0(e)
    i=np.nonzero((abs(ce[:,0]-cx)<.2)&(lo[:,2]>e[2]-.3)&(hi[:,2]<e[2]+.5)&(hi[:,1]<e[1]-.28)&(hi[:,1]>e[1]-.85)&(sz[:,2]<.4)&(sz[:,0]<.1)&(sz[:,1]<.25)&(n>7))[0]
    R=[]
    for q in i:
        if sz[q,2]<.1 or sz[q,2]<2.2*sz[q,0]:continue
        C=ce[q];di=l!=q;ys=[]
        for dx in(-1,1):
            for f in(.1,.35,.6,.9):
                o=np.array([C[0]+dx*(sz[q,0]/2+.02),hi[q,1]+.02,lo[q,2]+f*sz[q,2]]);d=isin(W[di],o,np.array([0,-1.,0]))
                if d<1:ys.append(o[1]-d)
        cik=hi[q,1]-(np.median(ys) if ys else lo[q,1]);u=[q]+[x for x in i if x!=q and (lo[x]>lo[q]-.03).all() and (hi[x]<hi[q]+.03).all()]
        R.append((cik-abs(C[0]-cx)*.2,cik,u,lo[u].min(0),hi[u].max(0)))
    R.sort(key=lambda x:-x[0]);return R,M,s,l,e
if __name__=='__main__':
    J={};ks=sorted(G);S={}
    for k in ks:
        R,M,s,l,e=hb(k)
        if R and R[0][1]>.025:J[k]=[[int(q) for q in R[0][2]],R[0][3].round(3).tolist(),R[0][4].round(3).tolist()]
    json.dump(J,open('elfren.json','w'));print(len(J),{k:v for k,v in J.items()})
    def f(k):
        M,P,son,s=yukle2(k);W=s['W'];l=ada(W.astype(float));e=np.array(G[k][:3]);g=np.isin(l,J[k][0]);F=(np.cross(W[:,1]-W[:,0],W[:,2]-W[:,0])*(e-W.mean(1))).sum(1)>0
        T=[dict(part='body',mi=i,W=W[F&~g&(s['mi']==i)],U=s['U'][F&~g&(s['mi']==i)]) for i in range(len(M))];C=(np.array(J[k][1])+J[k][2])/2;g2=C+[(-.15 if e[0]<0 else .15),.42,-.12];d=C-g2
        return ciz(M,T,g2,np.degrees(np.arctan2(d[0],d[2])),np.degrees(np.arctan2(-d[1],np.hypot(d[0],d[2]))),62,300,240,ek=[dict(W=W[g],U=s['U'][g],m=dict(a=0,tex='',c=(1,0,.8,1)))])[0]
    sayfa(list(J),f,'/tmp/hb.jpg',7,300,240)
