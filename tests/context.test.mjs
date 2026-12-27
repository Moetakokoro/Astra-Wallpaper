import {test} from 'node:test';
import assert from 'node:assert/strict';
import {readUsage} from '../core/context.mjs';
import {writeFile,unlink} from 'node:fs/promises';
import {tmpdir} from 'node:os';
import {join} from 'node:path';
test('latest usage across chunks, compaction and recovery',async t=>{
 const path=join(tmpdir(),crypto.randomUUID()+'.jsonl');
 t.after(()=>unlink(path));
 const row=n=>JSON.stringify({type:'event_msg',payload:{type:'token_count',info:{last_token_usage:{total_tokens:n},model_context_window:100}}})+'\n';
 let content=row(20)+row(93)+'x'.repeat(65500)+'\n';
 await writeFile(path,content);
 assert.deepEqual(await readUsage(path),{used:93,limit:100});
 content+='{"type":"compacted"}\n';
 await writeFile(path,content);
 assert.equal(await readUsage(path),null);
 await writeFile(path,content+row(25));
 assert.deepEqual(await readUsage(path),{used:25,limit:100});
});
