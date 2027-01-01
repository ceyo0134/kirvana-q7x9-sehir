# tavana cok yakin gozleri en cok 3.5 cm indir
import re,subprocess
t={}
for l in subprocess.run(['python3','/tmp/tavan.py'],capture_output=True,text=True).stdout.split('\n')[1:]:
    q=l.split()
    if len(q)==6:t[q[0]]=(float(q[1]),float(q[4]))
p='/home/claude/play/Assets/Resources/ic_goz.txt';O=[];n=0
for l in open(p):
    q=l.split()
    if q and q[0] in t:
        up,gd=t[q[0]];d=max(0,min(.12-up,.035,gd-.235))
        if d>.004:q[2]='%.4f'%(float(q[2])-d);l=' '.join(q)+'\n';n+=1
    O.append(l)
open(p,'w').write(''.join(O));print(len(t),'olculdu',n,'indirildi',len(O))
