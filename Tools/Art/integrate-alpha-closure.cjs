const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const root=path.resolve(__dirname,'../..');
const iso='/home/ivan-pc/.local/share/divinium-verification/final-veins-20261126/project';
const evidence=process.argv[2];assert(evidence,'Pass the durable evidence directory.');
const yaml=require('/home/ivan-pc/.local/share/divinium-verification/territory-story-20261202/evidence/runtime/node_modules/js-yaml');
const before=JSON.parse(fs.readFileSync(path.join(evidence,'Before.json')));
const visualRevision=process.argv.includes('--presentation-revision');
const ambientRevision=process.argv.includes('--ambient-revision');
const finalMusicRevision=process.argv.includes('--finale-music');
const functionalRevision=process.argv.includes('--functional');
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
function files(base,relative){
  const p=path.join(base,relative);if(!fs.existsSync(p))return[];
  if(fs.statSync(p).isFile())return[relative];
  return fs.readdirSync(p).flatMap(n=>files(base,relative+'/'+n));
}
function records(file){
  const text=fs.readFileSync(file,'utf8'),heads=[...text.matchAll(/^--- !u!\d+ &(-?\d+).*$/gm)];
  return new Map(heads.map((h,i)=>[h[1],yaml.load(text.slice(text.indexOf('\n',h.index)+1,heads[i+1]?.index??text.length))]));
}
const script=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Territorio_1a1/Riva_SaDomu_22_Storyboard_Dialoghi.json')));
const verified=new Set();function pair(p){verified.add(p);verified.add(p+'.meta');}
for(const name of ['ChapterOneAlphaClosureBuilder','ChapterOneAlphaClosureTests','ChapterOneAlphaClosurePlayModeChecks','ChapterOneAlphaBuild',
 'ChapterOneCrossroadsTests','ChapterOneCheckpointTests','ChapterOneMorningTests','ChapterOnePanoramaTests','ChapterOneShelterTests',
 'ChapterOneVeinsExitTests','ChapterOneIntegralPlayModeChecks','ChapterOneQuestTests','NewGameSavePlayModeSmokeTest','LoadingFadePlayModeObserver','VeinsApprovedLayoutChecks'])pair('Assets/Editor/'+name+'.cs');
pair('Assets/Editor/JonahSpriteTests.cs');
for(const p of ['Assets/Scripts/Story/ShelterCompanionPresence.cs','Assets/Editor/ShelterCompanionRevision.cs','Assets/Editor/ShelterCompanionTests.cs'])pair(p);
for(const name of ['ChapterOneFinalMusicRevision','ChapterOneFinalMusicTests','ChapterOneFinalMusicPCMChecks'])pair('Assets/Editor/'+name+'.cs');
for(const name of ['ChapterOneFunctionalChecks','ChapterOneFunctionalRevision','ChapterOneFunctionalTests','VeinsFunctionalChecks','ChapterOneCellsOpeningTests',
 'ChapterOneDamTests','ChapterOneMaintenanceEliteTests','ChapterOneNodeTests','ChapterOneOutletGuardTests','CharacterWorldPresentationTests','VeinsColonyTests'])pair('Assets/Editor/'+name+'.cs');
if(functionalRevision){
  for(const name of ['VeinsApprovedLayoutLogic','ApprovedVeinsMigrationTests'])pair('Assets/Editor/'+name+'.cs');
  pair('Assets/Scripts/World/ApprovedVeinsLayoutSaveMigration.cs');
  pair('Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity');
}
verified.add('Assets/Audio/Music/ChapterOneFinaleR2.meta');
for(const p of files(iso,'Assets/Audio/Music/ChapterOneFinaleR2'))verified.add(p);
if(ambientRevision){
  for(const name of ['ChapterOneAmbientRevision','ChapterOneAmbientTests','ChapterOneAmbientPCMChecks'])pair('Assets/Editor/'+name+'.cs');
  pair('Assets/Scripts/Audio/WorldAmbienceAudio.cs');
  verified.add('Assets/Audio/World/Exterior.meta');
  for(const p of files(iso,'Assets/Audio/World/Exterior'))verified.add(p);
}
for(const p of ['Assets/Editor/ChapterOneFinaleRevision.cs','Assets/Editor/ChapterOneFinaleRevisionTests.cs',
 'Assets/Scripts/World/WorldPreparationInteractable.cs','Assets/Scripts/Story/ShelterTableau.cs','Assets/Shaders/CinematicWorldLogo.shader'])pair(p);
