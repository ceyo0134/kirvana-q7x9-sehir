import struct,numpy as np
def oku(p):
    b=open(p,'rb').read();assert b[:4]==b'KCR2';o=4
    def i():
        nonlocal o;v=struct.unpack_from('<i',b,o)[0];o+=4;return v
    def s():
        nonlocal o;n=i();v=b[o:o+n].decode('utf8','replace');o+=n;return v
    def f(n,d='<f4'):
        nonlocal o;v=np.frombuffer(b,d,n,o).copy();o+=4*n;return v
    M=[dict(ad=s(),f=f(9),a=i(),tex=s()) for _ in range(i())]
    for m in M:m['c']=m['f'][:4]
    P=[]
    for _ in range(i()):
        p=dict(ad=s(),piv=f(3),subs=[])
        for _ in range(i()):
            mi,nv=i(),i();V,N,U=f(nv*3).reshape(-1,3),f(nv*3).reshape(-1,3),f(nv*2).reshape(-1,2);I=f(i(),'<i4').reshape(-1,3);p['subs'].append(dict(mi=mi,V=V,N=N,U=U,I=I))
        P.append(p)
    return M,P,b[o:]
def yaz(p,M,P,son=b''):
    L=[b'KCR2'];i=lambda v:L.append(struct.pack('<i',v));s=lambda t:(i(len(t.encode())),L.append(t.encode()));a=lambda x,d='<f4':L.append(np.ascontiguousarray(x,d).tobytes())
    i(len(M))
    for m in M:s(m['ad']);a(m['f']);i(m['a']);s(m['tex'])
    i(len(P))
    for p_ in P:
        S=[q for q in p_['subs'] if len(q['I'])];s(p_['ad']);a(p_['piv']);i(len(S))
        for q in S:
            u,inv=np.unique(q['I'],return_inverse=True);i(q['mi']);i(len(u));a(q['V'][u]);a(q['N'][u]);a(q['U'][u]);i(q['I'].size);a(inv.reshape(-1),'<i4')
    L.append(son);open(p,'wb').write(b''.join(L))
def corba(P):
    """parcalar -> ucgen corbasi: W,N,U (n,3,*), mi, part"""
    W,N,U,mi,pt=[],[],[],[],[]
    for k,p in enumerate(P):
        for q in p['subs']:
            I=q['I'];W.append(q['V'][I]+p['piv']);N.append(q['N'][I]);U.append(q['U'][I]);mi.append(np.full(len(I),q['mi']));pt.append(np.full(len(I),k))
    return dict(W=np.concatenate(W).astype(np.float32),N=np.concatenate(N),U=np.concatenate(U),mi=np.concatenate(mi),pt=np.concatenate(pt))
