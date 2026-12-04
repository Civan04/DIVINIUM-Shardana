const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),iso='/home/ivan-pc/.local/share/divinium-verification/final-veins-20261126/project';
const evidence=process.argv[2];if(!evidence)throw Error('Pass the durable evidence directory.');
const art='Assets/Art/Environment/Chapter01/MariErmi',world='Assets/Art/Environment/TerritoryStudy';
const doc='Docs/Design/Territorio_1a1',planPath=doc+'/Mari_Ermi_Allestimento_18.json';
const digest=f=>crypto.createHash('sha256').update(fs.readFileSync(f)).digest('hex');
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p))),write=(p,data)=>fs.writeFileSync(path.join(root,p),JSON.stringify(data,null,2)+'\n');
if(process.argv.includes('--prepare')){
  const plan=read(planPath);plan.approved=true;plan.damageModelsCreated=true;plan.status='approved_for_implementation';write(planPath,plan);
  const models={P0:'MariErmiPalisadeIntact',P1:'MariErmiPalisadeBroken',P2:'MariErmiPalisadeFallen',L0:'MariErmiOilLanternPostIntact',L1:'MariErmiOilLanternPostMissing',L2:'MariErmiOilLanternPostFallen'};
  const objects=[];
  for(const t of plan.palisades)t.modules.forEach((p,i)=>{if(p.variant!=='PX')objects.push({id:t.id+'-'+String(i+1).padStart(2,'0'),group:t.id,model:models[p.variant],variant:p.variant,x:p.x,z:p.z,yaw:p.yaw,collision:true});});
  for(const p of plan.lamps)objects.push({id:p.id,group:'Lampioni',model:models[p.variant],variant:p.variant,x:p.x,z:p.z,yaw:p.variant==='L2'?(p.fall[0]<0?180:0):p.yaw,collision:true});
  for(const t of plan.shrubGroups)t.plants.forEach((p,i)=>objects.push({id:t.id+'-'+String(i+1).padStart(2,'0'),group:t.id,model:'MariErmiFoliageShrub',variant:'shrub',x:p.x,z:p.z,yaw:p.yaw,collision:false}));
  if(objects.length!==188||new Set(objects.map(o=>o.id)).size!==188)throw Error('Invalid approved instance count.');
  write(world+'/VillageFurnishing.json',{schema:'mari-ermi-village-furnishing-r18',approved:true,studyOnly:true,sourcePlanSha256:digest(path.join(root,planPath)),objects});
  console.log('Prepared 114 fence modules, 10 unlit lamps, 64 shrubs.');
}
function complete(){
  const play=JSON.parse(fs.readFileSync(path.join(evidence,'FurnishingPlayMode.json')));
  if(play.instances!==188||play.rendered.length!==5||!play.lampsUnlit||!play.followerWithoutFootsteps)throw Error('Missing completed Unity review.');
  for(const name of ['VillageBoundaryProps.json','VillageBoundaryDamage.json','FoliageShrubPrototype.json']){
    const file=art+'/'+name,data=read(file);data.placedInVillage=true;
    if(name!=='FoliageShrubPrototype.json')data.brokenVariantsCreated=true;
    write(file,data);
  }
  const plan=read(planPath);plan.status='implemented_in_study';
  for(const source of plan.sources)source.sha256=digest(path.join(root,source.path));
  write(planPath,plan);
  const runtime=read(world+'/VillageFurnishing.json');runtime.sourcePlanSha256=digest(path.join(root,planPath));write(world+'/VillageFurnishing.json',runtime);
}
const before=JSON.parse(fs.readFileSync(path.join(evidence,'Before.json')));
const changedAllowed=new Set([planPath,'Assets/Editor/TerritoryScaleStudyBuilder.cs','Assets/Editor/TerritoryScaleStudyChecks.cs',
  'Assets/Editor/MariErmiVillagePropsTests.cs','Assets/Editor/MariErmiFoliageShrubTests.cs',
  'Tools/Art/create-mari-ermi-village-props.cjs','Tools/Art/create-mari-ermi-foliage-shrub.cjs',
  art+'/VillageBoundaryProps.json',art+'/VillageBoundaryDamage.json',art+'/FoliageShrubPrototype.json',
  'Assets/Scenes/Studies/TerritoryScaleStudy.unity',doc+'/README.md',doc+'/Mari_Ermi_Allestimento_18.md',doc+'/Mari_Ermi_Palizzata_Lampione_01.md',doc+'/Mari_Ermi_Cespuglio_Fogliame_01.md']);
