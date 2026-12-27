import {test} from 'node:test';
import assert from 'node:assert/strict';
import {execFileSync} from 'node:child_process';
import {existsSync,readFileSync,writeFileSync,mkdtempSync,rmSync} from 'node:fs';
import {join,dirname,basename,resolve} from 'node:path';
import {tmpdir} from 'node:os';
import {pathToFileURL} from 'node:url';
import {mount,update} from '../core/gauge.mjs';

const browsers=[
  join(process.env.ProgramFiles||'', 'Google/Chrome/Application/chrome.exe'),
  join(process.env['ProgramFiles(x86)']||'', 'Microsoft/Edge/Application/msedge.exe')
].filter(existsSync);
const css=readFileSync(new URL('../core/gauge.css',import.meta.url),'utf8');
const fixture=`<!DOCTYPE html><meta charset="utf-8">
<style>header{position:fixed;left:60px;top:36px;width:640px;}
[data-app-shell-header-toolbar]{display:flex;align-items:center;justify-content:space-between;height:46px}
.title{width:160px} [data-control-group]{width:100px;height:32px}</style>
<header data-app-shell-titlebar><div data-app-shell-header-toolbar><button class="title">Example</button>
<div data-control-group><button>Share</button></div></div></header>
<output></output>`;

// Local fixture only, never attach to a real account or change a user's open chat.
function verify(mount,update,css) {
  const output=document.querySelector('output');
  function check(ok,label){ if(!ok) {output.textContent='FAIL '+label;throw Error(label)} }
  const now=Date.now();
  const state={at:now,windows:[{left:90,reset:now+60000},{left:35,reset:now+86400000}]};
  const host=()=>document.getElementById('astra-usage-v12');
  const draw=(s=state,lease=30000)=>update(s,lease,mount,css);
  let header=document.querySelector('header');
  check(update(state)==='mount','initial probe');
  draw();
  const ui=host().shadowRoot, b=ui.querySelector('button'), card=ui.querySelector('aside');
  const rect=el=>el.getBoundingClientRect();
  check(!b.hidden && !b.classList.contains('compact') && b.textContent.includes('90%'),'wide');
  check(rect(b).right+8<=rect(header.querySelector('[data-control-group]')).left,'gap');
  b.dispatchEvent(new Event('pointerenter'));
  check(card.matches(':popover-open') && card.innerText.includes('35%') && rect(card).right<=innerWidth,'popover');
  const context=ui.querySelectorAll('section')[2];
  for(const [used,color] of [[69,null],[70,'rgb(255, 173, 102)'],[89,'rgb(255, 173, 102)'],[90,'rgb(255, 107, 122)']]){
    draw({...state,context:{used,limit:100,id:'a'}});
    check(context.querySelector('i').style.width===used+'%','threshold');
    for(const theme of ['light','dark']){
      header.style.colorScheme=theme;
      const normal=theme==='light'?getComputedStyle(ui.querySelector('section .bar i')).backgroundColor:'rgb(184, 161, 255)';
      const expected=color??normal;
      check(getComputedStyle(context.querySelector('i')).backgroundColor===expected,theme+' context bar '+used);
      check(getComputedStyle(b.querySelector('.context i')).backgroundImage.includes(expected),theme+' context ring '+used);
    }
    check(context.nextElementSibling.matches('.credits') && context.innerText.includes(used+' / 100 tokens'),'details');
  }
  update({...state,context:{used:10,limit:100,id:'a'}},30000,mount,css,()=> 'b');
  check(context.innerText.includes('暂无数据'),'stale context');
  draw();
  const hour=3600000, realClock=Date.now;
  const two={...state,cards:{count:2,expiry:now+48*hour}};
  const due=ui.querySelector('.credits time');
  const star=()=>getComputedStyle(b.querySelector('svg')).color;
  for(const theme of ['light','dark']){
    header.style.colorScheme=theme;
    Date.now=()=>now-1;
    draw(two);
    const original=star();
    check(!b.classList.contains('expiring') && due.dataset.level==='' && due.textContent.includes('最早'),'outside 48 hours');
    Date.now=()=>now;
    draw(two);
    const reminder=theme==='light'?'rgb(0, 98, 82)':'rgb(255, 227, 116)';
    check(star()===reminder && b.classList.contains('expiring') && due.dataset.level==='mid','48 hours inclusive');
    check(getComputedStyle(b.querySelector('[data-level=mid]')).color===reminder &&
      getComputedStyle(due).color===reminder &&
      getComputedStyle(ui.querySelector('section[data-level=mid] i')).backgroundColor===reminder,'one reminder color per theme');
    Date.now=()=>now+24*hour;
    draw(two);
    check(star()===reminder && due.dataset.level==='low' && getComputedStyle(due).color!==reminder,'24 hours keeps star color');
    draw({...state,cards:{count:0,expiry:null}});
    check(star()===original && due.textContent.includes('暂无'),'no cards');
    draw(state);
    check(star()===original && due.textContent.includes('暂不可用'),'unavailable');
  }
  Date.now=realClock;
  document.dispatchEvent(new KeyboardEvent('keydown',{key:'Escape'}));
  check(!card.matches(':popover-open'),'close');
  header.style.width='380px';draw(two);
  check(!b.hidden && b.classList.contains('compact') && b.classList.contains('expiring') && rect(b).left>rect(header.querySelector('.title')).right,'compact');
  header.style.width='285px';draw();check(b.hidden,'too narrow');
  header.style.width='640px';draw({error:true});
  check(!b.hidden && !b.innerText.includes('0%') && card.textContent.includes('查询失败'),'failure');
  header.style.colorScheme='dark';
  draw({at:now,windows:[null,{left:19,reset:now+60000}]});
  check(ui.querySelectorAll('section')[1].dataset.level==='low' && b.textContent.includes('—'),'partial data');
  const next=header.cloneNode(true);
  next.querySelector('#astra-usage-v12').remove();
  header.replaceWith(next);
  check(update(state)==='mount','header replaced');
  draw();draw();check(document.querySelectorAll('#astra-usage-v12').length===1,'single instance');
  draw(null);check(!host(),'disabled');
  draw(state,30);
  setTimeout(()=>{check(!host(),'expired');output.textContent='PASS'},120);
}
test('Codex header, hover, narrow layout, remount, cleanup', {skip:!browsers.length},t=>{
  const parent=resolve(tmpdir());
  const dir=mkdtempSync(join(parent,'AW-Gauge-'));
  try {
    const file=join(dir,'test.html');
    writeFileSync(file,fixture+'<script>('+verify+')('+mount+','+update+','+JSON.stringify(css)+')</script>');
    let html='';
    for(const browser of browsers){
      html=execFileSync(browser,['--headless=new','--disable-gpu','--no-first-run','--disable-background-networking',
        '--user-data-dir='+join(dir,basename(browser,'.exe')+'-profile'),'--virtual-time-budget=600','--dump-dom',pathToFileURL(file).href],
        {encoding:'utf8',timeout:20000,windowsHide:true,stdio:['ignore','pipe','ignore']});
      if(html.trim()) break;
      t.diagnostic(basename(browser)+' returned no DOM');
    }
    assert.equal(html.match(/<output>(.*?)<\/output>/)?.[1],'PASS');
  }finally{
    assert(dirname(dir)===parent && /^AW-Gauge-[a-zA-Z0-9]{6}$/.test(basename(dir)));
    rmSync(dir,{recursive:true,force:true,maxRetries:6,retryDelay:200});
  }
});
