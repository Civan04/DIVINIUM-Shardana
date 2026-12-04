const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const {spawn, execFileSync} = require('node:child_process');
const {PNG} = require('pngjs');
const {connect} = require('./create-c1-blockbench-pilot.cjs');

const root = path.resolve(__dirname, '../..');
const folder = path.join(root, 'Assets/Art/Environment/Atlantis');
const evidence = process.argv[2];
if (!evidence) throw Error('Pass a durable evidence directory.');
const parts = [];
const boxFaces = [[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
const dot = (a,b) => a.reduce((sum,v,i) => sum + v*b[i],0);
const cross = (a,b) => [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
function mesh(name, vertices, faces, material, section, detail = false) {
  let volume = 0;
  for (const face of faces) for (let i=1;i<face.length-1;i++)
    volume += dot(vertices[face[0]],cross(vertices[face[i]],vertices[face[i+1]]))/6;
  if (volume < 0) faces = faces.map(f => [...f].reverse());
  parts.push({name,vertices,faces,material,section,detail});
}
function box(name, from, to, material, section, detail = false) {
  const [x,y,z]=from,[a,b,c]=to;
  mesh(name,[[x,y,z],[a,y,z],[a,b,z],[x,b,z],[x,y,c],[a,y,c],[a,b,c],[x,b,c]],boxFaces,material,section,detail);
}
function ring(name, x,z,outer,inner,bottom,top,material,section,segments=48,detail=false) {
  const vertices=[],faces=[];
  for (const [r,y] of [[outer,bottom],[outer,top],[inner,bottom],[inner,top]])
    for(let i=0;i<segments;i++){const a=i*Math.PI*2/segments;vertices.push([x+Math.cos(a)*r,y,z+Math.sin(a)*r]);}
  for(let i=0;i<segments;i++){
    const j=(i+1)%segments;
    faces.push([i,j,segments+j,segments+i],
      [segments+i,segments+j,segments*3+j,segments*3+i],
      [segments*2+j,segments*2+i,segments*3+i,segments*3+j],
      [j,i,segments*2+i,segments*2+j]);
  }
  mesh(name,vertices,faces,material,section,detail);
}
function disk(name,x,z,r,bottom,top,material,section,segments=48,detail=false) {
  const vertices=[],faces=[];
  for(const y of [bottom,top])for(let i=0;i<segments;i++){
    const a=i*Math.PI*2/segments;vertices.push([x+Math.cos(a)*r,y,z+Math.sin(a)*r]);
  }
  vertices.push([x,bottom,z],[x,top,z]);
  for(let i=0;i<segments;i++){const j=(i+1)%segments;
    faces.push([i,j,segments+j,segments+i],[segments*2,j,i],[segments*2+1,segments+i,segments+j]);
  }
  mesh(name,vertices,faces,material,section,detail);
}
function spire(name,x,z,height,radius,angle,section,detail=false) {
  const sides=5,vertices=[],faces=[],materials=[];
  const rotation=angle*Math.PI/180;
  for(const [fraction,scale,lean] of [[0,1.22,0],[.13,.96,-.18],[.58,.65,.08],[.86,.39,.35]])
    for(let i=0;i<sides;i++){
      const a=rotation+i*Math.PI*2/sides;
      vertices.push([x+Math.cos(a)*radius*scale+lean*radius,4.2+height*fraction,z+Math.sin(a)*radius*scale]);
    }
  vertices.push([x+radius*.72,4.2+height,z+radius*.17]);
  faces.push([4,3,2,1,0]);materials.push(6);
  for(let level=0;level<3;level++)for(let i=0;i<sides;i++){
    const j=(i+1)%sides;
    faces.push([level*sides+i,level*sides+j,(level+1)*sides+j,(level+1)*sides+i]);materials.push([1,7,2,7,0][i]);
  }
  for(let i=0;i<sides;i++){faces.push([15+i,15+(i+1)%sides,20]);materials.push([0,1,2,7,0][i]);}
  mesh(name,vertices,faces,materials,section,detail);
}
function bridge(name, a,b, section) {
  const dx=b[0]-a[0],dz=b[1]-a[1],length=Math.hypot(dx,dz),ux=dx/length,uz=dz/length;
  const local=[];const first=parts.length;
  box(name+' deck',[-1,1.78,0],[1,2.04,length],5,section);
  for(const side of [-1,1]){
    box(name+' parapet '+side,[side<0?-1:.84,2.04,0],[side<0?-.84:1,2.37,length],0,section);
    box(name+' bronze rail '+side,[side<0?-1.01:.83,2.37,0],[side<0?-.83:1.01,2.43,length],4,section,true);
  }
  const spans=Math.max(1,Math.round(length/3.3)),step=length/spans,pier=.43;
  for(let i=0;i<=spans;i++)box(name+' pier '+i,[-.84,-1.75,Math.max(0,i*step-pier/2)],[.84,1.78,Math.min(length,i*step+pier/2)],6,section);
  for(let i=0;i<spans;i++){
    const start=i*step+pier/2,end=(i+1)*step-pier/2,r=(end-start)/2;
    for(let j=0;j<10;j++){
      const t0=Math.PI-j*Math.PI/10,t1=Math.PI-(j+1)*Math.PI/10;
      const z0=(start+end)/2+Math.cos(t0)*r,z1=(start+end)/2+Math.cos(t1)*r;
      const y0=.22+Math.sin(t0)*1.31,y1=.22+Math.sin(t1)*1.31;
      const profile=[[y0,z0],[y1,z1],[1.78,z1],[1.78,z0]];
      mesh(name+' arch '+i+' '+j,[...profile.map(([y,z])=>[-.84,y,z]),...profile.map(([y,z])=>[.84,y,z])],boxFaces,0,section);
    }
  }
  for(let i=first;i<parts.length;i++){
    const part=parts[i];local.push(part);
    part.vertices=part.vertices.map(([x,y,z])=>[a[0]+uz*x+ux*z,y,a[1]-ux*x+uz*z]);
  }
  return local;
}

// The rings and courtyards are annuli with inner walls and undersides, not uncapped cylinders.
disk('Main submerged foundation',0,0,14.8,-1.8,.22,6,'Central rings');
disk('Main terrace',0,0,14.65,.22,.46,5,'Central rings');
ring('Outer enclosure',0,0,14.9,14.1,.46,2.72,0,'Central rings');
ring('Outer coping',0,0,15.12,13.94,2.72,2.97,0,'Central rings');
ring('Detail outer bronze inlay',0,0,14.915,14.9,.88,1.03,4,'Central rings',64,true);
disk('Raised inner island',0,1.0,10.65,.46,3.35,6,'Central rings');
ring('Inner sacred enclosure',0,1,10.8,10.12,3.35,4.48,0,'Central rings');
ring('Inner coping',0,1,10.96,9.96,4.48,4.68,0,'Central rings');
disk('Crystal dais',0,1,7.4,3.35,4.22,7,'Central rings');
for(let i=0;i<40;i++){
  const a=i*Math.PI*2/40,r=14.91,x=Math.cos(a)*r,z=Math.sin(a)*r;
  const start=parts.length;
  box('Detail outer buttress '+i,[-.18,.46,-.10],[.18,2.71,.10],6,'Central rings',true);
  parts[start].vertices=parts[start].vertices.map(([u,y,v])=>[x+u*Math.cos(a)-v*Math.sin(a),y,z+u*Math.sin(a)+v*Math.cos(a)]);
}

const satellites=[
  {name:'Eastern ring',x:18.6,z:10.5,r:6.4,hole:3.0},
  {name:'Forecourt disc',x:17.4,z:-10.1,r:5.4,hole:0},
  {name:'Western ring',x:-14.7,z:9.0,r:4.2,hole:2.0},
];
for(const s of satellites){
  if(s.hole>0){
    ring(s.name+' foundation',s.x,s.z,s.r,s.hole,-1.8,.46,6,s.name);
    ring(s.name+' promenade',s.x,s.z,s.r-.12,s.hole+.12,.46,1.65,5,s.name);
  }else disk(s.name+' foundation',s.x,s.z,s.r,-1.8,1.65,5,s.name);
  ring(s.name+' wall',s.x,s.z,s.r,s.r-.45,1.65,2.25,0,s.name);
  ring(s.name+' crown',s.x,s.z,s.r+.12,s.r-.57,2.25,2.46,0,s.name);
  if(s.hole>0)ring(s.name+' inner reveal',s.x,s.z,s.hole+.34,s.hole,1.65,2.13,0,s.name);
  ring('Detail '+s.name+' inlay',s.x,s.z,s.r+.015,s.r,1.27,1.39,4,s.name,48,true);
}

// One dominant, irregular obelisk and asymmetric secondary needles follow the artwork's silhouette.
for(const spec of [
  ['Crown spire',.4,2.5,32.8,1.6,18],['High western needle',-5.4,2.8,25.5,1.0,-15],
  ['High eastern needle',5.0,3.6,22.0,1.15,42],['Front blade',1.4,-2.9,17.2,1.5,6],
  ['Eastern blade',7.4,.2,16.1,.98,35],['Western blade',-7.3,-.2,15.4,1.12,12],
  ['Rear needle',-2.3,6.3,20.1,.84,-32],['Rear eastern needle',4.2,7.3,17.8,.79,9],
  ['Central folded blade',-2.2,-.8,12.5,1.33,72],
])spire(...spec,'Crystal crown');
for(let i=0;i<13;i++){
  const a=i*Math.PI*2/13,r=i%2===0?11.55:8.5;
  spire('Detail peripheral shard '+i,Math.cos(a)*r,Math.sin(a)*r,3.2+(i%4)*1.4,.45+(i%3)*.13,i*31,'Peripheral shards',true);
}
bridge('Southwestern causeway',[-11.5,-7.2],[-30,-19],'Causeways');
bridge('Eastern ring causeway',[24.2,10.5],[38,10.5],'Causeways');
bridge('Northern causeway',[18.6,16.5],[18.6,30],'Causeways');
bridge('Forecourt causeway',[22.4,-10.1],[33.5,-10.1],'Causeways');
bridge('Eastern connector',[9.9,6],[13.5,8.0],'Causeways');
bridge('Forecourt connector',[10,-6.1],[12.8,-8],'Causeways');

function auditParts() {
  for(const part of parts){
    const edges=new Map();let volume=0;
    for(const f of part.faces){
      for(let i=0;i<f.length;i++){
        const a=f[i],b=f[(i+1)%f.length],key=[Math.min(a,b),Math.max(a,b)].join(',');
        const edge=edges.get(key)||{count:0,balance:0};edge.count++;edge.balance+=a<b?1:-1;edges.set(key,edge);
      }
      for(let i=1;i<f.length-1;i++)volume+=dot(part.vertices[f[0]],cross(part.vertices[f[i]],part.vertices[f[i+1]]))/6;
    }
    if([...edges.values()].some(e=>e.count!==2||e.balance!==0)||volume<=1e-7)
      throw Error('Open, inverted or degenerate part: '+part.name+' (volume '+volume+')');
  }
}
auditParts();
const cityParts=[...parts];parts.length=0;
bridge('Causeway bay',[0,0],[0,3.3],'Causeway module');auditParts();
const bayParts=[...parts];parts.length=0;
disk('Causeway joint foundation',0,0,1.18,-1.75,1.78,6,'Causeway joint',16);
disk('Causeway joint deck',0,0,1.25,1.78,2.04,5,'Causeway joint',16);auditParts();
const models=[{name:'AtlantisLandmark',parts:cityParts},{name:'AtlantisCauseway',parts:bayParts},{name:'AtlantisCausewayJoint',parts:[...parts]}];
async function evaluate(client,expression) {
  const result=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});
  if(result.exceptionDetails)throw Error(JSON.stringify(result.exceptionDetails));
  return result.result.value;
}
(async()=>{
  for(const model of models)if(fs.existsSync(path.join(folder,'Sources',model.name+'.bbmodel'))&&!process.argv.includes('--update-canonical'))
    throw Error('Canonical model exists; edit it or explicitly update the same canonical source.');
  fs.mkdirSync(evidence,{recursive:true});
  const colors=[[214,224,215],[174,220,210],[74,128,139],[61,83,90],[165,136,86],[184,199,191],[126,151,149],[133,185,184]];
  const png=new PNG({width:256,height:256});
  for(let y=0;y<256;y++)for(let x=0;x<256;x++){
    const color=colors[Math.floor(x/64)+Math.floor(y/128)*4],noise=((x*17+y*31)%5)-2;
    png.data.set([...color.map(c=>c+noise),255],(y*256+x)*4);
  }
  const texture=PNG.sync.write(png);let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'BlockbenchProfile')],{stdio:'ignore'});
    for(let i=0;i<120;i++){
      try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}
      await new Promise(r=>setTimeout(r,200));
    }
    if(!client)throw Error('Cannot start isolated Blockbench.');
    const exports=[];
    for(const model of models){
    const source=path.join(folder,'Sources',model.name+'.bbmodel');
    await evaluate(client,`(()=>{
      if(Project)Project.saved=true;
      newProject(Formats.free);Project.name=${JSON.stringify(model.name)};Project.texture_width=256;Project.texture_height=256;
      const texture=new Texture({name:'AtlantisPalette.png',uv_width:256,uv_height:256}).fromDataURL(${JSON.stringify('data:image/png;base64,'+texture.toString('base64'))}).add(false);
      const groups={};
      for(const part of ${JSON.stringify(model.parts)}){
        groups[part.section]??=new Group({name:part.section}).init();
        const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(v=>v*16)]));
        const element=new Mesh({name:part.name,vertices,faces:{}}).addTo(groups[part.section]).init();
        part.faces.forEach((f,index)=>{
          const material=Array.isArray(part.material)?part.material[index]:part.material;
          const x=(material%4)*64,y=Math.floor(material/4)*128,keys=f.map(i=>'v'+i),uv={};
          keys.forEach((key,i)=>{const a=i*Math.PI*2/keys.length;uv[key]=[x+32+Math.cos(a)*27,y+64+Math.sin(a)*57];});
          element.addFaces(new MeshFace(element,{vertices:keys,uv,texture:texture.uuid}));
        });
      }
      return Outliner.elements.length;
    })()`);
    for(let i=0;i<100;i++){
      if(await evaluate(client,"Texture.all[0].img.complete&&Texture.all[0].img.naturalWidth===256"))break;
      if(i===99)throw Error('Atlas texture did not load.');await new Promise(r=>setTimeout(r,100));
    }
    const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const files=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(model.name+'.mtl')}});return {project:Codecs.project.compile({absolute_paths:false}),obj:files.obj,mtl:files.mtl,version:Blockbench.version};})()`;
    const out=await evaluate(client,compile);
    await evaluate(client,`(()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});return true;})()`);
    const round=await evaluate(client,compile),a=out.obj.trim().split('\n'),b=round.obj.trim().split('\n');
    const maximumDelta={v:0,vn:0,vt:0},differences=[];
    for(let i=0;i<a.length;i++){
      if(a[i]===b[i])continue;
      const aa=a[i].trim().split(/\s+/),bb=(b[i]||'').trim().split(/\s+/),kind=aa[0];
      if(!Object.hasOwn(maximumDelta,kind)||kind!==bb[0]||aa.length!==bb.length){differences.push({i,a:a[i],b:b[i]});continue;}
      for(let j=1;j<aa.length;j++){
        const delta=Math.abs(+aa[j]-+bb[j]);maximumDelta[kind]=Math.max(maximumDelta[kind],delta);
        if(!Number.isFinite(delta)||delta>(kind==='vn'?1e-5:1e-6))differences.push({i,a:a[i],b:b[i]});
      }
    }
    if(a.length!==b.length||differences.length){
      fs.writeFileSync(path.join(evidence,model.name+'_First.obj'),out.obj);
      fs.writeFileSync(path.join(evidence,model.name+'_Reload.obj'),round.obj);
      throw Error('Native reload changed exported geometry: '+JSON.stringify({lengths:[a.length,b.length],differences:differences.slice(0,8)}));
    }
    for(const dir of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,dir),{recursive:true});
    fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2)+'\n');
    fs.writeFileSync(path.join(folder,'Exports',model.name+'.obj'),out.obj);
    fs.writeFileSync(path.join(folder,'Exports',model.name+'.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/AtlantisPalette.png'));
    exports.push({name:model.name,parts:model.parts.length,blockbench:out.version,maximumReloadDelta:maximumDelta});
    }
    fs.writeFileSync(path.join(folder,'Textures/AtlantisPalette.png'),texture);
    const reference='/mnt/01DA36695086D2D0/Documenti/UNIVERSIT\u00c0/DIVINIUM SHARDANA/Divinium Shardana Map.png';
    const report={exports,nativeReload:true,toleranceMetres:1e-6,parts:cityParts.length,
      closedOrientedParts:true,satellites:3,mainSpires:9,peripheralShards:13,
      reference,referenceSha256:crypto.createHash('sha256').update(fs.readFileSync(reference)).digest('hex'),
      purpose:'Reusable distant 3D landmark; not the navigable city or a real-world metric reconstruction',
      sections:[...new Set(cityParts.map(p=>p.section))],
      bridgeEnds:[{name:'Southwestern',x:-30,z:-19,dx:-18.5,dz:-11.8},{name:'Eastern',x:38,z:10.5,dx:1,dz:0},
        {name:'Northern',x:18.6,z:30,dx:0,dz:1},{name:'Forecourt',x:33.5,z:-10.1,dx:1,dz:0}]};
    fs.writeFileSync(path.join(folder,'Landmark.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeModel.json'),JSON.stringify(report,null,2));
    console.log(JSON.stringify(report));
  }finally{
    if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}
    if(app)app.kill();
  }
})().catch(e=>{console.error(e);process.exitCode=1;});
