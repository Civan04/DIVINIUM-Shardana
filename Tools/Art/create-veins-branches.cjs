// Canonical Blockbench sources for the approved G/H/S plan; explicit update only.
const fs=require('node:fs'),path=require('node:path');
const {authorModels,box,vault,faces}=require('./create-veins-arrival.cjs');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const ORIGIN=[2,-3,-31], FLOOR=-2.975, BED=-4.075, LOW=-1.475;
function wall(name,x0,z0,x1,z1,floor=FLOOR,spring=floor+3.6){return [
  box(name+' footing',[x0,floor-1.5,z0],[x1,floor+.55,z1],1),
  box(name+' mineral stone',[x0,floor+.55,z0],[x1,spring,z1])];}
function roof(name,width,from,to,center,spring,rise,axis='z'){
  return vault(width,to-from,spring,rise).map(p=>({...p,name:name+' '+p.name,vertices:p.vertices.map(([x,y,z])=>axis==='z'?[x+center,y,z+(from+to)/2]:[z+(from+to)/2,y,x+center])}));
}
function cap(name,width,center,from,to,spring,rise,axis='z'){
  const profile=[[center,spring],...Array.from({length:13},(_,i)=>[center+width/2*Math.cos(i*Math.PI/12),spring+rise*Math.sin(i*Math.PI/12)])];
  const vertices=[from,to].flatMap(d=>profile.map(([x,y])=>axis==='z'?[x,y,d]:[d,y,x]));
  const sides=[[1,13,27,15]];for(let i=1;i<=12;i++)sides.push([0,i+1,i],[14,i+14,i+15],[i,i+1,i+15,i+14]);
  return {name,material:0,vertices,faces:sides};
}
function prism(name,x0,z0,x1,z1,at,foundation,material=0){
  const p=[[x0,z0],[x1,z0],[x1,z1],[x0,z1]];
  return {name,material,vertices:[...p.map(([x,z])=>[x,foundation,z]),...p.map(([x,z])=>[x,at(x,z),z])],faces};
}
function slope(parts,at){return parts.map(p=>{
  const v=p.vertices||[[p.from[0],p.from[1],p.from[2]],[p.to[0],p.from[1],p.from[2]],[p.to[0],p.to[1],p.from[2]],[p.from[0],p.to[1],p.from[2]],
    [p.from[0],p.from[1],p.to[2]],[p.to[0],p.from[1],p.to[2]],[p.to[0],p.to[1],p.to[2]],[p.from[0],p.to[1],p.to[2]]];
  return {name:p.name,material:p.material,faces:p.faces||faces,vertices:v.map(([x,y,z])=>[x,y+at(x,z),z])};});}
const basin=[box('G basin bed',[5,-4.45,-28.25],[11,BED,-24.25],1),
  box('G south bank',[2,-4.45,-31],[14,FLOOR,-28.25]),
  box('G west bank',[2,-4.45,-28.25],[5,FLOOR,-24.25]),
  box('G east bank',[11,-4.45,-28.25],[14,FLOOR,-24.25]),
  box('G north west bank',[2,-4.45,-24.25],[9,FLOOR,-21]),
  box('G north east bank',[11,-4.45,-24.25],[14,FLOOR,-21]),
  box('G ramp head bank',[9,-4.45,-23],[11,FLOOR,-21]),
  prism('G supported basin descent',9,-27,11,-23,(x,z)=>BED+(z+27)/4*(FLOOR-BED),-4.45),
  ...wall('G west',1.5,-31.5,2,-20.5),...wall('G east',14,-31.5,14.5,-20.5),
  ...wall('G south',2,-31.5,14,-31),...wall('G north west',2,-21,6,-20.5),...wall('G north east',10,-21,14,-20.5),
  box('G entry lintel',[6,FLOOR+3.1,-21],[10,FLOOR+3.6,-20.5],2),
  ...roof('G complete vault',12,-31.5,-20.5,8,FLOOR+3.6,1.7),
  cap('G south vault end',12,8,-31.5,-31,FLOOR+3.6,1.7),cap('G north vault end',12,8,-21,-20.5,FLOOR+3.6,1.7),
  box('G west curb',[4.8,FLOOR,-28.45],[5,FLOOR+.2,-24.25],2),
  box('G east curb',[11,FLOOR,-28.45],[11.2,FLOOR+.2,-24.25],2),
  box('G south curb',[5,FLOOR,-28.45],[11,FLOOR+.2,-28.25],2),
  box('G north curb before descent',[4.8,FLOOR,-24.25],[9,FLOOR+.2,-24.05],2),
  box('G west localized moss',[2,FLOOR,-27.6],[2.035,FLOOR+.7,-26.4],4,'east'),
  box('G south drainage inset',[5.8,BED+.05,-28.26],[7.3,BED+.55,-28.245],7,'south')];
