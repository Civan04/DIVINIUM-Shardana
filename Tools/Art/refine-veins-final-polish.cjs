// Run only in the isolated art checkout. All exports pass through native Blockbench.
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Chapter01/Veins');
if(!/\/(?:\.cache|\.local\/share)\/divinium-verification\//.test(root))throw Error('Use the isolated verification checkout.');
const {authorModels,models:arrival}=require('./create-veins-arrival.cjs');
const {models:architecture}=require('./create-veins-approved.cjs');
const {models:details}=require('./create-veins-details.cjs');
const {model:consoleModel}=require('./refine-veins-console.cjs');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
async function main(){
 const selected={...architecture,VeinsServiceDoor:arrival.VeinsServiceDoor,VeinsConsole:consoleModel,
  VeinsMaintenanceShelf:details.VeinsMaintenanceShelf,VeinsWallTools:details.VeinsWallTools};
 await authorModels(selected,null,true);
 const name='VeinsChestLid',file=path.join(folder,'Sources',name+'.bbmodel'),source=JSON.parse(fs.readFileSync(file));
 const client=await connect();
 try{
  await evaluate(client,`(()=>{Codecs.project.load(${JSON.stringify(source)},{path:${JSON.stringify(file)},no_file:true});
   Cube.all.find(c=>c.name==='Lid crown').from[1]=.19*16;
   Cube.all.find(c=>c.name==='Lid strap').from[1]=.18*16;
   Canvas.updateAll();return true;})()`);
  const exportCode=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);
   const out=Codecs.obj.compile({all_files:true,mtl_name:'VeinsChestLid.mtl'});return {project:Codecs.project.compile({absolute_paths:false}),obj:out.obj,mtl:out.mtl,version:Blockbench.version};})()`;
  const out=await evaluate(client,exportCode);
  await evaluate(client,`(async()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(file)},no_file:true});for(const t of Texture.all)if(!t.img.complete||!t.img.naturalWidth)await new Promise(r=>t.img.addEventListener('load',r,{once:true}));return true;})()`);
  const round=await evaluate(client,exportCode),a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
  if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Number.isFinite(+b[i])&&Math.abs(+v-+b[i])<1e-8))throw Error('Chest lid round-trip mismatch');
  fs.writeFileSync(file,JSON.stringify(JSON.parse(out.project),null,2)+'\n');
  fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),out.obj+'\n');
  fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),out.mtl.split('\n').map(s=>s.startsWith('map_Kd ')?'map_Kd ../Textures/VeinsChestPalette.png':s).join('\n')+'\n');
  console.log(JSON.stringify({name,version:out.version,nativeRoundtrip:true,palettePreserved:true}));
 }finally{await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}
}
main().catch(error=>{console.error(error);process.exitCode=1;});
