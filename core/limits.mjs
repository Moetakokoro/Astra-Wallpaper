import {spawn} from 'node:child_process';
import {createInterface} from 'node:readline';
import {dirname} from 'node:path';

// Only shared windows and a reset-card summary leave this module. Never forward IDs.
export function windowsFrom(result, now = Date.now()) {
  const buckets = result?.rateLimitsByLimitId;
  const legacy = result?.rateLimits;
  const limits = buckets?.codex ?? (legacy?.limitId == null || legacy.limitId === 'codex' ? legacy : null);
  return [300, 10080].map(minutes => {
    const w = [limits?.primary, limits?.secondary].find(x => x?.windowDurationMins === minutes);
    if (!Number.isFinite(w?.usedPercent) || !Number.isSafeInteger(w.resetsAt) ||
        w.resetsAt * 1000 <= now || w.resetsAt > 8640000000000) return null;
    return {left: Math.round(Math.max(0, Math.min(100, 100 - w.usedPercent))), reset: w.resetsAt * 1000};
  });
}

export function cardsFrom(result, now = Date.now()) {
  const data = result?.rateLimitResetCredits;
  const total = data?.availableCount;
  if (!Number.isSafeInteger(total) || total < 0) return null;
  if (total === 0) return {count:0, expiry:null};
  const entries = Array.isArray(data.credits) ? data.credits : [];
  let expiry = null, expired = 0, available = 0;
  for (const item of entries) {
    if (item?.status !== 'available') continue;
    available++;
    const seconds = item.expiresAt;
    if (!Number.isSafeInteger(seconds) || seconds <= 0 || seconds > 8640000000000) continue;
    const ms = seconds * 1000;
    if (ms <= now) expired++;
    else if (expiry === null || ms < expiry) expiry = ms;
  }
  // Some responses contain only the total. Don't subtract expired entries twice
  // if the server has already excluded them from its count.
  const count = Math.min(total, Math.max(total, available) - expired);
  return {count, expiry};
}

// Use the CLI in the verified MSIX package. One short-lived private stdio connection,
// no listening socket, no chats, no direct access to login files.
export function readLimits(cli, signal) {
  return new Promise((resolve, reject) => {
    const child = spawn(cli, ['app-server','--listen','stdio://'], {
      cwd: dirname(cli), windowsHide: true, stdio:['pipe','pipe','ignore']
    });
    let done = false;
    const abort = () => finish(null);
    const timeout = setTimeout(abort, 18000);
    function finish(result) {
      if (done) return;
      done = true;
      signal.removeEventListener('abort', abort);
      clearTimeout(timeout);
      child.stdin.end();
      if (result) {
        const grace = setTimeout(() => child.kill(), 2000);
        grace.unref();
        child.once('close', () => clearTimeout(grace));
        resolve(result);
      } else {
        child.kill();
        reject(Error('额度查询不可用'));
      }
    }
    signal.addEventListener('abort', abort, {once:true});
    child.on('error', abort);
    child.stdin.on('error', abort);
    child.stdout.on('error', abort);
    child.once('close', abort);
    const send = value => child.stdin.write(JSON.stringify(value)+'\n');
    const lines = createInterface({input:child.stdout});
    lines.on('error', abort);
    lines.on('line', line => {
      if(done) return;
      let m;
      try { m=JSON.parse(line); } catch { return; }
      if (!m || m.method || (m.id!==1 && m.id!==2)) return;
      if (m.error || !m.result) return abort();
      if (m.id===1) {
        send({method:'initialized',params:{}});
        send({id:2,method:'account/rateLimits/read',params:{}});
      } else {
        const now = Date.now();
        const windows = windowsFrom(m.result, now);
        const cards = cardsFrom(m.result, now);
        if (windows.some(Boolean) || cards) finish({windows,cards});
        else abort();
      }
    });
    if(signal.aborted) return abort();
    send({id:1,method:'initialize',params:{clientInfo:{
      name:'astra_wallpaper',title:'Astra Wallpaper',version:'1.3.0'
    }}});
  });
}

export class UsageMonitor {
  constructor(cli, query = readLimits) {
    this.query = signal => query(cli,signal);
    this.stop();
  }
  stop() {
    this.request?.abort();
    this.request = null;
    this.state = null;
    this.next = 0;
  }
  poll(enabled) {
    if (!enabled) { this.stop(); return null; }
    const now = Date.now();
    if (this.state?.windows?.some(w => w && w.reset <= now) ||
        (this.state?.cards?.expiry ?? Infinity) <= now) {
      this.state = null;
      this.next = 0;
    }
    if (!this.request && now >= this.next) {
      const request = this.request = new AbortController();
      this.query(request.signal).then(({windows,cards}) => {
        if (request.signal.aborted) return;
        const at = Date.now();
        this.state = {windows, cards, at};
        this.next = at + 300000;
      }).catch(() => {
        if (request.signal.aborted) return;
        this.state = {error:true};
        this.next = Date.now() + 60000;
      }).finally(() => {
        if (this.request === request) this.request = null;
      });
    }
    return this.state ?? {loading:true};
  }
}
