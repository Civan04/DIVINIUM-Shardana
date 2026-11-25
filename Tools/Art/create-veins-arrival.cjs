// Native Blockbench authoring; --fix-joins explicitly repairs the current canonical joins.
const fs = require('node:fs');
const path = require('node:path');
const { PNG } = require('pngjs');
const { connect } = require('./create-c1-blockbench-pilot.cjs');
const root = path.resolve(__dirname, '../..');
const folder = path.join(root, 'Assets/Art/Environment/Chapter01/Veins');
const box = (name, from, to, material = 0, visibleFace = null) => ({ name, from, to, material, ...(visibleFace ? { visibleFace } : {}) });
const faces = [[3, 2, 1, 0], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]];

function palette() {
  const image = new PNG({ width: 1024, height: 512 });
  const colors = [[98, 108, 104], [69, 93, 87], [187, 188, 168], [146, 112, 73],
    [97, 121, 74], [146, 123, 82], [104, 92, 70], [96, 138, 126]];
  for (let y = 0; y < image.height; y++) for (let x = 0; x < image.width; x++) {
    const tile = Math.floor(x / 256) + Math.floor(y / 256) * 4;
    const localX = x % 256, localY = y % 256;
    const cluster = ((localX >> 3) * 17 + (localY >> 3) * 23) % 11;
    const grain = (localX * 13 + localY * 29 + localX * localY) % 97;
    const variation = cluster < 2 ? -10 : cluster > 8 ? 8 : 0;
    const noise = grain < 2 ? -13 : grain > 94 ? 9 : 0;
    image.data.set([...colors[tile].map(c => Math.max(0, Math.min(255, c + variation + noise))), 255], (y * image.width + x) * 4);
  }
  return PNG.sync.write(image);
}

function wall(name, from, to) {
  return [box(name + ' damp foot', from, [to[0], .55, to[2]], 1),
    box(name + ' mineral stone', [from[0], .55, from[2]], to)];
}

function vault(width, depth, spring, rise, hole = false) {
  const parts = [], count = 12;
  for (let i = 0; i < count; i++) {
    const a = Math.PI * i / count, b = Math.PI * (i + 1) / count;
    const x0 = Math.cos(a) * width / 2, x1 = Math.cos(b) * width / 2;
    const intervals = hole && Math.abs((x0 + x1) / 2) < 1.55
      ? [[-depth / 2, -2], [-.3, depth / 2]] : [[-depth / 2, depth / 2]];
    for (const [z0, z1] of intervals) {
      const p = [[x0, spring + Math.sin(a) * rise, z0],
        [x0 * 1.04, spring + Math.sin(a) * rise + .24, z0],
        [x1 * 1.04, spring + Math.sin(b) * rise + .24, z0],
        [x1, spring + Math.sin(b) * rise, z0]];
      parts.push({ name: 'Vault segment ' + i + ' ' + z0, material: i % 4 === 0 ? 2 : 0,
        vertices: [...p, ...p.map(v => [v[0], v[1], z1])], faces });
    }
    if (hole) for (const z0 of [-depth / 2, depth / 2 - .5]) {
      const p = [[x0, spring, z0], [x0, spring + Math.sin(a) * rise, z0],
        [x1, spring + Math.sin(b) * rise, z0], [x1, spring, z0]];
      parts.push({ name: 'Closed vault end ' + i + ' ' + z0, material: 0,
        vertices: [...p, ...p.map(v => [v[0], v[1], z0 + .5])], faces });
    }
  }
  return parts;
}

