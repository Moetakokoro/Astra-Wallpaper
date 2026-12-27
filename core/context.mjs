
import {glob,open,stat} from 'node:fs/promises';
import {homedir} from 'node:os';
import {join} from 'node:path';


const root=join(process.env.CODEX_HOME||join(homedir(),'.codex'),'sessions');

export async function readUsage(path){
    const file=await open(path,'r');

    try{
      let end=(await file.stat()).size,carry='';
      const buf=Buffer.alloc(65536);
      for(let count=0;end && count<128;count++){
        const size=Math.min(end,buf.length);
        end-=size;
        const {bytesRead}=await file.read(buf,0,size,end);
        if(bytesRead!==size)return null;
        const lines=(buf.toString('latin1',0,size)+carry).split('\n');
        carry=end?lines.shift():'';
        for(const line of lines.reverse()){
          if(line.slice(0,90).includes('"type":"compacted"'))return null;
          if(!line.slice(0,150).includes('"type":"token_count"'))continue;
          let event;
          try{event=JSON.parse(line)}catch{continue}
          if(event.type!=='event_msg'||event.payload?.type!=='token_count')continue;
          const info=event.payload.info;
          const used=info?.last_token_usage?.total_tokens,limit=info?.model_context_window;
          if(Number.isSafeInteger(used)&&used>=0&&Number.isSafeInteger(limit)&&limit>0)
            return {used,limit};
        }
      }
    }finally{await file.close()}
  return null;
}

export function active(){
 const ids=new Set();
 for(const n of document.querySelectorAll('[data-above-composer-conversation-id]')){
   if(n.parentElement?.getBoundingClientRect().width>0)
     ids.add(n.dataset.aboveComposerConversationId);
 }
 if(ids.size===1)return [...ids][0];
 const page=document.querySelector('[aria-current="page"]')?.closest('[data-sidebar-archive-thread-id]')?.dataset.sidebarArchiveThreadId;
 return ids.has(page)?page:null;
}

let cache;
export async function contextFor(evaluate){
  const id=await evaluate('('+active+')()');
  if(typeof id!=='string'||!/^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/.test(id))return null;
  if(cache?.id!==id || (!cache.path && Date.now()>cache.retry)){
    cache={id,retry:Date.now()+5000};
    for await(const name of glob('????/??/??/rollout-*-'+id+'.jsonl',{cwd:root})){
      cache.path=join(root,name);
      break;
    }
  }
  if(!cache.path)return null;
  try{
    const {size,mtimeMs}=await stat(cache.path);
    if(size!==cache.size || mtimeMs!==cache.mtimeMs){
      const data=await readUsage(cache.path);
      Object.assign(cache,{size,mtimeMs,data});
    }
    return cache.data?{id,...cache.data}:null;
  }catch{cache=null;return null}
}