const newAllowed=new Set(['Tools/Art/integrate-mari-ermi-furnishing.cjs',doc+'/Mari_Ermi_18_Montaggio.md']);
function pair(p){newAllowed.add(p);newAllowed.add(p+'.meta');}
for(const name of ['TerritoryVillageFurnishing','TerritoryVillageFurnishingTests','TerritoryVillageFurnishingPlayMode'])pair('Assets/Editor/'+name+'.cs');
pair(world+'/VillageFurnishing.json');
pair('Assets/Prefabs/Environment/Chapter01/MariErmi/Furnishing');
for(const name of ['MariErmiPalisadeBroken','MariErmiPalisadeFallen','MariErmiOilLanternPostMissing','MariErmiOilLanternPostFallen']){
  for(const p of [art+'/Sources/'+name+'.bbmodel',art+'/Exports/'+name+'.obj',art+'/Exports/'+name+'.mtl','Assets/Prefabs/Environment/Chapter01/MariErmi/Furnishing/'+name+'.prefab'])pair(p);
}
pair(art+'/VillageBoundaryDamage.json');
for(const name of ['MariErmiPalisadeIntact','MariErmiPalisadeBroken','MariErmiPalisadeFallen','MariErmiOilLanternPostIntact','MariErmiOilLanternPostMissing','MariErmiOilLanternPostFallen'])pair(world+'/Unity/VillageFurnishingCollision_'+name+'.asset');
function scan(base){const result={};function walk(d){for(const e of fs.readdirSync(path.join(base,d),{withFileTypes:true})){const p=d+'/'+e.name;if(e.isDirectory()){if(e.name!=='__pycache__')walk(p);}else if(e.isFile())result[p]=digest(path.join(base,p));}}
  for(const d of ['Assets','Packages','ProjectSettings','Tools/Art','Docs/Design/Territorio_1a1'])walk(d);return result;}
if(process.argv.includes('--transfer')){
  for(const p of [...changedAllowed,...newAllowed].filter(p=>p.startsWith('Assets/'))){
    const source=path.join(iso,p),target=path.join(root,p);
    if(!fs.existsSync(source)||!fs.statSync(source).isFile())continue;
    if(fs.existsSync(target)&&digest(target)===digest(source))continue;
    fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(source,target);
  }
}
if(process.argv.includes('--complete'))complete();
if(process.argv.includes('--verify')){
  const now=scan(root),changed=Object.keys(before).filter(p=>now[p]&&now[p]!==before[p]),added=Object.keys(now).filter(p=>!before[p]),removed=Object.keys(before).filter(p=>!now[p]);
  const unexpected=changed.filter(p=>!changedAllowed.has(p)).concat(added.filter(p=>!newAllowed.has(p)));
  const mirrors=[...changed,...added].filter(p=>p.startsWith('Assets/')).filter(p=>!fs.existsSync(path.join(iso,p))||digest(path.join(iso,p))!==now[p]);
  const plan=read(planPath),runtime=read(world+'/VillageFurnishing.json');
  const sourceBefore=JSON.parse(fs.readFileSync(path.join(evidence,'ApprovedPlanBefore.json')));
  const layoutUnchanged=['basePlan','accessPaths','gates','palisades','lamps','shrubGroups'].every(k=>JSON.stringify(plan[k])===JSON.stringify(sourceBefore[k]));
  const guids=new Map(),newMeta=new Set(added.filter(p=>p.endsWith('.meta')));
  for(const p of Object.keys(now).filter(p=>p.startsWith('Assets/')&&p.endsWith('.meta'))){
    const id=fs.readFileSync(path.join(root,p),'utf8').match(/^guid: (\w+)$/m)?.[1];
    if(id)guids.set(id,[...(guids.get(id)||[]),p]);
  }
  const duplicateGuids=[...guids.values()].filter(paths=>paths.length>1&&paths.some(p=>newMeta.has(p)));
  const checks={noRemovedFiles:removed.length===0,onlyExpectedChanges:unexpected.length===0,verifiedAssetsMirrored:mirrors.length===0,approvedLayoutUnchanged:layoutUnchanged,
    sourceHashMatches:runtime.sourcePlanSha256===digest(path.join(root,planPath)),all188Instances:runtime.objects.length===188,noNewDuplicateGuids:duplicateGuids.length===0,
    noCampaignChange:!changed.some(p=>p.startsWith('Assets/GameData/')||p.startsWith('Assets/Scenes/Story/')),
    noSettingsChange:!changed.some(p=>p.startsWith('ProjectSettings/')||p.startsWith('Packages/'))};
  const report={checks,passed:Object.values(checks).filter(Boolean).length,total:Object.keys(checks).length,baselineFiles:Object.keys(before).length,changed,added,removed,unexpected,mirrorFailures:mirrors,duplicateGuids};
  fs.writeFileSync(path.join(evidence,'IntegrationIntegrity.json'),JSON.stringify(report,null,2)+'\n');
  console.log(JSON.stringify({...report,changed:changed.length,added:added.length},null,2));
  if(!Object.values(checks).every(Boolean))process.exitCode=1;
}