for(const p of ['Assets/Scripts/UI/PauseMenuController.cs','Assets/Scripts/Story/ChapterOneEndingDirector.cs','Assets/Scripts/Story/ChapterOneTerritoryStage.cs','Assets/Scripts/World/WorldRouteSignText.cs'])pair(p);
for(const p of ['Assets/Scripts/Gameplay/PlayerSpritePresenter.cs','Assets/Scripts/Story/NarrativeSlideshowController.cs',
 'Assets/Scripts/Audio/ChapterOneFinalMusic.cs','Assets/Scripts/World/ShelterLampController.cs'])pair(p);
verified.add('Assets/Scripts/Verification.meta');pair('Assets/Scripts/Verification/ChapterOneStandaloneVerifier.cs');
pair('Assets/Shaders/WorldSignText.shader');
pair('Assets/Scripts/World/ContextualWorldInteractable.cs');pair('Assets/Scripts/SaveSystem/QuestLogSaveComponent.cs');
pair('Assets/Mapping/Story/Chapter01/MapArea_Chapter01_SaDomu.asset');
for(const c of script.conversations)pair(c.asset);
for(const p of ['Assets/Dialogue/Chapter01/Data/gf01_maimoni_closed.asset',
 'Assets/GameData/Story/Chapter01/Slideshows/BoccheLogo.asset','Assets/GameData/Story/Chapter01/Slideshows/SaDomuNight.asset',
 'Assets/GameData/Story/Chapter01/Chapter01_EscapeFromAtlantis.asset',
 'Assets/Scenes/Story/Chapter01/Chapter01_Territory.unity','Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity'])pair(p);
for(const directory of ['Assets/Art/Environment/Chapter01/SaDomu','Assets/Prefabs/Environment/Chapter01/SaDomu','Assets/GameData/Story/Chapter01/AlphaClosure'])
 {verified.add(directory+'.meta');for(const p of files(iso,directory))verified.add(p);}
verified.add('Assets/Audio/Music/ChapterOneFinale.meta');
for(const p of files(iso,'Assets/Audio/Music/ChapterOneFinale'))verified.add(p);
for(const table of ['Dialogue','UI_Story','UI_World','UI_Credits'])
 for(const p of files(iso,'Assets/Localization/Tables/'+table))verified.add(p);
