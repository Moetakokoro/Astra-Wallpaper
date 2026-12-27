import {active} from './context.mjs';
import {readFileSync} from 'node:fs';
const css=readFileSync(new URL('./gauge.css',import.meta.url),'utf8');

// Sent to the application only when a header first appears or is replaced.
export function mount(header, id, css, identify) {
  const host=document.createElement('div');
  host.id=id;
  const ui=host.attachShadow({mode:'open'});
  const star='<svg class="spark" viewBox="0 0 25 23" fill="currentColor" aria-hidden="true"><path d="M12 3 Q13 11 21 12 Q13 13 12 21 Q11 13 3 12 Q11 11 12 3 M21 0 Q22 3 25 4 Q22 5 21 8 Q20 5 17 4 Q20 3 21 0 M3 16 Q4 18 6 19 Q4 20 3 22 Q2 20 0 19 Q2 18 3 16"/></svg>';
  const section=label=>'<section><div class="row">'+label+'<b></b></div><div class="bar"><i></i></div><time></time></section>';
  ui.innerHTML='<style></style><button type="button" aria-expanded="false" aria-controls="details">'+star+
    '<span><small>5h</small><b></b></span><small class="dot">·</small><span><small>7d</small><b></b></span>'+ 
    '<span class="context"><i></i><b>—</b></span></button>'+
    '<aside id="details" popover="manual" role="region" aria-label="Codex 剩余额度"><strong>'+star+'Codex Usage</strong>'+
    section('5 小时剩余')+section('本周剩余')+section('上下文占用')+
    '<div class="credits"><div class="row"><span><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" aria-hidden="true">'+
    '<path d="M4 5h16a1 1 0 0 1 1 1v3a3 3 0 0 0 0 6v3a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1v-3a3 3 0 0 0 0-6V6a1 1 0 0 1 1-1Z M15 5v2m0 4v2m0 4v2"/></svg>'+
    '额度重置卡</span><b></b></div><time></time></div><footer></footer></aside>';
  const get=s=>ui.querySelector(s);
  get('style').textContent=css;
  const button=get('button'), card=get('aside'), footer=get('footer');
  const parts=[...ui.querySelectorAll('section')];
  const values=[...button.querySelectorAll('b')];
  const count=get('.credits b'), expiry=get('.credits time');
  let closeTimer, leaseTimer, last, frame;
  const close=()=>{
    clearTimeout(closeTimer);
    if(card.matches(':popover-open')) card.hidePopover();
    button.setAttribute('aria-expanded','false');
  };
  const place=()=>{
    const r=button.getBoundingClientRect();
    card.style.maxHeight=Math.max(0,innerHeight-r.bottom-14)+'px';
    card.style.left=Math.max(8,Math.min(r.right-card.offsetWidth,innerWidth-card.offsetWidth-8))+'px';
    card.style.top=(r.bottom+6)+'px';
  };
  const open=()=>{
    clearTimeout(closeTimer);
    if(button.hidden || !host.isConnected) return;
    if(!card.matches(':popover-open')) card.showPopover();
    button.setAttribute('aria-expanded','true');
    place();
  };
  function layout(){
    const bar=header.querySelector('[data-app-shell-header-toolbar]');
    const box=bar?.getBoundingClientRect();
    const vanish=()=>{button.hidden=true;close()};
    if(!box?.width || box.height<26 || box.bottom<=0) return vanish();
    const origin=host.getBoundingClientRect();
    let left=box.left+12, right=box.right-10;
    for(const item of bar.querySelectorAll('button,a,input,[role=button],[data-control-group],.truncate')){
      const r=item.getBoundingClientRect();
      if(!r.width || r.bottom<=box.top || r.top>=box.bottom) continue;
      if(item.closest('[data-control-group],.ms-auto') || r.left>=box.right-125 && r.width<50)
        right=Math.min(right,r.left-10);
      else left=Math.max(left,r.right+12);
    }
    const gap=right-left;
    if(gap<32) return vanish();
    button.hidden=false;
    button.classList.toggle('compact',gap<172);
    if(button.offsetWidth>gap) button.classList.add('compact');
    button.style.left=Math.round(right-origin.left-button.offsetWidth)+'px';
    button.style.top=Math.round(box.top-origin.top+(box.height-button.offsetHeight)/2)+'px';
    if(card.matches(':popover-open')) place();
  }
  const schedule=()=>{cancelAnimationFrame(frame);frame=requestAnimationFrame(layout)};
  const observer=new ResizeObserver(schedule);
  observer.observe(header);
  const clock=ms=>new Date(ms).toLocaleTimeString('zh-CN',{hour:'2-digit',minute:'2-digit',hour12:false});
  const reset=ms=>{
    const d=new Date(ms);
    return (d.toDateString()===new Date().toDateString()?'今天':(d.getMonth()+1)+'月'+d.getDate()+'日')+' '+clock(ms)+' 重置';
  };
  const level=w=>!w?'':w.left<20?'low':w.left<50?'mid':'';
  function paint(state,band){
    const windows=state.windows||[];
    parts.slice(0,2).forEach((part,i)=>{
      const w=windows[i], label=w?w.left+'%':'—';
      part.dataset.level=values[i].dataset.level=level(w);
      values[i].textContent=part.querySelector('b').textContent=label;
      part.querySelector('i').style.width=(w?.left??0)+'%';
      part.querySelector('time').textContent=w?reset(w.reset):state.loading?'正在查询…':'暂不可用';
    });
    const ctx=state.context;
    const percent=ctx?Math.min(100,Math.floor(ctx.used*100/ctx.limit)):0;
    const label=ctx?percent+'%':'—';
    const color=percent>=90?'#FF6B7A':percent>=70?'#FFAD66':'light-dark(var(--fine), #B8A1FF)';
    host.style.setProperty('--ctx-color',color);
    host.style.setProperty('--ctx-fill',percent+'%');
    values[2].textContent=parts[2].querySelector('b').textContent=label;
    parts[2].querySelector('i').style.width=percent+'%';
    parts[2].querySelector('time').textContent=ctx?
      ctx.used.toLocaleString('en-US')+' / '+ctx.limit.toLocaleString('en-US')+' tokens':'暂无数据';
    const cards=state.cards;
    button.classList.toggle('expiring',!!band);
    count.textContent=cards?'× '+cards.count:'—';
    expiry.dataset.level=band;
    if(!cards) expiry.textContent=state.loading?'正在查询…':'重置卡信息暂不可用';
    else if(!cards.count) expiry.textContent='暂无可用重置卡';
    else if(!cards.expiry) expiry.textContent='到期时间暂不可用';
    else {
      const d=new Date(cards.expiry);
      const year=d.getFullYear()===new Date().getFullYear()?'':d.getFullYear()+'年';
      expiry.textContent=(cards.count>1?'最早于 ':'')+year+(d.getMonth()+1)+'月'+d.getDate()+'日 '+clock(cards.expiry)+' 到期';
    }
    footer.textContent=state.error?'查询失败，稍后自动重试':state.loading?'正在读取 Codex 额度…':'额度更新于 '+clock(state.at)+' · 每 5 分钟刷新';
    button.setAttribute('aria-label','Codex 剩余额度，5 小时 '+values[0].textContent+'，本周 '+values[1].textContent+'，上下文占用 '+label+
      (cards?.count?'，重置卡 '+cards.count+' 张，':'，')+expiry.textContent);
  }
  const events=new AbortController();
  const listen=(el,name,callback)=>el.addEventListener(name,callback,{signal:events.signal});
  for(const el of [button,card]){
    listen(el,'pointerenter',open);
    listen(el,'pointerleave',()=>{closeTimer=setTimeout(close,180)});
  }
  listen(button,'click',open);
  listen(button,'focus',open);
  listen(button,'blur',close);
  listen(window,'blur',close);
  listen(window,'resize',schedule);
  listen(document,'keydown',e=>{if(e.key==='Escape')close()});
  listen(document,'pointerdown',e=>{if(!e.composedPath().includes(host))close()});
  let current;
  const changes=new MutationObserver(()=>{
    if(current?.context && identify && identify()!==current.context.id){
      current={...current,context:null};
      last=null;
      paint(current,expiry.dataset.level);
      schedule();
    }
  });
  changes.observe(document.body,{subtree:true,childList:true,attributes:true,
    attributeFilter:['data-above-composer-conversation-id','aria-current','hidden']});
  host.dispose=()=>{
    changes.disconnect();
    close();clearTimeout(leaseTimer);cancelAnimationFrame(frame);
    observer.disconnect();events.abort();host.remove();
  };
  host.update=(state,lease)=>{
    current=state;
    clearTimeout(leaseTimer);
    leaseTimer=setTimeout(host.dispose,lease);
    // Reevaluate the two thresholds on the existing UI heartbeat between reads.
    const left=state.cards?.expiry-Date.now();
    const band=left>0 && left<=48*3600000 ? (left<=24*3600000?'low':'mid') : '';
    const key=JSON.stringify(state)+new Date().toDateString()+band;
    if(key!==last){paint(state,band);last=key}
    layout();
  };
  header.appendChild(host);
  return host;
}

export function update(state,lease,install,css,identify) {
  const id='astra-usage-v12';
  let host=document.getElementById(id);
  const header=state && [...document.querySelectorAll('header[data-app-shell-titlebar]')].find(h=>
    h.querySelector('[data-app-shell-header-toolbar]')?.getBoundingClientRect().width>0);
  if(host && host.parentNode!==header){host.dispose();host=null}
  if(!header) return 'hidden';
  if(!host && !install) return 'mount';
  host??=install(header,id,css,identify);
  if(state.context && identify && identify()!==state.context.id) state={...state,context:null};
  host.update(state,lease);
  return 'ready';
}
export async function syncGauge(evaluate,state,lease=30000){
  const call='('+update.toString()+')('+JSON.stringify(state)+','+lease;
  const result=await evaluate(call+',null,null,'+active.toString()+')');
  return result==='mount'?evaluate(call+','+mount.toString()+','+JSON.stringify(css)+','+active.toString()+')'):result;
}
