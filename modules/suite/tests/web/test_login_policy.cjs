const assert=require('node:assert/strict');
const {chromium}=require('playwright');
const html=process.env.PANEL_HTML ? require('node:fs').readFileSync(process.env.PANEL_HTML,'utf8') : require('./embedded_page.cjs')();
(async()=>{
  const browser=await chromium.launch({executablePath:'/usr/bin/chromium',args:['--no-sandbox']});
  try {
    const page=await browser.newPage(), errors=[];
    page.setDefaultTimeout(8000);
    page.on('pageerror',e=>errors.push(e.message));
    let loggedIn=false, cookies=false;
    await page.route('**/*',route=>{
      const path=new URL(route.request().url()).pathname;
      if(path==='/')return route.fulfill({contentType:'text/html',body:html});
      if(path==='/api/anticheat')return route.fulfill({json:{enabled:true,available:true,forbiddenModIds:['gimap'],forbiddenFingerprints:[{modId:'gimap',packageSha256:'a'.repeat(64),contentSha256:'b'.repeat(64)}],consequenceRules:[{triggerType:'FindingCode',triggerValue:'FORBIDDEN_MOD',action:'Log',enabled:true}]}});
      if(path==='/api/login'){loggedIn=true;return route.fulfill({json:{success:true,csrfToken:'test'}});}
      return route.fulfill({json:path==='/api/session'?{authenticated:loggedIn&&cookies,username:'owner',role:'Owner',csrfToken:'test'}:{}});
    });
    await page.goto('http://localhost/');
    async function login(){
      await page.fill('#loginUser','owner');
      await page.fill('#loginPass','test');
      await page.click('#loginForm button[type=submit]');
    }
    await login();
    await page.waitForFunction(()=>document.querySelector('#loginError').textContent.includes('session cookie'));
    assert.equal(await page.isVisible('#app'),false);
    cookies=true;
    await login();
    await page.waitForSelector('#app');
    const rules=await page.evaluate(()=>{
      applySimpleAntiCheatEnforcement();
      const setup=collectAntiCheatConsequences();
      addAntiCheatPreset('forbidden-kick');
      return [setup,collectAntiCheatConsequences().at(-1)];
    });
    assert.equal(rules[0].find(x=>x.triggerValue==='FORBIDDEN_MOD').action,'Log');
    assert.equal(rules[1].triggerValue,'FORBIDDEN_MOD');
    assert.equal(rules[1].action,'Kick');
    const policy=await page.evaluate(async()=>{
      await loadAntiCheat(false);
      const label=document.querySelector('#acBlacklistRows').innerText;
      const buttons=[...document.querySelectorAll('#acBlacklistRows [data-copy-sha]')];
      const copied=[];
      Object.defineProperty(navigator,'clipboard',{value:{writeText:async value=>copied.push(value)},configurable:true});
      for(const button of buttons)button.click();
      return {label,copied,draft:collectAntiCheatConsequences().at(-1)?.action};
    });
    assert.match(policy.label,/Saved ID rule: Log/);
    assert.deepEqual(policy.copied,['a'.repeat(64),'b'.repeat(64)]);
    assert.equal(policy.draft,'Kick');
    assert.equal(await page.evaluate(()=>!window.dispatchEvent(new Event('beforeunload',{cancelable:true}))),true);
    await page.evaluate(async()=>{
      const old=window.fetch;
      let finish;
      window.fetch=(url,...args)=>url==='/api/performance/bundle'?new Promise(resolve=>finish=resolve):old(url,...args);
      const pending=downloadPerformanceBundle();
      await document.querySelector('#logoutBtn').onclick();
      window.fetch=old;
      window.deliver=async()=>{finish(new Response('',{status:401}));await pending;return document.querySelector('#app').style.display};
    });
    await login();
    await page.waitForSelector('#app');
    assert.equal(await page.evaluate(()=>window.deliver()),'block','old diagnostic failure must leave the new login active');
    assert.equal(await page.evaluate(()=>window.dispatchEvent(new Event('beforeunload',{cancelable:true}))),true);
    assert.deepEqual(errors,[]);
    console.log('PASS rejected cookie, login recovery, ID log and kick policies');
  } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
