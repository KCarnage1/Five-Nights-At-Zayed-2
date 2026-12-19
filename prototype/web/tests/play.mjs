import {chromium} from '/opt/node-tools/node_modules/playwright/index.mjs';
import http from 'http'; import fs from 'fs'; import path from 'path';
const root='/home/user/proto_game'; const mime={'.html':'text/html','.glb':'model/gltf-binary','.mp3':'audio/mpeg'};
const srv=http.createServer((q,r)=>{ const p=path.join(root,decodeURIComponent(q.url.split('?')[0]).replace(/^\/$/,'/index.html')); fs.readFile(p,(e,d)=>{ if(e){r.writeHead(404);r.end();return;} r.writeHead(200,{'content-type':mime[path.extname(p)]||'application/octet-stream'}); r.end(d); }); }).listen(8322);
const b=await chromium.launch({args:['--use-gl=swiftshader','--enable-unsafe-swiftshader','--no-sandbox']}); const pg=await b.newPage({viewport:{width:960,height:540}});
const errs=[]; pg.on('pageerror',e=>errs.push(e.message)); pg.on('console',m=>{ if(m.type()==='error') errs.push(m.text().slice(0,160)); });
await pg.goto('http://localhost:8322/index.html'); await pg.waitForFunction('window.__ready',null,{timeout:180000});
await pg.evaluate(()=>document.getElementById('go').click()); await pg.waitForTimeout(500);
await pg.screenshot({path:'/home/user/proto_game/p0.png'});
// boot the generator
await pg.evaluate(()=>{const d=__dbg; d.P.pos.set(17.5,1.62,-6.3); d.P.yaw=-Math.PI/2;}); await pg.keyboard.down('KeyE'); await pg.waitForTimeout(30000); await pg.keyboard.up('KeyE');
console.log('powered after hold E:', await pg.evaluate(()=>__dbg.powered));
await pg.evaluate(()=>{const d=__dbg; d.P.pos.set(0,1.62,3); d.P.yaw=Math.PI;}); await pg.waitForTimeout(1500); await pg.screenshot({path:'/home/user/proto_game/p1.png'});
// zayed: look away and let him come; he should reach the player
await pg.evaluate(()=>{const d=__dbg; d.mobs.zayed.m.position.set(0,0,9); d.P.pos.set(0,1.62,3); d.P.yaw=0;}); // facing -Z, away from him
await pg.waitForTimeout(40000); console.log("dead after zayed:", await pg.evaluate(()=>__dbg.P.dead)); await pg.screenshot({path:'/home/user/proto_game/p2.png'});
await pg.waitForTimeout(2500); await pg.screenshot({path:'/home/user/proto_game/p3.png'});
console.log('end screen visible:', await pg.evaluate(()=>!document.getElementById('end').classList.contains('hide')), 'text:', await pg.evaluate(()=>document.getElementById('et').textContent));
// restart and check falcon surge by forcing hour
await pg.evaluate(()=>document.getElementById('again').click()); await pg.waitForTimeout(300);
console.log('errors:', JSON.stringify(errs.slice(0,5)));
await b.close(); srv.close();
