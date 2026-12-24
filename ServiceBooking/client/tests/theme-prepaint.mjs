import { chromium } from "playwright";
import assert from "node:assert/strict";
const base=process.env.BOOKING_DEMO_URL||"http://127.0.0.1:5179";
const browser=await chromium.launch({headless:true,executablePath:process.env.BOOKING_CHROMIUM_EXECUTABLE||undefined,args:["--no-sandbox"]});
try{
 const ctx=await browser.newContext(),page=await ctx.newPage();
 await page.goto(base);
 await page.evaluate(()=>localStorage.setItem("booking-theme","lara-dark-blue"));
 const requests=[];
 page.on("request",r=>requests.push(r.url()));
 let reactReleased=false;
 await page.route("**/assets/index-*.js",async route=>{await new Promise(r=>setTimeout(r,1600));reactReleased=true;await route.continue()});
 await page.reload({waitUntil:"commit"});
 await page.waitForFunction(()=>document.documentElement.dataset.theme==="lara-dark-blue"&&document.querySelector("#booking-theme")?.getAttribute("href")==="/themes/lara-dark-blue.css");
 assert.equal(reactReleased,false,"dark theme must be selected before React loads");
 const background=await page.evaluate(()=>getComputedStyle(document.documentElement).backgroundColor);
 assert.equal(background,"rgb(17, 24, 39)");
 assert.ok(!requests.some(url=>url.includes("/themes/lara-light-teal.css")),"must not fetch light theme on dark reload");
 await page.getByRole("button",{name:"Выбрать тему"}).waitFor();
 assert.equal(await page.evaluate(()=>getComputedStyle(document.documentElement).getPropertyValue("--primary-color").trim()),"#60a5fa");
 console.log("PASS: dark theme and background before React, no light CSS request on refresh");
}finally{await browser.close()}
