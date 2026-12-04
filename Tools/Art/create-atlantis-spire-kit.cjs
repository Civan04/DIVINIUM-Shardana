const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),evidence=process.argv[2];
if(!evidence)throw Error('Pass durable evidence directory.');
const folder=path.join(root,'Assets/Art/Environment/Atlantis/SpireKit');
const layoutPath=path.join(root,'Assets/Art/Environment/TerritoryStudy/ScaleStudy.json');
const layout=JSON.parse(fs.readFileSync(layoutPath));
const cityPath=path.join(root,'Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel');
const mainPath=path.join(root,'Assets/Art/Environment/Atlantis/SpireStudy/Sources/AtlantisMainSpire.bbmodel');
const city=JSON.parse(fs.readFileSync(cityPath)),main=JSON.parse(fs.readFileSync(mainPath));
const texture=Buffer.from(city.textures[0].source.split(',')[1],'base64');
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
function nativeParts(model){return model.elements.map(e=>{const keys=Object.keys(e.vertices);return{
  name:e.name,section:e.name.includes('foundation')||e.name.includes('transition')?'Stone base':'Crystal',
  vertices:keys.map(k=>e.vertices[k].map(v=>v/16)),faces:Object.values(e.faces).map(f=>f.vertices.map(k=>keys.indexOf(k))),
  material:Object.values(e.faces).map(f=>{const uv=Object.values(f.uv);return Math.floor(uv.reduce((s,p)=>s+p[0],0)/uv.length/64)+4*Math.floor(uv.reduce((s,p)=>s+p[1],0)/uv.length/128);})};});}
