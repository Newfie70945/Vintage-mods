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
    const full=await page.evaluate(async()=>{
      const original=window.fetch,ask=window.confirm,dialog=window.panelPrompt;
      window.panelPrompt=async()=>'SAVE';
      let reads=0,writes=0,finish;
      window.fetch=(url,opts)=> {
        if(url!=='/api/anticheat/full-config')return original(url,opts);
        if(opts.method!=='POST'){
          reads++;
          return Promise.resolve(Response.json({revision:'one',json:'{"limit":1}'}));
        }
        const body=JSON.parse(opts.body);
        writes++;
        if(body.revision!=='one')throw new Error('Missing revision');
        if(writes===1)return Promise.resolve(Response.json({message:'Configuration changed'},{status:409}));
        return new Promise(resolve=>finish=()=>resolve(Response.json({success:true,revision:'two',json:body.json})));
      };
      await loadAntiCheatFullConfig();
      fullEditor.value='{}';
      await saveAntiCheatFullConfig();
      const invalid=writes;
      fullEditor.value='{"limit":2}';
      await saveAntiCheatFullConfig();
      const conflict=[fullStatus.textContent,fullEditor.value,fullDirty()];
      window.confirm=()=>false;
      await loadAntiCheatFullConfig();
      const pending=saveAntiCheatFullConfig();
      await Promise.resolve();
      await saveAntiCheatFullConfig();
      fullEditor.value='{"limit":3}';
      finish();
      await pending;
      const result=[invalid,conflict,reads,writes,fullEditor.value,fullDirty(),fullRevision];
      window.confirm=()=>true;
      await loadAntiCheatFullConfig();
      window.fetch=original;
      window.confirm=ask;
      window.panelPrompt=dialog;
      return result;
    });
    assert.deepEqual(full,[0,['Configuration changed','{"limit":2}',true],1,2,'{"limit":3}',true,'two']);
    const client=await page.evaluate(async()=>{
      await loadAntiCheat(false);
      const original=window.fetch,ask=window.confirm;
      window.confirm=()=>true;
      const delay=$('acClientHelloGrace'),required=$('acRequireClient');
      function edit(value){
        delay.value=value;
        delay.dispatchEvent(new Event('input'));
      }
      required.click();
      edit('135');
      $('acHeartbeatTimeout').value='555';
      await loadAntiCheat(false);
      const refreshed=[required.checked,delay.value,$('acHeartbeatTimeout').value,
        !window.dispatchEvent(new Event('beforeunload',{cancelable:true}))];
      let writes=0,finish;
      window.fetch=(url,...args)=>{
        if(url!=='/api/anticheat/client-settings')return original(url,...args);
        writes++;
        if(writes===1)return Promise.resolve(new Response('{}'));
        return new Promise(resolve=>finish=()=>resolve(new Response('{"success":true}')));
      };
      edit('1');
      await saveAntiCheatClientSettings();
      const invalid=writes;
      edit('135');
      await saveAntiCheatClientSettings();
      const failed=[clientEdits.size,$('acClientDraft').textContent.includes('unconfirmed')];
      const saving=saveAntiCheatClientSettings();
      edit('160');
      await loadAntiCheat(false);
      const locked=$('acClientSettingsSave').disabled;
      await saveAntiCheatClientSettings();
      finish();
      await saving;
      const result=[refreshed,invalid,failed,locked,writes,delay.value,[...clientEdits.keys()]];
      const last=saveAntiCheatClientSettings();
      finish();
      await last;
      window.fetch=original;
      window.confirm=ask;
      return [...result,clientEdits.size];
    });
    assert.deepEqual(client,[[true,'135','180',true],0,[2,true],true,2,'160',['acClientHelloGrace'],0]);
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
    const recovery=await page.evaluate(async()=>{
      const old=window.fetch,ask=window.confirm;
      let requests=0;
      window.fetch=async(url,...args)=>{
        if(url==='/api/session')throw new TypeError('offline');
        if(url==='/api/anticheat/consequences'){requests++;return new Response('<html>proxy error</html>');}
        return old(url,...args);
      };
      window.confirm=()=>true;
      await checkSession();
      const first=saveAntiCheatConsequences();
      const disabled=$('acConsequenceSave').disabled;
      await Promise.all([first,saveAntiCheatConsequences()]);
      window.confirm=()=>false;
      await $('logoutBtn').onclick();
      window.fetch=old;
      window.confirm=ask;
      return [requests,disabled,$('acConsequenceSave').disabled,policyDraft,$('app').style.display];
    });
    assert.deepEqual(recovery,[1,true,false,true,'block']);
    page.once('dialog',dialog=>dialog.accept());
    await page.evaluate(async()=>{
      const old=window.fetch;
      let finish,finishRead;
      window.fetch=(url,...args)=>url==='/api/performance/bundle'?new Promise(resolve=>finish=resolve):old(url,...args);
      const pending=downloadPerformanceBundle();
      const previous=window.fetch;
      window.fetch=(url,...args)=>url==='/api/old-session'?new Promise(resolve=>finishRead=resolve):previous(url,...args);
      const read=apiCore('/api/old-session').then(()=>true,e=>e.name!=='AbortError');
      window.deliverRead=()=>{finishRead(new Response('{}'));return read;};
      await document.querySelector('#logoutBtn').onclick();
      window.fetch=old;
      window.deliver=async()=>{finish(new Response('',{status:401}));await pending;return document.querySelector('#app').style.display};
    });
    assert.match(await page.textContent('#loginError'),/Logout could not be confirmed/);
    await login();
    await page.waitForSelector('#app');
    assert.equal(await page.evaluate(()=>window.deliver()),'block','old diagnostic failure must leave the new login active');
    assert.equal(await page.evaluate(()=>window.dispatchEvent(new Event('beforeunload',{cancelable:true}))),true);
    assert.equal(await page.evaluate(()=>window.deliverRead()),false,'old successful read must be rejected');
    assert.equal(await page.evaluate(async()=>{
      const old=window.fetch,ask=window.confirm;
      window.confirm=()=>true;
      window.fetch=(url,...args)=>url==='/api/anticheat/consequences'
        ?Promise.resolve(new Response('{"success":true}')):old(url,...args);
      addAntiCheatPreset('forbidden-kick');
      await saveAntiCheatConsequences();
      window.fetch=old;
      window.confirm=ask;
      return policyDraft;
    }),false,'confirmed save should clear the draft');
    const race=await page.evaluate(async()=>{
      const old=window.fetch,ask=window.confirm;
      window.confirm=()=>true;
      let release,reads=0;
      const snapshot=action=>new Response(JSON.stringify({enabled:true,available:true,
        consequenceRules:[{triggerType:'FindingCode',triggerValue:'FORBIDDEN_MOD',action,enabled:true}]}));
      window.fetch=(url,...args)=>{
        if(url==='/api/anticheat')return ++reads===1?new Promise(resolve=>release=resolve):Promise.resolve(snapshot('Kick'));
        if(url==='/api/anticheat/consequences')return Promise.resolve(new Response('{"success":true}'));
        return old(url,...args);
      };
      const pending=loadAntiCheat(false);
      addAntiCheatPreset('forbidden-kick');
      const save=saveAntiCheatConsequences();
      await new Promise(resolve=>setTimeout(resolve,100));
      release(snapshot('Log'));
      await Promise.all([pending,save]);
      window.fetch=old;
      window.confirm=ask;
      return [reads,collectAntiCheatConsequences()[0].action];
    });
    assert.deepEqual(race,[2,'Kick'],'late pre-save snapshot must not overwrite confirmed rules');
    const edited=await page.evaluate(async()=>{
      const old=window.fetch,ask=window.confirm;
      window.confirm=()=>true;
      let finish;
      window.fetch=(url,...args)=>url==='/api/anticheat/consequences'
        ?new Promise(resolve=>finish=resolve):old(url,...args);
      const saving=saveAntiCheatConsequences();
      $('acConsequenceAdd').click();
      const draft=JSON.stringify(collectAntiCheatConsequences());
      finish(new Response('{"success":true}'));
      await saving;
      window.fetch=old;
      window.confirm=ask;
      return [policyDraft,draft===JSON.stringify(collectAntiCheatConsequences()),
        $('acConsequenceState').textContent.includes('Newer edits')];
    });
    assert.deepEqual(edited,[true,true,true],'edits made during a save must survive its refresh');
    const timeout=await page.evaluate(async()=>{
      const old=window.fetch,ask=window.confirm,promptBefore=window.prompt,timer=window.setTimeout;
      window.confirm=()=>true;
      window.prompt=()=>'APPLY';
      window.setTimeout=(fn,ms,...args)=>timer(fn,ms===30000?5:ms,...args);
      let attempts=0;
      window.fetch=(url,opts)=>url==='/api/anticheat/consequences'?new Promise((resolve,reject)=>{
        attempts++;
        opts.signal.addEventListener('abort',()=>reject(new DOMException('Timed out','AbortError')));
      }):old(url,opts);
      $('acConsequenceApplyCurrent').checked=true;
      await saveAntiCheatConsequences();
      window.fetch=old;
      window.confirm=ask;
      window.prompt=promptBefore;
      window.setTimeout=timer;
      return [attempts,policyDraft,$('acConsequenceApplyCurrent').checked,$('acConsequenceSave').disabled,
        $('acConsequenceState').textContent.includes('unconfirmed')];
    });
    assert.deepEqual(timeout,[1,true,false,false,true]);
    assert.deepEqual(errors,[]);
    console.log('PASS rejected cookie, login recovery, ID rules, save confirmation, logout and stale responses');
  } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