const room = [box('Dry foundation', [-3.5, -.25, -4], [3.5, .025, 4]),
  ...wall('South wall', [-3.5, 0, -4], [3.5, 3.6, -3.5]),
  ...wall('North wall', [-3.5, 0, 3.5], [3.5, 3.6, 4]),
  ...wall('West south wall', [-3.5, 0, -3.5], [-3, 3.6, -1.1]),
  ...wall('West north wall', [-3.5, 0, 1.1], [-3, 3.6, 3.5]),
  box('West lintel', [-3.5, 2.8, -1.1], [-3, 3.6, 1.1], 2),
  ...wall('East south wall', [3, 0, -3.5], [3.5, 3.6, -1.25]),
  ...wall('East north wall', [3, 0, 1.25], [3.5, 3.6, 3.5]),
  box('East lintel', [3, 3.0, -1.25], [3.5, 3.6, 1.25], 2),
  box('Door recess floor', [-4.4, -.25, -1.35], [-3.5, .025, 1.35]),
  box('Door recess south', [-4.4, 0, -1.35], [-3.5, 2.8, -1.1], 1),
  box('Door recess north', [-4.4, 0, 1.1], [-3.5, 2.8, 1.35], 1),
  box('Door recess ceiling', [-4.4, 2.8, -1.35], [-3.5, 3.1, 1.35], 2),
  box('North wall ledge', [-2.5, .9, 3.16], [1.4, 1.06, 3.5], 2),
  box('Local moss west', [-2.99, .05, 1.8], [-2.97, .45, 2.9], 4),
  box('Local sediment east', [2.97, .03, -3.1], [2.99, .27, -1.9], 5),
  box('Wall bronze fastening', [-1.9, 1.15, 3.12], [-1.75, 1.48, 3.18], 3),
  ...vault(7, 8, 3.6, 1.75, true),
  box('Settled debris 1', [-2.7, .025, -3.1], [-2.1, .28, -2.7], 2),
  box('Settled debris 2', [-2.2, .025, -3.25], [-1.65, .19, -2.9]),
  box('Settled debris 3', [1.9, .025, -3.0], [2.55, .22, -2.5], 1)];
const connector = [box('Dry connector foundation', [.5, -.25, -1.5], [3.5, .025, 1.5]),
  ...wall('Connector south', [.5, 0, -1.5], [3.5, 3.1, -1.25]),
  ...wall('Connector north', [.5, 0, 1.25], [3.5, 3.1, 1.5]),
  ...vault(3, 3, 3.1, .8).map(part => ({ ...part,
    vertices: part.vertices.map(v => [v[2] + 2, v[1], v[0]]) }))];
const door = [box('Closed bronze leaf', [-.1, .025, -1.09], [.1, 2.78, 1.09], 3),
  box('Lower brace', [.1, .5, -1.05], [.17, .63, 1.05], 7),
  box('Upper brace', [.1, 2.12, -1.05], [.17, 2.25, 1.05], 7),
  box('Small grip', [.16, 1.12, .58], [.26, 1.4, .66], 3)];
const models = { VeinsArrivalRoom: room, VeinsDryConnector: connector, VeinsServiceDoor: door };

async function evaluate(client, expression) {
  const result = await client.call('Runtime.evaluate', { expression, awaitPromise: true, returnByValue: true });
  if (result.exceptionDetails) throw new Error(JSON.stringify(result.exceptionDetails));
  return result.result.value;
}

