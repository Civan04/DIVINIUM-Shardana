// Run with Node 22+ and NODE_PATH containing pngjs. Requires an isolated Blockbench
// instance listening on localhost:9333; never attaches to the user's normal profile.
const fs = require('node:fs');
const path = require('node:path');

const root = path.resolve(__dirname, '../..');
const cellsKit = process.argv.includes('--cells-kit');
const folder = path.join(root, 'Assets/Art/Environment/Chapter01', cellsKit ? 'Cells' : 'BlockbenchPilot');
const overwrite = process.argv.includes('--replace-pilot');
const names = cellsKit ? ['CellsWall4', 'CellsWall2', 'CellsPortal4', 'CellsCorner4', 'CellsFloor4', 'CellsFloor4x2', 'CellsGate2']
  : ['CellsWall4', 'CellsPortal4'];
if (require.main === module) for (const name of names) {
  if (!overwrite && fs.existsSync(path.join(folder, 'Sources', name + '.bbmodel')))
    throw new Error('Pilot already exists. Edit it in Blockbench; regeneration requires --replace-pilot.');
}

function paletteTexture(moss = false) {
  const { PNG } = require('pngjs');
  const png = new PNG({ width: 256, height: 256 });
  const stone = cellsKit ? [[59, 67, 66], [64, 73, 71], [48, 56, 55], [76, 85, 81]]
    : [[139, 157, 153], [147, 165, 161], [126, 145, 141], [159, 175, 169]];
  const bronze = [[157, 118, 70], [173, 134, 80], [134, 100, 61], [190, 155, 97]];
  const mossColors = [[66, 86, 54], [75, 96, 61], [50, 71, 43], [89, 108, 67]];
  for (let y = 0; y < 256; y++) for (let x = 0; x < 256; x++) {
    const seed = (x * 17 + y * 31 + x * y * 7) & 63;
    // Quiet stone planes and restrained hammered bronze, not a brick-wall pattern.
    let colors = y < (cellsKit ? 144 : 128) ? stone : bronze;
    if (moss && y < 144) {
      const patch = Math.sin(x / 13) + Math.cos(y / 17) + Math.sin((x + y) / 9);
      if (y > 55 && patch > 1.1 && seed > 7) colors = mossColors;
    }
    const index = seed < 3 ? 2 : seed > 61 ? 3 : ((x >> 4) + (y >> 4)) % 3 === 0 ? 1 : 0;
    const offset = (y * 256 + x) * 4;
    png.data.set([...colors[index], 255], offset);
  }
  return PNG.sync.write(png);
}

function block(name, from, to, bronze = false) { return { name, from, to, bronze }; }
function wall() {
  return [
    block('Continuous stone plane', [-2, .16, -.16], [2, 2.8, .16]),
    block('Stone foot', [-2, 0, -.2], [2, .16, .2]),
    block('Upper stone reveal', [-2, 2.8, -.18], [2, 2.92, .18]),
    block('Stone crown', [-2, 2.92, -.2], [2, 3, .2]),
    block('Low bronze inlay', [-2, .40, -.19], [2, .4625, -.159], true),
    block('High bronze inlay', [-2, 2.60, -.19], [2, 2.6625, -.159], true),
    block('Rear low bronze inlay', [-2, .40, .159], [2, .4625, .19], true),
    block('Rear high bronze inlay', [-2, 2.60, .159], [2, 2.6625, .19], true),
  ];
}
function portal() {
  const blocks = [
    block('Stone lintel', [-2, 2.4, -.20], [2, 2.8, .20]),
    block('Upper stone reveal', [-2, 2.8, -.22], [2, 2.92, .22]),
    block('Stone crown', [-2, 2.92, -.25], [2, 3, .25]),
    block('Lintel bronze inlay', [-2, 2.60, -.235], [2, 2.6625, -.199], true),
    block('Rear lintel bronze inlay', [-2, 2.60, .199], [2, 2.6625, .235], true),
  ];
  for (const [name, x0, x1] of [['Left', -2, -1], ['Right', 1, 2]]) {
    blocks.push(block(name + ' stone pier', [x0, .16, -.20], [x1, 2.4, .20]));
    blocks.push(block(name + ' stone foot', [x0, 0, -.25], [x1, .16, .25]));
    const x = name === 'Left' ? -1.22 : 1.16;
    blocks.push(block(name + ' bronze incision', [x, .40, -.235], [x + .0625, 2.4, -.199], true));
    blocks.push(block(name + ' rear bronze incision', [x, .40, .199], [x + .0625, 2.4, .235], true));
  }
  return blocks;
}

function kitWall(width = 4) {
  return wall().map(b => ({...b, from:[b.from[0] * width/4, b.from[1] > 2 ? b.from[1]+.25 : b.from[1], b.from[2]],
    to:[b.to[0] * width/4, b.to[1] > 2 ? b.to[1]+.25 : b.to[1], b.to[2]]}));
}

