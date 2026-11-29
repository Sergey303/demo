import test from 'node:test';
import assert from 'node:assert/strict';
import {createEnterprise,A_PROOF,B_PROOF} from './enterprise-model.mjs';
const c=(m,k,v)=>assert.equal(m.change(k,v),true);
test('EA01/02 exact A replay, quotes, ranges, provenance, no fabricated UUID',()=>{
 const m=createEnterprise();assert.equal(m.snapshot().result,null);const r=m.run();
 assert.equal(r.kind,'replay');assert.equal(r.answer,'Customers can request a refund within 30 days.');
 assert.deepEqual(r.sources.map(s=>[s.title,s.quote,s.location,s.proof]),[
 ['refund-policy.md','Customers may request a refund within 30 days.','символы 26–72',A_PROOF],
 ['refund-audio.wav','Customers can request a refund within 30 days.','0.00–3.00 с',A_PROOF]]);
 assert(r.sources.every(s=>!s.job));assert.equal(r.semanticVerified,false);
});
test('EA03/04, ET02 fresh request after grant change; no stale or hidden evidence',()=>{
 const m=createEnterprise();m.run();c(m,'grant',{id:'doc',enabled:false});assert.equal(m.snapshot().result,null);
 const r=m.run();assert.equal(r.kind,'extractive');assert.equal(r.answer,null);assert.deepEqual(r.sources.map(s=>s.id),['audio']);
 c(m,'grant',{id:'audio',enabled:false});assert.equal(m.run().reason,'no_access');assert.deepEqual(m.snapshot().result.sources,[]);
 c(m,'grant',{id:'doc',enabled:true});assert.deepEqual(m.run().sources.map(s=>s.id),['doc']);
});
test('EA05 insufficient and explicit extractive',()=>{
 const m=createEnterprise();c(m,'question','unknown');assert.equal(m.run().reason,'insufficient');assert.deepEqual(m.run().sources,[]);
 c(m,'question','refund');c(m,'mode','extractive');assert.equal(m.run().kind,'extractive');
});
test('EA06–08, ET03 two independent grants and historical B source metadata, not quote',()=>{
 const m=createEnterprise();c(m,'corpus','B');const a=m.run();
 assert.equal(a.answer,'Customers may request a refund within 30 days under the Alice Harbor policy.');
 assert.deepEqual(a.sources.map(s=>[s.title,s.job,s.proof,s.quote]),[['alice-refund-policy.md','ab5aff3f-5b41-4faf-b9b1-4f1d84454000',B_PROOF,undefined]]);
 c(m,'profile','bob');assert.equal(m.snapshot().result,null);const b=m.run();
 assert.equal(b.answer,'Customers may request a refund within 30 days under the Bob Valley policy.');
 assert.deepEqual(b.sources.map(s=>[s.title,s.job,s.proof,s.quote]),[['bob-refund-policy.md','d36405e7-b784-4263-afbb-824544f000ef',B_PROOF,undefined]]);
 c(m,'profile','alice');c(m,'grant',{id:'alice',enabled:false});assert.equal(m.run().reason,'no_access');assert.deepEqual(m.run().sources,[]);
 c(m,'profile','bob');assert.deepEqual(m.run(),b);c(m,'profile','alice');assert.equal(m.run().reason,'no_access');
});
test('EA09 ET04 synthetic C never chooses a term or marks live',()=>{
 const m=createEnterprise();c(m,'corpus','C');const r=m.run();assert.equal(r.kind,'conflict');assert.match(r.answer,/Не могу подтвердить/);
 assert.deepEqual(r.sources.map(s=>s.quote),['Срок 30 дней.','Срок 14 дней.']);assert(r.sources.every(s=>!s.proof&&!s.job&&s.origin.includes('Синтетический')));
});
test('EA11 reset, immutable snapshots, invalid controls cannot change result',()=>{
 const m=createEnterprise();c(m,'corpus','B');m.run();const old=m.snapshot();
 for(const [k,v] of [['profile','constructor'],['grant',{id:'bob',enabled:false}],['corpus','other'],['mode','extractive']])assert.equal(m.change(k,v),false);
 assert.deepEqual(m.snapshot(),old);old.result.sources[0].title='mutated';assert.notEqual(m.snapshot().result.sources[0].title,'mutated');
 c(m,'grant',{id:'alice',enabled:false});m.reset();assert.deepEqual(m.snapshot(),createEnterprise().snapshot());
});
