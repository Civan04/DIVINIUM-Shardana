// Native Blockbench authoring/export; only connects to the isolated session on 9333.
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const {spawn,execFileSync} = require('node:child_process');
const { PNG } = require('pngjs');
const { connect } = require('./create-c1-blockbench-pilot.cjs');
const folder = path.resolve(__dirname, '../../Assets/Art/Environment/Chapter01/Cells');
const names = ['CellsBed', 'CellsBowl', 'CellsChains', 'CellsDeposit', 'CellsWeight', 'CellsWallLamp', 'CellsInscriptions', 'CellsCorridorDoor'];
const bands = { stone: [0,0], bronze: [85,0], wood: [170,0], cloth: [0,128], ceramic: [85,128], light: [170,128] };

function texture() {
  const png = new PNG({width:256,height:256});
  const colors = [[60,68,66],[140,111,73],[88,78,66],[91,111,105],[135,141,127],[225,218,181]];
  for (let y=0;y<256;y++) for(let x=0;x<256;x++) {
    const color = colors[Math.min(2,Math.floor(x/85))+(y>=128?3:0)];
    const seed = (x*13+y*19+x*y*3)%97;
    const shade = seed===0 ? -9 : seed===96 ? 7 : 0;
    png.data.set([...color.map(v=>v+shade),255],(y*256+x)*4);
  }
  return PNG.sync.write(png);
}
function box(name, from, to, material='bronze', rotation=null, origin=[0,0,0]) {
  return {name,from,to,material,rotation,origin};
}
function ring(name,x,y,z,halfX,halfZ,thickness=.03125, yaw=0) {
  return [
    box(name+' front',[x-halfX,y,z-halfZ],[x+halfX,y+thickness,z-halfZ+thickness],'bronze',[0,yaw,0],[x,y,z]),
    box(name+' back',[x-halfX,y,z+halfZ-thickness],[x+halfX,y+thickness,z+halfZ],'bronze',[0,yaw,0],[x,y,z]),
    box(name+' left',[x-halfX,y,z-halfZ],[x-halfX+thickness,y+thickness,z+halfZ],'bronze',[0,yaw,0],[x,y,z]),
    box(name+' right',[x+halfX-thickness,y,z-halfZ],[x+halfX,y+thickness,z+halfZ],'bronze',[0,yaw,0],[x,y,z])
  ];
}
function model(name) {
  if(name==='CellsCorridorDoor') {
    const b=[];
    for(let i=0;i<8;i++) b.push(box('Timber door plank '+(i+1),[-1.6+i*.4,0,-.0625],[-1.6+(i+1)*.4,2.7,.0625],'wood'));
    for(const y of [.25,2.3]) for(let i=0;i<4;i++) b.push(box('Bronze cross rail '+y+' '+i,
      [-1.6+i*.8,y,-.09375],[-1.6+(i+1)*.8,y+.125,.09375],'bronze'));
    b.push(box('Door grip',[-.125,1.2,-.15625],[.125,1.45,-.09375],'bronze'));
    return b;
  }
  if(name==='CellsBed') {
    const b=[box('Wooden frame',[-.4375,.1875,-1],[.4375,.28125,1],'wood'),
      box('Folded mattress',[-.40625,.28125,-.9375],[.40625,.40625,.9375],'cloth'),
      box('Head fold',[-.375,.40625,.5625],[.375,.46875,.875],'cloth')];
    for(const x of [-.34375,.34375]) for(const z of [-.84375,.84375])
      b.push(box('Bed foot',[x-.0625,0,z-.0625],[x+.0625,.1875,z+.0625],'wood'));
    return b;
  }
  if(name==='CellsBowl') {
    const b=[box('Bowl base',[-.125,0,-.125],[.125,.03125,.125],'ceramic')];
    for(let i=0;i<8;i++) b.push(box('Octagonal ceramic rim '+i,[-.078125,.03125,.125],[.078125,.15625,.15625],
      'ceramic',[0,i*45,0],[0,0,0]));
    return b;
  }
  if(name==='CellsChains') {
    const b=[];
    for(let i=0;i<6;i++) b.push(...ring('Chain link '+i,(i-2.5)*.125,.015625,Math.sin(i)*.0625,.109375,.0625,.03125,i%2?20:-20));
    b.push(box('Chain fastening',[.34375,0,-.09375],[.4375,.09375,.09375]));
    return b;
  }
  if(name==='CellsDeposit') return [
    box('Stone deposit base',[-.375,0,-.25],[.375,.5,.25],'stone'),
    box('Wooden tray',[-.4375,.5,-.3125],[.4375,.53125,.3125],'wood'),
    box('Tray rear edge',[-.4375,.53125,.25],[.4375,.625,.3125],'wood'),
    box('Tray left edge',[-.4375,.53125,-.3125],[-.375,.625,.3125],'wood'),
    box('Tray right edge',[.375,.53125,-.3125],[.4375,.625,.3125],'wood'),
    box('Unclaimed cloth',[-.3125,.53125,.03125],[-.09375,.59375,.1875],'cloth')];
  if(name==='CellsWeight') return [
    box('Salt marked bronze base',[-.09375,0,-.09375],[.09375,.03125,.09375]),
    box('Inscribed bronze body',[-.078125,.03125,-.078125],[.078125,.125,.078125]),
    box('First tactile cut',[-.046875,.125,-.046875],[-.03125,.128,.046875],'stone'),
    box('Second tactile cut',[0,.125,-.046875],[.015625,.128,.046875],'stone')];
  if(name==='CellsWallLamp') return [
    box('Bronze wall plate',[-.15625,0,-.03125],[.15625,.625,0]),
    box('Lower bracket',[-.09375,.09375,-.15625],[.09375,.15625,0]),
    box('Matte light inset',[-.0625,.1875,-.125],[.0625,.4375,-.03125],'light'),
    box('Shield cap',[-.125,.4375,-.15625],[.125,.5,0])];
  if(name==='CellsInscriptions') {
    const b=[box('Incised stone patch',[-.25,0,-.03125],[.25,.5,0],'stone')];
    for(let i=0;i<5;i++) b.push(box('Interrupted tally '+i,[-.1875+i*.078125,.15625,-.033],[-.171875+i*.078125,.34375, -.03125],'wood'));
    return b;
  }
  throw new Error('Unknown Cells prop: '+name);
}