function kitPortal() {
  // The existing playable Cells doorway is 3.2m wide and 2.7m tall.
  const h = 2.7;
  const result = [
    block('Stone lintel', [-2,h,-.2], [2,3.05,.2]),
    block('Stone reveal', [-2,3.05,-.18], [2,3.17,.18]),
    block('Stone crown', [-2,3.17,-.2], [2,3.25,.2]),
    block('Lintel inlay', [-2,2.85,-.19], [2,2.9125,-.159], true),
    block('Rear lintel inlay', [-2,2.85,.159], [2,2.9125,.19], true),
  ];
  for (const [name,x0,x1] of [['Left',-2,-1.6],['Right',1.6,2]]) {
    result.push(block(name+' stone jamb',[x0,.16,-.16],[x1,h,.16]));
    result.push(block(name+' stone foot',[x0,0,-.2],[x1,.16,.2]));
    const x = (x0+x1)/2;
    result.push(block(name+' bronze incision',[x-.03125,.4,-.19],[x+.03125,h,-.159],true));
  }
  return result;
}

function kitModel(name) {
  if (name === 'CellsWall4') return kitWall();
  if (name === 'CellsWall2') return kitWall(2);
  if (name === 'CellsPortal4') return kitPortal();
  if (name === 'CellsFloor4' || name === 'CellsFloor4x2') {
    const depth = name === 'CellsFloor4' ? 2 : 1;
    return [block('Stone slab',[-2,-.25,-depth],[2,0,depth])];
  }
  if (name === 'CellsCorner4') {
    const back = kitWall().map(b=>({...b,name:'Back '+b.name,from:[b.from[0],b.from[1],b.from[2]+1.8],to:[b.to[0],b.to[1],b.to[2]+1.8]}));
    const side = kitWall().map(b=>({...b,name:'Return '+b.name,from:[b.from[2]-1.8,b.from[1],b.from[0]],to:[b.to[2]-1.8,b.to[1],b.to[0]]}));
    return [...back,...side];
  }
  if (name === 'CellsGate2') {
    const bars = Array.from({length:5},(_,i)=>block('Bronze bar '+(i+1),[(i-2)*.42-.06,0,-.06],[(i-2)*.42+.06,2.7,.06],true));
    return [...bars,block('Lower tie',[-.9,.3,-.08],[.9,.3625,.08],true),block('Upper tie',[-.9,2.35,-.08],[.9,2.4125,.08],true)];
  }
  throw new Error('Unknown kit module: '+name);
}

async function connect() {
  const tabs = await (await fetch('http://127.0.0.1:9333/json/list')).json();
  const tab = tabs.find(value => value.url.endsWith('/index.html'));
  if (!tab) throw new Error('Blockbench editor not found on the isolated debug port.');
  const ws = new WebSocket(tab.webSocketDebuggerUrl);
  await new Promise((resolve, reject) => {
    ws.addEventListener('open', resolve, { once: true });
    ws.addEventListener('error', reject, { once: true });
  });
  let id = 0;
  const pending = new Map();
  ws.addEventListener('message', event => {
    const value = JSON.parse(event.data);
    const task = pending.get(value.id);
    if (!task) return;
    pending.delete(value.id); clearTimeout(task.timer);
    if (value.error) task.reject(new Error(JSON.stringify(value.error)));
    else task.resolve(value.result);
  });
  return {
    call(method, params) {
      return new Promise((resolve, reject) => {
        const number = ++id;
        const timer = setTimeout(() => { pending.delete(number); reject(new Error(method + ' timed out')); }, 15000);
        pending.set(number, { resolve, reject, timer });
        ws.send(JSON.stringify({ id: number, method, params }));
      });
    },
    close: () => ws.close(),
  };
}

