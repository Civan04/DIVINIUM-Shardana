const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../..'),iso='/home/ivan-pc/.local/share/divinium-verification/final-veins-20261126/project';
const evidence=process.argv[2];if(!evidence)throw Error('Pass the durable evidence directory.');
const yaml=require(path.join(evidence,'runtime/node_modules/js-yaml'));
const before=JSON.parse(fs.readFileSync(path.join(evidence,'Before.json'))),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const allowed=new Set([
  'Assets/Scripts/Gameplay/OpenZoneCameraOrbit.cs','Assets/Editor/ChapterOneTerritoryBuilder.cs',
  'Assets/Editor/ChapterOneVeinsExitTests.cs','Assets/Editor/ChapterOneCrossroadsTests.cs','Assets/Editor/ChapterOnePanoramaTests.cs',
  'Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity','Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity',
  'Assets/GameData/Story/Chapter01/Sequences/VeinsExit.asset','Assets/GameData/Story/Chapter01/Sequences/BoccheLogo.asset',
  'Assets/GameData/Story/Chapter01/Slideshows/BoccheLogo.asset','Assets/Mapping/WorldMap.asset','ProjectSettings/EditorBuildSettings.asset']);
const added=new Set();
function pair(p){added.add(p);added.add(p+'.meta');}
for(const name of ['ChapterOneTerritoryStoryBuilder','ChapterOneTerritoryTests','ChapterOneTerritoryPlayModeChecks'])pair('Assets/Editor/'+name+'.cs');
added.add('Assets/Editor/ChapterOneTerritoryBuilder.cs.meta');
for(const name of ['ChapterOneTerritoryStage','ChapterOneLegacyExteriorTransfer'])pair('Assets/Scripts/Story/'+name+'.cs');
pair('Assets/Scenes/Story/Chapter01/Chapter01_Territory.unity');
added.add('Assets/GameData/Story/Chapter01/Territory.meta');
for(const name of ['TerritoryDawn','MariErmiMap'])pair('Assets/GameData/Story/Chapter01/Territory/'+name+'.asset');

