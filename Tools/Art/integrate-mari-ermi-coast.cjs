const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..'),iso='/home/ivan-pc/.local/share/divinium-verification/final-veins-20261126/project',evidence=process.argv[2];
if(!evidence)throw Error('Pass the durable evidence directory.');
const art='Assets/Art/Environment/TerritoryStudy',doc='Docs/Design/Territorio_1a1';
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const before=JSON.parse(fs.readFileSync(path.join(evidence,'Before.json')));
const allowed=new Set(['Assets/Editor/TerritoryScaleStudyBuilder.cs','Assets/Editor/TerritoryScaleStudyDressing.cs','Assets/Editor/TerritoryLandscape.cs',
  'Assets/Editor/TerritoryScaleStudyChecks.cs','Assets/Editor/TerritoryDressingTests.cs','Assets/Editor/TerritoryLandscapeTests.cs',
  art+'/TerritoryGround.shader',art+'/Unity/T_-2048_0.asset',art+'/Unity/T_-2048_-2048.asset',art+'/Unity/VillageGround.asset',
  'Assets/Scenes/Studies/TerritoryScaleStudy.unity',doc+'/README.md']);
const additions=new Set(['Tools/Art/prepare-mari-ermi-coast.py','Tools/Art/integrate-mari-ermi-coast.cjs',doc+'/Mari_Ermi_19_Costa.md']);
function pair(p){additions.add(p);additions.add(p+'.meta');}
for(const name of ['TerritoryCoast','TerritoryCoastTests','TerritoryCoastPlayMode'])pair('Assets/Editor/'+name+'.cs');
pair(art+'/CoastLayout.json');pair(art+'/Unity/CoastGround.asset');
function scan(base){const result={};function visit(d){for(const e of fs.readdirSync(path.join(base,d),{withFileTypes:true})){const p=d+'/'+e.name;
  if(e.isDirectory()){if(e.name!=='__pycache__')visit(p);}else if(e.isFile())result[p]=hash(path.join(base,p));}}
  for(const d of ['Assets','Tools/Art','Docs/Design/Territorio_1a1','ProjectSettings','Packages'])visit(d);return result;}
if(process.argv.includes('--transfer')){
  if(!fs.existsSync(path.join(evidence,'CoastPlayMode.json')))throw Error('A completed Play Mode report is required.');
  if(!JSON.parse(fs.readFileSync(path.join(evidence,'CoastPlayMode.json'))).completedRendering)throw Error('Rendered inspection did not finish.');
  for(const p of [...allowed,...additions].filter(p=>p.startsWith('Assets/'))){
    const source=path.join(iso,p),target=path.join(root,p);if(!fs.existsSync(source))throw Error('Missing verified asset: '+p);
    if(fs.existsSync(target)&&hash(target)===hash(source))continue;
    if(fs.existsSync(target)&&/\.(cs|shader|json)$/.test(p))throw Error('Source changed after verification; inspect before transfer: '+p);
    fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(source,target);
  }
}
if(process.argv.includes('--verify')){
  const now=scan(root),changed=Object.keys(before).filter(p=>now[p]&&now[p]!==before[p]),added=Object.keys(now).filter(p=>!before[p]),removed=Object.keys(before).filter(p=>!now[p]);
  const unexpected=changed.filter(p=>!allowed.has(p)).concat(added.filter(p=>!additions.has(p)));
  const mirrorFailures=[...changed,...added].filter(p=>p.startsWith('Assets/')).filter(p=>!fs.existsSync(path.join(iso,p))||hash(path.join(iso,p))!==now[p]);
  const coast=JSON.parse(fs.readFileSync(path.join(root,art+'/CoastLayout.json')));
  const guids=new Map(),newMeta=new Set(added.filter(p=>p.endsWith('.meta')));
  for(const p of Object.keys(now).filter(p=>p.startsWith('Assets/')&&p.endsWith('.meta'))){const id=fs.readFileSync(path.join(root,p),'utf8').match(/^guid: (\w+)$/m)?.[1];if(id)guids.set(id,[...(guids.get(id)||[]),p]);}
  const duplicateGuids=[...guids.values()].filter(paths=>paths.length>1&&paths.some(p=>newMeta.has(p)));
  const checks={noRemovedFiles:removed.length===0,onlyExpectedChanges:unexpected.length===0,verifiedAssetsMirrored:mirrorFailures.length===0,
    sourceInputsFrozen:coast.sources.every(s=>now[s.path]===s.sha256&&before[s.path]===s.sha256),noNewDuplicateGuids:duplicateGuids.length===0,
    campaignAndSettingsUnchanged:!changed.some(p=>/^(Packages|ProjectSettings|Assets\/GameData|Assets\/Scenes\/Story)\//.test(p)),
    approvedNativeModelsUnchanged:!changed.some(p=>p.startsWith('Assets/Art/Environment/Chapter01/MariErmi/')||p.startsWith('Assets/Prefabs/Environment/Chapter01/MariErmi/'))};
  const report={checks,passed:Object.values(checks).filter(Boolean).length,total:Object.keys(checks).length,baselineFiles:Object.keys(before).length,changed,added,removed,unexpected,mirrorFailures,duplicateGuids};
  fs.writeFileSync(path.join(evidence,'IntegrationIntegrity.json'),JSON.stringify(report,null,2)+'\n');
  console.log(JSON.stringify({...report,changed:changed.length,added:added.length},null,2));
  if(!Object.values(checks).every(Boolean))process.exitCode=1;
}
