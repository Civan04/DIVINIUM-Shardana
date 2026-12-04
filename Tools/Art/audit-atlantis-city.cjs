const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Atlantis/City');
const model=JSON.parse(fs.readFileSync(path.join(folder,'Sources/AtlantisCity.bbmodel')));
const manifest=JSON.parse(fs.readFileSync(path.join(folder,'City.json')));
const layout=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/TerritoryStudy/ScaleStudy.json')));
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
let faces=0,triangles=0;
for(const t of model.textures){const png=PNG.sync.read(Buffer.from(t.source.split(',')[1],'base64'));for(let i=3;i<png.data.length;i+=4)assert.equal(png.data[i],255,'Unexpected palette transparency');}
const bounds=[[Infinity,Infinity,Infinity],[-Infinity,-Infinity,-Infinity]];
for(const part of model.elements){
  const edges=new Map();let volume=0;
  for(const p of Object.values(part.vertices))for(let i=0;i<3;i++){assert(Number.isFinite(p[i]));bounds[0][i]=Math.min(bounds[0][i],p[i]/16);bounds[1][i]=Math.max(bounds[1][i],p[i]/16);}
  for(const f of Object.values(part.faces)){
    faces++;const points=f.vertices.map(v=>part.vertices[v]);
    assert(points.every(Boolean),'Undefined vertex: '+part.name);
    assert(model.textures[f.texture]||model.textures.some(t=>t.uuid===f.texture),'Missing texture: '+part.name);
    assert(Object.values(f.uv).every(p=>p.length===2&&p.every(v=>Number.isFinite(v)&&v>=0&&v<=256)),'Invalid UV: '+part.name);
    assert(Math.hypot(...cross(sub(points[1],points[0]),sub(points[2],points[0])))>1e-6,'Degenerate face: '+part.name);
    for(let i=1;i<points.length-1;i++){volume+=dot(points[0],cross(points[i],points[i+1]))/6;triangles++;}
    for(let i=0;i<f.vertices.length;i++){const a=f.vertices[i],b=f.vertices[(i+1)%f.vertices.length],key=[a,b].sort().join(':');
      const e=edges.get(key)||{count:0,balance:0};e.count++;e.balance+=a<b?1:-1;edges.set(key,e);}
  }
  assert(volume>0,'Inverted component: '+part.name);
  assert([...edges.values()].every(e=>e.count===2&&e.balance===0),'Open component: '+part.name);
}
assert.equal(model.elements.length,manifest.parts);assert.equal(triangles,manifest.triangles);
assert.equal(manifest.layoutSha256,crypto.createHash('sha256').update(fs.readFileSync(path.join(root,'Assets/Art/Environment/TerritoryStudy/ScaleStudy.json'))).digest('hex'));
assert.deepEqual(manifest.closedSatelliteRoofs,['C','E']);assert.deepEqual(manifest.roofOpenings,['D']);
const main=manifest.platforms.find(p=>p.id==='A');
for(const s of manifest.platforms.filter(p=>p.id!=='A'))assert(Math.hypot(s.x-main.x,s.z-main.z)>s.r+main.r,'Satellite penetrates main body');
assert.equal(model.elements.filter(p=>p.name==='C sealed roof'||p.name==='E sealed roof').length,2);
assert.equal(model.elements.filter(p=>p.name==='Arena continuous roof').length,1);
assert.equal(manifest.mainTowers,9);assert.equal(manifest.mainSpireHeight,layout.mainSpireHeight);
const report={passed:true,parts:model.elements.length,faces,triangles,boundsMetres:bounds,opaqueTextures:true,closedOrientedComponents:true,
  paletteAssignedOnEveryFace:true,approvedGeographicSourceUnchanged:true,satellitesSeparate:true,arenaOnlyRoofOpening:true,
  scope:'Native topology and source consistency, not artistic approval or future navigable interiors.'};
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(report,null,2)+'\n');
console.log(JSON.stringify(report,null,2));
