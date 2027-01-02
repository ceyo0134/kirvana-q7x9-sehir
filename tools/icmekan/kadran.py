"""gosterge atlasi: 3 stil x 1024 (hiz 200/260/320/400, devir 3/7/8/9/10, yakit, uyari isiklari, rakamlar)"""
from PIL import Image,ImageDraw,ImageFont
import numpy as np
S=4;C=256*S
F={0:'/usr/share/fonts/truetype/google-fonts/Poppins-Medium.ttf',1:'/usr/share/fonts/truetype/google-fonts/Poppins-Bold.ttf',2:'/usr/share/fonts/truetype/google-fonts/ofl/roboto/Roboto[wdth,wght].ttf'}
ST={0:dict(yuz=(232,222,192),yaz=(38,30,24),kir=(190,40,30),hal=(176,170,160),arka=(28,24,20)),1:dict(yuz=(14,14,16),yaz=(240,240,240),kir=(235,40,30),hal=(120,122,128),arka=(6,6,7)),2:dict(yuz=(6,12,20),yaz=(190,232,255),kir=(255,60,70),hal=(20,130,220),arka=(3,5,9))}
def pol(c,r,a):return c+r*np.cos(a),c-r*np.sin(a)
def kadran(st,mx,adim,ara,kir,bas,et=None,yay=270,kucuk=1.):
    s=ST[st];im=Image.new('RGBA',(C,C),(0,0,0,0));d=ImageDraw.Draw(im);c=C/2;R=C*.485
    d.ellipse([c-R,c-R,c+R,c+R],fill=(*s['hal'],255))
    for i in range(24):
        t=i/23;r=R*(1-.05*t);k=[int(s['hal'][j]*(1-t*.7)) for j in range(3)];d.ellipse([c-r,c-r,c+r,c+r],fill=(*k,255))
    r=R*.945;d.ellipse([c-r,c-r,c+r,c+r],fill=(*s['yuz'],255))
    if st==2:
        for i in range(40):q=r*(1-i/40);k=int(26*(i/40));d.ellipse([c-q,c-q,c+q,c+q],fill=(6+k//3,12+k,20+k*2,255))
        d.arc([c-r*.97,c-r*.97,c+r*.97,c+r*.97],135,45,fill=(0,150,255,255),width=int(R*.03))
    a0=np.radians(90+yay/2)
    A=lambda v:a0-np.radians(yay)*v/mx
    f=ImageFont.truetype(F[st],int(C*(.088 if mx>20 else .115)*kucuk))
    if st==2:f.set_variation_by_axes([700,80])
    n=int(round(mx/ara))
    if kir is not None:d.arc([c-r*.93,c-r*.93,c+r*.93,c+r*.93],-np.degrees(A(kir)),-np.degrees(A(mx)),fill=(*s['kir'],255),width=int(R*.05))
    for i in range(n+1):
        v=i*ara;b=abs(v/adim-round(v/adim))<1e-6;a=A(v);k=s['kir'] if kir is not None and v>=kir-1e-6 else s['yaz']
        d.line([pol(c,r*.93,a),pol(c,r*(.8 if b else .86),a)],fill=(*k,255),width=int(R*(.026 if b else .012)))
        if b and not et:x,y=pol(c,r*(.62 if mx>20 else .64),a);d.text((x,y),str(int(round(v))),font=f,fill=(*k,255),anchor='mm')
    g=ImageFont.truetype(F[st],int(C*.055))
    if st==2:g.set_variation_by_axes([600,90])
    if et:
        for v,t,k in et:x,y=pol(c,r*(.58 if t!='1/2' else .5),A(v));d.text((x,y),t,font=f if t!='1/2' else ImageFont.truetype(F[1 if st==1 else 0],int(C*.13)),fill=(*(s['kir'] if k else s['yaz']),255),anchor='mm')
    d.text((c,c+r*(.42 if not et else .5)),bas,font=g,fill=(*s['yaz'],255),anchor='mm')
    return im.resize((256,256),Image.LANCZOS)
def yap(st):
    A=Image.new('RGBA',(1024,1024),(0,0,0,0));koy=lambda im,i:A.paste(im,(i%4*256,i//4*256))
    for i,(m,a,b) in enumerate(((200,20,10),(260,40,10),(320,40,10),(400,50,10))):koy(kadran(st,m,a,b,None,'km/h',kucuk=.9 if m>260 else 1),i)
    for i,(m,k) in enumerate(((3,2.5),(7,6),(8,6.8),(9,8),(10,9))):koy(kadran(st,m,1 if m>3 else .5,.25 if m>3 else .1,k,'x1000',None) if m>3 else kadran(st,3,1,.25,2.5,'x1000'),4+i)
    koy(kadran(st,1,.5,.125,None,'',[(0.02,'E',1),(.5,'1/2',0),(.98,'F',0)],yay=180,kucuk=1.9),9)
    # yakit pompasi simgesi
    d=ImageDraw.Draw(A);x,y=256+128,512+172;k=(*ST[st]['yaz'],255);d.rectangle([x-16,y-4,x+8,y+34],fill=k);d.rectangle([x-11,y+1,x+3,y+12],fill=(*ST[st]['yuz'],255));d.rectangle([x-20,y+32,x+12,y+38],fill=k);d.line([(x+8,y+6),(x+18,y+10),(x+18,y+28)],fill=k,width=4)
    # uyari isiklari: el freni (P), motor
    im=Image.new('RGBA',(512,512),(0,0,0,0));d=ImageDraw.Draw(im);f=ImageFont.truetype(F[1],210);r=(255,45,35,255);d.ellipse([116,116,396,396],outline=r,width=30);d.text((256,262),'P',font=f,fill=r,anchor='mm');d.arc([56,56,456,456],130,230,fill=r,width=30);d.arc([56,56,456,456],-50,50,fill=r,width=30);koy(im.resize((256,256),Image.LANCZOS),10)
    im=Image.new('RGBA',(512,512),(0,0,0,0));d=ImageDraw.Draw(im);o=(255,165,20,255);d.line([(130,200),(210,200),(240,150),(330,150),(330,200),(390,200),(390,260),(430,260),(430,330),(390,330),(340,390),(190,390),(130,330),(130,200)],fill=o,width=26,joint='curve');d.line([(230,110),(340,110)],fill=o,width=26);d.line([(285,110),(285,150)],fill=o,width=26);d.line([(80,210),(80,330)],fill=o,width=26);d.line([(80,270),(130,270)],fill=o,width=26);koy(im.resize((256,256),Image.LANCZOS),11)
    f=ImageFont.truetype(F[2],150);f.set_variation_by_axes([800,80]);d=ImageDraw.Draw(A)
    for i,t in enumerate('0123456789RN'):d.text((i*85+42,896),t,font=f,fill=(255,255,255,255),anchor='mm')
    # saydam piksellerin rengi koyu kalsin (kenarda beyaz hale olmasin)
    a=np.asarray(A).copy();z=a[...,3]==0;a[z,:3]=ST[st]['arka'] if True else 0;a[768:,:,:3]=255;return Image.fromarray(a)
for st in range(3):yap(st).save(f'/home/claude/play/Assets/Resources/Tex/gosterge_{st}.png')
c=Image.new('RGB',(1536,512),(60,60,60))
for st in range(3):q=Image.open(f'/home/claude/play/Assets/Resources/Tex/gosterge_{st}.png').resize((512,512));c.paste(q,(st*512,0),q)
c.save('/tmp/kad.jpg')
