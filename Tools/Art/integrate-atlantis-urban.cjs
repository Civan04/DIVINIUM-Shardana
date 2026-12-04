const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {execFileSync}=require('node:child_process');
const root=path.resolve(__dirname,'../..'),iso='/home/ivan-pc/.local/share/divinium-verification/final-veins-20261126/project',evidence=process.argv[2];if(!evidence)throw Error('Pass durable evidence directory.');
const before=JSON.parse(fs.readFileSync(path.join(evidence,'Before.json'))),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const fixed=['Assets/Editor/TerritoryScaleStudyChecks.cs','Assets/Art/Environment/Atlantis/UrbanStudy.meta'];
for(const p of ['Assets/Editor/AtlantisUrbanBuilder.cs','Assets/Editor/AtlantisUrbanTests.cs','Assets/Editor/AtlantisUrbanReviewChecks.cs',
 'Assets/Scenes/Studies/AtlantisUrbanReview.unity',...['AtlantisTerracedPalazzo','AtlantisCurvedHabitat','AtlantisCourtyardPavilion','AtlantisUrbanStudy'].map(n=>'Assets/Prefabs/Environment/Atlantis/'+n+'.prefab')])fixed.push(p,p+'.meta');
const prefix='Assets/Art/Environment/Atlantis/UrbanStudy/';
function files(base,relative){const out=[];for(const e of fs.readdirSync(path.join(base,relative),{withFileTypes:true})){const p=relative+'/'+e.name;if(e.isDirectory())out.push(...files(base,p));else if(e.isFile())out.push(p);}return out;}
const mirrored=[...fixed,...files(iso,prefix.slice(0,-1))];
if(process.argv.includes('--transfer')){
 const tests=JSON.parse(execFileSync('python3',['-c','import json,sys,xml.etree.ElementTree as ET; print(json.dumps(ET.parse(sys.argv[1]).getroot().attrib))',path.join(evidence,'EditMode.xml')],{encoding:'utf8'}));
 assert.equal(tests.result,'Passed');assert.equal(+tests.total,55);assert.equal(+tests.failed,0);assert.equal(+tests.skipped,0);
 const topology=JSON.parse(fs.readFileSync(path.join(evidence,'Topology.json')));assert(topology.passed&&topology.paletteUnchanged&&topology.noOldHousingParts&&topology.noNewFootprintOverlap);
 const log=fs.readFileSync(path.join(evidence,'Visual.log'),'utf8');assert(log.includes('ATLANTIS URBAN VISUAL CHECKS PASSED'));assert(log.includes('TERRITORY SCALE PLAY MODE PASSED'));
 for(const p of mirrored){const source=path.join(iso,p),target=path.join(root,p);assert(fs.existsSync(source),'Missing verified file: '+p);
  if(fs.existsSync(target)&&hash(target)===hash(source))continue;assert(!before[p]||hash(target)===before[p],'Existing main file changed unexpectedly: '+p);
  fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(source,target);}
}
if(process.argv.includes('--verify')){
 const current={};for(const d of ['Assets','Packages','ProjectSettings'])for(const p of files(root,d))current[p]=hash(path.join(root,p));
 const changed=Object.keys(before).filter(p=>current[p]&&current[p]!==before[p]),removed=Object.keys(before).filter(p=>!current[p]),added=Object.keys(current).filter(p=>!before[p]);
 const unexpected=[...changed,...added].filter(p=>!p.startsWith(prefix)&&!fixed.includes(p)),mismatch=mirrored.filter(p=>!current[p]||hash(path.join(root,p))!==hash(path.join(iso,p)));
 const guids=new Map();for(const p of Object.keys(current).filter(p=>p.endsWith('.meta'))){const id=fs.readFileSync(path.join(root,p),'utf8').match(/^guid: (\w+)/m)?.[1];if(id)guids.set(id,[...(guids.get(id)||[]),p]);}
 const duplicateNewGuids=[...guids.values()].filter(ps=>ps.length>1&&ps.some(p=>added.includes(p)));
 const checks={onlyExpectedFiles:!unexpected.length,noRemovedFiles:!removed.length,verifiedFilesMirrored:!mismatch.length,noNewDuplicateGuids:!duplicateNewGuids.length,
 campaignDialogueAndGeographyUnchanged:!changed.some(p=>/^Assets\/(Dialogue|GameData|Mapping|Scenes\/Story|Art\/Environment\/TerritoryStudy)\//.test(p)),
 previousCityRimsAndTowersPreserved:!changed.some(p=>p.startsWith('Assets/Art/Environment/')||p.startsWith('Assets/Prefabs/')),settingsPreserved:!changed.some(p=>p.startsWith('ProjectSettings/')||p.startsWith('Packages/'))};
 fs.writeFileSync(path.join(evidence,'Integration.json'),JSON.stringify({checks,changed,added,removed,unexpected,mismatch,duplicateNewGuids},null,2)+'\n');
 console.log(JSON.stringify({checks,changed:changed.length,added:added.length,unexpected,mismatch,duplicateNewGuids},null,2));if(!Object.values(checks).every(Boolean))process.exitCode=1;
}
