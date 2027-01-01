ATLA={}
KIRP={'3c28f3d1':(1.1,1.6,2.4),'c1715ab2':(1.05,1.8,2.4)}
CAMSEC=dict(k_w_b9b69099=(0,1.0,.3),k_w_675e7831=(1,1.0,.35))
AYAR=dict(k_s_countach=dict(ayni=1),t_suv=dict(ayni=1),g_alpha=dict(ayni=1),k_w_1cc15628=dict(ayni=1),k_w_b4e5a4c5=dict(ayni=1))
H_=[.034,(.022,0,-.052)]
GOBEK=dict(arrow_strale=.034,arrow_strale_kit=.034,bavaro_m=[(.017,0,-.157)],corvallo_rosso=.03,g_alpha=H_,g_alpha_kit=H_,k_w_1cc15628=H_,g_baller=.05,g_bison=.036,g_dominator=.054,g_entity=.042,k_s_countach=.037,k_s_e92=[.031,(.014,0,-.13)],k_s_fiesta=.036,k_s_r32=.043,k_s_r34=.036,k_s_s13=.042,k_s_s15=[.03,(.02,0,-.115)],k_w_030d2d75=.035,k_w_11db2d5c=.038,k_w_15e5576f=.034,k_w_192011ef=.032,k_w_26b6b60c=.034,k_w_2da5059c=.038,k_w_374890e6=.047,k_w_38eb721c=.042,k_w_52320661=.027,k_w_52d13d3b=.031,k_w_56c780a9=.036,k_w_675e7831=.042,k_w_7655ffbe=.033,k_w_7e359874=.044,k_w_adae2edc=.038,k_w_b4183ce6=.038,k_w_b6a04764=.03,k_w_b9b69099=.038,k_w_cf851ecb=.038,k_w_dcb6c0e1=.046,k_w_d99bb7b0=.032,k_w_e1486bac=.032,k_w_fa3fd5ee=.038,merk_kurier=.042,nisora_kaze=.042,t_coupe_kit=.026,t_hatch=.032,t_kompakt=.032,g_dominator_gtx=.032,t_suv=.047,taurino_furia=.032,k_w_0bafa5fd=.05,corvallo_rosso_kit=.034)
# ust gogus, alt, direksiyon renkleri
RENKIC=dict(k_w_192011ef=((.06,.045,.032),(.36,.27,.17),(.045,.035,.028)),k_w_4016c97b=((.11,.018,.014),(.2,.05,.035),(.03,.03,.03)),t_sedan=((.05,.07,.1),(.16,.2,.25),(.03,.035,.045)),g_dominator_kit=((.03,.03,.033),(.05,.06,.12),(.03,.03,.032)),t_spor=((.035,.035,.038),(.09,.09,.095),(.025,.025,.027)))
GOST=dict(k_s_malibu='klasik',k_s_rx7='spor',k_w_505241c8='klasik',k_w_ec0f00b7='beyaz',k_w_e06683c2='siyah',k_w_4223fcc8='klasik',k_w_d0c64b49='spor',k_w_b4e5a4c5='spor',k_w_4016c97b='siyah',t_sedan='klasik',g_dominator_kit='spor',k_w_c9b36bc8='siyah',k_w_192011ef='siyah',t_spor='beyaz',k_w_3fa89e6b='klasik',k_w_2935f8fa='klasik',g_stanier='siyah',g_stanier_taksi='siyah',t_steyson='siyah',g_granger_polis='spor',k_s_gt500='beyaz',t_hatch='spor')
DIREK.update(k_s_c8=([-.361,.72,.42],[0,.19,-.98],.18),k_s_e34=([-.37,.89,.30],[0,.35,-.94],.19),k_s_roma=([-.37,.79,.06],[0,.25,-.97],.18),k_s_vgt=([-.3,.55,.43],[0,.2,-.98],.16),k_w_2236d2d7=([-.37,.87,.36],[0,.4,-.92],.18),k_w_40216c29=([-.387,.722,.572],[0,.29,-.957],.193),k_w_504ce391=([-.37,.85,.32],[0,.36,-.93],.19),k_w_5708f2ac=([-.34,.72,.03],[0,.2,-.98],.16),k_w_8bae74bd=([-.37,.53,.56],[0,.3,-.95],.16),k_w_d805bec0=([-.36,.63,.64],[0,.25,-.97],.16),t_coupe=([-.315,.842,.227],[0,.36,-.93],.19),t_minivan=([-.45,1.24,1.06],[0,.5,-.87],.2))
def kirmizi_simit(M,s,c,n,r):
    d=s['W'].mean(1)-c;ro=np.linalg.norm(d-(d@n)[:,None]*n,axis=1);h=d@n;q=((s['pt']==9)&(ro>r*.64))|((s['pt']==0)&(ro>r*.64)&(ro<r*1.3)&(np.abs(h)<.06)&np.array(['vertex1' in m['ad'] for m in M])[s['mi']]);s['pt'][q]=9;s['mi'][q]=malz(M,'ic_simit',(.28,.01,.02),0,.25)
