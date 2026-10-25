// Authors native, editable Blockbench meshes and exports them with Blockbench's OBJ codec.
const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const {spawn, execFileSync} = require('node:child_process');
const {PNG} = require('pngjs');
const {connect} = require('./create-c1-blockbench-pilot.cjs');
const rootArg = process.argv.indexOf('--project');
const root = rootArg >= 0 ? path.resolve(process.argv[rootArg + 1]) : path.resolve(__dirname, '../..');
const folder = path.join(root, 'Assets/Art/Environment/Chapter01/Arena');
const colors = [[177,193,195],[126,151,162],[84,112,123],[164,130,78],[83,163,158],[206,199,173],[40,57,66],[21,36,44]];
const materials = ['stone','slate','shadow','bronze','inlay','paving','recess','water'];
const names = ['ArenaFloorSector','ArenaSeatingSector','ArenaAisle','ArenaUpperWallSector',
  'ArenaGateway','ArenaRib','ArenaOculusSector','ArenaRoyalPlatform','ArenaThrone','ArenaTributeStone','ArenaBreach',
  'ArenaEntranceWallSector','ArenaRoofSector'];
const onlyArg = process.argv.indexOf('--only');
const selected = onlyArg >= 0 ? process.argv[onlyArg + 1].split(',') : names;
if(selected.some(name=>!names.includes(name)))throw new Error('Unknown Arena module selection.');
const rad = degrees => degrees * Math.PI / 180;
const polar = (radius, angle, y) => [Math.sin(rad(angle))*radius,y,Math.cos(rad(angle))*radius];
function box(name, from, to, material='stone', rotation=[0,0,0], origin=[0,0,0]) {
  return {name,from,to,material,rotation,origin};
}
function prism(name, points, bottom, top, material='stone') {
  return {name,material,vertices:[...points.map(p=>[p[0],bottom,p[1]]),...points.map(p=>[p[0],top,p[1]])],
    faces:[[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]]};
}
function ring(name, inner, outer, bottom, top, start, end, material='stone', segments=2) {
  const parts=[];
  for(let i=0;i<segments;i++) {
    const a=start+(end-start)*i/segments,b=start+(end-start)*(i+1)/segments;
    parts.push(prism(name+' '+i,[polar(inner,a,0),polar(outer,a,0),polar(outer,b,0),polar(inner,b,0)]
      .map(p=>[p[0],p[2]]),bottom,top,material));
  }
  return parts;
}
function entranceRecess() {
  const parts=[box('Unlit access recess',[-.98,0,.43],[.98,2.6,1.7],'recess')];
  for(let i=0;i<8;i++) {
    const a=rad(-90+i*22.5),b=rad(-90+(i+1)*22.5);
    const front=[[0,2.6,.43],[Math.sin(a)*.98,2.6+Math.cos(a)*.98,.43],
      [Math.sin(b)*.98,2.6+Math.cos(b)*.98,.43]];
    parts.push({name:'Unlit arch backing '+i,material:'recess',
      vertices:[...front,...front.map(p=>[p[0],p[1],1.7])],
      faces:[[0,2,1],[3,4,5],[0,1,4,3],[1,2,5,4],[2,0,3,5]]});
  }
  return parts;
}
function model(name) {
  const parts=[];
  if(name==='ArenaFloorSector') {
    const rings=[[1.15,4.4,'paving'],[4.4,4.48,'inlay'],[4.48,9.7,'paving'],[9.7,9.8,'bronze'],
      [9.8,15.3,'paving'],[15.3,15.4,'inlay'],[15.4,29.2,'paving']];
    for(const [a,b,material] of rings) parts.push(...ring('Ground ring',a,b,-.35,0,-7.5,7.5,material,3));
  } else if(name==='ArenaSeatingSector') {
    parts.push(...ring('Perimeter plinth',16,16.65,-.35,.7,-6,6,'slate',3));
    parts.push(...ring('Bronze parapet cap',16.05,16.65,.7,.78,-6,6,'bronze',3));
    for(let row=0;row<10;row++) {
      const a=16.65+row*1.06,b=a+1.06,y=.45+row*.45;
      parts.push(...ring('Terrace '+row,a,b,-.35,y,-6,6,row%2?'slate':'stone',3));
      parts.push(...ring('Seat lip '+row,a+.4,b-.1,y,y+.18,-6,6,'stone',3));
    }
    parts.push(...ring('Upper walkway',27.25,28.4,-.35,4.5,-6,6,'slate',3));
  } else if(name==='ArenaAisle') {
    parts.push(box('Arena access landing',[-.8,-.35,16],[.8,0,16.65],'paving'));
    for(let step=0;step<20;step++) {
      const a=16.65+step*.53,y=.225+step*.225;
      parts.push(box('Public stair '+step,[-.8,-.35,a],[.8,y,a+.53],step%2?'slate':'stone'));
    }
    parts.push(box('Landing',[-.8,-.35,27.25],[.8,4.5,28.4],'slate'));
  } else if(name==='ArenaUpperWallSector') {
    parts.push(...ring('Arcade backing',28.4,29.2,-.35,8.5,-7.5,7.5,'stone',3));
    parts.push(...ring('Entablature',28.1,29.45,8.5,8.9,-7.5,7.5,'slate',3));
    parts.push(...ring('Crown inlay',28.05,29.5,8.9,9,-7.5,7.5,'bronze',3));
    for(const angle of [-7.5,7.5]) {
      const p=polar(28,angle,0);
      parts.push(box('Arcade pilaster',[p[0]-.3,4.5,p[2]-.35],[p[0]+.3,8.5,p[2]+.35],'slate',[0,angle,0],p));
    }
  } else if(name==='ArenaEntranceWallSector') {
    const cut=Math.asin(.95/28.4)*180/Math.PI;
    parts.push(...ring('Wall below public entrance',28.4,29.2,-.35,4.5,-7.5,7.5,'stone',3));
    parts.push(...ring('Entrance left wall',28.4,29.2,4.5,8.2,-7.5,-cut,'stone',2));
    parts.push(...ring('Entrance right wall',28.4,29.2,4.5,8.2,cut,7.5,'stone',2));
    parts.push(...ring('Wall above arch',28.4,29.2,8.2,8.5,-7.5,7.5,'stone',3));
    parts.push(...ring('Entablature',28.1,29.45,8.5,8.9,-7.5,7.5,'slate',3));
    parts.push(...ring('Crown inlay',28.05,29.5,8.9,9,-7.5,7.5,'bronze',3));
    for(let i=0;i<8;i++) {
      const a=rad(-90+i*22.5),b=rad(-90+(i+1)*22.5);
      const x0=Math.sin(a)*.95,x1=Math.sin(b)*.95,y0=7.1+Math.cos(a)*.95,y1=7.1+Math.cos(b)*.95;
      const front=x=>Math.sqrt(28.4*28.4-x*x),back=x=>Math.sqrt(29.2*29.2-x*x);
      parts.push({name:'Wall over curved opening '+i,material:'stone',
        vertices:[[x0,y0,front(x0)],[x1,y1,front(x1)],[x1,8.2,front(x1)],[x0,8.2,front(x0)],
          [x0,y0,back(x0)],[x1,y1,back(x1)],[x1,8.2,back(x1)],[x0,8.2,back(x0)]],
        faces:[[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]]});
    }
    for(const angle of [-7.5,7.5]) {
      const p=polar(28,angle,0);
      parts.push(box('Arcade pilaster',[p[0]-.3,4.5,p[2]-.35],[p[0]+.3,8.5,p[2]+.35],'slate',[0,angle,0],p));
    }
  } else if(name==='ArenaGateway') {
    for(const side of [-1,1]) {
      parts.push(box('Gateway pier',[side*1.25-.3,0,-.45],[side*1.25+.3,2.65,.45],'stone'));
      parts.push(box('Gateway base',[side*1.25-.4,0,-.55],[side*1.25+.4,.25,.55],'slate'));
    }
    for(let i=0;i<8;i++) {
      const a=rad(-90+i*22.5),b=rad(-90+(i+1)*22.5);
      const v=[[Math.sin(a)*.95,2.6+Math.cos(a)*.95,-.45],[Math.sin(a)*1.55,2.6+Math.cos(a)*1.55,-.45],
        [Math.sin(b)*1.55,2.6+Math.cos(b)*1.55,-.45],[Math.sin(b)*.95,2.6+Math.cos(b)*.95,-.45]];
      parts.push({name:'Arch voussoir '+i,material:i===3||i===4?'bronze':'stone',
        vertices:[...v,...v.map(p=>[p[0],p[1],.45])],faces:[[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]]});
    }
    parts.push(...entranceRecess());
  } else if(name==='ArenaRib') {
    const points=[[28.4,8.8],[26,10.8],[22.8,12.9],[19,14.6],[14.5,15.8],[8,16.3]];
    for(let i=0;i<points.length-1;i++) {
      const [z0,y0]=points[i],[z1,y1]=points[i+1];
      parts.push({name:'Structural rib '+i,material:'stone',vertices:[[-.35,y0,z0],[.35,y0,z0],[.35,y0+.65,z0],[-.35,y0+.65,z0],
        [-.35,y1,z1],[.35,y1,z1],[.35,y1+.65,z1],[-.35,y1+.65,z1]],
        faces:[[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]]});
    }
  } else if(name==='ArenaRoofSector') {
    const points=[[29.25,8.8],[28.4,8.8],[26,10.8],[22.8,12.9],[19,14.6],[14.5,15.8],[8,16.3]];
    for(let band=0;band<points.length-1;band++)for(let slice=0;slice<6;slice++) {
      const [outer,y0]=points[band],[inner,y1]=points[band+1],a=slice*5,b=(slice+1)*5;
      const bottom=[polar(inner,a,y1+.16),polar(outer,a,y0+.16),polar(outer,b,y0+.16),polar(inner,b,y1+.16)];
      parts.push({name:'Vault panel '+band+'-'+slice,material:'slate',
        vertices:[...bottom,...bottom.map(p=>[p[0],p[1]+.22,p[2]])],
        faces:[[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]]});
    }
  } else if(name==='ArenaOculusSector') {
    parts.push(...ring('Open sky oculus',7.65,8.45,16.25,16.9,-7.5,7.5,'stone',3));
    parts.push(...ring('Oculus bronze rim',7.6,7.7,16.24,16.91,-7.5,7.5,'bronze',3));
  } else if(name==='ArenaRoyalPlatform') {
    parts.push(box('Court podium',[-5,0,-1],[5,3.6,5.5],'slate'));
    parts.push(box('Court pavement',[-5.2,3.6,-1.2],[5.2,3.75,5.7],'stone'));
    for(let i=0;i<16;i++) parts.push(box('Royal stair '+i,[-2.4,0,-8.4+i*.45],[2.4,(i+1)*.225,-7.95+i*.45],'stone'));
    parts.push(box('Royal rear screen',[-5,3.75,5],[5,7.7,5.5],'slate'));
    for(const x of [-4.7,-3.3,3.3,4.7]) {
      parts.push(box('Column plinth',[x-.32,3.75,-.5],[x+.32,4.05,.14],'stone'));
      parts.push(box('Royal column',[x-.23,4.05,-.41],[x+.23,7.8,.05],'stone'));
      parts.push(box('Column capital',[x-.38,7.8,-.56],[x+.38,8.05,.2],'bronze'));
    }
    parts.push(box('Canopy fascia',[-5.5,8.05,-1],[5.5,8.4,5.8],'stone'));
    parts.push(box('Canopy inlay',[-5.5,8.1,-1.04],[5.5,8.18,-1],'inlay'));
    parts.push(box('Lower pediment',[-4.7,8.4,-.9],[4.7,8.65,5.5],'slate'));
    parts.push(box('Upper pediment',[-3.4,8.65,-.8],[3.4,8.9,5.4],'stone'));
    for(const x of [-4.8,4.8]) parts.push(box('Court balustrade',[x-.14,3.75,-1],[x+.14,4.45,4.8],'bronze'));
  } else if(name==='ArenaThrone') {
    parts.push(box('Throne foot',[-.8,0,-.65],[.8,.15,.65],'slate'));
    parts.push(box('Throne seat',[-.6,.52,-.5],[.6,.65,.5],'stone'));
    for(const x of [-.48,.34]) for(const z of [-.38,.24])
      parts.push(box('Throne leg',[x,.15,z],[x+.14,.52,z+.14],'stone'));
    parts.push(box('Throne back',[-.66,.65,.4],[.66,2.6,.68],'stone'));
    parts.push(box('Back inset',[-.48,.8,.36],[.48,2.35,.4],'inlay'));
    for(const x of [-.66,.52]) parts.push(box('Throne arm',[x,.65,-.56],[x+.14,1.15,.52],'bronze'));
    parts.push(box('Throne crown',[-.8,2.6,.3],[.8,2.76,.76],'bronze'));
  } else if(name==='ArenaTributeStone') {
    parts.push(...ring('Tribute base',.001,1.8,0,.12,-180,180,'slate',32));
    parts.push(...ring('Tribute step',.001,1.35,.12,.24,-180,180,'stone',32));
    parts.push({name:'Faceted Tribute monolith',material:'stone',vertices:[[-.55,.24,-.4],[-.55,.24,.4],[.55,.24,.4],[.55,.24,-.4],
      [-.45,3.2,-.32],[-.45,3.2,.32],[.45,3.65,.32],[.45,3.65,-.32]],
      faces:[[3,2,1,0],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]]});
    for(let i=0;i<4;i++) parts.push(box('Engraved vow '+i,[-.3+i*.17,.9+i*.15,-.405],[-.268+i*.17,2.5-i*.12,-.39],'inlay'));
    for(const y of [1.35,2]) parts.push(box('Bronze vow crossing',[-.32,y,-.41],[.32,y+.035,-.398],'bronze'));
  } else if(name==='ArenaBreach') {
    parts.push(...ring('Broken shaft',1.06,1.15,-2.7,-.02,-180,180,'recess',32));
    parts.push(...ring('Dark water below',.001,1.14,-2.75,-2.73,-180,180,'water',32));
  } else throw new Error('Unknown module '+name);
  return parts;
}
function texture() {
  const png=new PNG({width:256,height:128});
  for(let y=0;y<128;y++) for(let x=0;x<256;x++) {
    const tile=(x>>6)+(y>>6)*4,seed=(x*13+y*17)%101,shade=seed===0?-5:seed===100?4:0;
    png.data.set([...colors[tile].map(v=>v+shade),255],(y*256+x)*4);
  }
  return PNG.sync.write(png);
}
async function evaluate(client,expression) {
  const result=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});
  if(result.exceptionDetails) throw new Error(JSON.stringify(result.exceptionDetails));
  return result.result.value;
}
async function exportNative(client,name) {
  return evaluate(client,`(() => { Canvas.updateAll();scene.updateMatrixWorld(true);
    const result=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}});
    return {project:Codecs.project.compile({absolute_paths:false}),obj:result.obj,mtl:result.mtl,
      version:Blockbench.version,elements:Outliner.elements.length}; })()`);
}
async function load(client,project) {
  await evaluate(client,`(async () => { Codecs.project.load(${JSON.stringify(project)},{path:'source.bbmodel',no_file:true});
    for(const t of Texture.all) if(!t.img.complete||!t.img.naturalWidth) await new Promise((resolve,reject)=>{
      t.img.addEventListener('load',resolve,{once:true});t.img.addEventListener('error',reject,{once:true});});
    await new Promise(resolve=>setTimeout(resolve,100));return true; })()`);
}
async function checkWinding(client,repair) {
  return evaluate(client,`(() => {
    let reversed=0,faces=0;
    for(const mesh of Mesh.all) {
      const vertices=Object.values(mesh.vertices),center=[0,1,2].map(k=>vertices.reduce((sum,v)=>sum+v[k],0)/vertices.length);
      for(const face of Object.values(mesh.faces)) {
        if(face.vertices.length<3)throw new Error('Non-surface face in '+mesh.name);
        const points=face.getSortedVertices().map(key=>mesh.vertices[key]);
        const normal=face.getNormal(true),mid=[0,1,2].map(k=>points.reduce((sum,v)=>sum+v[k],0)/points.length);
        const dot=normal.reduce((sum,v,k)=>sum+v*(mid[k]-center[k]),0);
        if(dot < -1e-5) {
          if(!${JSON.stringify(repair)})throw new Error('Inward face in '+mesh.name);
          face.vertices.reverse();reversed++;
        }
        faces++;
      }
    }
    return {faces,reversed};
  })()`);
}
async function fitEntranceRecess(client) {
  return evaluate(client,`(() => {
    const data=${JSON.stringify(entranceRecess())},base=Cube.all.find(c=>c.name==='Unlit access recess');
    if(!base)throw new Error('Missing canonical entrance recess.');
    const quantize=n=>Number((n*16).toFixed(5));
    const from=data[0].from.map(quantize),to=data[0].to.map(quantize);
    let changed=JSON.stringify(base.from)!==JSON.stringify(from)||JSON.stringify(base.to)!==JSON.stringify(to);
    base.from=from;base.to=to;
    const texture=Texture.all[0];
    for(const item of data.slice(1)) {
      if(Mesh.all.some(m=>m.name===item.name))continue;
      const group=new Group({name:item.name,origin:[0,0,0]}).init();
      const vertices=Object.fromEntries(item.vertices.map((p,i)=>['v'+i,p.map(quantize)]));
      const mesh=new Mesh({name:item.name,vertices,faces:{}}).addTo(group).init();
      for(const indices of item.faces) {
        const keys=indices.map(i=>'v'+i),uv={};
        keys.forEach((key,i)=>{uv[key]=[130+(i===1||i===2?56:0),66+(i>=2?56:0)];});
        mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv,texture:texture.uuid}));
      }
      changed=true;
    }
    return changed;
  })()`);
}
async function main() {
  let app,client;
  try {
    let occupied=false;try{occupied=(await fetch('http://127.0.0.1:9333/json/list')).ok;}catch{}
    if(occupied) throw new Error('Port 9333 already in use; refusing to modify another session.');
    const installation=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(installation,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader',
      '--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+fs.mkdtempSync(path.join(os.tmpdir(),'divinium-arena-'))],
      {stdio:['ignore','ignore','inherit']});
    for(let i=0;i<100;i++) {
      try {const tabs=await(await fetch('http://127.0.0.1:9333/json/list')).json();if(tabs.some(t=>t.url.endsWith('/index.html')))break;}catch{}
      if(app.exitCode!==null)throw new Error('Blockbench exited.');
      await new Promise(resolve=>setTimeout(resolve,250));
    }
    client=await connect();
    for(let i=0;i<100;i++) {
      if(await evaluate(client,"typeof Mesh==='function'&&typeof newProject==='function'&&!!Interface.tab_bar"))break;
      if(i===99)throw new Error('Blockbench failed to mount.');
      await new Promise(resolve=>setTimeout(resolve,250));
    }
    // A fresh profile can still be mounting the editor after the API becomes visible.
    await new Promise(resolve=>setTimeout(resolve,3000));
    for(const directory of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,directory),{recursive:true});
    const png=texture();
    const texturePath=path.join(folder,'Textures/ArenaPalette.png');
    if(!fs.existsSync(texturePath))fs.writeFileSync(texturePath,png);
    const manifest=path.join(folder,'ArenaKit.json');
    const previous=fs.existsSync(manifest)?JSON.parse(fs.readFileSync(manifest,'utf8')).modules:[];
    const reports=new Map(previous.map(report=>[report.name,report]));
    for(const name of selected) {
      const source=path.join(folder,'Sources',name+'.bbmodel');
      const created=!fs.existsSync(source)||process.argv.includes('--rebuild');
      if(!created) await load(client,JSON.parse(fs.readFileSync(source,'utf8')));
      else {
        await evaluate(client,`(async () => {
          newProject(Formats.free);Project.name=${JSON.stringify(name)};Project.texture_width=256;Project.texture_height=128;
          const texture=new Texture({name:'ArenaPalette.png'}).fromDataURL(${JSON.stringify('data:image/png;base64,'+png.toString('base64'))}).add(false);
          if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(resolve=>texture.img.addEventListener('load',resolve,{once:true}));
          const data=${JSON.stringify(model(name))},materials=${JSON.stringify(materials)};
          for(const item of data) {
            const tile=materials.indexOf(item.material),u=(tile%4)*64+2,v=Math.floor(tile/4)*64+2;
            const group=new Group({name:item.name,origin:[0,0,0]}).init();
            if(item.vertices) {
              const vertices=Object.fromEntries(item.vertices.map((p,i)=>['v'+i,p.map(n=>Number((n*16).toFixed(5)))]));
              const mesh=new Mesh({name:item.name,vertices,faces:{}}).addTo(group).init();
              for(const indices of item.faces) {
                const keys=indices.map(i=>'v'+i),uv={};
                keys.forEach((key,i)=>{uv[key]=[u+(i===1||i===2?56:0),v+(i>=2?56:0)];});
                mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv,texture:texture.uuid}));
              }
            } else {
              const quantize=n=>Number((n*16).toFixed(5));
              const cube=new Cube({name:item.name,from:item.from.map(quantize),to:item.to.map(quantize),
                rotation:item.rotation,origin:item.origin.map(quantize),autouv:0}).addTo(group).init();
              for(const face of Object.values(cube.faces)){face.texture=texture.uuid;face.uv=[u,v,u+56,v+56];}
            }
          }
          return true;
        })()`);
      }
      const fitted=name==='ArenaGateway'&&process.argv.includes('--fit-entrance-recess')?await fitEntranceRecess(client):false;
      const winding=await checkWinding(client,created||fitted||process.argv.includes('--repair-winding'));
      await checkWinding(client,false);
      const output=await exportNative(client,name);
      if(created||fitted||winding.reversed>0)fs.writeFileSync(source,JSON.stringify(JSON.parse(output.project),null,2)+'\n');
      await load(client,JSON.parse(output.project));
      await checkWinding(client,false);
      const roundtrip=await exportNative(client,name);
      const tokens=s=>s.trim().split(/\s+/),a=tokens(output.obj),b=tokens(roundtrip.obj);
      if(a.length!==b.length||!a.every((v,i)=>v===b[i]||(Number.isFinite(+v)&&Number.isFinite(+b[i])&&Math.abs(+v-+b[i])<1e-8)))
        throw new Error(name+': native project roundtrip changed geometry: '+JSON.stringify({length:[a.length,b.length],
          mismatch:a.map((v,i)=>({i,a:v,b:b[i]})).filter(v=>v.a!==v.b).slice(0,8)}));
      fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),output.obj+'\n');
      fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),output.mtl.split('\n').map(line=>line.startsWith('map_Kd ')?'map_Kd ../Textures/ArenaPalette.png':line).join('\n')+'\n');
      reports.set(name,{name,blockbench:output.version,elements:output.elements,nativeRoundtrip:true,outwardFacesValidated:true});
      console.log(name+': '+output.elements+' native elements; '+winding.reversed+' inward faces corrected; OBJ roundtrip verified.');
    }
    fs.writeFileSync(path.join(folder,'ArenaKit.json'),JSON.stringify({units:'metres',source:'Original modular geometry authored in Blockbench',
      reference:'/mnt/01DA36695086D2D0/Documenti/UNIVERSITÀ/DIVINIUM SHARDANA/Amphitheater of Concord Background.jpg',
      sourcesAreCanonical:true,modules:names.map(name=>reports.get(name)).filter(Boolean)},null,2)+'\n');
  } finally {if(client)client.close();if(app)app.kill();}
}
module.exports={names};
if(require.main===module)main().catch(error=>{console.error(error);process.exitCode=1;});
