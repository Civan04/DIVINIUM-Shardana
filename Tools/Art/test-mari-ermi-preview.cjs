const fs=require('node:fs'),path=require('node:path');
const {chromium}=require('playwright');
const preview=process.argv[2],evidence=process.argv[3];
if(!preview||!evidence)throw Error('Pass the rendered preview and evidence directory.');
(async()=>{
  const browser=await chromium.launch({headless:true,executablePath:process.env.CHROME_PATH||'/usr/bin/google-chrome'});
  const report=[];
  try {
    for(const colorScheme of ['light','dark']) for(const width of [320,736,1024]) {
      const page=await browser.newPage({viewport:{width,height:1200},colorScheme});
      const errors=[];page.on('pageerror',e=>errors.push(e.message));
      await page.goto('file://'+path.resolve(preview));
      const frame=page.frameLocator('iframe');
      await frame.locator('#me-place option').last().waitFor({state:'attached'});
      const check=await frame.locator('#mari-ermi-village-r12').evaluate(root=>{
        const r=root.getBoundingClientRect(),svg=root.querySelector('svg'),plot=svg.getBoundingClientRect();
        const text=Array.from(svg.querySelectorAll('text')).map(t=>({text:t.textContent,r:t.getBoundingClientRect()}));
        const overlaps=[];
        for(let i=0;i<text.length;i++)for(let j=i+1;j<text.length;j++){
          const a=text[i].r,b=text[j].r;
          if(a.left<b.right&&a.right>b.left&&a.top<b.bottom&&a.bottom>b.top)overlaps.push([text[i].text,text[j].text]);
        }
        const clipped=text.filter(t=>t.r.left<plot.left-1||t.r.right>plot.right+1||t.r.top<plot.top-1||t.r.bottom>plot.bottom+1).map(t=>t.text);
        return {width:r.width,overflow:document.documentElement.scrollWidth>document.documentElement.clientWidth+1,marks:svg.querySelectorAll('[data-id]').length,overlaps,clipped,height:Math.ceil(document.documentElement.scrollHeight)};
      });
      if(check.overflow||check.marks!==41||check.overlaps.length||check.clipped.length)throw Error(JSON.stringify({colorScheme,width,check}));
      await frame.locator('#me-place').selectOption('CC');
      if(!(await frame.locator('.me-detail').innerText()).includes('Casa comune'))throw Error('Selection did not update the plan detail.');
      await frame.locator('svg [data-id="H1"]').click();
      if((await frame.locator('#me-place').inputValue())!=='H1')throw Error('Map picking did not update selection.');
      await frame.locator('#mari-ermi-village-r12').evaluate(()=>window.dispatchEvent(new CustomEvent('openai:set_globals',{detail:{globals:{widgetState:{schema:'mari-ermi-village-r12',selected:'L1'}}}})));
      if((await frame.locator('#me-place').inputValue())!=='L1')throw Error('Saved plan state was not restored.');
      await frame.locator('#me-place').selectOption('P');
      await page.locator('iframe').evaluate((iframe,height)=>iframe.style.height=height+'px',check.height+8);
      await page.screenshot({path:path.join(evidence,'Pianta_'+colorScheme+'_'+width+'.png'),fullPage:true});
      if(errors.length)throw Error(errors.join('\n'));
      report.push({colorScheme,width,marks:check.marks,noOverflow:true,noLabelOverlap:true,selection:true,restore:true});
      await page.close();
    }
    fs.writeFileSync(path.join(evidence,'PlanBrowser.json'),JSON.stringify({passed:report.length,total:6,tests:report},null,2)+'\n');
    console.log(JSON.stringify({passed:report.length,total:6,tests:report},null,2));
  } finally {await browser.close();}
})().catch(error=>{console.error(error);process.exitCode=1;});
