import {test} from 'node:test';
import assert from 'node:assert/strict';
import {setImmediate as tick} from 'node:timers/promises';
import {windowsFrom, cardsFrom, UsageMonitor} from '../core/limits.mjs';

const primary={usedPercent:9,windowDurationMins:300,resetsAt:1900000000};
const secondary={usedPercent:65,windowDurationMins:10080,resetsAt:1900000100};
const expected=[{left:91,reset:1900000000000},{left:35,reset:1900000100000}];
test('use shared windows by duration, discard other buckets and personal fields',()=>{
  const result={rateLimitsByLimitId:{codex:{primary:secondary,secondary:primary,credits:123}},rateLimits:{}};
  assert.deepEqual(windowsFrom(result,0),expected);
  assert.deepEqual(windowsFrom({rateLimits:{primary,secondary}},0),expected);
  assert.deepEqual(windowsFrom({rateLimits:{limitId:'other',primary}},0),[null,null]);
});
test('no zero substitution for expired, absent or invalid windows',()=>{
  assert.deepEqual(windowsFrom({rateLimits:{primary,secondary}},primary.resetsAt*1000),[null,expected[1]]);
  for(const usedPercent of [null,undefined,'',NaN]){
    assert.deepEqual(windowsFrom({rateLimits:{primary:{...primary,usedPercent}}},0),[null,null]);
  }
  assert.deepEqual(windowsFrom({rateLimits:{primary:{...primary,usedPercent:100}}},0)[0].left,0);
});
test('no background query when disabled, no overlap, ignore a late reply after disable',async()=>{
  const calls=[];
  const m=new UsageMonitor('',(_,signal)=>new Promise(resolve=>calls.push({resolve,signal})));
  assert.equal(m.poll(false),null);
  assert.equal(calls.length,0);
  assert(m.poll(true).loading && m.poll(true).loading);
  assert.equal(calls.length,1);
  m.poll(false);
  assert(calls[0].signal.aborted);
  m.poll(true);
  calls[0].resolve({windows:expected});
  await tick();
  assert(m.poll(true).loading);
  calls[1].resolve({windows:expected});
  await tick();
  assert.deepEqual(m.poll(true).windows,expected);
  assert.equal(calls.length,2);
  m.stop();
});
test('five minute refresh, immediate reset, retry on failure, recover',async t=>{
  t.mock.timers.enable({apis:['Date'],now:primary.resetsAt*1000-301000});
  let n=0;
  const m=new UsageMonitor('',async()=>{
    if(++n===3)throw Error('offline');
    return {windows:n>3?[null,expected[1]]:expected};
  });
  m.poll(true);await tick();
  t.mock.timers.tick(299999);
  assert.deepEqual(m.poll(true).windows,expected);
  assert.equal(n,1);
  t.mock.timers.tick(1);m.poll(true);await tick();assert.equal(n,2);
  t.mock.timers.tick(1000);assert(m.poll(true).loading);await tick();
  assert.deepEqual(m.poll(true),{error:true});
  t.mock.timers.tick(60000);m.poll(true);await tick();
  assert.deepEqual(m.poll(true).windows,[null,expected[1]]);
});
test('only return count and earliest usable expiry, never IDs, used cards or expired dates',()=>{
  const entry=(expiresAt,status='available')=>({expiresAt,status,id:'not-for-display'});
  const summary=(availableCount,credits)=>cardsFrom({rateLimitResetCredits:{availableCount,credits}},100000);
  assert.deepEqual(summary(2,[entry(600),entry(100),entry(150,'consumed'),entry(200)]),{count:2,expiry:200000});
  assert.deepEqual(summary(1,[entry(100)]),{count:0,expiry:null});
  assert.deepEqual(summary(0,[entry(200)]),{count:0,expiry:null});
  assert.deepEqual(summary(1,[entry(null)]),{count:1,expiry:null});
  assert.deepEqual(summary(1),{count:1,expiry:null});
  assert.equal(summary(null),null);
  assert.equal(cardsFrom({}),null);
});
test('expiry triggers one new read, including when another card remains',async t=>{
  t.mock.timers.enable({apis:['Date'],now:100000});
  let n=0;
  const m=new UsageMonitor('',async()=>({windows:expected,cards:++n===1?
    {count:2,expiry:110000}:{count:1,expiry:500000}}));
  m.poll(true);await tick();
  t.mock.timers.tick(9999);assert.equal(m.poll(true).cards.count,2);
  t.mock.timers.tick(1);assert(m.poll(true).loading);await tick();
  assert.deepEqual(m.poll(true).cards,{count:1,expiry:500000});
  assert.equal(n,2);
});