for(const x of [8.9,11]){
  const p=slope([box('G descent side railing '+x,[x,FLOOR+.8,-27],[x+.1,FLOOR+.95,-23],3)],(x,z)=>(z+23)/4*(FLOOR-BED));
  basin.push(...p);
  for(const z of [-26.7,-25,-23.3]){const f=BED+(z+27)/4*(FLOOR-BED);basin.push(box('G descent anchored post '+x+' '+z,[x,f,z],[x+.1,f+.8,z+.1],3));}
}
for(let i=0;i<6;i++)basin.push(box('G low drain bar '+i,[5.86+i*.24,BED+.05,-28.29],[5.91+i*.24,BED+.55,-28.23],3));
const ramp=slope([box('G supported entry ramp',[6,-4.45,-21],[10,FLOOR,-10]),
  ...wall('G ramp west',5.5,-20.5,6,-10.6),...wall('G ramp east',10,-20.5,10.5,-10.6),
  ...roof('G entry ramp vault',4,-21,-10,8,FLOOR+3.6,.9)],(x,z)=>(z+21)/11*1.5);
const hall=[box('H corridor floor',[22,LOW-.6,-8],[28,LOW,-4]),
  ...wall('H corridor south',22.6,-8.5,28,-8,LOW),...wall('H corridor north',22.6,-4,28,-3.5,LOW),
  ...roof('H corridor vault',4,22,28,-6,LOW+3.6,.9,'x')];
const store=[box('H supported floor',[28,LOW-.6,-9.5],[36,LOW,-2.5]),
  ...wall('H south',27.5,-10,36.5,-9.5,LOW),...wall('H north',27.5,-2.5,36.5,-2,LOW),
  ...wall('H east',36,-9.5,36.5,-2.5,LOW),...wall('H west south',27.5,-9.5,28,-8,LOW),...wall('H west north',27.5,-4,28,-2.5,LOW),
  box('H doorway header',[27.5,LOW+3.1,-8],[28,LOW+3.6,-4],2),
  ...roof('H complete vault',7,27.5,36.5,-6,LOW+3.6,1.3,'x'),
  cap('H west vault end',7,-6,27.5,28,LOW+3.6,1.3,'x'),cap('H east vault end',7,-6,36,36.5,LOW+3.6,1.3,'x'),
  box('H low north shelf',[30,LOW,-3.1],[34.5,LOW+.45,-2.5],6),
  box('H low south shelf',[30,LOW,-9.5],[33,LOW+.45,-8.9],6),
  box('H inert container',[30.5,LOW+.45,-3.05],[31.1,LOW+.95,-2.55],5),
  box('H settled sediment',[35.8,LOW,-9.3],[35.95,LOW+.3,-8.1],5)];
const observation=[box('S low vestibule',[14,-2,14],[18,LOW,18]),box('S supported alcove',[3,-2,14.6],[9,.025,18]),
  ...wall('S west',2.5,14.6,3,18.5,.025),...wall('S east',18,14.6,18.5,18.5,LOW,3.625),
  ...wall('S north',3,18,18,18.5,LOW,3.625),
  ...roof('S supported roof',3.9,2.5,18.5,16.55,3.625,.85,'x'),
  cap('S west roof end',3.9,16.55,2.5,3,3.625,.85,'x'),cap('S east roof end',3.9,16.55,18,18.5,3.625,.85,'x'),
  box('S observation limestone sill',[4,1.025,14.35],[8,1.15,14.75],2)];