async function evaluate(client, expression) {
  const result=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});
  if(result.exceptionDetails) throw new Error(JSON.stringify(result.exceptionDetails));
  return result.result.value;
}
function saveExport(name, output, textureName, saveSource) {
  for(const dir of ['Sources','Exports','Textures']) fs.mkdirSync(path.join(folder,dir),{recursive:true});
  if(saveSource) fs.writeFileSync(path.join(folder,'Sources',name+'.bbmodel'),JSON.stringify(JSON.parse(output.project),null,2)+'\n');
  fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),output.obj+'\n');
  fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),output.mtl.split('\n').map(line=>
    line.startsWith('map_Kd ')?'map_Kd ../Textures/'+textureName+'.png':line).join('\n')+'\n');
}
function sameGeometry(first, second) {
  const a=first.trim().split(/\s+/),b=second.trim().split(/\s+/);
  return a.length===b.length && a.every((value,i)=>value===b[i] ||
    (Number.isFinite(Number(value)) && Number.isFinite(Number(b[i])) && Math.abs(Number(value)-Number(b[i]))<1e-9));
}
async function exportProject(client, name) {
  return evaluate(client,`(() => { Canvas.updateAll();scene.updateMatrixWorld(true);
    const e=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}});
    return {version:Blockbench.version,project:Codecs.project.compile({absolute_paths:false}),obj:e.obj,mtl:e.mtl,cubes:Cube.all.length}; })()`);
}
async function load(client, project) {
  await evaluate(client,`(async () => { Codecs.project.load(${JSON.stringify(project)},{path:'source.bbmodel',no_file:true});
    for(const t of Texture.all) if(!t.img.complete || !t.img.naturalWidth) await new Promise((resolve,reject)=>{
      t.img.addEventListener('load',resolve,{once:true});t.img.addEventListener('error',reject,{once:true});});
    await new Promise(resolve=>setTimeout(resolve,100)); return true; })()`);
}
async function main() {
  let application,client;
  try {
  if(process.argv.includes('--launch')) {
    let occupied=false;
    try {occupied=(await fetch('http://127.0.0.1:9333/json/list')).ok;}catch{}
    if(occupied) throw new Error('Port 9333 is already in use; refusing to attach to or close another Blockbench session.');
    const installation=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    const profile=fs.mkdtempSync(path.join(os.tmpdir(),'divinium-cells-blockbench-'));
    application=spawn(path.join(installation,'files/bin/Blockbench/blockbench'),[
      '--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader',
      '--remote-debugging-port=9333','--user-data-dir='+profile],{stdio:['ignore','ignore','inherit']});
    let ready=false;
    for(let attempt=0;attempt<80;attempt++) {
      if(application.exitCode!==null) throw new Error('Isolated Blockbench exited before authoring.');
      try {const tabs=await(await fetch('http://127.0.0.1:9333/json/list')).json();if(tabs.some(t=>t.url.endsWith('/index.html'))){ready=true;break;}}catch{}
      await new Promise(resolve=>setTimeout(resolve,250));
    }
    // On a clean profile the native API exists before the Vue editor is mounted.
    await new Promise(resolve=>setTimeout(resolve,3000));
    if(!ready) {application.kill();throw new Error('Blockbench debug endpoint did not become ready.');}
  }
  client=await connect();
    for(let attempt=0;attempt<80;attempt++) {
      const ready=await evaluate(client,"typeof Blockbench!=='undefined' && typeof Codecs!=='undefined' && typeof newProject==='function' && !!Interface.tab_bar");
      if(ready) break;
      if(attempt===79) throw new Error('Blockbench editor did not mount: '+await evaluate(client,"document.body.innerText.slice(0,3500)"));
      await new Promise(resolve=>setTimeout(resolve,250));
    }
    const png=texture();
    for(const name of names) {
      const source=path.join(folder,'Sources',name+'.bbmodel');
      if(fs.existsSync(source)) {
        if(!process.argv.includes('--export-existing') && !process.argv.includes('--refresh-palette')) { console.log(name+': existing canonical source preserved.');continue; }
        await load(client,JSON.parse(fs.readFileSync(source,'utf8')));
        if(process.argv.includes('--refresh-palette')) await evaluate(client,`(async () => {
          const t=Texture.all[0];t.fromDataURL(${JSON.stringify('data:image/png;base64,'+png.toString('base64'))});
          await new Promise(resolve=>setTimeout(resolve,150));
          for(const c of Cube.all) for(const [dir,face] of Object.entries(c.faces)) {
            const tile=${JSON.stringify(bands)}[c.parent.name];if(!tile) throw new Error('Unknown material group: '+c.parent.name);
            const size=c.to.map((v,i)=>(v-c.from[i])/16),axes=dir==='up'||dir==='down'?[0,2]:dir==='east'||dir==='west'?[2,1]:[0,1];
            face.uv=[tile[0]+4,tile[1]+4,tile[0]+4+size[axes[0]]*32,tile[1]+4+size[axes[1]]*32];face.texture=t.uuid;
          }
          return true; })()`);
      } else {
        const blocks=model(name);
        await evaluate(client,`(async () => { newProject('free');Project.name=${JSON.stringify(name)};
          Project.texture_width=256;Project.texture_height=256;settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';
          const texture=new Texture({name:'CellsPropsPalette.png',uv_width:256,uv_height:256})
            .fromDataURL(${JSON.stringify('data:image/png;base64,'+png.toString('base64'))}).add(false);
          if(!texture.img.complete || !texture.img.naturalWidth) await new Promise((resolve,reject)=>{
            texture.img.addEventListener('load',resolve,{once:true});texture.img.addEventListener('error',reject,{once:true});});
          await new Promise(resolve=>setTimeout(resolve,100));
          const groups={};
          for(const b of ${JSON.stringify(blocks)}) {
            if(!groups[b.material]) groups[b.material]=new Group({name:b.material,origin:[0,0,0]}).init();
            const cube=new Cube({name:b.name,from:b.from.map(v=>v*16),to:b.to.map(v=>v*16),
              origin:b.origin.map(v=>v*16),rotation:b.rotation||[0,0,0],box_uv:false,autouv:0}).addTo(groups[b.material]).init();
            const size=b.to.map((v,i)=>v-b.from[i]);
            for(const [dir,face] of Object.entries(cube.faces)) {
              const axes=dir==='up'||dir==='down'?[0,2]:dir==='east'||dir==='west'?[2,1]:[0,1];
              const tile=${JSON.stringify(bands)}[b.material];face.uv=[tile[0]+4,tile[1]+4,tile[0]+4+size[axes[0]]*32,tile[1]+4+size[axes[1]]*32];face.texture=texture.uuid;
            }
          }
          Canvas.updateAll();return Cube.all.length; })()`);
      }
      const output=await exportProject(client,name);
      saveExport(name,output,'CellsPropsPalette',!fs.existsSync(source)||process.argv.includes('--refresh-palette'));
      await load(client,JSON.parse(output.project));
      const reopened=await exportProject(client,name);
      if(!sameGeometry(reopened.obj,output.obj) || reopened.cubes!==output.cubes) throw new Error(name+': native round trip differs.');
      console.log(name+': Blockbench '+output.version+', '+output.cubes+' editable cubes, source/export verified.');
    }
    const texturePath=path.join(folder,'Textures/CellsPropsPalette.png');
    if(!fs.existsSync(texturePath)||process.argv.includes('--refresh-palette')) fs.writeFileSync(texturePath,png);
    if(process.argv.includes('--fit-gate')) {
      const name='CellsGate2';const source=path.join(folder,'Sources',name+'.bbmodel');
      await load(client,JSON.parse(fs.readFileSync(source,'utf8')));
      const changed=await evaluate(client,`(() => {
        const bars=Cube.all.filter(c=>c.name.startsWith('Bronze bar '));
        const lower=Cube.all.find(c=>c.name==='Lower tie');const upper=Cube.all.find(c=>c.name==='Upper tie');
        if(!lower||!upper||bars.length!==5) throw new Error('Gate is no longer the original five-bar model; inspect it before updating.');
        if(Math.abs((lower.to[0]-lower.from[0])/16-3.2)<.001) return false;
        if(Math.abs((lower.to[0]-lower.from[0])/16-1.8)>.001) throw new Error('Gate was edited; refusing automatic geometry replacement.');
        bars.forEach((c,i)=>{const x=(i-2)*.75;c.from[0]=(x-.046875)*16;c.to[0]=(x+.046875)*16;});
        for(const [i,x] of [-1.125,-.375,.375,1.125].entries()) {
          const c=new Cube({name:'Intermediate bar '+(i+1),from:[(x-.046875)*16,0,-.046875*16],to:[(x+.046875)*16,2.7*16,.046875*16],
            box_uv:false,autouv:0}).addTo(bars[0].parent).init();
        }
        for(const c of [lower,upper]) {c.from[0]=-1.6*16;c.to[0]=1.6*16;}
        for(const c of Cube.all) for(const [dir,face] of Object.entries(c.faces)) {
          const size=c.to.map((v,i)=>(v-c.from[i])/16);const axes=dir==='up'||dir==='down'?[0,2]:dir==='east'||dir==='west'?[2,1]:[0,1];
          face.uv=[8,144,8+size[axes[0]]*32,144+size[axes[1]]*32];face.texture=Texture.all[0].uuid;
        }
        return true; })()`);
      const output=await exportProject(client,name);
      saveExport(name,output,'CellsPalette',changed);
      await load(client,JSON.parse(output.project));
      const reopened=await exportProject(client,name);
      if(!sameGeometry(reopened.obj,output.obj)) throw new Error('Fitted gate source round trip differs.');
      console.log('CellsGate2: canonical source '+(changed?'fitted':'already fits')+' to the 3.2 x 2.7m doorway.');
    }
    await evaluate(client,'Project.saved=true;true');
  } finally {
    if(application) {
      try {if(client) await client.call('Browser.close',{});}catch{}
      if(application.exitCode===null) application.kill();
    }
    client?.close();
  }
}
main().catch(error=>{console.error(error);process.exitCode=1;});
