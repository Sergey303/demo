const { chromium }=require('playwright');
(async()=>{
const browser=await chromium.launch({headless:true});
try{
const page=await browser.newPage({viewport:{width:1440,height:1000},locale:'ru-RU'});
const errors=[]; page.on('pageerror',e=>errors.push(String(e)));
await page.goto('http://127.0.0.1:5190');
await page.locator('article').filter({hasText:'Прибыль'}).getByText(/1.610/).waitFor();
await page.getByRole('button',{name:/2026-12-05/}).click();
await page.getByText(/Партия #1/).waitFor();
await page.screenshot({path:'dashboard.png',fullPage:true});
await page.locator('select').first().selectOption('sale');
await page.locator('input[name=unit]').fill('2000');
await page.getByRole('button',{name:'Сохранить и пересчитать'}).click();
await page.locator('article').filter({hasText:'Прибыль'}).getByText(/2.610/).waitFor();
await page.locator('input[type=date]').first().fill('2026-12-06');
await page.locator('input[type=date]').nth(1).fill('2026-12-06');
await page.getByRole('button',{name:'Применить'}).click();
await page.locator('article').filter({hasText:'Прибыль'}).getByText(/200/).waitFor();
await page.locator('select').first().selectOption('receipt');
await page.locator('input[name=qty]').fill('90001');
await page.locator('input[name=unit]').fill('999999999.99');
await page.locator('input[type=date]').first().fill('2026-12-01');
await page.locator('input[type=date]').nth(1).fill('2026-12-31');
await page.getByRole('button',{name:'Применить'}).click();
await page.getByRole('button',{name:'Сохранить и пересчитать'}).click();
await page.getByText(/90\s000\s999\s999\s099,99\s₽/).first().waitFor();
await page.locator('input[type=date]').first().fill('2026-12-31');
await page.locator('input[type=date]').nth(1).fill('2026-12-01');
await page.getByRole('button',{name:'Применить'}).click();
await page.getByRole('alert').waitFor();
await page.getByRole('status').getByText(/2026-12-01 — 2026-12-31/).waitFor();
await page.setViewportSize({width:390,height:844});
if(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth))throw Error('Mobile page overflow');
if(errors.length) throw Error(errors.join('; '));
console.log('PASS Chromium: dashboard, FIFO detail, add sale, period filter; no JS errors');
}finally{await browser.close()}
})().catch(e=>{console.error(e);process.exit(1)});
