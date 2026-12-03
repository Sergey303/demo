const test=require('node:test');
const assert=require('node:assert/strict');
const {rpSubmission,rpCount,linkSubmission,linkCard}=require('./browser_search.cjs');
test('registry completion is tied to the submitted query and count',()=>{
  const name='Яндекс';
  const payload={type:'trademarks',query:name,total:808,query_params:JSON.stringify({
    datasets:['trademarks','known_trademarks','international_trademarks'],searchKind:'text',
    restore:{query:name,filters:{search_kind_id:'fuzzy'}}
  })};
  const p=rpSubmission(JSON.stringify(payload),name);
  assert.equal(p.total,808);
  assert.equal(rpSubmission(JSON.stringify(payload),'other'),null);
  assert.throws(()=>rpCount('Всего записей: 0',p));
  assert.throws(()=>rpCount('Всего записей: 800',p));
  assert.equal(rpCount('Всего записей: 808',p),808);
  assert.equal(rpCount('Всего записей: 0',{total:0}),0);
});
test('LinkMark request and card cannot borrow data from an adjacent result',()=>{
  assert.equal(linkSubmission('search=%D0%A2%D0%B5%D1%81%D1%82&search=','Тест'),true);
  assert.equal(linkSubmission('search=other','Тест'),false);
  assert.equal(linkSubmission('search=other&search=Test','Test'),false);
  assert.equal(linkCard({'Свидетельство:':'123'},'действует'),null);
  assert.deepEqual(linkCard({'Свидетельство:':'123','МКТУ:':'9, 42'},'other'),{registration:'123',classes:'9, 42',status:'unknown'});
});