for(let i=0;i<16;i++)observation.push(box('S supported step '+i,[14-(i+1)*5/16,-2,14.6],[14-i*5/16,LOW+(i+1)*1.5/16,18],2));
function local(parts){const point=p=>p.map((v,i)=>Math.round((v-ORIGIN[i])*16e5)/16e5);return parts.map(p=>p.vertices?{...p,vertices:p.vertices.map(point)}:{...p,from:point(p.from),to:point(p.to)});}
const models={VeinsReserveRoom:local(basin),VeinsReserveRamp:local(ramp),VeinsDryStore:local(store),VeinsDryStoreHall:local(hall),VeinsObservation:local(observation)};

async function patchCollector(){
  const source=path.resolve(__dirname,'../../Assets/Art/Environment/Chapter01/Veins/Sources/VeinsCollectorShell.bbmodel');
  const client=await connect();
  try{
    const result=await client.call('Runtime.evaluate',{returnByValue:true,expression:`(()=>{
      Codecs.project.load(${fs.readFileSync(source,'utf8')},{path:${JSON.stringify(source)},no_file:true});
      const wall=Cube.all.find(c=>c.name==='North F to S wall mineral stone');if(!wall)throw Error('Missing canonical north wall');
      if(!Cube.all.some(c=>c.name==='S observation upper lintel')){
        const expected=[8,.55,24,20,4.8,24.6].map(v=>v*16),actual=[...wall.from,...wall.to];
        if(actual.some((v,i)=>Math.abs(v-expected[i])>1e-4))throw Error('Preserve edited north wall');
        const texture=Object.values(wall.faces)[0].texture;
        wall.to[1]=2.525*16;
        const added=[['S observation upper lintel',[8,4.6,24],[20,4.8,24.6]],['S observation west pier',[8,2.525,24],[10,4.6,24.6]],['S observation east pier',[14,2.525,24],[20,4.6,24.6]]];
        for(const [name,a,b]of added){const c=new Cube({name,from:a.map(v=>v*16),to:b.map(v=>v*16),autouv:0,box_uv:false}).addTo(wall.parent).init();for(const face of Object.values(c.faces)){face.texture=texture;face.uv=[0,0,96,96];}}
        for(const [side,face]of Object.entries(wall.faces)){const a=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];face.uv=[0,0,Math.min(255,(wall.to[a[0]]-wall.from[a[0]])*2),Math.min(255,(wall.to[a[1]]-wall.from[a[1]])*2)];}
      }
      Project.saved=true;return Codecs.project.compile({absolute_paths:false});})()`});
    if(result.exceptionDetails)throw Error(JSON.stringify(result.exceptionDetails));
    fs.writeFileSync(source,JSON.stringify(JSON.parse(result.result.value),null,2)+'\n');
  }finally{client.close();}
  await authorModels({VeinsCollectorShell:[]},'BranchesCollectorPatch.json',false);
  const folder=path.dirname(path.dirname(source)),kitPath=path.join(folder,'CollectorKit.json');
  const kit=JSON.parse(fs.readFileSync(kitPath)),patch=JSON.parse(fs.readFileSync(path.join(folder,'BranchesCollectorPatch.json')));
  kit.modules=kit.modules.map(m=>m.name==='VeinsCollectorShell'?patch.modules[0]:m);
  fs.writeFileSync(kitPath,JSON.stringify(kit,null,2)+'\n');
}
module.exports={models};
if(require.main===module)(async()=>{
  await authorModels(models,'BranchesKit.json',process.argv.includes('--update-branches'));
  await patchCollector();
})().catch(e=>{console.error(e);process.exitCode=1;});
