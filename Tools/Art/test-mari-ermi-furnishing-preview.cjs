const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {chromium}=require('playwright');
const preview=process.argv[2],evidence=process.argv[3];
if(!preview||!evidence)throw Error('Pass the rendered preview and evidence directory.');

(async()=>{
  const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'/usr/bin/google-chrome'});
  const tests=[];
  try{
    for(const colorScheme of ['light','dark'])for(const width of [320,736,1024]){
      const page=await browser.newPage({viewport:{width,height:1400},colorScheme});
      const errors=[];page.on('pageerror',e=>errors.push(e.message));
      await page.goto('file://'+path.resolve(preview));
      const frame=page.frameLocator('iframe'),root=frame.locator('#mari-ermi-furnishing-r18');
      await frame.locator('#mf-item option').last().waitFor({state:'attached'});
      for(const category of ['all','palisade','lamp','shrub']){
        await frame.locator('#mf-category').selectOption(category);
        await page.waitForTimeout(100);
        const check=await root.evaluate(root=>{
          const svg=root.querySelector('svg'),bounds=svg.getBoundingClientRect();
          const texts=[...svg.querySelectorAll('text')].map(t=>({text:t.textContent,r:t.getBoundingClientRect()}));
          const overlaps=[];
          for(let i=0;i<texts.length;i++)for(let j=i+1;j<texts.length;j++){
            const a=texts[i].r,b=texts[j].r;
            if(a.left<b.right&&a.right>b.left&&a.top<b.bottom&&a.bottom>b.top)overlaps.push([texts[i].text,texts[j].text]);
          }
          const clipped=texts.filter(t=>t.r.left<bounds.left-1||t.r.right>bounds.right+1||t.r.top<bounds.top-1||t.r.bottom>bounds.bottom+1).map(t=>t.text);
          const controls=[...root.querySelectorAll('select')].map(e=>e.getBoundingClientRect());
          return{marks:svg.querySelectorAll('[data-id]').length,overlaps,clipped,
            overflow:document.documentElement.scrollWidth>document.documentElement.clientWidth+1,
            controlsFit:controls.every(r=>r.left>=0&&r.right<=document.documentElement.clientWidth+1)};
        });
        const expected={all:30,palisade:8,lamp:10,shrub:12}[category];
        if(check.marks!==expected||check.overlaps.length||check.clipped.length||check.overflow||!check.controlsFit)throw Error(JSON.stringify({colorScheme,width,category,check}));
        tests.push({colorScheme,width,category,...check});
      }
      await frame.locator('#mf-category').selectOption('lamp');
      await frame.locator('#mf-item').selectOption('L07');
      if(!(await frame.locator('.mf-detail').innerText()).includes('Lanterna mancante'))throw Error('Missing-lantern detail not shown.');
      await frame.locator('#mf-item').selectOption('L09');
      if(!(await frame.locator('.mf-detail').innerText()).includes('Palo spezzato'))throw Error('Fallen-lamp detail not shown.');
      await frame.locator('#mf-category').selectOption('shrub');
      await frame.locator('#mf-item').selectOption('B01');
      if(!(await frame.locator('.mf-detail').innerText()).includes('8 cespugli'))throw Error('Shrub count not shown.');
      await frame.locator('#mf-category').selectOption('palisade');
      await frame.locator('svg [data-id="T1"] path').first().click();
      if((await frame.locator('#mf-item').inputValue())!=='T1')throw Error('Map picking did not update selection.');
      await root.evaluate(()=>window.dispatchEvent(new CustomEvent('openai:set_globals',{detail:{globals:{widgetState:{modelContent:{schema:'mari-ermi-furnishing-r18',category:'shrub',selected:'B03'}}}}})));
      if((await frame.locator('#mf-category').inputValue())!=='shrub'||(await frame.locator('#mf-item').inputValue())!=='B03')throw Error('Saved category and selection not restored.');
      await frame.locator('#mf-category').selectOption('all');
      await frame.locator('summary').click();
      const height=await root.evaluate(root=>Math.ceil(document.documentElement.scrollHeight));
      await page.locator('iframe').evaluate((iframe,height)=>iframe.style.height=height+'px',height+8);
      await page.screenshot({path:path.join(evidence,'Allestimento_'+colorScheme+'_'+width+'.png'),fullPage:true});
      if(errors.length)throw Error(errors.join('\n'));
      await page.close();
    }
    const report={passed:tests.length,total:24,selectionAndRestore:true,tests};
    fs.writeFileSync(path.join(evidence,'PlanBrowser.json'),JSON.stringify(report,null,2)+'\n');
    console.log(JSON.stringify({passed:tests.length,total:24,selectionAndRestore:true}));
    const project=path.resolve(__dirname,'../..'),before=JSON.parse(fs.readFileSync(path.join(evidence,'Before.json')));
    const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
    const changed=[],removed=[],added=[];
    for(const[p,digest]of Object.entries(before)){
      const file=path.join(project,p);
      if(!fs.existsSync(file))removed.push(p);else if(hash(file)!==digest)changed.push(p);
    }
    function inventory(folder){
      if(!fs.existsSync(path.join(project,folder)))return;
      for(const entry of fs.readdirSync(path.join(project,folder),{withFileTypes:true})){
        const relative=folder+'/'+entry.name;
        if(entry.isDirectory()){if(entry.name!=='__pycache__')inventory(relative);}
        else if(entry.isFile()&&!Object.hasOwn(before,relative))added.push(relative);
      }
    }
    for(const folder of ['Assets','Packages','ProjectSettings','Tools/Art','Docs/Design/Territorio_1a1'])inventory(folder);
    const allowedChanges=new Set(['Assets/Art/Environment/Chapter01/MariErmi/VillageBoundaryProps.json','Tools/Art/create-mari-ermi-village-props.cjs',
      'Docs/Design/Territorio_1a1/README.md','Docs/Design/Territorio_1a1/Mari_Ermi_Palizzata_Lampione_01.md']);
    const allowedNew=new Set(['Tools/Art/prepare-mari-ermi-furnishing-plan.py','Tools/Art/test-mari-ermi-furnishing-preview.cjs',
      'Docs/Design/Territorio_1a1/Mari_Ermi_Allestimento_18.json','Docs/Design/Territorio_1a1/Mari_Ermi_Allestimento_18.md']);
    const proposal=JSON.parse(fs.readFileSync(path.join(project,'Docs/Design/Territorio_1a1/Mari_Ermi_Allestimento_18.json')));
    const checks={noRemovedFiles:removed.length===0,onlyExpectedChanges:changed.every(p=>allowedChanges.has(p)),onlyExpectedAdditions:added.every(p=>allowedNew.has(p)),
      sourceHashesMatch:proposal.sources.every(s=>hash(path.join(project,s.path))===s.sha256),proposalNotBuilt:!proposal.approved&&!proposal.damageModelsCreated,
      scenesUnchanged:!changed.some(p=>p.startsWith('Assets/Scenes/')),nativeModelsUnchanged:!changed.some(p=>/\/(Sources|Exports)\//.test(p)),
      noCampaignChange:!changed.some(p=>p.startsWith('Assets/GameData/'))};
    const integrity={passed:Object.values(checks).filter(Boolean).length,total:Object.keys(checks).length,checks,baselineFiles:Object.keys(before).length,changed,added,removed};
    fs.writeFileSync(path.join(evidence,'IntegrationIntegrity.json'),JSON.stringify(integrity,null,2)+'\n');
    console.log(JSON.stringify(integrity,null,2));
    if(!Object.values(checks).every(Boolean))throw Error('Protected files differ from the before snapshot.');
  }finally{await browser.close();}
})().catch(error=>{console.error(error);process.exitCode=1;});