function chunks(file){
  const text=fs.readFileSync(file,'utf8'),headers=[...text.matchAll(/^--- !u!\d+ &(-?\d+).*$/gm)],out=new Map();
  for(let i=0;i<headers.length;i++)out.set(headers[i][1],text.slice(headers[i].index,headers[i+1]?.index??text.length));
  return {preamble:text.slice(0,headers[0]?.index??text.length),records:out};
}
function records(file){
  const out=new Map();
  for(const[id,text]of chunks(file).records)out.set(id,yaml.load(text.slice(text.indexOf('\n')+1)));
  return out;
}
function differences(a,b,p=''){
  if(JSON.stringify(a)===JSON.stringify(b))return[];
  if(!a||!b||typeof a!=='object'||typeof b!=='object'||Array.isArray(a)||Array.isArray(b))return[p];
  return [...new Set([...Object.keys(a),...Object.keys(b)])].flatMap(k=>differences(a[k],b[k],p?p+'.'+k:k));
}
if(process.argv.includes('--prepare-scenes')){
  // Keep the original raw Unity records. Re-test these minimal scenes before transfer.
  for(const name of ['Chapter01_Veins','Chapter01_SaDomu']){
    const p='Assets/Scenes/Story/Chapter01/'+name+'.unity',target=path.join(iso,p),original=path.join(root,p);
    assert.equal(hash(original),before[p],'Main scene changed since baseline: '+p);
    const old=chunks(original),verified=chunks(target),a=records(original),b=records(target);
    if(name.endsWith('Veins')){
      const newIds=[...b.keys()].filter(k=>!a.has(k));assert.equal(newIds.length,1);
      const component=b.get(newIds[0]).MonoBehaviour;
      const guid=fs.readFileSync(path.join(iso,'Assets/Scripts/Story/ChapterOneLegacyExteriorTransfer.cs.meta'),'utf8').match(/^guid: (\w+)/m)[1];
      assert.equal(component.m_Script.guid,guid);
      const owner=String(component.m_GameObject.fileID);
      assert.deepEqual(differences(a.get(owner),b.get(owner)),['GameObject.m_Component']);
      old.records.set(owner,verified.records.get(owner));old.records.set(newIds[0],verified.records.get(newIds[0]));
    }else{
      const ids=[...a.keys()].filter(k=>a.get(k).MonoBehaviour?.destinationSceneName==='Chapter01_Veins'&&b.get(k)?.MonoBehaviour?.destinationSceneName==='Chapter01_Territory');
      assert.equal(ids.length,1);
      const id=ids[0],text=old.records.get(id),line='  destinationSceneName: Chapter01_Veins\n';
      assert(text.includes(line));old.records.set(id,text.replace(line,'  destinationSceneName: Chapter01_Territory\n'));
    }
    fs.writeFileSync(target,old.preamble+[...old.records.values()].join(''));
  }
}
if(process.argv.includes('--audit')){
  const scenes={};
  for(const name of ['Chapter01_Veins','Chapter01_SaDomu']){
    const p='Assets/Scenes/Story/Chapter01/'+name+'.unity',a=records(path.join(root,p)),b=records(path.join(iso,p));
    const removed=[...a.keys()].filter(k=>!b.has(k)),newRecords=[...b.keys()].filter(k=>!a.has(k));
    const changed=[...a.keys()].filter(k=>b.has(k)).flatMap(k=>differences(a.get(k),b.get(k)).map(field=>({id:k,field})));
    if(changed.length!==1)console.log(JSON.stringify({name,newRecords,changed:changed.map(c=>{
      const read=o=>c.field.split('.').reduce((v,k)=>v?.[k],o);
      return {...c,before:JSON.stringify(read(a.get(c.id)))?.slice(0,200),after:JSON.stringify(read(b.get(c.id)))?.slice(0,200)};
    })},null,2));
    assert.equal(removed.length,0);
    if(name.endsWith('Veins')){
      assert.equal(newRecords.length,1);assert.equal(changed.length,1);assert.equal(changed[0].field,'GameObject.m_Component');
      const newComponent=b.get(newRecords[0]).MonoBehaviour;
      const guid=fs.readFileSync(path.join(iso,'Assets/Scripts/Story/ChapterOneLegacyExteriorTransfer.cs.meta'),'utf8').match(/^guid: (\w+)/m)[1];
      assert.equal(newComponent.m_Script.guid,guid);
    }else{
      assert.equal(newRecords.length,0);assert.equal(changed.length,1);assert.equal(changed[0].field,'MonoBehaviour.destinationSceneName');
      assert.equal(b.get(changed[0].id).MonoBehaviour.destinationSceneName,'Chapter01_Territory');
    }
    const untouched=[...a.keys()].filter(k=>!changed.some(c=>c.id===k));
    const oldChunks=chunks(path.join(root,p)),verifiedChunks=chunks(path.join(iso,p));
    assert(untouched.every(k=>oldChunks.records.get(k)===verifiedChunks.records.get(k)),'Unrelated Unity record was reserialized.');
    scenes[name]={removed,newRecords,changed,unrelatedRecordsBytePreserved:untouched.length};
  }
  const worldPath='Assets/Mapping/WorldMap.asset',oldWorld=[...records(path.join(root,worldPath)).values()][0].MonoBehaviour;
  const newWorld=[...records(path.join(iso,worldPath)).values()][0].MonoBehaviour;
  assert.deepEqual(oldWorld.locations,newWorld.locations);assert.deepEqual(oldWorld.artwork,newWorld.artwork);
  assert.deepEqual(oldWorld.areaPlacements,newWorld.areaPlacements.slice(0,oldWorld.areaPlacements.length));
  assert.equal(newWorld.areaPlacements.length,oldWorld.areaPlacements.length+1);
  assert.deepEqual({...newWorld,areaPlacements:oldWorld.areaPlacements},oldWorld);
  const build='ProjectSettings/EditorBuildSettings.asset',oldBuild=[...records(path.join(root,build)).values()][0].EditorBuildSettings;
  const newBuild=[...records(path.join(iso,build)).values()][0].EditorBuildSettings;
  assert.deepEqual(oldBuild.m_Scenes,newBuild.m_Scenes.slice(0,oldBuild.m_Scenes.length));assert.equal(newBuild.m_Scenes.length,oldBuild.m_Scenes.length+1);
  assert.deepEqual({...newBuild,m_Scenes:oldBuild.m_Scenes},oldBuild);
  const appendedScene=newBuild.m_Scenes.at(-1);
  assert.equal(appendedScene.path,'Assets/Scenes/Story/Chapter01/Chapter01_Territory.unity');assert.equal(appendedScene.enabled,1);
  assert.equal(appendedScene.guid,fs.readFileSync(path.join(iso,appendedScene.path+'.meta'),'utf8').match(/^guid: (\w+)/m)[1]);
  for(const name of ['VeinsExit','BoccheLogo']){
    const p='Assets/GameData/Story/Chapter01/Sequences/'+name+'.asset';
    const old=[...records(path.join(root,p)).values()][0].MonoBehaviour,next=[...records(path.join(iso,p)).values()][0].MonoBehaviour;
    const expected={...old,destinationSceneName:'Chapter01_Territory',transitionStyle:2,
      dialogue:old.dialogue??{fileID:0},immediateTimeChange:old.immediateTimeChange??0};
    if(name==='BoccheLogo')expected.destinationArrivalId='mari_ermi_arrival';
    assert.deepEqual(next,expected,'Unexpected story data changes: '+p);
  }
  const slideshow='Assets/GameData/Story/Chapter01/Slideshows/BoccheLogo.asset';
  const oldSlides=[...records(path.join(root,slideshow)).values()][0].MonoBehaviour,nextSlides=[...records(path.join(iso,slideshow)).values()][0].MonoBehaviour;
  assert.equal(oldSlides.slides.length,1);
  const expectedSlides={...oldSlides,fadeThroughBlack:oldSlides.fadeThroughBlack??0,dialogueOverWorld:oldSlides.dialogueOverWorld??0,
    musicIntro:oldSlides.musicIntro??{fileID:0},musicLoop:oldSlides.musicLoop??{fileID:0},slides:oldSlides.slides.map(s=>({...s,
      speakerName:s.speakerName??{tableName:'GameData',entryKey:null,englishFallback:null,italianFallback:null},innerThought:s.innerThought??0,minimumDuration:6}))};
  assert.deepEqual(nextSlides,expectedSlides,'Unexpected title content or music changes.');
  const audit={passed:true,scenes,worldMap:'Existing world definition unchanged; one new area calibration.',buildSettings:'Existing settings retained; one campaign scene appended.',
    storyData:'Only destinations, cinematic transition styles and logo duration changed; rewards, prerequisites, text and music retained.'};
  fs.writeFileSync(path.join(evidence,'SemanticAudit.json'),JSON.stringify(audit,null,2));console.log(JSON.stringify(audit,null,2));
}
if(process.argv.includes('--transfer')){
  assert(JSON.parse(fs.readFileSync(path.join(evidence,'SemanticAudit.json'))).passed);
  const report=JSON.parse(fs.readFileSync(path.join(evidence,'PlayMode.json')));
  for(const[k,v]of Object.entries(report))if(typeof v==='boolean')assert(v,k);
  assert(fs.readFileSync(path.join(evidence,'PlayModeVerified.log'),'utf8').includes('C1 TERRITORY STORY PLAY MODE PASSED'));
  for(const p of [...allowed,...added]){
    const source=path.join(iso,p),target=path.join(root,p);assert(fs.existsSync(source),'Missing verified file '+p);
    if(fs.existsSync(target)&&hash(target)===hash(source))continue;
    if(fs.existsSync(target)&&(/\.cs$/.test(p)||before[p]&&hash(target)!==before[p]))throw Error('Main file changed after baseline; inspect before transfer: '+p);
    fs.mkdirSync(path.dirname(target),{recursive:true});fs.copyFileSync(source,target);
  }
}
if(process.argv.includes('--verify')){
  const now={};function visit(d){for(const e of fs.readdirSync(path.join(root,d),{withFileTypes:true})){const p=d+'/'+e.name;if(e.isDirectory())visit(p);else if(e.isFile())now[p]=hash(path.join(root,p));}}
  for(const d of ['Assets','ProjectSettings','Packages'])visit(d);
  const changed=Object.keys(before).filter(p=>now[p]&&before[p]!==now[p]),newFiles=Object.keys(now).filter(p=>!before[p]),removed=Object.keys(before).filter(p=>!now[p]);
  const unexpected=[...changed.filter(p=>!allowed.has(p)),...newFiles.filter(p=>!added.has(p))];
  const mirror=[...allowed,...added].filter(p=>!fs.existsSync(path.join(root,p))||hash(path.join(root,p))!==hash(path.join(iso,p)));
  const guids=new Map();for(const p of Object.keys(now).filter(p=>p.endsWith('.meta'))){const id=fs.readFileSync(path.join(root,p),'utf8').match(/^guid: (\w+)/m)?.[1];if(id)guids.set(id,[...(guids.get(id)||[]),p]);}
  const duplicates=[...guids.values()].filter(ps=>ps.length>1&&ps.some(p=>newFiles.includes(p)));
  const checks={onlyExpectedChanges:!unexpected.length,noRemovedFiles:!removed.length,verifiedFilesMirrored:!mirror.length,noNewDuplicateGuids:!duplicates.length,
    nativeArtAndVegetationUnchanged:!changed.some(p=>/^Assets\/(Art|Prefabs\/Environment)\//.test(p)),settingsAndPackagesPreserved:!changed.some(p=>p.startsWith('Packages/')||p.startsWith('ProjectSettings/')&&p!=='ProjectSettings/EditorBuildSettings.asset')};
  const report={checks,changed,newFiles,removed,unexpected,mirror,duplicates};
  fs.writeFileSync(path.join(evidence,'IntegrationIntegrity.json'),JSON.stringify(report,null,2));
  console.log(JSON.stringify({checks,changed:changed.length,added:newFiles.length,unexpected,mirror,duplicates},null,2));
  if(!Object.values(checks).every(Boolean))process.exitCode=1;
}
