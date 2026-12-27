import test from 'node:test';
import assert from 'node:assert/strict';
import {load,sync} from '../core/wallpaper.mjs';
import {valid} from '../core/cdp.mjs';
import {runInNewContext} from 'node:vm';
import {setTimeout as sleep} from 'node:timers/promises';
test('only local Codex page',()=>{
 const t={type:'page',id:'123',url:'app://-/',webSocketDebuggerUrl:'ws://127.0.0.1:8000/devtools/page/123'};
 assert(valid(t,8000));assert(!valid(t,8001));assert(!valid({...t,url:'https://example.org'},8000));
});
test('configuration, image update, reload, disable, disconnected cleanup',async()=>{
 const c=load(), nodes=new Map();
 const document={head:{appendChild(n){nodes.set(n.id,n)}},body:{},getElementById:id=>nodes.get(id),createElement:()=>({dataset:{},remove(){if(nodes.get(this.id)===this)nodes.delete(this.id)}})};
 const evaluate=code=>runInNewContext(code,{document,Image:class{async decode(){}},clearTimeout,setTimeout});
 await sync(evaluate,c,500);
 const art=()=>nodes.get('astra-wallpaper-v1-art');
 const first=art();
 assert(first.textContent.includes(c.art));
 await sync(evaluate,{...c,opacity:0.5},500);
 assert.equal(first,art());assert(art().textContent.includes('50%'));
 await sync(evaluate,{...c,hash:'second'},500);assert.notEqual(first,art());
 nodes.clear();await sync(evaluate,c,500);assert.equal(nodes.size,2);
 await sync(evaluate,{enabled:false});assert.equal(nodes.size,0);
 await sync(evaluate,c,40);await sleep(100);assert.equal(nodes.size,0);
});

test('portable gallery resolves only the supported paths',async()=>{
 const {mkdtempSync,writeFileSync,mkdirSync,copyFileSync,unlinkSync,rmdirSync}=await import('node:fs');
 const {tmpdir}=await import('node:os');
 const {join}=await import('node:path');
 const dir=mkdtempSync(join(tmpdir(),'AW gallery '));
 const folder=join(dir,'wallpapers','Astra Select');
 const file=join(folder,'测试.png'),config=join(dir,'config.json');
 mkdirSync(folder,{recursive:true});
 copyFileSync(new URL('../wallpapers/Astra Select/Echoes of Starlight.png',import.meta.url),file);
 function check(image){
   writeFileSync(config,JSON.stringify({enabled:true,image,opacity:.9,chatTransparency:.9}));
   return load(dir);
 }
 try{
   assert(check('Astra Select/测试.png').art.startsWith('data:image/png'));
   for(const invalid of ['../x.png','C:/x.jpg','Astra Select/../x.png','other/x.png'])assert.throws(()=>check(invalid),/Astra Select/);
 }finally{
   unlinkSync(file);unlinkSync(config);rmdirSync(folder);rmdirSync(join(dir,'wallpapers'));rmdirSync(dir);
 }
});