function mesh(parts,name,vertices,faces,material,section){
  const tris=[],slots=[];faces.forEach((f,j)=>{for(let i=1;i<f.length-1;i++){tris.push([f[0],f[i],f[i+1]]);slots.push(Array.isArray(material)?material[j]:material);}});
  const volume=tris.reduce((s,f)=>s+dot(vertices[f[0]],cross(vertices[f[1]],vertices[f[2]]))/6,0);
  parts.push({name,vertices,faces:volume<0?tris.map(f=>[...f].reverse()):tris,material:slots,section});
}
function blade(parts,name,stations,tip,slots=[2,7,3,5]){
  const v=[],f=[],m=[];
  for(const[y,l,r,ridge,front,back]of stations)v.push([l,y,0],[ridge,y,-front],[r,y,0],[ridge,y,back]);
  f.push([3,2,1,0]);m.push(1);
  for(let n=0;n<stations.length-1;n++)for(let i=0;i<4;i++){const j=(i+1)%4;f.push([n*4+i,n*4+j,(n+1)*4+j,(n+1)*4+i]);m.push(slots[i]);}
  const last=(stations.length-1)*4,id=v.length;v.push(tip);
  for(let i=0;i<4;i++){f.push([last+i,last+(i+1)%4,id]);m.push(slots[i]);}
  mesh(parts,name,v,f,m,'Crystal');
}
function base(parts,w,d){
  const shape=[[-.36,-.5],[.36,-.5],[.5,-.32],[.5,.32],[.36,.5],[-.36,.5],[-.5,.32],[-.5,-.32]];
  const v=[],f=[],m=[];for(const[y,s]of[[0,.96],[22,1],[35,.94],[102,.77],[126,.75]])for(const[x,z]of shape)v.push([x*w*s,y,z*d*s]);
  f.push([7,6,5,4,3,2,1,0]);m.push(1);
  for(let n=0;n<4;n++)for(let i=0;i<8;i++){const j=(i+1)%8;f.push([n*8+i,n*8+j,(n+1)*8+j,(n+1)*8+i]);m.push(n%2?1:0);}
  f.push([...Array(8).keys()].map(i=>32+i));m.push(0);mesh(parts,'Bevelled stone footing',v,f,m,'Stone base');
}
function profile(parts,name,h,rows,tip,slots){blade(parts,name,rows.map(([t,...s])=>[116+(h-116)*t,...s]),[tip[0],116+(h-116)*tip[1],tip[2]||0],slots);}
function rootFin(parts,name,x,width,zDepth,peak,lean=0){
  blade(parts,name,[[28,x-width,x+width,x,zDepth,zDepth],[126,x-width*.7,x+width*.7,x+lean*.2,zDepth*.8,zDepth*.8],[peak*.65,x-width*.3+lean*.6,x+width*.3+lean*.6,x+lean*.6,zDepth*.4,zDepth*.4]],[x+lean,peak,0],[5,2,3,7]);
}
function archWing(parts,h,mirror=false){
  const start=parts.length;
  blade(parts,'Descending arch buttress',[[35,110,178,147,39,34],[h*.18,96,150,120,37,32],
    [h*.31,65,122,92,34,29],[h*.4,30,85,56,30,25],[h*.47,-8,47,19,25,22],[h*.52,-48,13,-15,21,19]],[-60,h*.63,0]);
  if(mirror)for(const p of parts.slice(start)){p.vertices=p.vertices.map(([x,y,z])=>[-x,y,z]);p.faces=p.faces.map(f=>[...f].reverse());}
}
const definitions=[
  ['T1','Dominant fork','Approved r24 geometry, recoloured with the previous city atlas'],
  ['T2','High arch','Tall parallel shaft with a descending structural branch and an open negative space'],
  ['T3','Reed','Narrow upright blade, long bevelled crown and low offset root'],
  ['T4','Shouldered crown','Broad intermediate crystal with a flared shoulder and asymmetrical cap'],
  ['T5','Slanted sail','Wide oblique crown carried by a narrow lower shaft'],
  ['T6','Bent blade','Low blade with a leaning chisel crown'],
  ['T7','Bifid crown','Two connected upper points of unequal height'],
  ['T8','Reverse arch','Opposite-facing lower arch with a differently proportioned primary shaft'],
  ['T9','Low bulwark','Broad low crystal with a pronounced upper mass']
];
const models=definitions.map(([id,label,description])=>{
  const s=layout.spires.find(s=>s.id===id),h=s.height,r=s.radius,parts=[];
  if(id==='T1'){
    for(const p of nativeParts(main)){
      if(p.section==='Crystal')p.material=p.material.map(slot=>({0:2,1:5,2:7,3:3,5:1}[slot]??slot));
      parts.push(p);
    }
  }else{
    base(parts,id==='T8'?Math.max(r*2.35,385):r*2.35,r*1.65);
    if(id==='T2'){
      profile(parts,'Parallel arch shaft',h,[[0,-114,-8,-60,53,48],[.35,-108,-12,-59,49,44],[.77,-105,-16,-57,46,40],[.91,-111,-32,-70,38,33],[.98,-90,-65,-79,19,17]],[-91,1]);
      archWing(parts,h);rootFin(parts,'Rear planted root',-80,55,80,h*.24,20);
    }else if(id==='T3'){
      profile(parts,'Reed shaft',h,[[0,-89,73,-4,69,55],[.4,-72,62,1,55,44],[.75,-77,65,6,54,41],[.9,-79,49,0,42,29],[.98,-59,-25,-43,18,14]],[-70,1]);
      rootFin(parts,'Offset low blade',-103,77,59,h*.4,47);rootFin(parts,'Rear keel',17,70,94,h*.27,-5);
    }else if(id==='T4'){
      profile(parts,'Broad shoulder',h,[[0,-143,103,-7,112,94],[.32,-111,91,2,98,79],[.54,-175,142,8,119,96],[.67,-156,132,11,101,83],[.85,-84,110,20,78,59],[.96,-38,55,30,32,28]],[51,1]);
      rootFin(parts,'Left spreading root',-155,84,86,h*.46,66);rootFin(parts,'Rear spreading root',10,99,143,h*.35,0);
    }else if(id==='T5'){
      profile(parts,'Slanted sail',h,[[0,-103,68,-7,68,60],[.4,-95,74,0,69,56],[.62,-100,97,5,75,58],[.79,-90,105,14,72,48],[.95,41,98,69,29,25]],[88,1]);
      rootFin(parts,'Sail heel',-90,70,68,h*.38,36);
    }else if(id==='T6'){
      profile(parts,'Bent chisel',h,[[0,-94,77,-5,74,65],[.38,-94,74,-3,72,60],[.63,-114,59,-20,66,54],[.78,-121,39,-42,55,41],[.94,-112,-56,-81,27,21]],[-68,1]);
      rootFin(parts,'Bent blade heel',64,71,62,h*.34,-41);
    }else if(id==='T7'){
      profile(parts,'Bifid primary',h,[[0,-77,67,-5,62,50],[.46,-72,58,-8,60,48],[.64,-79,38,-24,51,40],[.88,-83,-3,-43,40,28],[.98,-65,-32,-48,16,13]],[-50,1]);
      profile(parts,'Connected second point',h,[[.39,3,65,36,39,34],[.5,35,111,74,40,31],[.59,78,139,109,31,26],[.81,91,129,111,22,18],[.86,102,126,113,13,11]],[117,.9]);
    }else if(id==='T8'){
      profile(parts,'Reverse arch shaft',h,[[0,5,106,57,51,44],[.44,12,100,55,47,41],[.8,12,97,55,41,36],[.95,38,104,75,27,22],[.98,60,91,77,15,12]],[85,1]);
      archWing(parts,h,true);
    }else if(id==='T9'){
      profile(parts,'Low upper mass',h,[[0,-128,115,-1,107,94],[.22,-123,114,-4,103,87],[.43,-177,161,-10,132,106],[.65,-189,146,-28,126,96],[.85,-93,112,-8,76,62],[.96,-40,24,-14,31,27]],[-23,1]);
      rootFin(parts,'Lower side fold',-115,89,85,h*.49,30);rootFin(parts,'Lower rear fold',28,100,139,h*.35,-5);
    }
  }
  return{name:'AtlantisSpire'+id,id,label,description,height:h,position:s.position,radius:r,parts};
});
function audit(parts){let triangles=0;for(const p of parts){const edges=new Map();let volume=0;
  for(const f of p.faces){const points=f.map(i=>p.vertices[i]);assert(points.every(v=>v&&v.every(Number.isFinite)));
    assert(Math.hypot(...cross(sub(points[1],points[0]),sub(points[2],points[0])))>1e-6,'Degenerate '+p.name);
    for(let i=1;i<f.length-1;i++){volume+=dot(points[0],cross(points[i],points[i+1]))/6;triangles++;}
    for(let i=0;i<f.length;i++){const a=f[i],b=f[(i+1)%f.length],k=[Math.min(a,b),Math.max(a,b)].join(':');const e=edges.get(k)||{count:0,balance:0};e.count++;e.balance+=a<b?1:-1;edges.set(k,e);}
  }assert(volume>0,'Inverted '+p.name);assert([...edges.values()].every(e=>e.count===2&&e.balance===0),'Open '+p.name);
}return triangles;}
for(const m of models)m.triangles=audit(m.parts);
const removed=new Set(city.elements.filter(e=>/^T[1-9] /.test(e.name)).map(e=>e.uuid));assert.equal(removed.size,45);
const shellProject=structuredClone(city);shellProject.elements=shellProject.elements.filter(e=>!removed.has(e.uuid));
function stripOutliner(list){return list.filter(e=>typeof e!=='string'||!removed.has(e)).map(e=>typeof e==='string'?e:{...e,children:stripOutliner(e.children||[])}).filter(e=>typeof e==='string'||e.children.length);}
shellProject.outliner=stripOutliner(shellProject.outliner);shellProject.name='AtlantisSpireReviewShell';shellProject.textures[0].name='AtlantisSpirePalette.png';
const reviewShell={name:'AtlantisSpireReviewShell',shell:true,removedOldParts:removed.size,parts:nativeParts(shellProject)};reviewShell.triangles=audit(reviewShell.parts);
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  if(fs.existsSync(path.join(folder,'Kit.json'))&&!process.argv.includes('--update'))throw Error('Existing kit; explicit --update required.');
  fs.mkdirSync(evidence,{recursive:true});let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'BlockbenchProfile')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    const reports=[];
    for(const model of [...models,reviewShell]){
      if(model.shell)await evaluate(client,`(()=>{if(Project)Project.saved=true;Codecs.project.load(${JSON.stringify(shellProject)},{path:'AtlantisSpireReviewShell.bbmodel',no_file:true});return true;})()`);
      else await evaluate(client,`(()=>{if(Project)Project.saved=true;newProject(Formats.free);Project.name=${JSON.stringify(model.name)};Project.texture_width=256;Project.texture_height=256;
        const t=new Texture({name:'AtlantisSpirePalette.png',uv_width:256,uv_height:256}).fromDataURL(${JSON.stringify('data:image/png;base64,'+texture.toString('base64'))}).add(false);const groups={};
        for(const p of ${JSON.stringify(model.parts)}){groups[p.section]??=new Group({name:p.section}).init();
          const e=new Mesh({name:p.name,vertices:Object.fromEntries(p.vertices.map((v,i)=>['v'+i,v.map(n=>n*16)])),faces:{}}).addTo(groups[p.section]).init();
          p.faces.forEach((f,index)=>{const slot=Array.isArray(p.material)?p.material[index]:p.material,x=(slot%4)*64,y=Math.floor(slot/4)*128,uv={};
            const a=p.vertices[f[0]],b=p.vertices[f[1]],c=p.vertices[f[2]],ab=b.map((v,i)=>v-a[i]),ac=c.map((v,i)=>v-a[i]);const normal=[ab[1]*ac[2]-ab[2]*ac[1],ab[2]*ac[0]-ab[0]*ac[2],ab[0]*ac[1]-ab[1]*ac[0]];
            const drop=normal.map(Math.abs).indexOf(Math.max(...normal.map(Math.abs))),axes=[0,1,2].filter(v=>v!==drop),lo=axes.map(k=>Math.min(...f.map(i=>p.vertices[i][k]))),hi=axes.map(k=>Math.max(...f.map(i=>p.vertices[i][k])));
            for(const i of f)uv['v'+i]=axes.map((k,j)=>(j?y:x)+(j?8:4)+(p.vertices[i][k]-lo[j])/Math.max(.0001,hi[j]-lo[j])*(j?112:56));
            e.addFaces(new MeshFace(e,{vertices:f.map(i=>'v'+i),uv,texture:t.uuid}));});
        }return Mesh.all.length;})()`);
      for(let i=0;i<100;i++){if(await evaluate(client,"Texture.all[0].img.complete&&Texture.all[0].img.naturalWidth===256"))break;if(i===99)throw Error('Texture failed');await new Promise(r=>setTimeout(r,100));}
      const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const f=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(model.name+'.mtl')}});return{native:Codecs.project.compile({absolute_paths:false}),obj:f.obj,mtl:f.mtl,version:Blockbench.version};})()`;
      const first=await evaluate(client,compile),native=JSON.parse(first.native);
      assert.equal(audit(nativeParts(native)),model.triangles);
      await evaluate(client,`(()=>{Codecs.project.load(${first.native},{path:${JSON.stringify(model.name+'.bbmodel')},no_file:true});return true;})()`);
      const second=await evaluate(client,compile),a=first.obj.trim().split('\n'),b=second.obj.trim().split('\n');assert.equal(a.length,b.length);let delta=0;
      for(let i=0;i<a.length;i++)if(a[i]!==b[i]){const aa=a[i].split(/\s+/),bb=b[i].split(/\s+/);assert(['v','vn','vt'].includes(aa[0])&&aa[0]===bb[0]&&aa.length===bb.length);for(let j=1;j<aa.length;j++){const d=Math.abs(+aa[j]-+bb[j]);assert(Number.isFinite(d)&&d<1e-4);delta=Math.max(delta,d);}}
      for(const d of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,d),{recursive:true});
      fs.writeFileSync(path.join(folder,'Sources',model.name+'.bbmodel'),JSON.stringify(native,null,2)+'\n');
      fs.writeFileSync(path.join(folder,'Exports',model.name+'.obj'),first.obj);
      fs.writeFileSync(path.join(folder,'Exports',model.name+'.mtl'),first.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/AtlantisSpirePalette.png'));
      reports.push({...Object.fromEntries(['name','id','label','description','height','position','radius','triangles','shell','removedOldParts'].map(k=>[k,model[k]])),parts:model.parts.length,nativeReload:true,maximumReloadDelta:delta,blockbench:first.version});
    }
    fs.writeFileSync(path.join(folder,'Textures/AtlantisSpirePalette.png'),texture);
    const report={schema:'atlantis-spire-kit-r25',studyOnly:true,cityAndCampaignReplaced:false,artisticApproval:false,
      approvedMainGeometrySha256:sha(mainPath),citySourceSha256:sha(cityPath),layoutSha256:sha(layoutPath),palette:'Exact previous city atlas; new face assignments favour aquamarine on crystal front planes.',models:reports.filter(m=>!m.shell),reviewShell:reports.find(m=>m.shell)};
    fs.writeFileSync(path.join(folder,'Kit.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeModel.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(reports.map(m=>({id:m.id,parts:m.parts,triangles:m.triangles,reloaded:m.nativeReload}))));
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
