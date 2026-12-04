const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {spawn,execFileSync}=require('node:child_process');
const {PNG}=require('pngjs');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),evidence=process.argv[2];
if(!evidence)throw Error('Pass durable evidence directory.');
const folder=path.join(root,'Assets/Art/Environment/Atlantis/SpireStudy');
const layout=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/TerritoryStudy/ScaleStudy.json')));
const height=layout.mainSpireHeight,parts=[];
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
function mesh(name,vertices,faces,material,section){
  const triangles=[],slots=[];faces.forEach((f,j)=>{for(let i=1;i<f.length-1;i++){triangles.push([f[0],f[i],f[i+1]]);slots.push(Array.isArray(material)?material[j]:material);}});
  const volume=triangles.reduce((s,f)=>s+dot(vertices[f[0]],cross(vertices[f[1]],vertices[f[2]]))/6,0);
  parts.push({name,vertices,faces:volume<0?triangles.map(f=>[...f].reverse()):triangles,material:slots,section});
}
function diamondLoft(name,sections,tip,slots,group){
  const v=[],f=[],m=[];
  for(const s of sections){const[y,l,r,ridge,front,back]=s;
    v.push([l,y,0],[ridge,y,-front],[r,y,0],[ridge,y,back]);}
  f.push([3,2,1,0]);m.push(5);
  for(let n=0;n<sections.length-1;n++)for(let i=0;i<4;i++){const j=(i+1)%4;f.push([n*4+i,n*4+j,(n+1)*4+j,(n+1)*4+i]);m.push(slots[i]);}
  const last=(sections.length-1)*4;
  if(tip){const id=v.length;v.push(tip);for(let i=0;i<4;i++){f.push([last+i,last+(i+1)%4,id]);m.push(slots[i]);}}
  else{f.push([last,last+1,last+2,last+3]);m.push(0);}
  mesh(name,v,f,m,group);
}
function plinth(name,w,d,sections,group){
  const shape=[[-.36,-.5],[.36,-.5],[.5,-.32],[.5,.32],[.36,.5],[-.36,.5],[-.5,.32],[-.5,-.32]],v=[],f=[],m=[];
  for(const[y,scale]of sections)for(const[x,z]of shape)v.push([x*w*scale,y,z*d*scale]);
  f.push([7,6,5,4,3,2,1,0]);m.push(1);
  for(let l=0;l<sections.length-1;l++)for(let i=0;i<8;i++){const j=(i+1)%8;f.push([l*8+i,l*8+j,(l+1)*8+j,(l+1)*8+i]);m.push(l%2?1:0);}
  f.push([...Array(8).keys()].map(i=>i+(sections.length-1)*8));m.push(0);mesh(name,v,f,m,group);
}

plinth('Integrated bevelled foundation',500,350,[[0,.96],[22,1],[36,.94]],'Architectural base');
plinth('Sloping stone transition',470,320,[[35,.96],[104,.79],[128,.76]],'Architectural base');
const stem=116,span=height-stem;
// Explicit profile stations follow the narrow shaft, enlarged upper shoulder and oblique crown in the reference.
const bodyProfile=[
  [0,-145,95,0,90,76],[.24,-110,92,6,73,65],[.49,-116,105,14,86,67],
  [.61,-155,132,18,98,70],[.67,-130,124,20,85,65],[.85,-94,100,24,70,53],
  [.91,-83,81,27,51,39],[.975,-10,52,30,21,19]
];
diamondLoft('Main blade - shouldered shaft',bodyProfile.map(([y,...s])=>[stem+y*span,...s]),[39,height,2],[0,2,3,1],'Main crystal');
const branch=[
  [.25,52,135,90,65,56],[.34,110,190,150,56,48],[.43,207,265,233,42,37],
  [.49,247,287,265,31,28],[.68,247,279,263,22,18],[.72,257,280,269,17,14]
];
diamondLoft('Fused rising side branch',branch.map(([y,...s])=>[stem+y*span,...s]),[275,stem+.76*span,0],[0,2,3,1],'Main crystal');

// Two low structural flares continue into the stem instead of leaving an isolated circular pedestal.
diamondLoft('Left structural root',[[32,-224,-88,-144,102,100],[123,-173,-71,-111,89,82],[260,-132,-85,-103,57,51]],[-105,460,-12],[1,2,3,1],'Architectural base');
diamondLoft('Rear structural root',[[28,-78,119,23,20,132],[120,-73,94,18,17,113],[268,-54,73,16,12,79]],[14,395,32],[1,2,3,1],'Architectural base');

const previousPath=path.join(root,'Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel');
const previous=JSON.parse(fs.readFileSync(previousPath));
const anchor=layout.spires.find(s=>s.id==='T1').position;
const offset=[anchor.x-layout.cityCentre.x,24,anchor.z-layout.cityCentre.z];
const oldParts=previous.elements.filter(e=>/^T1 /.test(e.name)).map(e=>{
  assert(!e.rotation||e.rotation.every(v=>v===0),'Previous module contains an unexpected transform');
  const keys=Object.keys(e.vertices),faces=Object.values(e.faces);
  return{name:e.name,section:'Previous r23 module',vertices:keys.map(k=>e.vertices[k].map((v,i)=>v/16-offset[i])),faces:faces.map(f=>f.vertices.map(k=>keys.indexOf(k))),
    material:faces.map(f=>{const uv=Object.values(f.uv);return Math.floor(uv.reduce((s,p)=>s+p[0],0)/uv.length/64)+4*Math.floor(uv.reduce((s,p)=>s+p[1],0)/uv.length/128);})};
});
assert.equal(oldParts.length,5,'Previous T1 module was not found.');

