const assert=require('node:assert/strict'),{chromium}=require('playwright');
const html=require('./embedded_page.cjs')();
(async()=>{
 const browser=await chromium.launch({executablePath:'/usr/bin/chromium',headless:true,args:['--no-sandbox']});
 try{
  const page=await browser.newPage({viewport:{width:1440,height:1000}}),errors=[],reads=[],writes=[];
  page.on('pageerror',e=>errors.push(e.message));page.on('dialog',d=>d.accept());
  const row={code:'default',name:'Survivor',description:'',privilegeLevel:0,colorHex:'#FFFFFF',nameColorHex:'',defaultGameMode:'Survival',homeLimit:4,landClaimAllowance:100,landClaimMaxAreas:3,claimMinX:5,claimMinY:5,claimMinZ:5,privileges:['chat'],policies:{warp:{allowed:false,cooldownSeconds:60}},autoGrant:false,assignedPlayers:1,isDefault:true};
  const policy={name:'Survivor',homeLimit:2,homeSource:'Global default',claimAreas:3,privileges:['chat'],deniedPrivileges:[],commands:[{command:'home',allowed:true,cooldownSeconds:30,source:'Command default'}]};
  const roles={available:true,policiesAvailable:true,colorsAvailable:true,useRoleNameColors:false,revision:'first',globalHomeLimit:2,knownPrivileges:['chat'],gameModes:['Survival'],defaultCooldowns:{},roles:[row]};
  await page.route('**/*',async route=>{
   const req=route.request(),url=new URL(req.url()),path=url.pathname;
   if(path==='/')return route.fulfill({status:200,contentType:'text/html',body:html});
   let data={};if(req.method()==='POST')writes.push({path,data:req.postDataJSON()});else reads.push(path+url.search);
   if(path==='/api/session')data={authenticated:false};
   if(path==='/api/operations/diagnostics'){await new Promise(r=>setTimeout(r,80));data={capturedAt:Date.now(),webPanel:{entries:4,capacity:128,keys:[{key:'live',ageMs:50}]},admin:{snapshotHeaders:96,loadedPayloads:1,sampledBytes:4096},antiCheat:{modDbEntries:3,modDbEstimatedBytes:512},logger:{pendingEvents:2},oreShield:{pendingVeinJobs:1,oldestVeinJobAgeMs:250},note:'Measured counters; not whole-heap attribution.'};}
   if(path==='/api/roles'){
    if(req.method()==='POST'){
     const body=req.postDataJSON();
     data={success:true,message:'Role saved.',snapshot:{...roles,revision:'second',roles:[row,{...body.role,assignedPlayers:0}]}};
    }else data=roles;
   }
   if(path==='/api/roles/players')data={total:1,players:[{playerUid:'alice',playerName:'Alice',roleCode:'default',online:false}]};
   if(path==='/api/roles/preview')data={success:true,affectedPlayers:1,effective:policy};
   if(path==='/api/roles/effective')data={available:true,playerName:'Alice',effective:policy};
   if(path==='/api/roles/batch'){const body=req.postDataJSON();data=body.preview?{success:true,players:[{playerName:'Alice',effective:policy}]}:{success:true,message:'Assigned 1 of 1 players.',applied:1};}
   if(path==='/api/admin/player')data={player:{playerUid:url.searchParams.get('player'),name:url.searchParams.get('player'),online:false},inventoryStatus:{available:false,readOnly:true,message:'Load on demand'}};
   if(path==='/api/admin/investigation'){const who=url.searchParams.get('player');await new Promise(r=>setTimeout(r,100));data={capturedAt:Date.now(),player:{playerUid:who,name:who},antiCheat:{status:who,riskScore:50,decision:{speedExplanation:'Waiting for confirmed observations.',confirmedSpeedReports:1},findings:[]},role:{effective:policy},riskHistory:[{code:'SPEED',riskBefore:0,riskAfter:50}],inventorySnapshots:[],detailNote:'Loaded on demand'};}
   if(path==='/api/admin/block-history')data={history:[{timestampUtc:'2026-10-13T20:00:00Z',action:'BlockBreak',blockCode:'game:stone',x:1,y:2,z:3,dimension:'0'}]};
   return route.fulfill({status:200,contentType:'application/json',body:JSON.stringify(data)});
  });
  await page.goto('http://polish-panel.invalid/');await page.evaluate(()=>showApp({username:'Fixture',role:'Owner',owner:true,safeDiagnosticsMode:true}));
  await page.evaluate(()=>{setSection('memory',false);for(let i=0;i<30;i++)loadRetentionCounters();});
  await page.waitForFunction(()=>retentionData&&!retentionBusy);assert.equal(reads.filter(p=>p==='/api/operations/diagnostics').length,1);
  assert.match(await page.textContent('#retentionCounters'),/96/);assert.match(await page.textContent('#retentionKeys'),/live/);
  await page.evaluate(()=>setSection('roles'));await page.waitForFunction(()=>rolesData&&!roleBusy);
  await page.click('#rolePreview');await page.waitForFunction(()=>!document.querySelector('#rolePreviewResult').hidden);assert.match(await page.textContent('#rolePreviewResult'),/Nothing has been saved/);
  assert.equal(writes.filter(x=>x.path==='/api/roles').length,0,'Preview never saves a definition');
  await page.click('#rolePlayerFind');await page.waitForFunction(()=>rolePlayersData.length===1&&!rolePlayersLoading);
  await page.check('[data-role-batch-uid="alice"]');await page.click('#roleBatchPreview');await page.waitForFunction(()=>roleBatchDraft);
  await page.click('#roleBatchApply');await page.waitForFunction(()=>!roleBusy&&!rolePlayersLoading);
  assert.deepEqual(writes.filter(x=>x.path==='/api/roles/batch').map(x=>x.data.preview),[true,false]);
  await page.evaluate(()=>setSection('admin',false));await page.evaluate(()=>selectAdminPlayer('Alice'));
  assert(reads.some(p=>p.includes('/api/admin/player?details=summary')));
  assert(!reads.some(p=>p.startsWith('/api/admin/inventory')||p.startsWith('/api/admin/block-history')),'Selecting a player does not fetch item contents or block history');
  await page.evaluate(()=>{loadPlayerInvestigation();selectAdminPlayer('Bob');});await page.waitForFunction(()=>document.querySelector('#adminPlayerTitle').textContent.includes('Bob'));
  await page.waitForTimeout(180);assert.equal(await page.textContent('#investigationBody'),'','Late Alice summary cannot repopulate Bob');
  await page.click('[data-ui-tab="player:investigation"]');await page.click('#investigationLoad');await page.waitForFunction(()=>investigationData?.player?.name==='Bob');assert.match(await page.textContent('#investigationBody'),/Recorded risk changes/);
  await page.click('#investigationBlocks');await page.waitForFunction(()=>document.querySelector('#investigationBlockRows').textContent.includes('game:stone'));
  for(const width of [390,320]){await page.setViewportSize({width,height:1000});assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth>innerWidth+1),false,'Investigation fits mobile');}
  await page.setViewportSize({width:1440,height:1000});
  await page.evaluate(()=>setSection('roles',false));
  await page.press('#roleTemplatePrivileges','Space');
  await page.press('#roleTemplateTravel','Space');
  await page.click('#roleCopyTemplate');
  assert.equal(await page.inputValue('#roleCode'),'');
  assert.equal(await page.inputValue('#roleHomeLimit'),'');
  assert.equal(await page.inputValue('#rolePolicy_warp'),'inherit');
  assert.equal(await page.locator('[data-role-privilege][value="chat"]').isChecked(),false);
  await page.click('#roleDiscard');
  await page.press('#roleTemplatePrivileges','Space');
  await page.press('#roleTemplateTravel','Space');
  await page.click('#roleCopyTemplate');
  assert.equal(await page.inputValue('#roleName'),'Survivor Copy');
  assert.equal(await page.inputValue('#roleHomeLimit'),'4');
  assert.equal(await page.inputValue('#rolePolicy_warp'),'deny');
  assert.equal(await page.inputValue('#roleCooldown_warp'),'60');
  assert.equal(await page.locator('[data-role-privilege][value="chat"]').isChecked(),true);
  assert.equal(writes.filter(x=>x.path==='/api/roles').length,0,'Copy starts a local draft');
  await page.fill('#roleCode','traveler');
  await page.fill('#roleName','Traveler');
  await page.selectOption('#rolePolicy_warp','allow');
  await page.click('#roleSave');
  await page.waitForFunction(()=>roleSelected==='traveler'&&!roleBusy);
  const [savedRole]=writes.filter(x=>x.path==='/api/roles').map(x=>x.data);
  assert.equal(savedRole.action,'create');
  assert.equal(savedRole.role.code,'traveler');
  assert.equal(savedRole.role.homeLimit,4);
  assert.deepEqual(savedRole.role.privileges,['chat']);
  assert.deepEqual(savedRole.role.policies.warp,{allowed:true,cooldownSeconds:60});
  await page.click('[data-role-select="default"]');
  assert.equal(await page.inputValue('#rolePolicy_warp'),'deny','Saving the copy leaves the source untouched');
  await page.evaluate(()=>{currentSessionRole='ReadOnly';setSection('roles',false);renderRolePlayers();roleSync();});
  assert.equal(await page.locator('#roleCopyTemplate').isDisabled(),true);
  assert.equal(await page.locator('#roleBatchPreview').isDisabled(),true);assert.equal(await page.locator('[data-role-batch-uid="alice"]').isDisabled(),true);
  assert.deepEqual(errors,[]);console.log('PASS: bounded diagnostic capture, draft/bulk previews, on-demand investigations, stale-player response rejection, mobile layouts and read-only controls.');
 }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
