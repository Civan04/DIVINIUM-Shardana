// Canonical Blockbench sources: existing projects are re-exported, never regenerated.
const fs = require('node:fs');
const path = require('node:path');
const {connect} = require('./create-c1-blockbench-pilot.cjs');
const arg = process.argv.indexOf('--project');
const root = arg < 0 ? path.resolve(__dirname, '../..') : path.resolve(process.argv[arg + 1]);
const folder = path.join(root, 'Assets/Art/Environment/Chapter01/Veins');
const box = (name, from, to, bronze = false) => ({name, from, to, bronze});
const faces = [[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
function arch() {
  const parts = [box('Left pier',[-2.35,0,-.35],[-2,2.4,.35]), box('Right pier',[2,0,-.35],[2.35,2.4,.35])];
  for(let i=0;i<10;i++) {
    const a=Math.PI*i/10,b=Math.PI*(i+1)/10;
    const p=[[Math.cos(a)*2,2.4+Math.sin(a)*2,-.35],[Math.cos(a)*2.35,2.4+Math.sin(a)*2.35,-.35],
      [Math.cos(b)*2.35,2.4+Math.sin(b)*2.35,-.35],[Math.cos(b)*2,2.4+Math.sin(b)*2,-.35]];
    parts.push({name:'Vault stone '+i,bronze:i===4||i===5,vertices:[...p,...p.map(v=>[v[0],v[1],.35])],faces});
  }
  return parts;
}
const models = {
  VeinsWall4:[box('Damp stone wall',[-2,0,-.3],[2,3.25,.3]),box('Worn base',[-2,0,-.4],[2,.25,.4]),
    box('Bronze waterline',[-2,.45,-.315],[2,.51,-.3],true)],
  VeinsArch4:arch(),
  VeinsPier:[box('Plinth',[-.65,0,-.65],[.65,.28,.65]),box('Shaft',[-.43,.28,-.43],[.43,4.2,.43]),
    box('Capital',[-.65,4.2,-.65],[.65,4.5,.65]),box('Incision',[-.45,.6,-.45],[.45,.67,.45],true)],
  VeinsBank4:[box('Canal bank',[-2,-1,-.4],[2,.1,.4]),box('Stone coping',[-2,.1,-.5],[2,.25,.5]),
    box('Bronze edge',[-2,.25,-.28],[2,.29,.28],true)],
  VeinsBridge4:[box('Dry bridge',[-2,-.35,-2],[2,0,2]),box('Left coping',[-2,0,-2],[-1.85,.2,2]),
    box('Right coping',[1.85,0,-2],[2,.2,2])],
  VeinsStair1_5:Array.from({length:12},(_,i)=>box('Wide stair '+i,[-2,-1.75,i*.5],[2,-1.5+(i+1)*.125,(i+1)*.5])),
  VeinsCounterweight:[box('Weight',[-.7,0,-.7],[.7,2.8,.7]),box('Upper band',[-.74,2.2,-.74],[.74,2.4,.74],true),
    box('Lower band',[-.74,.4,-.74],[.74,.6,.74],true),box('Chain guide',[-.12,2.8,-.12],[.12,3.7,.12],true)],
  VeinsParatia4:[box('Stone gate',[-2,0,-.3],[2,3,.3]),box('Brace',[-1.85,.7,-.34],[1.85,.85,-.3],true),
    box('Upper brace',[-1.85,2.2,-.34],[1.85,2.35,-.3],true)],
  VeinsConsole:require('./refine-veins-console.cjs').model,
  VeinsChestBase:[box('Stone chest base',[-.6,0,-.4],[.6,.55,.4]),box('Left strap',[-.45,.05,-.42],[-.36,.56,.42],true),
    box('Right strap',[.36,.05,-.42],[.45,.56,.42],true),box('Latch',[-.08,.3,-.44],[.08,.55,-.4],true)],
  VeinsChestLid:[box('Lid',[-.63,0,-.43],[.63,.2,.43]),box('Lid crown',[-.54,.19,-.35],[.54,.28,.35]),
    box('Lid strap',[-.06,.18,-.37],[.06,.3,.37],true)],
  VeinsLamp:[box('Stone lamp',[-.24,0,-.24],[.24,.4,.24]),box('Bowl',[-.34,.4,-.34],[.34,.53,.34],true)],
  VeinsDamCrown:[box('Dam lintel',[-2,0,-.6],[2,.8,.6]),box('Deep reveal',[-2,.8,-.5],[2,1.1,.5]),
    box('Bronze seam',[-2,.25,-.62],[2,.34,-.6],true)],
  VeinsDebris:[box('Slipped stone',[-.7,0,-.5],[.7,.4,.5]),box('Second fragment',[-.9,0,.3],[-.2,.7,.9]),
    box('Broken lintel',[.3,0,-.8],[1.15,.8,-.2])],
};
async function evaluate(client,expression) {
  const result=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});
  if(result.exceptionDetails)throw new Error(JSON.stringify(result.exceptionDetails));
  return result.result.value;
}
async function main() {
  const client=await connect(),report=[];
  const texture=fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Cells/Textures/VeinsMossPalette.png'));
  try {
    for(const directory of ['Sources','Exports'])fs.mkdirSync(path.join(folder,directory),{recursive:true});
    for(const [name,parts] of Object.entries(models)) {
      if(name==='VeinsConsole'){
        await require('./create-veins-arrival.cjs').authorModels({VeinsConsole:parts},null,false);
        report.push({name,version:await evaluate(client,'Blockbench.version'),elements:parts.length,texture:'VeinsArrivalPalette.png',nativeRoundtrip:true});continue;
      }
      const source=path.join(folder,'Sources',name+'.bbmodel');
      if(fs.existsSync(source)) {
        await evaluate(client,`Codecs.project.load(${fs.readFileSync(source,'utf8')},{path:${JSON.stringify(source)},no_file:true});true`);
      } else {
        await evaluate(client,`(async()=>{
          newProject(Formats.free);Project.name=${JSON.stringify(name)};Project.texture_width=256;Project.texture_height=256;
          const texture=new Texture({name:'VeinsMossPalette.png',uv_width:256,uv_height:256}).fromDataURL(${JSON.stringify('data:image/png;base64,'+texture.toString('base64'))}).add(false);
          if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(resolve=>texture.img.addEventListener('load',resolve,{once:true}));
          const group=new Group({name:${JSON.stringify(name)},origin:[0,0,0]}).init();
          for(const item of ${JSON.stringify(parts)}) {
            const y=item.bronze?150:8;
            if(item.vertices) {
              const mesh=new Mesh({name:item.name,vertices:Object.fromEntries(item.vertices.map((p,i)=>['v'+i,p.map(v=>Number((v*16).toFixed(5)))])),faces:{}}).addTo(group).init();
              for(const face of item.faces) {
                const keys=face.map(i=>'v'+i),uv={};keys.forEach((key,i)=>uv[key]=[8+(i===1||i===2?60:0),y+(i>=2?60:0)]);
                mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv,texture:texture.uuid}));
              }
            } else {
              const cube=new Cube({name:item.name,from:item.from.map(v=>v*16),to:item.to.map(v=>v*16),autouv:0,box_uv:false}).addTo(group).init();
              for(const [side,face] of Object.entries(cube.faces)) {
                const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];
                const size=axes.map(i=>Math.min(item.bronze?96:128,(item.to[i]-item.from[i])*32));
                face.texture=texture.uuid;face.uv=[8,y,8+size[0],y+size[1]];
              }
            }
          }
          for(const mesh of Mesh.all) {
            const v=Object.values(mesh.vertices),center=[0,1,2].map(k=>v.reduce((s,p)=>s+p[k],0)/v.length);
            for(const face of Object.values(mesh.faces)) {
              const p=face.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(k=>p.reduce((s,v)=>s+v[k],0)/p.length);
              if(face.getNormal(true).reduce((s,v,k)=>s+v*(mid[k]-center[k]),0)<-1e-5)face.vertices.reverse();
            }
          }
          return true;
        })()`);
      }
      const exportExpression=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);
        const out=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}});
        return {project:Codecs.project.compile({absolute_paths:false}),obj:out.obj,mtl:out.mtl,elements:Outliner.elements.length,version:Blockbench.version};})()`;
      const out=await evaluate(client,exportExpression);
      await evaluate(client,`(async()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(name+'.bbmodel')},no_file:true});
        for(const t of Texture.all)if(!t.img.complete||!t.img.naturalWidth)await new Promise(resolve=>t.img.addEventListener('load',resolve,{once:true}));return true;})()`);
      const round=await evaluate(client,exportExpression);
      const a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
      if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Number.isFinite(+b[i])&&Math.abs(+v-+b[i])<1e-8))throw new Error('Native round-trip: '+name);
      if(!fs.existsSync(source))fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2)+'\n');
      fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),out.obj+'\n');
      fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),out.mtl.split('\n').map(s=>s.startsWith('map_Kd ')?'map_Kd ../../Cells/Textures/VeinsMossPalette.png':s).join('\n')+'\n');
      report.push({name,version:out.version,elements:out.elements,nativeRoundtrip:true});console.log(name+' verified');
    }
    fs.writeFileSync(path.join(folder,'DungeonKit.json'),JSON.stringify({canonical:true,units:'metres',texture:'Shared VeinsMossPalette; per-module overrides below',modules:report},null,2)+'\n');
  } finally {client.close();}
}
module.exports={models};
if(require.main===module)main().catch(error=>{console.error(error);process.exitCode=1;});
