import {contextFor} from './context.mjs';
import {spawn,execFileSync} from 'node:child_process';
import {once} from 'node:events';
import {createServer} from 'node:net';
import {join} from 'node:path';
import {mkdirSync,existsSync} from 'node:fs';
import {setTimeout as sleep} from 'node:timers/promises';
import {load,readSettings,sync} from './wallpaper.mjs';
import {UsageMonitor} from './limits.mjs';
import {syncGauge} from './gauge.mjs';
import {connect} from './cdp.mjs';

function ps(cmd){
 return execFileSync(join(process.env.SystemRoot,'System32/WindowsPowerShell/v1.0/powershell.exe'),
 ['-NoProfile','-NonInteractive','-Command',"$ErrorActionPreference='Stop';"+cmd],
 {encoding:'utf8',timeout:12000,windowsHide:true,stdio:['ignore','pipe','ignore']}).trim();
}
let stopping=false,session,child,usage,last='';
function status(text){if(last!==text)console.log(text);last=text}
async function run(){
 let settings=readSettings(),config={enabled:false};
 const pkg=JSON.parse(ps('Get-AppxPackage OpenAI.Codex | Select-Object Version,InstallLocation,PublisherId | ConvertTo-Json -Compress'));
 const exe=join(pkg.InstallLocation,'app','ChatGPT.exe');
 if(pkg.PublisherId!=='2p2nqsd0c76g0'||!existsSync(exe))throw Error('未找到目标安装包');
 console.log('AstraWallpaper v1.3 / Codex '+pkg.Version);
 const cli=join(pkg.InstallLocation,'app','resources','codex.exe');
 usage=new UsageMonitor(cli);
 if(process.argv.includes('--check')){
   load(undefined,settings);
   console.log(existsSync(cli)?'额度查询组件已找到':'未找到额度查询组件，壁纸仍可使用');
   return;
 }
 if(ps('@(Get-Process ChatGPT -ErrorAction SilentlyContinue).Count')!=='0')throw Error('请从托盘或菜单彻底退出 ChatGPT 后重试。');
 const profile=join(process.env.LOCALAPPDATA,'AstraWallpaper','profile');
 mkdirSync(profile,{recursive:true});
 const server=createServer();
 server.listen(0,'127.0.0.1');
 await once(server,'listening');
 const port=server.address().port;
 await new Promise(resolve=>server.close(resolve));
 console.log('仅限本机的调试端口 '+port+' 将保持开启，彻底退出 ChatGPT 才会关闭。');
 child=spawn(exe,['--remote-debugging-address=127.0.0.1','--remote-debugging-port='+port,'--user-data-dir='+profile],{cwd:profile,stdio:'ignore',detached:true});
 await once(child,'spawn');
 child.unref();
 const alive=()=>child.exitCode===null&&child.signalCode===null;
 process.on('SIGINT',()=>{stopping=true});
 process.stdin.on('end',()=>{stopping=true});
 process.stdin.setEncoding('utf8');
 process.stdin.on('data',v=>{if(v.trim().toLowerCase()==='q')stopping=true});
 console.log('等待 Codex 主窗口');
 let start=Date.now();
 while(!stopping&&alive()){
   if(!session){
     if(Date.now()-start>60000)throw Error('连接超时，请退出 ChatGPT 再启动。');
     const rows=JSON.parse(ps('ConvertTo-Json -Compress -InputObject @(Get-NetTCPConnection -State Listen -LocalPort '+port+' -ErrorAction SilentlyContinue | Select-Object LocalAddress,OwningProcess)'));
     if(!rows.length){await sleep(1000);continue}
     if(rows.some(r=>r.LocalAddress!=='127.0.0.1'||r.OwningProcess!==child.pid)||!alive())throw Error('端口归属异常，拒绝连接');
   }
   let warning='';
   try{
     settings=readSettings();
     config=load(undefined,settings);
   }catch{warning='配置或图片无效，沿用上次读取的配置'}
   const state=usage.poll(settings.showUsage===true);
   try{
     session??=await connect(port);
     try{await syncGauge(session.evaluate,state && {...state,context:await contextFor(session.evaluate).catch(()=>null)})}
     catch{warning='额度显示暂不可用'}
     const result=await sync(session.evaluate,config);
     start=Date.now();
     status(warning||({on:'壁纸已启用 '+config.opacity+' / '+config.chat,off:state?'仅显示额度':'已恢复默认外观',loading:'等待加载'})[result]);
   }catch{
     session?.close();session=null;
     status('等待页面或重连中，请检查客户端和图片。');
   }
   if(!stopping && alive()) await sleep(session?850:1800);
 }
}
try{await run()}catch(e){console.error(e.message);process.exitCode=1}
finally{
 usage?.stop();
 process.stdin.pause();
 if(session){
   try{await syncGauge(session.evaluate,null)}catch{}
   try{await sync(session.evaluate,{enabled:false})}catch{}
   session.close();
 }
 if(child)console.log('核心已停止。若客户端仍在运行，请彻底退出以关闭调试端口。');
}


