from don2 import *
def acik(M):
    for m in M:
        c=np.array(m['c'][:3],float);m['c']=tuple(np.maximum(c,.09))+(m['c'][3],) if m['a']!=2 else m['c']
    return M
TXL={}
def profil(M,T,lo,hi,W=480,H=330,sg=-1):
    """orta tunelden surucu tarafina bakis; izgara 0.25 m"""
    acik(M);zc=(lo[2]+hi[2])/2+.15;tt=[]
    for t in T:
        if t['part']!='body':continue
        c=t['W'].mean(1);m=(c[:,0]*sg>.1)&(c[:,0]*sg<.62);tt.append(dict(t,W=t['W'][m],U=t['U'][m]))
    D_=40;half=1.3;y0=hi[1]*.58
    im=ciz(M,tt,np.array([-sg*D_,y0,zc]),90*sg,0,2*np.degrees(np.arctan(half*H/W/D_)),W,H)[0];d=ImageDraw.Draw(im);s=W/2/half
    for i in range(-8,9):
        z=i*.25;x=W/2+(z-zc)*s*(-sg if sg>0 else 1);d.line([(x,0),(x,H)],fill=(255,0,0) if i%2==0 else (200,120,120));d.text((x+1,1),f'{z:.1f}' if i%2==0 else '',fill='red')
    for i in range(0,10):
        y=i*.25;Y=H/2-(y-y0)*s;d.line([(0,Y),(W,Y)],fill=(0,0,255) if i%2==0 else (120,120,220));d.text((1,Y-10),f'{y:.1f}' if i%2==0 else '',fill='blue')
    return im
if __name__=='__main__':
    def f(k):
        M,T,lo,hi,_,_=yukle(k);return profil(M,T,lo,hi)
    sayfa('g_alpha k_s_c8 k_s_e34 k_s_roma k_s_vgt k_w_1cc15628 k_w_2236d2d7 k_w_504ce391 k_w_5708f2ac k_w_83bcb308 k_w_8bae74bd t_minivan t_sedan g_interceptor k_w_d0c64b49 k_w_c9b36bc8 t_coupe k_w_40216c29 k_w_d805bec0 k_w_0ede9426'.split(),f,'pr.jpg',5,480,330)