// Every generated transfer is explicit. Project settings, world geography and previous art are never copied.
if(process.argv.includes('--audit')){
  for(const p of verified)assert(fs.existsSync(path.join(iso,p)),'Missing verified file: '+p);
  if(functionalRevision){
    const defaults={
      WorldDialogueTrigger:{startOnSceneReady:0,waitForMechanism:{fileID:0}},
      CameraZone:{boundaryHysteresis:0,footprint:[],retentionFootprint:[]},
      ZoneCameraController:{includeCameraVolumes:0},InteractionPromptView:{messageAvoidanceArea:{fileID:0}},
      WorldFootstepAudio:{scriptedApproach:{fileID:0}},
      WorldAmbienceAudio:{playDuringNarrative:0,daylightOnly:0,repeatDelay:{x:0,y:0},distanceFade:0}
    };
    for(const scene of ['Chapter01_Veins','Chapter01_SaDomu']){
      const p='Assets/Scenes/Story/Chapter01/'+scene+'.unity',a=records(path.join(root,p)),b=records(path.join(iso,p));
      assert.deepEqual(new Set(a.keys()),new Set(b.keys()),'Functional fixes must not add/remove scene objects.');
      for(const[id,v]of a){
        const next=structuredClone(b.get(id)),type=Object.keys(v)[0];
        if(scene==='Chapter01_Veins'){
          if(id==='1240130706'){
            assert(Math.abs(next.Transform.m_LocalPosition.z+9.400002)<.001,'M recovery anchor is not on its approved bank.');
            next.Transform.m_LocalPosition=v.Transform.m_LocalPosition;
          }
          if(type==='MonoBehaviour'){
            const name=v.MonoBehaviour.m_EditorClassIdentifier?.split('.').pop();
            for(const[field,value]of Object.entries(defaults[name]??{}))if(!Object.hasOwn(v.MonoBehaviour,field)){
              assert.deepEqual(next.MonoBehaviour[field],value,'Unexpected serialized default: '+name+'.'+field);
              delete next.MonoBehaviour[field];
            }
          }
          if(type==='PrefabInstance'){
            // Unity can unquote numeric prefab overrides without changing their value.
            const old=v.PrefabInstance.m_Modification.m_Modifications,now=next.PrefabInstance.m_Modification.m_Modifications;
            assert.equal(now.length,old.length);
            now.forEach((value,i)=>{assert.equal(String(value.value),String(old[i].value));value.value=old[i].value;});
          }
        }else if(['424246518','1038296691','1621953664'].includes(id)){
          assert.equal(next.SpriteRenderer.m_ReceiveShadows,1);
          assert.equal(next.SpriteRenderer.m_LightProbeUsage,0);assert.equal(next.SpriteRenderer.m_ReflectionProbeUsage,0);
          assert.deepEqual(next.SpriteRenderer.m_Materials,[{fileID:2100000,guid:'7d232edb9fda2c338bdcb84f4c2f35fb',type:2}]);
          for(const field of ['m_ReceiveShadows','m_LightProbeUsage','m_ReflectionProbeUsage','m_Materials'])next.SpriteRenderer[field]=v.SpriteRenderer[field];
        }
        assert.deepEqual(next,v,'Unrelated functional scene change: '+p+' '+id);
      }
    }
  }
  if(finalMusicRevision){
    assert.equal(JSON.parse(fs.readFileSync(path.join(root,'Audio/ChapterOneFinaleR2/Approval.json'))).listening_approved,true);
    const cues=new Set(files(iso,'Assets/Audio/Music/ChapterOneFinaleR2').filter(p=>p.endsWith('.wav.meta')).map(p=>fs.readFileSync(path.join(iso,p),'utf8').match(/^guid: (\w+)/m)[1]));
    assert.equal(cues.size,6);
    for(const p of ['Assets/Scenes/Story/Chapter01/Chapter01_Territory.unity','Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity']){
      const music=[...records(path.join(iso,p)).values()].find(v=>v.MonoBehaviour?.m_EditorClassIdentifier?.endsWith('::DiviniumShardana.Audio.ChapterOneFinalMusic')).MonoBehaviour;
      for(const field of ['shore','village','shelter','credits','shoreIntro','shoreReveal'])assert(cues.has(music[field].guid),'Unapproved cue: '+field);
    }
  }
  for(const c of script.conversations){
    const a=[...records(path.join(root,c.asset)).values()][0].MonoBehaviour;
    const b=[...records(path.join(iso,c.asset)).values()][0].MonoBehaviour;
    assert.equal(a.conversationId,b.conversationId);
    assert(a.nodes.some(n=>n.type===3)&&b.nodes.some(n=>n.type===3),'Missing terminal nodes.');
    assert.deepEqual(a.nodes.filter(n=>n.type===3).map(n=>n.events),b.nodes.filter(n=>n.type===3).map(n=>n.events),'Dialogue effects changed: '+c.id);
  }
  for(const p of ['Assets/Scenes/Story/Chapter01/Chapter01_Territory.unity','Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity']){
    const a=records(path.join(root,p)),b=records(path.join(iso,p));
    for(const[id,v]of a){const name=v.MonoBehaviour?.m_EditorClassIdentifier??'';
      if(/::DiviniumShardana\.(SaveSystem\.(GameSaveSession|GameProgressSaveComponent)|Party\.PartyRosterComponent|Story\.StoryFlowController|World\.(WorldRestSiteInteractable|WorldPreparationInteractable))$/.test(name)){
        const next=structuredClone(b.get(id));
        if(name.endsWith('WorldPreparationInteractable')){
          assert.deepEqual(next.MonoBehaviour.prompt,{tableName:'UI_World',entryKey:'c1.shelter.prepare',englishFallback:'Prepare the shelter',italianFallback:'Prepara il rifugio'});
          next.MonoBehaviour.prompt=v.MonoBehaviour.prompt;
          if(visualRevision){
            assert.deepEqual(next.MonoBehaviour.dialogue,v.MonoBehaviour.dialogue);
            assert.deepEqual(next.MonoBehaviour.prerequisites,v.MonoBehaviour.prerequisites);
            assert.equal(next.MonoBehaviour.parts.length,2);
            for(const part of next.MonoBehaviour.parts)assert.deepEqual(part.closedPosition,part.openPosition);
            for(const key of ['parts','blackout','clutter','workAudio','workSounds']){
              if(Object.hasOwn(v.MonoBehaviour,key))next.MonoBehaviour[key]=v.MonoBehaviour[key];else delete next.MonoBehaviour[key];
            }
          }
        }
        assert.deepEqual(next,v,'Durable owner changed: '+p+' '+name);
      }
    }
  }
  fs.writeFileSync(path.join(evidence,'SemanticAudit.json'),JSON.stringify({passed:true,
    scope:[...verified],visualRevision,ambientRevision,finalMusicRevision,functionalRevision,dialogueOwnersAndTerminalEffects:'preserved',persistentSceneOwners:'preserved',
    protected:functionalRevision?'Only the M recovery anchor and three staged Jonah lighting settings change in scenes; geometry, rewards, progression owners, artwork, packages and project settings are preserved.':'No project settings, packages, saves, geographic sources, Veins/Arena/Cells scenes or approved Atlantis source assets are transferred; revision clearings remain within the Territory scene.'},null,2));
}
if(process.argv.includes('--transfer')){
  assert(JSON.parse(fs.readFileSync(path.join(evidence,'SemanticAudit.json'))).passed);
  if(functionalRevision){
    assert(JSON.parse(fs.readFileSync(path.join(evidence,'SemanticAudit.json'))).functionalRevision);
    assert(/<test-run[^>]+result="Passed"/.test(fs.readFileSync(path.join(evidence,'Regression.xml'),'utf8')));
    const report=JSON.parse(fs.readFileSync(path.join(evidence,'FunctionalProgress.json')));
    for(const stage of ['regression','full','restart','blob-first','right-route','outlets','defeat-checkpoint','defeat-save','recovery-ui','legacy-checkpoint']){
      assert.equal(report[stage]?.passed,true,'Incomplete functional stage: '+stage);
      assert.equal(hash(path.join(evidence,stage+'.log')),report[stage].log_sha256,'Functional evidence changed: '+stage);
    }
  }else{
  assert(/<test-run[^>]+result="Passed"/.test(fs.readFileSync(path.join(evidence,'EditMode.xml'),'utf8')));
  assert(fs.readFileSync(path.join(evidence,'PlayModeGpu.log'),'utf8').includes('C1 ALPHA TAIL PLAY MODE PASSED'));
  if(finalMusicRevision){
    assert.equal(JSON.parse(fs.readFileSync(path.join(evidence,'FinalMusicPCM.json'))).status,'passed');
    assert(JSON.parse(fs.readFileSync(path.join(evidence,'SemanticAudit.json'))).finalMusicRevision);
    assert(fs.readFileSync(path.join(evidence,'EditMode.xml'),'utf8').includes('ChapterOneFinalMusicTests'));
  }
  if(ambientRevision){
    assert(JSON.parse(fs.readFileSync(path.join(evidence,'SemanticAudit.json'))).ambientRevision);
    assert.equal(JSON.parse(fs.readFileSync(path.join(evidence,'AmbientPCM.json'))).status,'passed');
    assert(fs.readFileSync(path.join(evidence,'EditMode.xml'),'utf8').includes('ChapterOneAmbientTests'));
  }
  if(visualRevision){
    assert(JSON.parse(fs.readFileSync(path.join(evidence,'SemanticAudit.json'))).visualRevision);
    const report=JSON.parse(fs.readFileSync(path.join(evidence,'Preflight.json')));
    assert(report.passed);assert.deepEqual(report.scope,['EditMode','PlayModeGpu']);
    assert(fs.readFileSync(path.join(evidence,'EditMode.xml'),'utf8').includes('ChapterOneFinaleRevisionTests'));
  }else assert(fs.readFileSync(path.join(evidence,'Integral.log'),'utf8').includes('C1 INTEGRAL ALPHA PASSED'));
  }
  if(!process.argv.includes('--before-build'))assert.equal(JSON.parse(fs.readFileSync(path.join(evidence,'StandaloneBuild.json'))).result,'Succeeded');
  for(const p of verified){
    const from=path.join(iso,p),to=path.join(root,p);
    if(fs.existsSync(to)&&hash(to)===hash(from))continue;
    if(fs.existsSync(to)&&before[p]&&hash(to)!==before[p])throw Error('Main changed since baseline; inspect: '+p);
    fs.mkdirSync(path.dirname(to),{recursive:true});fs.copyFileSync(from,to);
  }
}
if(process.argv.includes('--verify')){
  const now=Object.fromEntries(['Assets','Packages','ProjectSettings'].flatMap(d=>files(root,d)).map(p=>[p,hash(path.join(root,p))]));
  const changed=Object.keys(before).filter(p=>now[p]&&now[p]!==before[p]);
  const added=Object.keys(now).filter(p=>!before[p]),removed=Object.keys(before).filter(p=>!now[p]);
  const unexpected=changed.concat(added).filter(p=>!verified.has(p));
  const mirror=[...verified].filter(p=>!fs.existsSync(path.join(root,p))||hash(path.join(root,p))!==hash(path.join(iso,p)));
  const ids=new Map();for(const p of Object.keys(now).filter(p=>p.endsWith('.meta'))){const id=fs.readFileSync(path.join(root,p),'utf8').match(/^guid: (\w+)/m)?.[1];if(id)ids.set(id,[...(ids.get(id)||[]),p]);}
  const duplicateGuids=[...ids.values()].filter(p=>p.length>1&&p.some(f=>added.includes(f)));
  const checks={onlyScopedChanges:!unexpected.length,noRemovals:!removed.length,verifiedMirror:!mirror.length,noNewDuplicateGuids:!duplicateGuids.length,
    settingsPackagesPreserved:!changed.some(p=>/^(Packages|ProjectSettings)\//.test(p))};
  if(functionalRevision){
    const fixes=new Set(['Assets/Scripts/World/ApprovedVeinsLayoutSaveMigration.cs','Assets/Scenes/Story/Chapter01/Chapter01_Veins.unity','Assets/Scenes/Story/Chapter01/Chapter01_SaDomu.unity']);
    checks.onlyFunctionalFixes=changed.concat(added).every(p=>p.startsWith('Assets/Editor/')||fixes.has(p));
    checks.sceneFixesSemanticallyAudited=JSON.parse(fs.readFileSync(path.join(evidence,'SemanticAudit.json'))).functionalRevision===true;
  }
  fs.writeFileSync(path.join(evidence,'IntegrationIntegrity.json'),JSON.stringify({checks,changed,added,removed,unexpected,mirror,duplicateGuids},null,2));
  console.log(JSON.stringify({checks,changed:changed.length,added:added.length,unexpected,mirror,duplicateGuids},null,2));
  assert(Object.values(checks).every(Boolean),'Integration integrity failed.');
}
