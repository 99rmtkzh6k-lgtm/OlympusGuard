const {chromium}=require("playwright"),assert=require("node:assert/strict"),path=require("node:path"),{pathToFileURL}=require("node:url");
(async()=>{const browser=await chromium.launch({headless:true});
try{
 const page=await browser.newPage({viewport:{width:1440,height:900}});
 const errors=[];page.on("pageerror",e=>errors.push(e.message));
 // Do not depend on external sites or send user data during test. Frame count and source only.
 await page.route("https://**/*",r=>r.fulfill({status:200,contentType:"text/html",body:"<!doctype html><p>Offline iframe fixture</p>"}));
 await page.goto(pathToFileURL(path.resolve(__dirname,"../nova-sala/index.html")).href);
 assert.equal(await page.locator("#resultCount").textContent(),"1–12 de 100 jogos");
 assert.equal(await page.locator("iframe").count(),0);
 await page.locator(".screen-play").click();assert.equal(await page.locator("iframe").count(),1);
 await page.locator("#nextGame").click();assert.equal(await page.locator("iframe").count(),0);
 await page.locator("#eraRail button").nth(5).click();assert.equal(await page.locator("#roomConsole").textContent(),"Nintendo 64");
 await page.locator("#robotHost").click();assert.match(await page.locator("#historyText").textContent(),/1996/);
 await page.locator("#historyClose").click();
 await page.locator("#nightMode").click();assert(await page.locator("#frontRoom").evaluate(e=>e.classList.contains("night")));
 await page.locator("#dayMode").click();await page.screenshot({path:"classics-desktop.png",fullPage:true});
 await page.setViewportSize({width:390,height:844});await page.screenshot({path:"classics-mobile.png",fullPage:true});
 assert.equal(await page.locator("body").evaluate(e=>e.scrollWidth<=innerWidth),true);
 assert.deepEqual(errors,[]);
 console.log("PASS: browser interaction, iframe fixture, desktop and mobile screenshots, assets and runtime JavaScript.");
}finally{await browser.close()}})().catch(e=>{console.error(e);process.exitCode=1});