function audit(elements){let triangles=0;for(const p of elements){
  const edges=new Map();let volume=0;
  for(const f of p.faces){const points=f.map(i=>p.vertices[i]);assert(points.every(v=>v&&v.every(Number.isFinite)));
    assert(Math.hypot(...cross(sub(points[1],points[0]),sub(points[2],points[0])))>1e-6,'Degenerate face: '+p.name);
    for(let i=1;i<f.length-1;i++){volume+=dot(points[0],cross(points[i],points[i+1]))/6;triangles++;}
    for(let i=0;i<f.length;i++){const a=f[i],b=f[(i+1)%f.length],k=[Math.min(a,b),Math.max(a,b)].join(':');const e=edges.get(k)||{count:0,balance:0};e.count++;e.balance+=a<b?1:-1;edges.set(k,e);}
  }
  assert(volume>0,'Inverted component: '+p.name);assert([...edges.values()].every(e=>e.count===2&&e.balance===0),'Open component: '+p.name);
}return triangles;}
const colours=[[239,233,213],[206,217,204],[172,217,206],[125,178,180],[223,238,222],[162,180,171],[199,191,169],[248,243,224]];
const png=new PNG({width:256,height:256});for(let y=0;y<256;y++)for(let x=0;x<256;x++)png.data.set([...colours[Math.floor(x/64)+4*Math.floor(y/128)],255],(y*256+x)*4);
const oldTexture=Buffer.from(previous.textures[0].source.split(',')[1],'base64');
const models=[{name:'AtlantisMainSpire',parts,texture:PNG.sync.write(png)},{name:'AtlantisPreviousSpire',parts:oldParts,texture:oldTexture}];
for(const m of models)m.triangles=audit(m.parts);
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  if(fs.existsSync(path.join(folder,'Sources/AtlantisMainSpire.bbmodel'))&&!process.argv.includes('--update'))throw Error('Existing study; explicit --update required.');
  fs.mkdirSync(evidence,{recursive:true});let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'BlockbenchProfile')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    const reports=[];
    for(const model of models){
      await evaluate(client,`(()=>{if(Project)Project.saved=true;newProject(Formats.free);Project.name=${JSON.stringify(model.name)};Project.texture_width=256;Project.texture_height=256;
        const t=new Texture({name:${JSON.stringify(model.name+'Palette.png')},uv_width:256,uv_height:256}).fromDataURL(${JSON.stringify('data:image/png;base64,'+model.texture.toString('base64'))}).add(false);const groups={};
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
      const reopenedParts=native.elements.map(e=>{const keys=Object.keys(e.vertices);return{name:e.name,vertices:keys.map(k=>e.vertices[k]),faces:Object.values(e.faces).map(f=>f.vertices.map(k=>keys.indexOf(k)))};});
      assert.equal(audit(reopenedParts),model.triangles);
      for(const e of native.elements)for(const f of Object.values(e.faces)){assert(native.textures[f.texture]||native.textures.some(t=>t.uuid===f.texture));assert(Object.values(f.uv).every(uv=>uv.every(n=>Number.isFinite(n)&&n>=0&&n<=256)));}
      await evaluate(client,`(()=>{Codecs.project.load(${first.native},{path:${JSON.stringify(model.name+'.bbmodel')},no_file:true});return true;})()`);
      const second=await evaluate(client,compile),a=first.obj.trim().split('\n'),b=second.obj.trim().split('\n');assert.equal(a.length,b.length);let delta=0;
      for(let i=0;i<a.length;i++)if(a[i]!==b[i]){const aa=a[i].split(/\s+/),bb=b[i].split(/\s+/);assert(['v','vn','vt'].includes(aa[0])&&aa[0]===bb[0]&&aa.length===bb.length);for(let j=1;j<aa.length;j++){const d=Math.abs(+aa[j]-+bb[j]);assert(Number.isFinite(d)&&d<1e-4);delta=Math.max(delta,d);}}
      for(const d of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,d),{recursive:true});
      fs.writeFileSync(path.join(folder,'Sources',model.name+'.bbmodel'),JSON.stringify(native,null,2)+'\n');
      fs.writeFileSync(path.join(folder,'Exports',model.name+'.obj'),first.obj);
      fs.writeFileSync(path.join(folder,'Exports',model.name+'.mtl'),first.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/'+model.name+'Palette.png'));
      fs.writeFileSync(path.join(folder,'Textures',model.name+'Palette.png'),model.texture);
      reports.push({name:model.name,parts:model.parts.length,triangles:model.triangles,nativeReload:true,closedOrientedComponents:true,paletteAssigned:true,maximumReloadDelta:delta,blockbench:first.version});
    }
    const report={schema:'atlantis-main-spire-r24',heightMetres:height,studyOnly:true,cityAndCampaignReplaced:false,artisticApproval:false,
      reference:'/mnt/01DA36695086D2D0/Documenti/UNIVERSITÀ/DIVINIUM SHARDANA/Divinium Shardana Main Menu Background.jpg',
      originalCitySha256:crypto.createHash('sha256').update(fs.readFileSync(previousPath)).digest('hex'),bodyProfile,branchProfile:branch,
      baseNote:'Conservative interpretation of the partly occluded base; no new city plan or navigable building.',models:reports};
    fs.writeFileSync(path.join(folder,'SpireStudy.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeModel.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report.models));
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
