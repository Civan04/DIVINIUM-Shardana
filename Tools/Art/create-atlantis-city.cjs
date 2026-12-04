const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {spawn,execFileSync}=require('node:child_process');
const {PNG}=require('pngjs');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),evidence=process.argv[2];
if(!evidence)throw Error('Pass a durable evidence directory.');
const folder=path.join(root,'Assets/Art/Environment/Atlantis/City');
const layout=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/TerritoryStudy/ScaleStudy.json')));
const centre=layout.cityCentre,parts=[],boxFaces=[[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
function mesh(name,vertices,faces,material,section){
  let volume=0;for(const f of faces)for(let i=1;i<f.length-1;i++)volume+=dot(vertices[f[0]],cross(vertices[f[i]],vertices[f[i+1]]))/6;
  if(volume<0)faces=faces.map(f=>[...f].reverse());
  parts.push({name,vertices,faces,material,section});
}
function box(name,from,to,material,section){
  const[x,y,z]=from,[a,b,c]=to;
  mesh(name,[[x,y,z],[a,y,z],[a,b,z],[x,b,z],[x,y,c],[a,y,c],[a,b,c],[x,b,c]],boxFaces,material,section);
}
function turn(start,x,z,angle){
  const co=Math.cos(angle),si=Math.sin(angle);
  for(let n=start;n<parts.length;n++)parts[n].vertices=parts[n].vertices.map(([u,y,v])=>[x+co*u-si*v,y,z+si*u+co*v]);
}
function ring(name,x,z,r,inner,low,high,material,section,segments=96){
  const v=[],f=[];for(const[rr,y]of[[r,low],[r,high],[inner,low],[inner,high]])for(let i=0;i<segments;i++){
    const a=2*Math.PI*i/segments;v.push([x+rr*Math.cos(a),y,z+rr*Math.sin(a)]);
  }
  for(let i=0;i<segments;i++){const j=(i+1)%segments;f.push([i,j,segments+j,segments+i],
    [segments+i,segments+j,3*segments+j,3*segments+i],[2*segments+j,2*segments+i,3*segments+i,3*segments+j],
    [j,i,2*segments+i,2*segments+j]);}mesh(name,v,f,material,section);
}
function disk(name,x,z,r,low,high,material,section,segments=96){
  const v=[],f=[];for(const y of[low,high])for(let i=0;i<segments;i++){const a=i*2*Math.PI/segments;v.push([x+r*Math.cos(a),y,z+r*Math.sin(a)]);}
  v.push([x,low,z],[x,high,z]);for(let i=0;i<segments;i++){const j=(i+1)%segments;f.push([i,j,segments+j,segments+i],[2*segments,j,i],[2*segments+1,segments+i,segments+j]);}
  mesh(name,v,f,material,section);
}
function extrusion(surface,low,high,material,section){
  const n=surface.vertices.length,v=surface.vertices.map(p=>[p.x-centre.x,low,p.z-centre.z]);
  v.push(...surface.vertices.map(p=>[p.x-centre.x,high,p.z-centre.z]));
  const f=[],edges=new Map();
  for(let i=0;i<surface.triangles.length;i+=3){
    let[a,b,c]=surface.triangles.slice(i,i+3);
    if(cross(sub(v[b],v[a]),sub(v[c],v[a]))[1]<0)[b,c]=[c,b];
    f.push([a+n,b+n,c+n],[c,b,a]);
    for(const[p,q]of[[a,b],[b,c],[c,a]]){const key=[Math.min(p,q),Math.max(p,q)].join(':');if(edges.has(key))edges.delete(key);else edges.set(key,[p,q]);}
  }
  for(const[a,b]of edges.values())f.push([a,b,b+n,a+n]);
  mesh(surface.id,v,f,material,section);
}
function profilePrism(name,profile,depth,material,section){
  const turns=profile.map((p,i)=>{const a=profile[(i+1)%profile.length],b=profile[(i+2)%profile.length];return(a[0]-p[0])*(b[1]-a[1])-(a[1]-p[1])*(b[0]-a[0]);}).filter(v=>Math.abs(v)>1e-6);
  if(turns.some(v=>Math.sign(v)!==Math.sign(turns[0])))throw Error('Non-convex profile: '+name);
  const n=profile.length,v=[...profile.map(([x,y])=>[x,y,-depth/2]),...profile.map(([x,y])=>[x,y,depth/2])];
  const f=[[...Array(n).keys()].reverse(),[...Array(n).keys()].map(i=>i+n)];
  for(let i=0;i<n;i++){const j=(i+1)%n;f.push([i,j,j+n,i+n]);}mesh(name,v,f,material,section);
}
function arch(name,width,bottom,spring,thickness,depth,material,section){
  const r=width/2,profile=[[-r,bottom],[-r,spring]];
  for(let j=1;j<=12;j++){const a=Math.PI-j*Math.PI/12;profile.push([Math.cos(a)*r,spring+Math.sin(a)*r]);}
  profile.push([r,bottom]);profilePrism(name+' recess',profile,depth,6,section);
  box(name+' jamb L',[-r-thickness,bottom,-depth/2-1],[-r,spring,depth/2+1],material,section);
  box(name+' jamb R',[r,bottom,-depth/2-1],[r+thickness,spring,depth/2+1],material,section);
  for(let j=0;j<12;j++){
    const a=Math.PI-j*Math.PI/12,b=Math.PI-(j+1)*Math.PI/12;
    profilePrism(name+' voussoir '+j,[[Math.cos(a)*r,spring+Math.sin(a)*r],[Math.cos(b)*r,spring+Math.sin(b)*r],
      [Math.cos(b)*(r+thickness),spring+Math.sin(b)*(r+thickness)],[Math.cos(a)*(r+thickness),spring+Math.sin(a)*(r+thickness)]],depth+2,material,section);
  }
}
function crystal(name,x,z,r,height,floor,angle,section){
  const n=6,v=[],f=[],m=[],widths=[1,.94,.71,.37],levels=[0,.10,.55,.84];
  for(let l=0;l<4;l++)for(let i=0;i<n;i++){
    const a=angle+i*2*Math.PI/n,rr=r*widths[l]*(i%2?.82:1);
    v.push([x+Math.cos(a)*rr+r*levels[l]*.15,floor+height*levels[l],z+Math.sin(a)*rr]);
  }
  v.push([x+r*.34,floor+height,z+r*.08]);f.push([5,4,3,2,1,0]);m.push(1);
  for(let l=0;l<3;l++)for(let i=0;i<n;i++){const j=(i+1)%n;f.push([l*n+i,l*n+j,(l+1)*n+j,(l+1)*n+i]);m.push([5,2,3,7,2,5][i]);}
  for(let i=0;i<n;i++){f.push([18+i,18+(i+1)%n,24]);m.push([5,2,3,7,2,5][i]);}
  mesh(name,v,f,m,section);
}
function hipRoof(name,w,d,y,h,section){
  const v=[[-w/2,y,-d/2],[w/2,y,-d/2],[w/2,y,d/2],[-w/2,y,d/2],[-w*.23,y+h,0],[w*.23,y+h,0]];
  mesh(name,v,[[3,2,1,0],[0,1,5,4],[1,2,5],[2,3,4,5],[3,0,4]],[1,2,3,2,5],section);
}
function average(surface){const n=surface.vertices.length,x=surface.vertices.reduce((s,p)=>s+p.x,0)/n-centre.x,z=surface.vertices.reduce((s,p)=>s+p.z,0)/n-centre.z;
  return{x,z,r:Math.min(...surface.vertices.map(p=>Math.hypot(p.x-centre.x-x,p.z-centre.z-z)))-3};}

const platforms=layout.city.filter(s=>s.kind==='city_platform'),main=average(platforms.find(s=>s.id==='A'));
const inner=average(layout.city.find(s=>s.kind==='internal_zone_boundary'));
for(const s of platforms){
  if(s.id==='A'){
    extrusion({...s,id:'Foundation below outlets'},-2,.15,1,'Foundations');
    for(const band of layout.outletBand)extrusion(band,.15,3.15,1,'Foundations');
    extrusion({...s,id:'Foundation above outlets'},3.15,24,0,'Foundations');
  }else extrusion(s,-2,24,0,'Foundations');
}
for(const s of layout.city.filter(s=>s.kind==='proposed_bridge')){
  // A small positive deck offset avoids coplanar end caps against the preserved platforms.
  extrusion(s,17,24.04,0,'Bridges');
  const c=average(s),v=s.vertices.map(p=>[p.x-centre.x-c.x,p.z-centre.z-c.z]);
  const xx=v.reduce((n,p)=>n+p[0]*p[0],0),zz=v.reduce((n,p)=>n+p[1]*p[1],0),xz=v.reduce((n,p)=>n+p[0]*p[1],0);
  const a=.5*Math.atan2(2*xz,xx-zz),co=Math.cos(a),si=Math.sin(a);
  const along=v.map(p=>p[0]*co+p[1]*si),across=v.map(p=>-p[0]*si+p[1]*co);
  const halfWidth=(Math.max(...across)-Math.min(...across))/2,lo=Math.min(...along)+halfWidth,hi=Math.max(...along)-halfWidth;
  const spans=Math.max(1,Math.round((hi-lo)/65)),step=(hi-lo)/spans,pier=7,start=parts.length;
  for(let i=0;i<=spans;i++){
    const x=lo+i*step;
    box(s.id+' pier '+i,[x-pier/2,-2,-halfWidth*.82],[x+pier/2,17,halfWidth*.82],1,'Bridges');
  }
  for(let i=0;i<spans;i++)for(let j=0;j<10;j++){
    const left=lo+i*step+pier/2,right=lo+(i+1)*step-pier/2,mid=(left+right)/2,r=(right-left)/2;
    const t0=Math.PI-j*Math.PI/10,t1=Math.PI-(j+1)*Math.PI/10;
    const x0=mid+Math.cos(t0)*r,x1=mid+Math.cos(t1)*r,y0=2+Math.sin(t0)*11,y1=2+Math.sin(t1)*11;
    profilePrism(s.id+' bridge arch '+i+' '+j,[[x0,y0],[x1,y1],[x1,17],[x0,17]],halfWidth*1.64,0,'Bridges');
  }
  for(const side of[-1,1])box(s.id+' parapet '+side,[lo,24.04,side*halfWidth*.90-1],[hi,26,side*halfWidth*.90+1],0,'Bridges');
  turn(start,c.x,c.z,a);
}

// Continuous enclosures and arcades read at distance; the inner court rises above the residential ring.
ring('Outer inhabited enclosure',0,0,main.r,main.r-28,24,134,0,'Outer ring');
ring('Outer plinth band',0,0,main.r+1,main.r-30,31,38,1,'Outer ring');
ring('Outer cornice',0,0,main.r+2,main.r-32,134,141,0,'Outer ring');
ring('Outer bronze line',0,0,main.r+2.2,main.r-32.2,141,143,4,'Outer ring');
disk('Inner raised court',0,0,inner.r,24,126,0,'Inner ring');
ring('Inner enclosure',0,0,inner.r+2,inner.r-26,126,226,0,'Inner ring');
ring('Inner cornice',0,0,inner.r+4,inner.r-30,226,234,0,'Inner ring');
ring('Inner bronze line',0,0,inner.r+4.2,inner.r-30.2,234,236,4,'Inner ring');
for(const[r,base,spring,width,count,section]of[[main.r,48,92,42,96,'Outer ring'],[inner.r+2,144,184,38,80,'Inner ring']]){
  for(let i=0;i<count;i++){
    const a=2*Math.PI*i/count,start=parts.length;
    arch('Arcade '+section+' '+i,width,base,spring,4,2,0,section);
    turn(start,Math.cos(a)*(r+1),Math.sin(a)*(r+1),a-Math.PI/2);
  }
}
const axes=layout.city.filter(s=>s.kind==='proposed_bridge').map(s=>Math.atan2(average(s).z,average(s).x));
let residential=0;
for(let row=0;row<3;row++)for(let i=0;i<64;i++){
  const a=2*Math.PI*(i+(row%2)*.5)/64;
  if(axes.some(axis=>Math.abs(Math.atan2(Math.sin(a-axis),Math.cos(a-axis)))<.055))continue;
  const r=inner.r+115+row*150,start=parts.length,w=104+(i%3)*8,d=66+(i%2)*10,h=28+((i*3+row)%5)*8;
  box('Residential wing '+residential,[-w/2,24,-d/2],[w/2,24+h,d/2],i%4===0?1:0,'Residential terraces');
  hipRoof('Residential roof '+residential,w+3,d+3,24+h,9,'Residential terraces');
  for(let level=0;level<Math.floor(h/10);level++)
    box('Balcony '+residential+' '+level,[-w/2-1,31+level*10,-d/2-1],[w/2+1,32+level*10,d/2+1],1,'Residential terraces');
  turn(start,Math.cos(a)*r,Math.sin(a)*r,a+Math.PI/2);residential++;
}
// Broad stepped bases connect the crystal structures to the court, without hovering shards.
for(const s of layout.spires){
  const x=s.position.x-centre.x,z=s.position.z-centre.z;
  disk(s.id+' stepped base',x,z,s.radius*1.1,126,148,1,'Crystal court',24);
  disk(s.id+' stone crown',x,z,s.radius*1.03,148,158,0,'Crystal court',24);
  crystal(s.id+' faceted tower',x,z,s.radius*.91,s.height+24-158,158,.3+Number(s.id.slice(1))*.37,'Crystal court');
  for(let i=0;i<2;i++){
    const a=i*Math.PI+Number(s.id.slice(1))*.7,rr=s.radius*.93;
    crystal(s.id+' basal blade '+i,x+Math.cos(a)*rr,z+Math.sin(a)*rr,s.radius*.24,s.height*(i===0?.19:.25),148,a,'Crystal court');
  }
}
for(let i=0;i<30;i++){
  const a=i*2*Math.PI/30,r=inner.r-125;
  crystal('Peripheral crystal '+i,Math.cos(a)*r,Math.sin(a)*r,42+(i%3)*12,125+(i%5)*38,126,a+.1,'Peripheral crystals');
}
for(const s of platforms.filter(s=>s.id!=='A')){
  const{x,z,r}=average(s),h=s.id==='D'?178:s.id==='E'?108:84,sec='Satellite '+s.id;
  ring(s.id+' enclosure',x,z,r,r-28,24,h,0,sec);
  ring(s.id+' upper cornice',x,z,r+2,r-32,h,h+7,0,sec);
  ring(s.id+' bronze detail',x,z,r+2.2,r-32.2,h+7,h+9,4,sec);
  ring(s.id+' foot band',x,z,r+1,r-30,31,38,1,sec);
  const count=s.id==='D'?48:40;
  for(let i=0;i<count;i++){
    const a=i*2*Math.PI/count,start=parts.length;
    arch(s.id+' arcade '+i,s.id==='D'?42:32,40,Math.max(60,h-45),4,2,0,sec);
    turn(start,x+Math.cos(a)*(r+1),z+Math.sin(a)*(r+1),a-Math.PI/2);
  }
  if(s.id==='D'){
    const hole=average(layout.city.find(p=>p.kind==='roof_opening_not_ground_water')).r;
    ring('Arena continuous roof',x,z,r-28,hole,h-5,h+2,1,sec);
    ring('Arena oculus rim',x,z,hole+12,hole,h+2,h+10,0,sec);
    disk('Arena shaded stone floor',x,z,hole,24.04,26,4,sec);
    for(let i=0;i<5;i++)ring('Arena recessed seating '+i,x,z,hole-10-i*40,hole-50-i*40,26,h-30-i*24,i%2?1:0,sec);
    for(let i=0;i<24;i++){
      const a=i*2*Math.PI/24,start=parts.length;
      box('Arena roof rib '+i,[hole+14,h+2,-4],[r-34,h+6,4],0,sec);turn(start,x,z,a);
    }
  }else{
    disk(s.id+' sealed roof',x,z,r-28,h-5,h+2,1,sec);
    disk(s.id+' central closed crown',x,z,r*.48,h+2,h+10,0,sec);
    ring(s.id+' roof concentric detail',x,z,r*.72,r*.72-6,h+2,h+4,0,sec);
  }
}

function audit(){
  let triangles=0;
  for(const p of parts){
    const edges=new Map();let volume=0;
    for(const f of p.faces){
      if(f.length<3||new Set(f).size!==f.length)throw Error('Degenerate face '+p.name);
      const normal=cross(sub(p.vertices[f[1]],p.vertices[f[0]]),sub(p.vertices[f[2]],p.vertices[f[0]]));
      if(Math.hypot(...normal)<1e-6)throw Error('Zero area '+p.name);
      for(let j=1;j<f.length-1;j++){volume+=dot(p.vertices[f[0]],cross(p.vertices[f[j]],p.vertices[f[j+1]]))/6;triangles++;}
      for(let j=0;j<f.length;j++){const a=f[j],b=f[(j+1)%f.length],k=[Math.min(a,b),Math.max(a,b)].join(':');const e=edges.get(k)||{count:0,balance:0};e.count++;e.balance+=a<b?1:-1;edges.set(k,e);}
    }
    if(volume<=1e-5||[...edges.values()].some(e=>e.count!==2||e.balance!==0))throw Error('Open or inverted mesh: '+p.name);
  }
  return triangles;
}
const triangles=audit();
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  if(fs.existsSync(path.join(folder,'Sources/AtlantisCity.bbmodel'))&&!process.argv.includes('--update'))throw Error('City source exists. Explicit --update required.');
  fs.mkdirSync(evidence,{recursive:true});
  const colors=[[231,230,216],[191,205,196],[172,224,210],[107,175,177],[167,144,92],[222,243,229],[67,105,114],[130,194,191]];
  const png=new PNG({width:256,height:256});
  for(let y=0;y<256;y++)for(let x=0;x<256;x++){const c=colors[Math.floor(x/64)+4*Math.floor(y/128)],n=((x*7+y*13)%5)-2;png.data.set([...c.map(v=>v+n),255],(y*256+x)*4);}
  const texture=PNG.sync.write(png);let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'BlockbenchProfile')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    await evaluate(client,`(()=>{if(Project)Project.saved=true;newProject(Formats.free);Project.name='AtlantisCity';Project.texture_width=256;Project.texture_height=256;
      new Texture({name:'AtlantisCityPalette.png',uv_width:256,uv_height:256}).fromDataURL(${JSON.stringify('data:image/png;base64,'+texture.toString('base64'))}).add(false);return true;})()`);
    for(let offset=0;offset<parts.length;offset+=150){
      await evaluate(client,`(()=>{window.cityGroups??={};const texture=Texture.all[0];for(const part of ${JSON.stringify(parts.slice(offset,offset+150))}){
        cityGroups[part.section]??=new Group({name:part.section}).init();
        const element=new Mesh({name:part.name,vertices:Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(v=>v*16)])),faces:{}}).addTo(cityGroups[part.section]).init();
        part.faces.forEach((face,index)=>{const slot=Array.isArray(part.material)?part.material[index]:part.material,x=(slot%4)*64,y=Math.floor(slot/4)*128,uv={};
          const a=part.vertices[face[0]],b=part.vertices[face[1]],c=part.vertices[face[2]],ab=b.map((v,i)=>v-a[i]),ac=c.map((v,i)=>v-a[i]);
          const normal=[ab[1]*ac[2]-ab[2]*ac[1],ab[2]*ac[0]-ab[0]*ac[2],ab[0]*ac[1]-ab[1]*ac[0]],drop=normal.map(Math.abs).indexOf(Math.max(...normal.map(Math.abs))),axes=[0,1,2].filter(v=>v!==drop);
          const lo=axes.map(k=>Math.min(...face.map(i=>part.vertices[i][k]))),hi=axes.map(k=>Math.max(...face.map(i=>part.vertices[i][k])));
          for(const i of face)uv['v'+i]=axes.map((k,j)=>(j?y:x)+(j?8:4)+(part.vertices[i][k]-lo[j])/Math.max(.0001,hi[j]-lo[j])*(j?112:56));
          element.addFaces(new MeshFace(element,{vertices:face.map(i=>'v'+i),uv,texture:texture.uuid}));});
      }return Outliner.elements.length;})()`);
    }
    for(let i=0;i<100;i++){if(await evaluate(client,"Texture.all[0].img.complete&&Texture.all[0].img.naturalWidth===256"))break;if(i===99)throw Error('Texture failed');await new Promise(r=>setTimeout(r,100));}
    const compile="(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const f=Codecs.obj.compile({all_files:true,mtl_name:'AtlantisCity.mtl'});return {project:Codecs.project.compile({absolute_paths:false}),obj:f.obj,mtl:f.mtl,version:Blockbench.version};})()";
    const first=await evaluate(client,compile),native=JSON.parse(first.project);
    for(const e of native.elements)for(const f of Object.values(e.faces||{})){
      if(!native.textures[f.texture]&&!native.textures.some(t=>t.uuid===f.texture))throw Error('Missing native face texture');
      if(Object.values(f.uv).some(p=>p.some(v=>!Number.isFinite(v)||v<0||v>256)))throw Error('Invalid UV');
    }
    await evaluate(client,`(()=>{Codecs.project.load(${first.project},{path:'AtlantisCity.bbmodel',no_file:true});return true;})()`);
    const second=await evaluate(client,compile),a=first.obj.trim().split('\n'),b=second.obj.trim().split('\n');
    if(a.length!==b.length)throw Error('Native reopen changed OBJ length');let maximumReloadDelta=0;
    for(let i=0;i<a.length;i++)if(a[i]!==b[i]){
      const aa=a[i].trim().split(/\s+/),bb=b[i].trim().split(/\s+/);
      if(!['v','vn','vt'].includes(aa[0])||aa[0]!==bb[0]||aa.length!==bb.length)throw Error('Native reopen changed topology');
      for(let k=1;k<aa.length;k++){const delta=Math.abs(+aa[k]-+bb[k]);if(!Number.isFinite(delta)||delta>1e-4)throw Error('Native reopen changed geometry');maximumReloadDelta=Math.max(maximumReloadDelta,delta);}
    }
    for(const d of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,d),{recursive:true});
    fs.writeFileSync(path.join(folder,'Sources/AtlantisCity.bbmodel'),JSON.stringify(native,null,2)+'\n');
    fs.writeFileSync(path.join(folder,'Exports/AtlantisCity.obj'),first.obj);
    fs.writeFileSync(path.join(folder,'Exports/AtlantisCity.mtl'),first.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/AtlantisCityPalette.png'));
    fs.writeFileSync(path.join(folder,'Textures/AtlantisCityPalette.png'),texture);
    const report={schema:'atlantis-city-r23',nativeReload:true,closedOrientedParts:true,opaquePalette:true,parts:parts.length,triangles,maximumReloadDelta,
      blockbench:first.version,cityCentre:centre,horizontalMetresPerUnit:1,layoutSha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,'Assets/Art/Environment/TerritoryStudy/ScaleStudy.json'))).digest('hex'),
      platforms:platforms.map(s=>({id:s.id,...average(s)})),residentialWings:residential,mainTowers:layout.spires.length,peripheralCrystals:30,
      closedSatelliteRoofs:['C','E'],roofOpenings:['D'],mainSpireHeight:layout.mainSpireHeight,
      purpose:'Canonical reusable city exterior model for C1 vistas; not the future navigable city interiors. Artistic acceptance remains separate from technical validation.'};
    fs.writeFileSync(path.join(folder,'City.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeModel.json'),JSON.stringify(report,null,2)+'\n');
    console.log(JSON.stringify({parts:report.parts,triangles,nativeReload:true,maximumReloadDelta,residentialWings:residential,blockbench:first.version}));
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
