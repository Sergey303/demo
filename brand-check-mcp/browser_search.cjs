/* Anonymous public UI, not a private API or a CAPTCHA bypass. One browser per invocation. */
'use strict';
const {chromium} = require('playwright');
const URL = 'https://searchplatform.rospatent.gov.ru/trademarks';
const LINKMARK = 'https://linkmark.ru/';
const datasets = ['ТЗ РФ','Общеизвестные ТЗ РФ','Международные ТЗ'];
async function search(browser, name) {
  const page = await browser.newPage();
  page.setDefaultTimeout(5000);
  try {
    await page.goto(URL, {waitUntil:'domcontentloaded', timeout:15000});
    const input = page.getByPlaceholder('Введите текст для поиска', {exact:true});
    await input.waitFor({timeout:10000});
    for (const label of datasets) {
      const selected = await page.getByText(label,{exact:true}).first().evaluate(e =>
        !!e.closest('label')?.querySelector('.checkbox_custom_active'));
      if (!selected) throw Error('Unexpected registry dataset selection');
    }
    const match = await page.locator('input[name="match-options"]').evaluateAll(es => es.map(e => e.checked));
    if (match.length !== 2 || match[0] || !match[1]) throw Error('Unexpected registry search mode');
    await input.fill(name);
    await page.getByRole('button',{name:'Поиск',exact:true}).click({timeout:5000});
    const count = page.getByText(/Всего записей:/);
    await count.waitFor({timeout:15000});
    const number = (await count.innerText()).trim().match(/^Всего записей:\s*([0-9\s]+)$/);
    if (!number) throw Error('Unexpected result count');
    const total = Number(number[1].replace(/\s/g,''));
    if (!Number.isSafeInteger(total) || total < 0) throw Error('Unexpected total');
    let rows = [];
    if (total > 0) {
      await page.locator('tr:has(td)').first().waitFor({timeout:5000});
      rows = await page.locator('tr:has(td)').evaluateAll(trs => trs.slice(0,10).map(tr => {
        const c = Array.from(tr.querySelectorAll('td'), x => x.innerText.trim().slice(0,300));
        return {application:c[1],registration:c[2],kind:c[3],filed:c[4],registered:c[5],holder:c[6]};
      }));
      if (rows.length === 0 || rows.some(r => !r.application || !r.kind)) throw Error('Unexpected result rows');
    }
    return {name,total,rows,datasets,mode:'fuzzy spelling'};
  } catch (e) {
    return {name,error:'Public registry UI did not return a verified result'};
  } finally {
    await page.close();
  }
}
async function linkmark(browser, name) {
  const page = await browser.newPage();
  page.setDefaultTimeout(5000);
  try {
    await page.goto(LINKMARK,{waitUntil:'domcontentloaded',timeout:15000});
    await page.locator('#search-form input[name=search]').first().fill(name);
    await page.locator('#search-bottom').click({timeout:5000});
    await page.getByText('Мы нашли:',{exact:true}).waitFor({timeout:15000});
    const body = await page.locator('body').innerText();
    const match = body.match(/Мы нашли:\s*([0-9\s]+?)\s*товарных\s*знаков/i);
    if (!match) throw Error('Missing result count');
    const total = Number(match[1].replace(/\s/g,''));
    if (!Number.isSafeInteger(total) || total < 0) throw Error('Bad count');
    const lines = body.split(/\n/).map(x=>x.trim()).filter(Boolean);
    const rows = [];
    for(let i=0;i<lines.length && rows.length<5;i++) {
      if (!/^Свидетельство:\s*\d+/.test(lines[i])) continue;
      const block=lines.slice(i,i+12);
      const registration=lines[i].match(/\d+/)[0];
      const classes=block.find(x=>x.startsWith('МКТУ:'));
      const status=block.find(x=>/^(действует|не действует|не продлен)$/i.test(x));
      if (classes) rows.push({registration,classes:classes.slice(5).trim(),status:status||'unknown'});
    }
    if(total>0 && rows.length===0) throw Error('No usable records');
    return {name,total,rows};
  } catch(e) { return {name,error:'Public free LinkMark result unavailable'}; }
  finally { await page.close(); }
}

async function main() {
  // Arguments are names only; no URL, code, path or browser options accepted.
  const names=JSON.parse(process.argv[2]);
  const provider=process.argv[3];
  if (!["rospatent","linkmark"].includes(provider)) throw Error("Invalid provider");
  if (provider==="linkmark" && names.length!==1) throw Error("One free query only");
  if (!Array.isArray(names) || names.length<1 || names.length>3 || names.some(n=>typeof n!=='string'||n.length>80)) throw Error('Invalid input');
  const browser=await chromium.launch({headless:true});
  try {
    const output=[];
    for(const name of names) output.push(await (provider==="linkmark" ? linkmark(browser,name) : search(browser,name)));
    process.stdout.write(JSON.stringify(output));
  } finally { await browser.close(); }
}
main().catch(()=>{process.exitCode=1;});
