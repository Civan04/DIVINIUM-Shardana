const fs=require('node:fs'),path=require('node:path');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const {authorModels,box,faces}=require('./create-veins-arrival.cjs');
const {models}=require('./create-veins-pressure-gallery.cjs');
const folder=path.resolve(__dirname,'../../Assets/Art/Environment/Chapter01/Veins');
const audit=process.argv[2];if(!audit)throw Error('Supply an audit directory.');
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
async function patchLayout(){
 const client=await connect(),changed=[];
 const patches=[
  {name:'VeinsPressureEntry',remove:['VeinsPressureEntry n '],add:models.VeinsPressureEntry.filter(p=>p.name.startsWith('VeinsPressureEntry n '))},
  {name:'VeinsPressureGallery',remove:['I beam founded cradle ','I gate '],add:models.VeinsPressureGallery.filter(p=>p.name.startsWith('I gate '))},
  {name:'VeinsReturnRamp',remove:['VeinsReturnRamp '],add:models.VeinsReturnRamp.filter(p=>p.name.startsWith('VeinsReturnRamp ')||p.name.startsWith('KD gate '))},
  {name:'VeinsCheckpointRoom',remove:['L exit full lintel'],add:models.VeinsCheckpointRoom.filter(p=>p.name==='L exit full lintel')},
  {name:'VeinsCollectorBasin',remove:['NE vestibule supported floor','NE annex supported floor'],add:[]},
  {name:'VeinsCollectorShell',remove:['NE '],add:[box('North sealed return footing',[26,-2.2,24],[28,.55,24.6],1),box('North sealed return stone',[26,.55,24],[28,4.6,24.6])]},
 ];
 try{for(const patch of patches){
  const file=path.join(folder,'Sources',patch.name+'.bbmodel');const source=JSON.parse(fs.readFileSync(file));backup(patch.name,file);
  const after=await evaluate(client,`(()=>{
   Codecs.project.load(${JSON.stringify(source)},{path:${JSON.stringify(file)},no_file:true});
   const remove=${JSON.stringify(patch.remove)};for(const e of [...Outliner.elements])if(remove.some(p=>e.name.startsWith(p)))e.remove();
   const group=Group.all[0],texture=Texture.all[0];
   for(const item of ${JSON.stringify(patch.add)}){
    const tx=item.material%4*256,ty=Math.floor(item.material/4)*256;
    if(item.vertices){
     const vertices={},remap=[],byPosition=new Map();for(const p of item.vertices){const v=p.map(n=>Number((n*16).toFixed(5))),sig=v.join(',');if(!byPosition.has(sig)){const key='v'+byPosition.size;byPosition.set(sig,key);vertices[key]=v;}remap.push(byPosition.get(sig));}
     const mesh=new Mesh({name:item.name,vertices,faces:{}}).addTo(group).init();
     for(const indices of item.faces){const keys=[...new Set(indices.map(i=>remap[i]))];if(keys.length<3)continue;const uv={};keys.forEach((key,i)=>uv[key]=[tx+(i===1||i===2?128:0),ty+(i>=2?128:0)]);mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv,texture:texture.uuid}));}
     const points=Object.values(vertices),center=[0,1,2].map(i=>points.reduce((s,p)=>s+p[i],0)/points.length);
     for(const face of Object.values(mesh.faces)){const p=face.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(i=>p.reduce((s,v)=>s+v[i],0)/p.length);if(face.getNormal(true).reduce((s,n,i)=>s+n*(mid[i]-center[i]),0)<-1e-5)face.vertices.reverse();}
    }else{const c=new Cube({name:item.name,from:item.from.map(v=>v*16),to:item.to.map(v=>v*16),autouv:0,box_uv:false}).addTo(group).init();for(const[side,f]of Object.entries(c.faces)){const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];f.texture=texture.uuid;f.uv=[tx,ty,tx+Math.min(255,(c.to[axes[0]]-c.from[axes[0]])*2),ty+Math.min(255,(c.to[axes[1]]-c.from[axes[1]])*2)];}}
   }
   Canvas.updateAll();Project.saved=true;return Codecs.project.compile({absolute_paths:false});})()`);
  fs.writeFileSync(file,JSON.stringify(JSON.parse(after),null,2)+'\n');changed.push(patch.name);
 }}finally{client.close();}
 await authorModels({VeinsWallWinch:models.VeinsWallWinch},null,false);changed.push('VeinsWallWinch');
 await exportModels(changed);
 fs.writeFileSync(path.join(audit,'LayoutNativeModels.json'),JSON.stringify(changed,null,2));
}
function backup(name,file){const p=path.join(audit,'NativeBefore',name+'.bbmodel');fs.mkdirSync(path.dirname(p),{recursive:true});if(!fs.existsSync(p))fs.copyFileSync(file,p);}
async function exportModels(names){
 const previous=fs.existsSync(path.join(folder,'StabilityKit.json'))?JSON.parse(fs.readFileSync(path.join(folder,'StabilityKit.json'))).modules:[];
 await authorModels(Object.fromEntries(names.map(n=>[n,[]])),'StabilityKit.json',false);
 const updates=JSON.parse(fs.readFileSync(path.join(folder,'StabilityKit.json'))).modules;
 fs.writeFileSync(path.join(folder,'StabilityKit.json'),JSON.stringify({canonical:true,units:'metres',modules:previous.filter(m=>!updates.some(u=>u.name===m.name)).concat(updates)},null,2)+'\n');
 for(const entry of fs.readdirSync(folder).filter(n=>n.endsWith('Kit.json')&&n!=='StabilityKit.json')){
  const p=path.join(folder,entry),data=JSON.parse(fs.readFileSync(p));if(!Array.isArray(data.modules))continue;
  let changed=false;data.modules=data.modules.map(m=>{const u=updates.find(v=>v.name===m.name);if(u&&JSON.stringify(u)!==JSON.stringify(m)){changed=true;return u;}return m;});if(changed)fs.writeFileSync(p,JSON.stringify(data,null,2)+'\n');
 }
}
module.exports={evaluate,backup,exportModels,folder,audit};
if(require.main===module)patchLayout().catch(e=>{console.error(e);process.exitCode=1;});
