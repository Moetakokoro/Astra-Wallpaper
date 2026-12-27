import {readFileSync,statSync,realpathSync} from 'node:fs';
import {fileURLToPath} from 'node:url';
import {resolve,dirname} from 'node:path';
import {createHash} from 'node:crypto';

const root=fileURLToPath(new URL('../',import.meta.url));
const css=readFileSync(new URL('./wallpaper.css',import.meta.url),'utf8');
let cache;
export function readSettings(dir=root){
  const c=JSON.parse(readFileSync(resolve(dir,'config.json'),'utf8').replace(/^\uFEFF/,''));
  if(typeof c.enabled!=='boolean')throw Error('enabled 必须是布尔值');
  if(c.showUsage!==undefined && typeof c.showUsage!=='boolean')throw Error('showUsage 必须是布尔值');
  return c;
}
export function load(dir=root,c=readSettings(dir)){
  if(!c.enabled)return {enabled:false};
  for(const key of ['opacity','chatTransparency']){
    if(!Number.isFinite(c[key])||c[key]<0||c[key]>1)throw Error(key+' 必须在 0 到 1 之间');
  }
  const parts=typeof c.image==='string'?c.image.split('/'):[];
  const name=parts.at(-1);
  if(!(parts.length===1 || (parts.length===2 && parts[0]==='Astra Select')) ||
      !/^[^<>:"/\\|?*\x00-\x1f]+\.(png|jpe?g)$/i.test(name))
    throw Error('请选用 wallpapers 或 Astra Select 里的 PNG/JPEG');
  const folder=resolve(realpathSync(dir),'wallpapers',...parts.slice(0,-1));
  const path=realpathSync(resolve(folder,name));
  if(dirname(path)!==folder)throw Error('图片路径超出目录');
  const st=statSync(path);
  if(!st.isFile()||st.size>10*1024*1024)throw Error('图片应小于等于 10 MiB');
  const key=JSON.stringify([path,st.size,st.mtimeMs,st.ctimeMs]);
  if(cache?.key!==key){
    const bytes=readFileSync(path);
    const mime=/\.png$/i.test(path)?'png':'jpeg';
    if(!bytes.toString('hex',0,8).startsWith(mime==='png'?'89504e470d0a1a0a':'ffd8ff'))throw Error('图片格式不匹配');
    cache={key,hash:createHash('sha256').update(bytes).digest('hex'),art:'data:image/'+mime+';base64,'+bytes.toString('base64')};
  }
  return {enabled:true,art:cache.art,hash:cache.hash,opacity:c.opacity,chat:c.chatTransparency};
}

// Runs in the app page. Only styles owned by Astra are added or removed.
export async function render(c,art,rules,lease){
  const id='astra-wallpaper-v1';
  const find=s=>document.getElementById(id+s);
  const clean=()=>{for(const s of ['-art','-settings'])find(s)?.remove()};
  if(!c.enabled){clean();return 'off'}
  if(!document.head||!document.body)return 'loading';
  const reset=node=>{
    clearTimeout(node.astraTimer);
    node.astraTimer=setTimeout(()=>node.remove(),lease);
  };
  let image=find('-art');
  if(image?.dataset.hash!==c.hash){
    if(!art)return 'need-image';
    const img=new Image();
    img.src=art;
    await img.decode();
    const next=document.createElement('style');
    next.id=id+'-art';
    next.dataset.hash=c.hash;
    next.astraRules=rules.replace("var(--astra-image)",'url("'+art+'")');
    image?.remove();
    image=next;
    document.head.appendChild(image);
  }
  reset(image);
  let settings=find('-settings');
  if(!settings){
    settings=document.createElement('style');
    settings.id=id+'-settings';
    document.head.appendChild(settings);
  }
  const tint='color-mix(in srgb, light-dark(#faf9ff,#1e1e23) '+((1-c.opacity)*100)+'%, transparent)';
  const text='html body{--astra-tint:'+tint+';--astra-cover:'+((1-c.chat)*100)+'%}';
  if(settings.textContent!==text||!image.textContent){
    settings.textContent=text;
    image.textContent=image.astraRules.replaceAll('var(--astra-tint)',tint);
  }
  reset(settings);
  return 'on';
}
export async function sync(evaluate,config,lease=30000){
  const {art,...c}=config;
  const call=(image='',style='')=>evaluate('('+render.toString()+')('+[c,image,style,lease].map(v=>JSON.stringify(v)).join(',')+')');
  const result=await call();
  return result==='need-image'?call(art,css):result;
}