async function authorModels(modelSpecs = models, kitFile = 'ArrivalKit.json', replace = false) {
  for (const dir of ['Sources', 'Exports', 'Textures']) fs.mkdirSync(path.join(folder, dir), { recursive: true });
  const texturePath = path.join(folder, 'Textures/VeinsArrivalPalette.png');
  if (!fs.existsSync(texturePath)) fs.writeFileSync(texturePath, palette());
  const image = fs.readFileSync(texturePath);
  const client = await connect(), report = [];
  try {
    for (const [name, parts] of Object.entries(modelSpecs)) {
      const source = path.join(folder, 'Sources', name + '.bbmodel');
      if (fs.existsSync(source) && !replace) {
        await evaluate(client, `Codecs.project.load(${fs.readFileSync(source, 'utf8')},{path:${JSON.stringify(source)},no_file:true});true`);
        if (process.argv.includes('--fix-joins') && name !== 'VeinsServiceDoor') {
          await evaluate(client, `(()=>{
            const parts=${JSON.stringify(parts)};
            for(const cube of Cube.all){
              const part=parts.find(p=>p.name===cube.name);
              if(!part)throw new Error('Unknown edited cube '+cube.name);
              if(Project.name==='VeinsArrivalRoom'&&cube.name.startsWith('Door recess '))cube.to[0]=-3.5*16;
              if(Project.name==='VeinsDryConnector'){
                if(cube.from[0]!==0&&cube.from[0]!==8)throw new Error('Preserve manually edited connector '+cube.name);
                cube.from[0]=8;
              }
              const tx=(part.material%4)*256,ty=Math.floor(part.material/4)*256;
              for(const[side,face]of Object.entries(cube.faces)){
                const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];
                face.uv=[tx,ty,tx+Math.min(255,(cube.to[axes[0]]-cube.from[axes[0]])*2),ty+Math.min(255,(cube.to[axes[1]]-cube.from[axes[1]])*2)];
              }
            }
            if(Project.name==='VeinsDryConnector'){
              const all=Mesh.all.flatMap(mesh=>Object.values(mesh.vertices));const min=Math.min(...all.map(v=>v[0]));
              if(Math.abs(min)<.0001){for(const mesh of Mesh.all)for(const point of Object.values(mesh.vertices))point[0]=8+point[0]*3/3.5;}
              else if(Math.abs(min-8)>.0001)throw new Error('Preserve manually edited connector vault');
              for(const mesh of Mesh.all)for(const face of Object.values(mesh.faces)){
                const keys=face.getSortedVertices(),p=keys.map(key=>mesh.vertices[key]),previous=Object.values(face.uv);
                const tx=Math.floor(Math.min(...previous.map(uv=>uv[0]))/256)*256,ty=Math.floor(Math.min(...previous.map(uv=>uv[1]))/256)*256;
                const distance=(a,b)=>Math.hypot(...a.map((v,i)=>v-b[i]))*2;
                const width=Math.min(255,distance(p[0],p[1])),height=Math.min(255,distance(p[1],p[2]));
                keys.forEach((key,i)=>face.uv[key]=[tx+(i===1||i===2?width:0),ty+(i>=2?height:0)]);
              }
            }return true;
          })()`);
        }
      } else {
        await evaluate(client, `(async()=>{
          newProject(Formats.free);Project.name=${JSON.stringify(name)};Project.texture_width=1024;Project.texture_height=512;
          const texture=new Texture({name:'VeinsArrivalPalette.png',uv_width:1024,uv_height:512})
            .fromDataURL(${JSON.stringify('data:image/png;base64,' + image.toString('base64'))}).add(false);
          if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(resolve=>texture.img.addEventListener('load',resolve,{once:true}));
          const group=new Group({name:${JSON.stringify(name)},origin:[0,0,0]}).init();
          for(const item of ${JSON.stringify(parts)}){
            const tx=(item.material%4)*256,ty=Math.floor(item.material/4)*256;
            if(item.vertices){
              const vertices={},byPosition=new Map(),remap=[];
              for(const p of item.vertices){
                const point=p.map(v=>Number((v*16).toFixed(5))),signature=point.join(',');
                if(!byPosition.has(signature)){const key='v'+byPosition.size;byPosition.set(signature,key);vertices[key]=point;}
                remap.push(byPosition.get(signature));
              }
              const mesh=new Mesh({name:item.name,vertices,faces:{}}).addTo(group).init();
              for(const face of item.faces){
                const keys=[...new Set(face.map(i=>remap[i]))],uv={};if(keys.length<3)continue;
                const p=keys.map(key=>mesh.vertices[key]);
                const distance=(a,b)=>Math.hypot(...a.map((v,i)=>v-b[i]))*2;
                const width=Math.min(255,distance(p[0],p[1])),height=Math.min(255,distance(p[1],p[2]));
                const wallFloor=item.wallUvFoundation?Math.max(...p.map(v=>v[1])):Math.min(...p.map(v=>v[1]));
                keys.forEach((key,i)=>uv[key]=[tx+(i===1||i===2?width:0),ty+(item.wallUvAnchor!==undefined?item.wallUvAnchor-(p[i][1]-wallFloor)*2:(i>=2?height:0))]);
                mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv,texture:texture.uuid}));
              }
              const points=Object.values(mesh.vertices),center=[0,1,2].map(k=>points.reduce((s,p)=>s+p[k],0)/points.length);
              for(const face of item.preserveWinding?[]:Object.values(mesh.faces)){
                const p=face.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(k=>p.reduce((s,v)=>s+v[k],0)/p.length);
                if(face.getNormal(true).reduce((s,v,k)=>s+v*(mid[k]-center[k]),0)<-1e-5)face.vertices.reverse();
              }
            }else{
              const cube=new Cube({name:item.name,from:item.from.map(v=>v*16),to:item.to.map(v=>v*16),autouv:0,box_uv:false}).addTo(group).init();
              for(const [side,face]of Object.entries(cube.faces)){
                const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];
                face.texture=!item.visibleFace||side===item.visibleFace?texture.uuid:null;face.uv=[tx,ty,tx+Math.min(255,(item.to[axes[0]]-item.from[axes[0]])*32),ty+Math.min(255,(item.to[axes[1]]-item.from[axes[1]])*32)];
                // Wall grain follows a shared floor datum, not the varying lintel/vault height.
                if(item.wallUvAnchor!==undefined&&side!=='up'&&side!=='down'){
                  face.uv[1]=ty+item.wallUvAnchor-item.to[1]*32;
                  face.uv[3]=ty+item.wallUvAnchor-item.from[1]*32;
                }
              }
            }
          }return true;
        })()`);
      }
      const expression = `(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);
        const out=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name + '.mtl')}});
        return {project:Codecs.project.compile({absolute_paths:false}),obj:out.obj,mtl:out.mtl,elements:Outliner.elements.length,version:Blockbench.version};})()`;
      const out = await evaluate(client, expression);
      await evaluate(client, `(async()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});
        for(const texture of Texture.all)if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(resolve=>texture.img.addEventListener('load',resolve,{once:true}));return true;})()`);
      const round = await evaluate(client, expression);
      const a = out.obj.trim().split(/\s+/), b = round.obj.trim().split(/\s+/);
      if (a.length !== b.length || !a.every((v, i) => v === b[i] || Number.isFinite(+v) && Number.isFinite(+b[i]) && Math.abs(+v - +b[i]) < 1e-8))
        throw new Error('Native round-trip mismatch: ' + name);
      if (!fs.existsSync(source) || replace || process.argv.includes('--fix-joins')) fs.writeFileSync(source, JSON.stringify(JSON.parse(out.project), null, 2) + '\n');
      fs.writeFileSync(path.join(folder, 'Exports', name + '.obj'), out.obj + '\n');
      fs.writeFileSync(path.join(folder, 'Exports', name + '.mtl'), out.mtl.split('\n').map(line => line.startsWith('map_Kd ') ? 'map_Kd ../Textures/VeinsArrivalPalette.png' : line).join('\n') + '\n');
      report.push({ name, version: out.version, elements: out.elements, nativeRoundtrip: true });
    }
    if (kitFile) fs.writeFileSync(path.join(folder, kitFile), JSON.stringify({ canonical: true, units: 'metres', modules: report }, null, 2) + '\n');
    console.log(JSON.stringify(report));
  } finally { await evaluate(client, 'Project.saved=true;true').catch(() => {}); client.close(); }
}
module.exports = { models, authorModels, box, wall, vault, faces };
if (require.main === module) authorModels().catch(error => { console.error(error); process.exitCode = 1; });
