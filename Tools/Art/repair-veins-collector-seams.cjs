// Patch the canonical projects in Blockbench; never rebuild the rooms or their scene placement.
const fs = require('node:fs'), path = require('node:path');
const { connect } = require('./create-c1-blockbench-pilot.cjs');
const { evaluate, backup, exportModels, folder, audit } = require('./refine-veins-stability.cjs');
const roofs = [
  {name:'VeinsPatrolConnector', prefix:'Raccordo Vault', origin:[-18,-1.5,-23], axis:0, from:-6.61, to:-6.6, pitch:0},
  {name:'VeinsColonyWestRamp', prefix:'West ramp sloped', origin:[-31,-3,1], axis:0, from:-6.61, to:-6.6, pitch:1.5/11},
  {name:'VeinsColonyReturn', prefix:'North ramp sloped', origin:[-31,-3,1], axis:2, from:14.61, to:14.6, pitch:-1.5/6},
  {name:'VeinsReserveRamp', prefix:'G entry ramp vault', origin:[2,-3,-31], axis:2, from:-10.61, to:-10.6, pitch:1.5/11},
  {name:'VeinsDryStoreHall', prefix:'H corridor vault', origin:[2,-3,-31], axis:0, from:22.61, to:22.6, pitch:0},
  {name:'VeinsPressureEntry', prefix:'VeinsPressureEntry complete vault', origin:[22,-1.5,2], axis:0, from:22.61, to:22.6, pitch:0},
  {name:'VeinsObservation', prefix:'S supported roof', origin:[2,-3,-31], axis:2, from:14.61, to:14.6, pitch:0}
];
async function main() {
  const client = await connect(), report = [];
  try {
    for (const spec of [{name:'VeinsCollectorShell'}, ...roofs]) {
      const file = path.join(folder, 'Sources', spec.name+'.bbmodel');
      backup(spec.name, file);
      const source = JSON.parse(fs.readFileSync(file));
      const out = await evaluate(client, `(()=>{
        Codecs.project.load(${JSON.stringify(source)},{path:${JSON.stringify(file)},no_file:true});
        const spec=${JSON.stringify(spec)};let changed=0;
        if(spec.name==='VeinsCollectorShell'){
          const walls=Cube.all.filter(c=>c.name.startsWith('East I to K pier '));
          if(walls.length!==3)throw Error('Preserve unknown east wall geometry');
          for(const cube of walls){
            if(Math.abs(cube.to[2]/16-22)>1e-5)throw Error('East wall already edited');
            cube.to[2]=24*16;
            for(const [side,face]of Object.entries(cube.faces)){
              const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];
              face.uv[2]=face.uv[0]+Math.min(255,(cube.to[axes[0]]-cube.from[axes[0]])*2);
              face.uv[3]=face.uv[1]+Math.min(255,(cube.to[axes[1]]-cube.from[axes[1]])*2);
            }changed++;
          }
          const old=Outliner.elements.filter(e=>e.name.startsWith('East K header'));
          if(!old.length)throw Error('Missing obsolete header');for(const e of old)e.remove();
          for(const mesh of Mesh.all){
            const north=mesh.name.startsWith('North vault end cap '),south=mesh.name.startsWith('South vault end cap ');
            if(!north&&!south)continue;
            for(const p of Object.values(mesh.vertices)){
              const old=north?24.3:-.3, next=north?24.6:-.6;
              if(Math.abs(p[2]/16-old)<1e-5){p[2]=next*16;changed++;}
            }
          }
        }else{
          for(const mesh of Mesh.all.filter(m=>m.name.startsWith(spec.prefix)))for(const p of Object.values(mesh.vertices)){
            if(Math.abs(p[spec.axis]/16+spec.origin[spec.axis]-spec.from)>.00001)continue;
            const next=(spec.to-spec.origin[spec.axis])*16;
            p[1]+=(next-p[spec.axis])*spec.pitch;p[spec.axis]=next;changed++;
          }
        }
        if(!changed)throw Error('No canonical seam vertices found');
        Canvas.updateAll();Project.saved=true;
        return {project:Codecs.project.compile({absolute_paths:false}),changed};
      })()`);
      fs.writeFileSync(file, JSON.stringify(JSON.parse(out.project), null, 2)+'\n');
      report.push({model:spec.name,changed:out.changed});
    }
  } finally { client.close(); }
  await exportModels(report.map(r=>r.model));
  fs.writeFileSync(path.join(audit,'NativeSeams.json'),JSON.stringify(report,null,2));
  console.log(report);
}
main().catch(error=>{console.error(error);process.exitCode=1;});