YAZI=dict(k_s_s13=kirmizi_simit)
def duzlem(i,y0,y1):
    def f(M,s):
        W=s['W'];n=np.cross(W[:,1]-W[:,0],W[:,2]-W[:,0]);n=n/np.maximum(np.linalg.norm(n,axis=1,keepdims=True),1e-12);c=W.mean(1);k=(s['mi']==i)&(np.abs(n[:,1])>.9)&(c[:,1]>y0)&(c[:,1]<y1)&(np.abs(c[:,0])<.85)&(np.abs(c[:,2])<1.6);print('   duzlem',k.sum());return {a:b[~k] for a,b in s.items()}
    return f
def uzun(i,L):
    def f(M,s):
        W=s['W'];e=max(1,1);l=np.linalg.norm(W-W[:,[1,2,0]],axis=-1).max(1);k=(s['mi']==i)&(l>L)&(W[...,1].mean(1)>.45);print('   uzun',k.sum());return {a:b[~k] for a,b in s.items()}
    return f
def duzrenk(ek,c):
    def f(M,s):
        for m in M:
            if ek in m['tex'] or ek in m['ad']:m['tex']='';m['f'][:3]=c;m['f'][3]=1;m['a']=0 if m['a']!=2 else 2;m['c']=m['f'][:4]
        return s
    return f
def kutubos(k0,k1,c=(.01,.01,.011)):
    def f(M,s):
        m=s['W'].mean(1);q=((m>np.array(k0))&(m<np.array(k1))).all(1);f9=np.array([*c,1,0,.6,0,0,0],np.float32);M.append(dict(ad='ic_bos',f=f9,c=f9[:4],a=0,tex=''));s['mi'][q]=len(M)-1;return s
    return f
ONCE=dict(k_s_malibu=duzlem(9,.7,.9),k_w_505241c8=duzlem(8,.68,.85),g_alpha=uzun(5,.8),k_s_m1=duzrenk('Glass_Windscreen',(.02,.02,.02)),k_w_a6a35613=duzrenk('Logoinnterior',(.01,.01,.01)))
SONRA=dict(t_suv=duzrenk('ic_3db45bf3_4',(.008,.01,.016)),k_w_fa3fd5ee=kutubos((-.1,.58,-.06),(.1,.7,.06)))
GOBEK.update(k_s_c8=.045,k_s_roma=.037,k_s_vgt=.036,k_w_2236d2d7=[.022,(.024,.07,0)],k_w_40216c29=.045,t_minivan=.032,k_s_s13=[.042,(.022,0,-.105)])
GOST.update(k_s_e34='siyah',t_coupe='spor',k_w_504ce391='beyaz')
DIREK.update(k_w_5708f2ac=([-.215,.72,.03],[0,.2,-.98],.16),k_w_8bae74bd=([-.25,.53,.56],[0,.3,-.95],.14))
UCGEN=('k_w_3fa89e6b','k_w_2935f8fa')
YARI={'k_w_192011ef':.205}
SONRA['t_suv']=kutubos((-.16,1.15,.5),(.17,1.33,.64),(.008,.01,.016))
GOBEK.update(k_s_c8=[(.048,0,-.045,(.02,.02,.02))],k_s_vgt=[(.036,-.055,-.028,(.015,.015,.016))],k_w_2236d2d7=[(.03,0,0,(.02,.02,.02)),(.026,.068,0,(.02,.02,.02))])
def kdf(M,s):
    c=s['W'].mean(1);k=(c[:,2]>1.55)&(c[:,1]>1.0)&(s['mi']==0);print('   yazi',k.sum());return {a:b[~k] for a,b in s.items()}
ONCE['k_w_7a246b18']=kdf
DIREK['sehir_otobus']=([-.69,1.49,4.74],[0,.93,-.37],.28);GOZ['sehir_otobus']=(0,.47,-.42)
GOST['sehir_otobus']=('siyah',0,-.02,.3)
YARI={'k_w_192011ef':.235}
GOBEK.update(k_s_roma=[(.037,-.007,-.073)],k_s_c8=[(.052,0,-.052,(.02,.02,.02))],t_minivan=[(.036,-.028,0)],k_w_40216c29=[(.042,-.02,0)],k_w_52d13d3b=[(.033,0,-.006)])
SONRA['k_w_a6a35613']=kutubos((-.1,.40,.55),(.3,.70,1.0))

GOBEK.update(t_minivan=[(.05,-.012,0,(.022,.014,.013))])

DIREK['k_s_vgt']=([-.3,.50,.43],[0,.2,-.98],.17);GOZ['k_s_vgt']=(0,.27,-.46);GOBEK['k_s_vgt']=[(.036,-.055,.022,(.015,.015,.016))]
DIREK['k_s_vgt']=([-.335,.50,.43],[0,.2,-.98],.165);GOBEK['k_s_vgt']=[(.036,-.02,.022,(.015,.015,.016))];GOZ['k_s_vgt']=(.03,.27,-.46)
DIREK['k_w_d805bec0']=([-.36,.63,.64],[0,.25,-.97],.13)

YARI['k_s_s13']=.185
