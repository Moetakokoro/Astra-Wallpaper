import {once} from 'node:events';
export function valid(t,port){
  return t.type==='page' && /^app:\/\/(?:-|codex)(?:\/|$)/.test(t.url) && /^[\w-]+$/.test(t.id) &&
    t.webSocketDebuggerUrl==='ws://127.0.0.1:'+port+'/devtools/page/'+t.id;
}
export async function connect(port){
  const res=await fetch('http://127.0.0.1:'+port+'/json/list',{redirect:'error',signal:AbortSignal.timeout(3000)});
  if(!res.ok)throw Error('页面列表不可用');
  for(const t of (await res.json()).filter(t=>valid(t,port))){
    const ws=new WebSocket(t.webSocketDebuggerUrl);
    let seq=0;
    try{
      await once(ws,'open',{signal:AbortSignal.timeout(4000)});
      const evaluate=expression=>new Promise((ok,fail)=>{
        const id=++seq;
        const finish=(value,error)=>{
          clearTimeout(timer);
          ws.removeEventListener('message',receive);
          ws.removeEventListener('close',closed);
          if(error)fail(Error(error));else ok(value);
        };
        const closed=()=>finish(null,'页面已断开');
        const receive=e=>{
          const m=JSON.parse(e.data);
          if(m.id!==id)return;
          if(m.error||m.result?.exceptionDetails)finish(null,'页面执行失败，请检查图片或页面状态');
          else finish(m.result.result.value);
        };
        const timer=setTimeout(()=>finish(null,'页面响应超时'),8000);
        ws.addEventListener('message',receive);
        ws.addEventListener('close',closed);
        ws.send(JSON.stringify({id,method:'Runtime.evaluate',params:{expression,awaitPromise:true,returnByValue:true}}));
      });
      if(await evaluate('location.protocol==="app:" && innerWidth>350 && innerHeight>250 && !!document.body')){
        return {evaluate,close:()=>ws.close()};
      }
      ws.close();
    }catch(e){ws.close();throw e}
  }
  throw Error('等待主窗口');
}
