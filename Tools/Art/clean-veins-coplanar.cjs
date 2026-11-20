// Offline native face trimming. Requires polygon-clipping 0.15.7 (MIT) in NODE_PATH.
const fs=require('node:fs'),path=require('node:path'),clip=require('polygon-clipping');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const {evaluate,backup,exportModels,folder,audit}=require('./refine-veins-stability.cjs');
const inspection=JSON.parse(fs.readFileSync(process.argv[3]));
const counts=new Map();for(const p of inspection.instances){const n=path.basename(p.prefab,'.prefab');counts.set(n,(counts.get(n)||0)+1);}
const selectedIndex=process.argv.indexOf('--models');
const selected=selectedIndex>=0?new Set((process.argv[selectedIndex+1]||'').split(',').filter(Boolean)):null;
if(selected&&selected.size===0)throw Error('--models requires at least one canonical model name.');
const editable=n=>(!selected||selected.has(n))&&counts.get(n)===1&&!/Wall4|Arch4|Pier$|Bank4|Bridge4|Stair1_5|Counterweight|Paratia|Console|Chest|Lamp|Debris|Channel4|SupportBeam|BeamCradle|Leaf|Grate|Gate|WallCommand|WallWinch|WoodCrossing/.test(n);
const sub=(a,b)=>a.map((v,i)=>v-b[i]),dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
function rotate(p,a,inverse=false){let v=[...p];for(const axis of inverse?[1,0,2]:[2,0,1]){const t=a[axis]*Math.PI/180*(inverse?-1:1),c=Math.cos(t),s=Math.sin(t),[x,y,z]=v;v=axis===0?[x,y*c-z*s,y*s+z*c]:axis===1?[x*c+z*s,y,-x*s+z*c]:[x*c-y*s,x*s+y*c,z];}return v;}
const area=p=>Math.abs(p.reduce((s,v,i)=>{const b=p[(i+1)%p.length];return s+v[0]*b[1]-b[0]*v[1];},0)/2);
const geometryArea=p=>p.reduce((s,r)=>s+area(r[0])-r.slice(1).reduce((n,h)=>n+area(h),0),0);
function cubeFaces(e){const[a,b,c]=e.from,[d,f,g]=e.to;return{north:[[d,b,c],[a,b,c],[a,f,c],[d,f,c]],south:[[a,b,g],[d,b,g],[d,f,g],[a,f,g]],west:[[a,b,c],[a,b,g],[a,f,g],[a,f,c]],east:[[d,b,g],[d,b,c],[d,f,c],[d,f,g]],up:[[a,f,g],[d,f,g],[d,f,c],[a,f,c]],down:[[a,b,c],[d,b,c],[d,b,g],[a,b,g]]};}
const all=[],sources=new Map();
for(const [order,instance]of inspection.instances.entries()){
 const name=path.basename(instance.prefab,'.prefab');if(!sources.has(name))sources.set(name,JSON.parse(fs.readFileSync(path.join(folder,'Sources',name+'.bbmodel'))));
 if(/SluiceLeaf|PressurePedestrianLeaf|PressureWaterLeaf|PatrolGrate|Paratia4|ChestBase|ChestLid/.test(name))continue;
 const model=sources.get(name),angles=['x','y','z'].map(k=>instance.rotation[k]),scale=['x','y','z'].map(k=>instance.scale[k]),origin=['x','y','z'].map(k=>instance.position[k]);
 for(const e of model.elements.filter(e=>e.export!==false)){
  const cubes=e.type==='mesh'?null:cubeFaces(e);
  for(const[key,face]of Object.entries(e.faces).filter(([,f])=>f.texture!==null)){
   const local=e.type==='mesh'?face.vertices.map(k=>e.vertices[k]):cubes[key];if(!local||local.length<3)continue;
   const pivot=e.origin||[0,0,0],rot=e.rotation||[0,0,0];
   const world=local.map(p=>rotate(sub(p,pivot),rot).map((v,i)=>(v+pivot[i])/16*scale[i])).map(p=>rotate(p,angles).map((v,i)=>v+origin[i]));
   let normal=cross(sub(world[1],world[0]),sub(world[2],world[0])),len=Math.hypot(...normal);if(len<1e-8)continue;normal=normal.map(v=>v/len);
   const distance=dot(normal,world[0]),axis=normal.map(Math.abs).indexOf(Math.max(...normal.map(Math.abs))),ring=world.map(p=>p.filter((_,i)=>i!==axis));
   const uv=e.type==='mesh'?face.vertices.map(k=>face.uv[k]):[[face.uv[0],face.uv[3]],[face.uv[2],face.uv[3]],[face.uv[2],face.uv[1]],[face.uv[0],face.uv[1]]];
   const inverse=p=>rotate(sub(p,origin),angles,true).map((v,i)=>v/scale[i]*16).map((v,i)=>v-pivot[i]);
   const toLocal=p=>rotate(inverse(p),rot,true).map((v,i)=>v+pivot[i]);
   const localNormal=cross(sub(local[1],local[0]),sub(local[2],local[0]));
   all.push({name,uuid:e.uuid,key,face,normal,localNormal,distance,axis,ring,uv,order,world,toLocal,editable:editable(name)});
  }
 }
}
const buckets=new Map();for(const f of all){const key=[...f.normal,f.distance].map(n=>Math.round(n*1e4)).join(',');if(!buckets.has(key))buckets.set(key,[]);buckets.get(key).push(f);}
const patches=new Map(),report=[];
function bary(p,a,b,c){const v=sub(b,a),w=sub(c,a),q=sub(p,a),den=v[0]*w[1]-v[1]*w[0];if(Math.abs(den)<1e-12)return null;const s=(q[0]*w[1]-q[1]*w[0])/den,t=(v[0]*q[1]-v[1]*q[0])/den;return[1-s-t,s,t];}
for(const group of buckets.values()){
 group.sort((a,b)=>Number(a.editable)-Number(b.editable)||a.order-b.order);
 let covered=[];
 for(const f of group){
  const polygon=[[f.ring]],initial=area(f.ring);if(initial<1e-7)continue;
  const remaining=f.editable&&covered.length?clip.difference(polygon,covered):polygon;
  const removed=initial-geometryArea(remaining);
  if(f.editable&&removed>1e-6){
   const point=v=>{const world=[];let k=0;for(let i=0;i<3;i++)world[i]=i===f.axis?0:v[k++];world[f.axis]=(f.distance-dot(f.normal,world))/f.normal[f.axis];
    let weights=null,indices=null;for(let i=1;i<f.ring.length-1;i++){const b=bary(v,f.ring[0],f.ring[i],f.ring[i+1]);if(b&&b.every(n=>n>=-1e-5)){weights=b;indices=[0,i,i+1];break;}}
    if(!weights)throw Error('UV interpolation outside source face '+f.name+' '+f.key);
    return{position:f.toLocal(world),uv:[0,1].map(i=>weights.reduce((s,w,j)=>s+w*f.uv[indices[j]][i],0))};};
   const p={uuid:f.uuid,key:f.key,normal:f.localNormal,polygons:remaining.map(poly=>poly.map(r=>r.slice(0,-1).map(point)))};
   if(!patches.has(f.name))patches.set(f.name,[]);patches.get(f.name).push(p);report.push({model:f.name,element:f.uuid,face:f.key,removedArea:removed,fragments:remaining.length});
  }
  covered=covered.length?clip.union(covered,polygon):polygon;
 }
}
async function main(){
 fs.writeFileSync(path.join(audit,'CoplanarPlan.json'),JSON.stringify(report,null,2));if(process.argv.includes('--plan')){console.log({models:patches.size,faces:report.length});return;}
 const client=await connect();try{for(const[name,changes]of patches){
  const file=path.join(folder,'Sources',name+'.bbmodel');backup(name,file);
  const out=await evaluate(client,`(()=>{
   Codecs.project.load(${JSON.stringify(sources.get(name))},{path:${JSON.stringify(file)},no_file:true});
   for(const patch of ${JSON.stringify(changes)}){
    const e=Outliner.elements.find(v=>v.uuid===patch.uuid);if(!e)throw Error('Missing native element');
    if(e instanceof Cube)e.faces[patch.key].texture=null;else delete e.faces[patch.key];
    const texture=Texture.all[0].uuid;
    for(const polygon of patch.polygons){
     const project=v=>{const axis=patch.normal.map(Math.abs).indexOf(Math.max(...patch.normal.map(Math.abs)));return new THREE.Vector2(...v.position.filter((_,i)=>i!==axis));};
     const triangles=THREE.ShapeUtils.triangulateShape(polygon[0].map(project),polygon.slice(1).map(r=>r.map(project)));
     const points=polygon.flat(),vertices=Object.fromEntries(points.map((p,i)=>['v'+i,p.position.map(v=>Number(v.toFixed(5)))]));
     const mesh=new Mesh({name:e.name+' trimmed '+patch.key,origin:[...(e.origin||[0,0,0])],rotation:[...(e.rotation||[0,0,0])],vertices,faces:{}}).addTo(e.parent).init();
     for(const triangle of triangles){const keys=triangle.map(i=>'v'+i),uv=Object.fromEntries(triangle.map(i=>['v'+i,points[i].uv]));const face=new MeshFace(mesh,{vertices:keys,uv,texture});mesh.addFaces(face);if(face.getNormal(true).reduce((s,v,i)=>s+v*patch.normal[i],0)<0)face.vertices.reverse();}
    }
   }
   Canvas.updateAll();Project.saved=true;return Codecs.project.compile({absolute_paths:false});})()`);
  fs.writeFileSync(file,JSON.stringify(JSON.parse(out),null,2)+'\n');
 }}finally{client.close();}
 await exportModels([...patches.keys()]);console.log({models:patches.size,faces:report.length,removedArea:report.reduce((s,r)=>s+r.removedArea,0)});
}
main().catch(e=>{console.error(e);process.exitCode=1;});
