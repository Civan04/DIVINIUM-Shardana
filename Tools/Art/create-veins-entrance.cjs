// Native authoring/export/read-back in an isolated Blockbench instance on port 9333.
const fs = require('node:fs');
const path = require('node:path');
const { connect } = require('./create-c1-blockbench-pilot.cjs');
const root = path.resolve(__dirname, '../..');
const folder = path.join(root, 'Assets/Art/Environment/Chapter01/Veins');
const box = (name, from, to, bronze = false) => ({ name, from, to, bronze });
const models = {
  VeinsChannel4: [
    box('Canal bed', [-1.6,-.7,-2], [1.6,-.55,2]),
    box('West stone bank', [-1.8,-.7,-2], [-1.6,.08,2]),
    box('East stone bank', [1.6,-.7,-2], [1.8,.08,2]),
    box('West bronze seam', [-1.82,-.18,-2], [-1.59,-.12,2], true),
    box('East bronze seam', [1.59,-.18,-2], [1.82,-.12,2], true),
  ],
  VeinsSupportBeam: [
    box('Fallen stone lintel', [-1.7,-.24,-.28], [1.7,.24,.28]),
    box('Left worn bronze band', [-1.4,-.27,-.31], [-1.28,.27,.31], true),
    box('Right worn bronze band', [1.28,-.27,-.31], [1.4,.27,.31], true),
    box('Broken upper edge', [-.7,.24,-.25], [.4,.34,.25]),
  ],
  VeinsBeamCradle: [
    box('Stone upright', [-.22,0,-.34], [.22,3.25,.34]),
    box('Visible lower seat', [-.38,2.30,-.45], [.38,2.44,.45], true),
    box('Rear latch', [-.34,2.44,.30], [.34,3.05,.43], true),
    box('Front latch', [-.34,2.44,-.43], [.34,3.05,-.30], true),
    box('Upper stop', [-.38,3.02,-.45], [.38,3.15,.45], true),
  ],
};

async function main() {
  for (const name of Object.keys(models))
    if (fs.existsSync(path.join(folder,'Sources',name+'.bbmodel')))
      throw new Error('Preserve the existing canonical source: '+name);
  const texture = fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Cells/Textures/VeinsMossPalette.png'));
  const client = await connect();
  const report = [];
  try {
    for (const [name, blocks] of Object.entries(models)) {
      const result = await client.call('Runtime.evaluate', {awaitPromise:true,returnByValue:true,expression:`(async()=>{
        newProject('free'); Project.name=${JSON.stringify(name)};
        Project.texture_width=256; Project.texture_height=256;
        settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';
        const t=new Texture({name:'VeinsMossPalette.png',uv_width:256,uv_height:256}).fromDataURL(${JSON.stringify('data:image/png;base64,'+texture.toString('base64'))}).add(false);
        await new Promise((resolve,reject)=>{if(t.img.complete&&t.img.naturalWidth)return resolve();t.img.addEventListener('load',resolve,{once:true});t.img.addEventListener('error',reject,{once:true});});
        await new Promise(resolve=>setTimeout(resolve,150));
        const group=new Group({name:${JSON.stringify(name)},origin:[0,0,0]}).init();
        for(const b of ${JSON.stringify(blocks)}){
          const cube=new Cube({name:b.name,from:b.from.map(v=>v*16),to:b.to.map(v=>v*16),box_uv:false,autouv:0}).addTo(group).init();
          const size=b.to.map((v,i)=>v-b.from[i]);
          for(const [direction,face] of Object.entries(cube.faces)){
            const axes=direction==='up'||direction==='down'?[0,2]:direction==='east'||direction==='west'?[2,1]:[0,1];
            if(b.bronze&&size[axes[1]]*32>106){axes.reverse();face.rotation=90;}
            const y=b.bronze?150:8;face.uv=[8,y,8+size[axes[0]]*32,y+size[axes[1]]*32];face.texture=t.uuid;
          }
        }
        Canvas.updateAll();scene.updateMatrixWorld(true);
        const out=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}});
        return {version:Blockbench.version,project:Codecs.project.compile({absolute_paths:false}),obj:out.obj,mtl:out.mtl,cubes:Cube.all.length};
      })()`});
      if(result.exceptionDetails)throw new Error(JSON.stringify(result.exceptionDetails));
      const out=result.result.value;const model=JSON.parse(out.project);
      model.credit='DIVINIUM Shardana - canonical Veins entrance source, Blockbench 16 units/metre, shared 32px/metre palette';
      const reload=await client.call('Runtime.evaluate',{awaitPromise:true,returnByValue:true,expression:`(async()=>{
        Codecs.project.load(${JSON.stringify(model)},{path:${JSON.stringify(name+'.bbmodel')},no_file:true});
        await new Promise(resolve=>setTimeout(resolve,200));Canvas.updateAll();scene.updateMatrixWorld(true);
        return {cubes:Cube.all.length,width:Texture.all[0].img.naturalWidth,obj:Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}}).obj};
      })()`});
      if(reload.exceptionDetails)throw new Error(JSON.stringify(reload.exceptionDetails));
      const round=reload.result.value;
      const tokens=s=>s.trim().split(/\s+/);const a=tokens(out.obj),b=tokens(round.obj);
      if(round.cubes!==blocks.length||round.width!==256||a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(Number(v))&&Number.isFinite(Number(b[i]))&&Math.abs(Number(v)-Number(b[i]))<1e-9))throw new Error('Native round-trip mismatch: '+name);
      for(const dir of ['Sources','Exports'])fs.mkdirSync(path.join(folder,dir),{recursive:true});
      fs.writeFileSync(path.join(folder,'Sources',name+'.bbmodel'),JSON.stringify(model,null,2)+'\n');
      fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),out.obj+'\n');
      fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),out.mtl.split('\n').map(line=>line.startsWith('map_Kd ')?'map_Kd ../../Cells/Textures/VeinsMossPalette.png':line).join('\n')+'\n');
      report.push({name,version:out.version,cubes:out.cubes,textureWidth:round.width,nativeRoundtrip:true});
    }
    fs.writeFileSync(path.join(folder,'BlockbenchVerification.json'),JSON.stringify(report,null,2)+'\n');
    return report;
  } finally {client.close();}
}
module.exports={main};
if(require.main===module)main().then(console.log).catch(error=>{console.error(error);process.exitCode=1;});
