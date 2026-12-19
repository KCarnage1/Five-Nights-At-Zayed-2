import {chromium} from '/opt/node-tools/node_modules/playwright/index.mjs';import fs from 'fs';
const [,, from='0', to='38', fps='20', outdir='out/trailer'] = process.argv;
const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--no-sandbox','--ignore-gpu-blocklist']});const p=await b.newPage({viewport:{width:1280,height:720}});
p.on('pageerror',e=>console.log('PAGEERR',e.message));p.on('console',m=>{if(m.type()==='error')console.log('CONSOLE',m.text())});
await p.goto('http://localhost:8123/trailer/index.html');await p.waitForFunction(()=>window.__ready,null,{timeout:120000});await p.evaluate(()=>document.fonts.ready);
fs.mkdirSync(outdir,{recursive:true});const F=Number(fps),start=Math.round(Number(from)*F),end=Math.round(Number(to)*F);
// warm up animators from t=0 so poses are continuous
for(let i=0;i<start;i++){await p.evaluate(t=>setT(t,false),i/F)}
for(let i=start;i<end;i++){await p.evaluate(t=>setT(t),i/F);await p.screenshot({path:`${outdir}/f${String(i).padStart(4,'0')}.png`})}
await b.close();console.log('shot',start,end);
