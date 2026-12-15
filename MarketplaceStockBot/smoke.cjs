const assert=require('node:assert/strict');
const {chromium}=require(process.env.PLAYWRIGHT_MODULE||'playwright');
(async()=>{const b=await chromium.launch({headless:true,args:['--no-sandbox']});try{
const p=await b.newPage({viewport:{width:1200,height:900}});await p.goto(process.env.DEMO_URL||'http://127.0.0.1:18761/');
await p.locator('#rows tr').nth(8).waitFor();
assert.equal(await p.locator('#rows tr').count(),9);
await p.locator('#channel').selectOption('WB');assert.equal(await p.locator('#rows tr').count(),3);
await p.locator('#risk').check();assert.equal(await p.locator('#rows tr').count(),2);
assert.match(await p.locator('#rows').innerText(),/Нет данных/);
await p.locator('#failure').check();await p.waitForFunction(()=>document.querySelector('#error').textContent.includes('WB'));
assert.equal(await p.locator('#rows tr').count(),3);
assert.match(await p.locator('#preview').innerText(),/WB: данные недоступны/);
await p.locator('#failure').uncheck();await p.waitForFunction(()=>document.querySelector('#error').textContent==='');
assert.equal(await p.locator('#rows tr').count(),2);
await p.locator('#risk').uncheck();await p.locator('#channel').selectOption('');
assert.equal(await p.locator('#rows tr').count(),9);
await p.screenshot({path:'dashboard.png',fullPage:true});console.log('Browser acceptance PASS: 9 rows, filters, upstream failure, recovery, Telegram preview');
}finally{await b.close()}})().catch(e=>{console.error(e);process.exit(1)});