async function main() {
  const client = await connect();
  const png = paletteTexture();
  try {
    for (const name of names) {
      const blocks = cellsKit ? kitModel(name) : name === names[0] ? wall() : portal();
      const result = await client.call('Runtime.evaluate', {
        awaitPromise: true, returnByValue: true,
        expression: `(async () => {
          newProject('free'); Project.name = ${JSON.stringify(name)};
          Project.texture_width = 256; Project.texture_height = 256;
          settings.model_export_scale.value = 16; settings.obj_face_export_mode.value = 'tris';
          const texture = new Texture({name:'CellsPalette.png',uv_width:256,uv_height:256})
            .fromDataURL(${JSON.stringify('data:image/png;base64,' + png.toString('base64'))}).add(false);
          await new Promise((resolve, reject) => {
            if (texture.img.complete && texture.img.naturalWidth) return resolve();
            texture.img.addEventListener('load', resolve, {once:true});
            texture.img.addEventListener('error', reject, {once:true});
          });
          await new Promise((resolve,reject) => {
            let attempts=0; const timer=setInterval(()=>{
              if(texture.width===256 && texture.height===256){clearInterval(timer);resolve();}
              else if(++attempts>100){clearInterval(timer);reject(new Error('Texture metadata not ready'));}
            },20);
          });
          const stone = new Group({name:'Carved stone',origin:[0,0,0]}).init();
          const bronze = new Group({name:'Bronze inlays',origin:[0,0,0]}).init();
          for (const b of ${JSON.stringify(blocks)}) {
            const cube = new Cube({name:b.name,from:b.from.map(v=>v*16),to:b.to.map(v=>v*16),
              box_uv:false,autouv:0,color:b.bronze?5:3}).addTo(b.bronze?bronze:stone).init();
            const size = b.to.map((value,i)=>value-b.from[i]);
            for (const [direction, face] of Object.entries(cube.faces)) {
              const axes = direction === 'up' || direction === 'down' ? [0,2]
                : direction === 'east' || direction === 'west' ? [2,1] : [0,1];
              const y = b.bronze ? 144 : 8;
              face.uv = [8,y,8+size[axes[0]]*32,y+size[axes[1]]*32];
              face.texture = texture.uuid;
            }
          }
          Canvas.updateAll(); scene.updateMatrixWorld(true);
          Preview.selected.loadAnglePreset({projection:'perspective',position:[-75,53,-85],target:[0,23,0]});
          const exported = Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name + '.mtl')}});
          return {version:Blockbench.version,project:Codecs.project.compile({absolute_paths:false}),
            obj:exported.obj,mtl:exported.mtl,cubes:Cube.all.length};
        })()`
      });
      if (result.exceptionDetails) throw new Error(JSON.stringify(result.exceptionDetails));
      const output = result.result.value;
      for (const directory of ['Sources', 'Exports', 'Textures']) fs.mkdirSync(path.join(folder, directory), { recursive: true });
      const model = JSON.parse(output.project);
      // Native embedded texture keeps the source portable, without local absolute paths.
      model.credit = 'Divinium Shardana - Blockbench pilot; 16 units/metre; 32 pixels/metre';
      fs.writeFileSync(path.join(folder, 'Sources', name + '.bbmodel'), JSON.stringify(model, null, 2) + '\n');
      fs.writeFileSync(path.join(folder, 'Exports', name + '.obj'), output.obj + '\n');
      const mtl = output.mtl.split('\n').map(line => line.startsWith('map_Kd ')
        ? 'map_Kd ../Textures/CellsPalette.png' : line).join('\n');
      fs.writeFileSync(path.join(folder, 'Exports', name + '.mtl'), mtl + '\n');
      fs.writeFileSync(path.join(folder, 'Textures', 'CellsPalette.png'), png);
      if (cellsKit) fs.writeFileSync(path.join(folder, 'Textures', 'VeinsMossPalette.png'), paletteTexture(true));
      const reopened = await client.call('Runtime.evaluate', {
        returnByValue: true, awaitPromise: true,
        expression: `(async () => {
          Codecs.project.load(${JSON.stringify(model)}, {path:${JSON.stringify(name + '.bbmodel')},no_file:true});
          for (const t of Texture.all) if (!t.img.complete || !t.img.naturalWidth)
            await new Promise((resolve,reject)=>{t.img.addEventListener('load',resolve,{once:true});t.img.addEventListener('error',reject,{once:true});});
          await new Promise((resolve,reject) => {
            let attempts=0; const timer=setInterval(()=>{
              if(Texture.all[0].width===256 && Texture.all[0].height===256){clearInterval(timer);resolve();}
              else if(++attempts>100){clearInterval(timer);reject(new Error('Reloaded texture metadata not ready'));}
            },20);
          });
          Canvas.updateAll(); scene.updateMatrixWorld(true);
          return {cubes:Cube.all.length,texture:Texture.all[0].img.naturalWidth,obj:Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name + '.mtl')}}).obj};
        })()`
      });
      if (reopened.exceptionDetails) throw new Error(JSON.stringify(reopened.exceptionDetails));
      const roundTrip = reopened.result.value;
      const tokens = value => value.trim().split(/\s+/);
      const originalTokens = tokens(output.obj), reopenedTokens = tokens(roundTrip.obj);
      const identicalGeometry = originalTokens.length === reopenedTokens.length && originalTokens.every((token, i) =>
        token === reopenedTokens[i] || (Number.isFinite(Number(token)) && Number.isFinite(Number(reopenedTokens[i]))
          && Math.abs(Number(token) - Number(reopenedTokens[i])) < 1e-9));
      if (roundTrip.cubes !== blocks.length || roundTrip.texture !== 256 || !identicalGeometry)
        throw new Error(name + ': native source reload/export mismatch (cubes=' + roundTrip.cubes
          + ', texture=' + roundTrip.texture + ', geometry=' + identicalGeometry + ').');
      console.log(name + ': Blockbench ' + output.version + ', ' + output.cubes + ' editable cubes, native OBJ exported.');
    }
  } finally { client.close(); }
}
module.exports = { connect };
if (require.main === module) main().catch(error => { console.error(error); process.exitCode = 1; });
