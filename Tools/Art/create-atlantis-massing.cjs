const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),evidence=process.argv[2];if(!evidence)throw Error('Pass durable evidence directory.');
const art='Assets/Art/Environment/Atlantis/MassingStudy',folder=path.join(root,art),name='AtlantisMassingStudy';
const read=p=>JSON.parse(fs.readFileSync(path.join(root,p))),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const cityPath='Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel',layoutPath='Assets/Art/Environment/TerritoryStudy/ScaleStudy.json';
const kitPath='Assets/Art/Environment/Atlantis/SpireKit/Kit.json',shellPath='Assets/Art/Environment/Atlantis/SpireKit/Sources/AtlantisSpireReviewShell.bbmodel';
const city=read(cityPath),project=read(shellPath),layout=read(layoutPath),kit=read(kitPath),centre=layout.cityCentre;
const oldCity=read('Assets/Art/Environment/Atlantis/City/City.json'),outerR=oldCity.platforms.find(p=>p.id==='A').r;
const zone=layout.city.find(s=>s.kind==='internal_zone_boundary');
const zx=zone.vertices.reduce((s,p)=>s+p.x,0)/zone.vertices.length,zz=zone.vertices.reduce((s,p)=>s+p.z,0)/zone.vertices.length;
const innerR=Math.min(...zone.vertices.map(p=>Math.hypot(p.x-zx,p.z-zz)))-3;
const rings={outer:{baseY:24,topY:134,outerBase:outerR,outerTop:outerR,innerBase:outerR-130,innerTop:outerR-130,capY:141},
 inner:{baseY:126,topY:226,outerBase:innerR+2,outerTop:innerR-58,innerBase:innerR-210,innerTop:innerR-155,capY:234}};
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
const newElements=[],changed=new Set(),removed=new Set(),towerReports=[];
function nativeMesh(label,v,faces,slots){
  const triangles=[],materials=[];faces.forEach((f,j)=>{for(let i=1;i<f.length-1;i++){triangles.push([f[0],f[i],f[i+1]]);materials.push(Array.isArray(slots)?slots[j]:slots);}});
  if(triangles.reduce((s,f)=>s+dot(v[f[0]],cross(v[f[1]],v[f[2]]))/6,0)<0)triangles.forEach(f=>f.reverse());
  const out={name:label,type:'mesh',uuid:crypto.randomUUID(),origin:[0,0,0],rotation:[0,0,0],vertices:Object.fromEntries(v.map((p,i)=>['v'+i,p.map(n=>n*16)])),faces:{}};
  triangles.forEach((f,i)=>{
    const points=f.map(k=>v[k]),normal=cross(sub(points[1],points[0]),sub(points[2],points[0])),drop=normal.map(Math.abs).indexOf(Math.max(...normal.map(Math.abs))),axes=[0,1,2].filter(k=>k!==drop);
    const lo=axes.map(k=>Math.min(...points.map(p=>p[k]))),hi=axes.map(k=>Math.max(...points.map(p=>p[k]))),slot=materials[i],uv={};
    for(const k of f)uv['v'+k]=axes.map((axis,j)=>(j?Math.floor(slot/4)*128:slot%4*64)+(j?8:4)+(v[k][axis]-lo[j])/Math.max(1e-8,hi[j]-lo[j])*(j?112:56));
    out.faces['f'+i]={vertices:f.map(k=>'v'+k),uv,texture:0};
  });newElements.push(out);return out;
}
function annular(label,stations,slot){
  const n=96,v=[],f=[];for(const[y,outer,inner]of stations)for(const r of[outer,inner])for(let i=0;i<n;i++){const a=i*2*Math.PI/n;v.push([Math.cos(a)*r,y,Math.sin(a)*r]);}
  for(let i=0;i<n;i++){const j=(i+1)%n;f.push([j,i,n+i,n+j]);
    for(let s=0;s<stations.length-1;s++){const b=s*2*n,c=(s+1)*2*n;f.push([b+i,b+j,c+j,c+i],[b+n+j,b+n+i,c+n+i,c+n+j]);}
    const b=(stations.length-1)*2*n;f.push([b+i,b+j,b+n+j,b+n+i]);}
  return nativeMesh(label,v,f,slot);
}
function interpolate(value,a,b){return a+(b-a)*Math.max(0,Math.min(1,value));}
const replacedRings=new Set(['Outer inhabited enclosure','Outer cornice','Outer bronze line','Inner enclosure','Inner cornice','Inner bronze line']);
for(const e of project.elements){
  if(replacedRings.has(e.name)){removed.add(e.name);continue;}
  if(e.name.startsWith('Arcade Inner ring ')){
    for(const p of Object.values(e.vertices)){const x=p[0]/16,y=p[1]/16,z=p[2]/16,r=Math.hypot(x,z);
      const newR=interpolate((y-rings.inner.baseY)/(rings.inner.topY-rings.inner.baseY),rings.inner.outerBase,rings.inner.outerTop);
      const delta=newR-(innerR+2);p[0]=(x+x/r*delta)*16;p[2]=(z+z/r*delta)*16;
    }
    const faces={};for(const f of Object.values(e.faces))for(let i=1;i<f.vertices.length-1;i++){
      const vs=[f.vertices[0],f.vertices[i],f.vertices[i+1]];faces['f'+Object.keys(faces).length]={...f,vertices:vs,uv:Object.fromEntries(vs.map(k=>[k,f.uv[k]]))};
    }e.faces=faces;changed.add(e.name);
  }
}
project.elements=project.elements.filter(e=>!removed.has(e.name));
for(const[id,r]of Object.entries(rings)){
  annular(id==='inner'?'Inner inclined enclosure':'Outer substantial enclosure',[[r.baseY,r.outerBase,r.innerBase],[r.topY,r.outerTop,r.innerTop]],0);
  const co=id==='inner'?r.outerTop+3:outerR+2,ci=id==='inner'?r.innerTop-3:outerR-133;
  annular(id+' broad stone cornice',[[r.topY,co,ci],[r.capY,co,ci]],0);
  annular(id+' restrained bronze edge',[[r.capY,co+.2,co-2.8],[r.capY+2,co+.2,co-2.8]],4);
}
const factors=[[1.45,1.55],[1.6,1.55],[1.5,1.6],[1.35,1.35],[1.45,1.55],[1.5,1.45],[1.45,1.55],[1.5,1.5],[1.3,1.35]];
for(let i=0;i<kit.models.length;i++){
  const model=kit.models[i],sourcePath='Assets/Art/Environment/Atlantis/SpireKit/Sources/'+model.name+'.bbmodel',source=read(sourcePath),[sx,sz]=factors[i];
  const x=model.position.x-centre.x,z=model.position.z-centre.z,vertices=[];
  for(const src of source.elements){const e=structuredClone(src);e.uuid=crypto.randomUUID();e.name=model.id+' '+e.name;
    for(const p of Object.values(e.vertices)){p[0]=(p[0]/16*sx+x)*16;p[1]+=model.position.y*16;p[2]=(p[2]/16*sz+z)*16;vertices.push(p.map(v=>v/16));}
    newElements.push(e);
  }
  const localRadius=Math.max(...vertices.map(v=>Math.hypot(v[0]-x,v[2]-z)));
  towerReports.push({id:model.id,sourcePath,sourceSha256:sha(sourcePath),scaleX:sx,scaleZ:sz,height:model.height,position:model.position,x,z,footprintRadius:localRadius});
}
// Recess the small court crystals behind the thicker wall and omit those inside a widened main footing.
const peripheral=[];for(const e of project.elements.filter(e=>e.name.startsWith('Peripheral crystal '))){
  const id=Number(e.name.split(' ').pop()),a=id*2*Math.PI/30,oldR=innerR-125,newR=innerR-360;
  const ox=Math.cos(a)*oldR,oz=Math.sin(a)*oldR,x=Math.cos(a)*newR,z=Math.sin(a)*newR;
  if(towerReports.some(t=>Math.hypot(t.x-x,t.z-z)<t.footprintRadius+100)){removed.add(e.name);continue;}
  for(const p of Object.values(e.vertices)){p[0]=(x+(p[0]/16-ox)*1.25)*16;p[2]=(z+(p[2]/16-oz)*1.25)*16;}
  changed.add(e.name);peripheral.push(e.name);
}
const bridgeAngles=oldCity.platforms.filter(p=>p.id!=='A').map(p=>Math.atan2(p.z,p.x));bridgeAngles.push(bridgeAngles[1]+Math.PI);
const lowTowers=[];const angles=[8,24,72,109,153,190,228,263,303,344],heights=[360,470,330,520,400,560,350,460,380,500];
for(let i=0;i<angles.length;i++){
  let a=angles[i]*Math.PI/180;while(bridgeAngles.some(b=>Math.abs(Math.atan2(Math.sin(a-b),Math.cos(a-b)))<.13))a+=.14;
  const width=180+(i%4)*17,footprintRadius=Math.hypot(width*.65,width*.55),lo=innerR+2+footprintRadius+30,hi=rings.outer.innerBase-footprintRadius-30;
  const r=Math.max(lo,Math.min(hi,(lo+hi)/2+[-32,20,5,30,-15][i%5])),x=Math.cos(a)*r,z=Math.sin(a)*r,h=heights[i],start=newElements.length;
  const baseShape=[[-.36,-.5],[.36,-.5],[.5,-.32],[.5,.32],[.36,.5],[-.36,.5],[-.5,.32],[-.5,-.32]],v=[],f=[];
  for(const[y,s]of[[24,1],[44,.92]])for(const[u,w]of baseShape)v.push([u*width*1.3*s,y,w*width*1.1*s]);
  f.push([7,6,5,4,3,2,1,0],[8,9,10,11,12,13,14,15]);for(let k=0;k<8;k++){const j=(k+1)%8;f.push([k,j,8+j,8+k]);}
  nativeMesh('Outer low tower O'+(i+1)+' stone foot',v,f,1);
  const bv=[],bf=[],slots=[];for(const[t,l,rr,ridge,d]of[[0,-.34,.3,-.03,.3],[.35,-.5,.46,0,.4],[.72,-.44,.4,.02,.34],[.93,-.12,.2,.08,.14]]){
    const y=40+t*(h-16);bv.push([l*width,y,0],[ridge*width,y,-d*width],[rr*width,y,0],[ridge*width,y,d*width*.85]);
  }
  bf.push([3,2,1,0]);slots.push(1);for(let n=0;n<3;n++)for(let k=0;k<4;k++){const j=(k+1)%4;bf.push([n*4+k,n*4+j,(n+1)*4+j,(n+1)*4+k]);slots.push([2,7,3,5][k]);}
  bv.push([(i%2?.13:-.09)*width,24+h,0]);for(let k=0;k<4;k++){bf.push([12+k,12+(k+1)%4,16]);slots.push([2,7,3,5][k]);}
  nativeMesh('Outer low tower O'+(i+1)+' broad blade',bv,bf,slots);
  const co=Math.cos(a+.4),si=Math.sin(a+.4);for(const e of newElements.slice(start))for(const p of Object.values(e.vertices)){const u=p[0]/16,w=p[2]/16;p[0]=(x+co*u-si*w)*16;p[2]=(z+si*u+co*w)*16;}
  lowTowers.push({id:'O'+(i+1),x,z,height:h,width,footprintRadius,angle:a});
}
const clearedHomes=[];for(const e of project.elements.filter(e=>e.name.startsWith('Residential wing '))){
  const v=Object.values(e.vertices),x=v.reduce((s,p)=>s+p[0]/16,0)/v.length,z=v.reduce((s,p)=>s+p[2]/16,0)/v.length;
  if(lowTowers.some(t=>Math.hypot(t.x-x,t.z-z)<t.footprintRadius+90))clearedHomes.push(Number(e.name.split(' ').pop()));
}
for(const e of project.elements){const m=e.name.match(/^(?:Residential wing|Residential roof|Balcony) (\d+)(?: |$)/);if(m&&clearedHomes.includes(+m[1]))removed.add(e.name);}
project.elements=project.elements.filter(e=>!removed.has(e.name));
const remaining=new Set(project.elements.map(e=>e.uuid));
function clean(list){return list.filter(e=>typeof e!=='string'||remaining.has(e)).map(e=>typeof e==='string'?e:{...e,children:clean(e.children||[])}).filter(e=>typeof e==='string'||e.children.length);}
project.outliner=clean(project.outliner);
const group={name:'R26 massing, broad rims and low outer towers',uuid:crypto.randomUUID(),origin:[0,0,0],rotation:[0,0,0],children:newElements.map(e=>e.uuid)};
project.elements.push(...newElements);project.outliner.push(group);project.name=name;project.textures[0].name='AtlantisMassingPalette.png';
const palette=Buffer.from(project.textures[0].source.split(',')[1],'base64');
function audit(native){let triangles=0;for(const e of native.elements){const edges=new Map();let volume=0;
  for(const f of Object.values(e.faces)){const v=f.vertices.map(k=>e.vertices[k]);assert(v.every(v=>v&&v.every(Number.isFinite)));
    assert(Math.hypot(...cross(sub(v[1],v[0]),sub(v[2],v[0])))>1e-6,'Degenerate '+e.name);
    for(let i=1;i<v.length-1;i++){volume+=dot(v[0],cross(v[i],v[i+1]))/6;triangles++;}
    for(let i=0;i<f.vertices.length;i++){const a=f.vertices[i],b=f.vertices[(i+1)%f.vertices.length],key=[a,b].sort().join(':');const p=edges.get(key)||{count:0,balance:0};p.count++;p.balance+=a<b?1:-1;edges.set(key,p);}
  }assert(volume>0,'Inverted '+e.name);assert([...edges.values()].every(p=>p.count===2&&p.balance===0),'Open '+e.name);
}return triangles;}
const triangles=audit(project);
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  if(fs.existsSync(path.join(folder,'Massing.json'))&&!process.argv.includes('--update'))throw Error('Existing study; explicit --update required.');
  fs.mkdirSync(evidence,{recursive:true});let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'BlockbenchProfile')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    await evaluate(client,`(()=>{if(Project)Project.saved=true;Codecs.project.load(${JSON.stringify(project)},{path:'${name}.bbmodel',no_file:true});return true;})()`);
    for(let i=0;i<100;i++){if(await evaluate(client,"Texture.all[0].img.complete&&Texture.all[0].img.naturalWidth===256"))break;if(i===99)throw Error('Texture failed');await new Promise(r=>setTimeout(r,100));}
    const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const f=Codecs.obj.compile({all_files:true,mtl_name:'${name}.mtl'});return{native:Codecs.project.compile({absolute_paths:false}),obj:f.obj,mtl:f.mtl,version:Blockbench.version};})()`;
    const first=await evaluate(client,compile),native=JSON.parse(first.native);assert.equal(audit(native),triangles);
    await evaluate(client,`(()=>{Codecs.project.load(${first.native},{path:'${name}.bbmodel',no_file:true});return true;})()`);
    const second=await evaluate(client,compile),a=first.obj.trim().split('\n'),b=second.obj.trim().split('\n');assert.equal(a.length,b.length);let delta=0;
    for(let i=0;i<a.length;i++)if(a[i]!==b[i]){const aa=a[i].split(/\s+/),bb=b[i].split(/\s+/);assert(['v','vn','vt'].includes(aa[0])&&aa[0]===bb[0]&&aa.length===bb.length);for(let j=1;j<aa.length;j++){const d=Math.abs(+aa[j]-+bb[j]);assert(Number.isFinite(d)&&d<1e-4);delta=Math.max(delta,d);}}
    for(const d of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,d),{recursive:true});
    fs.writeFileSync(path.join(folder,'Sources',name+'.bbmodel'),JSON.stringify(native,null,2)+'\n');fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),first.obj);
    fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),first.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/AtlantisMassingPalette.png'));fs.writeFileSync(path.join(folder,'Textures/AtlantisMassingPalette.png'),palette);
    const report={schema:'atlantis-massing-r26',studyOnly:true,cityAndCampaignReplaced:false,artisticApproval:false,citySourceSha256:sha(cityPath),shellSourceSha256:sha(shellPath),layoutSha256:sha(layoutPath),kitSha256:sha(kitPath),
      rings,towers:towerReports,lowTowers,retainedCourtCrystals:peripheral,clearedHomes,changedParts:[...changed],removedParts:[...removed],parts:native.elements.length,triangles,
      nativeReload:true,maximumReloadDelta:delta,blockbench:first.version,paletteUnchanged:true};
    fs.writeFileSync(path.join(folder,'Massing.json'),JSON.stringify(report,null,2)+'\n');fs.writeFileSync(path.join(evidence,'NativeModel.json'),JSON.stringify(report,null,2)+'\n');
    console.log(JSON.stringify({parts:report.parts,triangles,lowTowers:lowTowers.length,courtCrystals:peripheral.length,clearedHomes:clearedHomes.length,maximumReloadDelta:delta}));
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
