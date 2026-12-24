// EXE'nin simgesini ve "Ozellikler" bilgisini yazar (Linux'ta derlenen Unity EXE'sinde simge degismeyebiliyor).
// node exe_ikon.mjs <exe> <ico> <ad> <surum>
import {execSync} from 'child_process';import fs from 'fs';import os from 'os';import path from 'path';import {pathToFileURL} from 'url';
const [,,exe,ico,ad,surum]=process.argv;const d=path.join(os.tmpdir(),'ikon');fs.mkdirSync(d,{recursive:true});
execSync(`npm i --silent --no-fund --no-audit --prefix ${d} resedit@2.0.3 pe-library@1.0.1`,{stdio:'inherit'});
const {NtExecutable,NtExecutableResource}=await import(pathToFileURL(path.join(d,'node_modules/pe-library/dist/index.js')));
const R=await import(pathToFileURL(path.join(d,'node_modules/resedit/dist/index.js')));
const e=NtExecutable.from(fs.readFileSync(exe),{ignoreCert:true}),res=NtExecutableResource.from(e);
const g=R.Resource.IconGroupEntry.fromEntries(res.entries),dosya=R.Data.IconFile.from(fs.readFileSync(ico)).icons.map(i=>i.data);
for(const x of (g.length?g:[{id:103,lang:1033}]))R.Resource.IconGroupEntry.replaceIconsForResource(res.entries,x.id,x.lang,dosya);
const v=R.Resource.VersionInfo.fromEntries(res.entries)[0]??R.Resource.VersionInfo.createEmpty();const p=surum.split('.').map(Number);while(p.length<4)p.push(0);
v.setFileVersion(...p,1033);v.setProductVersion(...p,1033);
v.setStringValues({lang:1033,codepage:1200},{CompanyName:'ceyo0134',FileDescription:ad,ProductName:ad,FileVersion:surum,ProductVersion:surum,LegalCopyright:'(c) 2026 ceyo0134'});
v.outputToResourceEntries(res.entries);res.outputResource(e);fs.writeFileSync(exe,Buffer.from(e.generate()));console.log('simge yazildi:',exe,'grup',g.length);
