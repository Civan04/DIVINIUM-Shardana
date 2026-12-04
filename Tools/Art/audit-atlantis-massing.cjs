const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),art='Assets/Art/Environment/Atlantis/MassingStudy',read=p=>JSON.parse(fs.readFileSync(path.join(root,p))),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const m=read(art+'/Massing.json'),native=read(art+'/Sources/AtlantisMassingStudy.bbmodel'),old=read('Assets/Art/Environment/Atlantis/SpireKit/Sources/AtlantisSpireReviewShell.bbmodel');
assert.equal(sha('Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel'),m.citySourceSha256);
assert.equal(sha('Assets/Art/Environment/Atlantis/SpireKit/Sources/AtlantisSpireReviewShell.bbmodel'),m.shellSourceSha256);
assert.equal(sha('Assets/Art/Environment/TerritoryStudy/ScaleStudy.json'),m.layoutSha256);
assert.equal(sha('Assets/Art/Environment/Atlantis/SpireKit/Kit.json'),m.kitSha256);
const palette=fs.readFileSync(path.join(root,art+'/Textures/AtlantisMassingPalette.png'));
assert(palette.equals(fs.readFileSync(path.join(root,'Assets/Art/Environment/Atlantis/SpireKit/Textures/AtlantisSpirePalette.png'))));
assert.equal(native.textures.length,1);assert(Buffer.from(native.textures[0].source.split(',')[1],'base64').equals(palette));
const png=PNG.sync.read(palette);for(let i=3;i<png.data.length;i+=4)assert.equal(png.data[i],255);
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
const byName=new Map(native.elements.map(e=>[e.name,e]));assert.equal(byName.size,native.elements.length);
let triangles=0;const bounds=[[Infinity,Infinity,Infinity],[-Infinity,-Infinity,-Infinity]];
for(const e of native.elements){const edges=new Map();let volume=0;
  for(const p of Object.values(e.vertices))for(let k=0;k<3;k++){assert(Number.isFinite(p[k]));bounds[0][k]=Math.min(bounds[0][k],p[k]/16);bounds[1][k]=Math.max(bounds[1][k],p[k]/16);}
  for(const f of Object.values(e.faces)){
    const v=f.vertices.map(k=>e.vertices[k]);assert(v.every(Boolean));assert(Math.hypot(...cross(sub(v[1],v[0]),sub(v[2],v[0])))>1e-6,'Degenerate '+e.name);
    assert(native.textures[f.texture]||native.textures.some(t=>t.uuid===f.texture));
    assert.equal(Object.keys(f.uv).length,f.vertices.length);assert(Object.values(f.uv).every(uv=>uv.length===2&&uv.every(v=>Number.isFinite(v)&&v>=0&&v<=256)));
    for(let i=1;i<v.length-1;i++){volume+=dot(v[0],cross(v[i],v[i+1]))/6;triangles++;}
    for(let i=0;i<f.vertices.length;i++){const a=f.vertices[i],b=f.vertices[(i+1)%f.vertices.length],key=[a,b].sort().join(':');const p=edges.get(key)||{count:0,balance:0};p.count++;p.balance+=a<b?1:-1;edges.set(key,p);}
  }assert(volume>0,'Inverted '+e.name);assert([...edges.values()].every(p=>p.count===2&&p.balance===0),'Open '+e.name);
}
function geo(e){return{vertices:e.vertices,faces:Object.values(e.faces).map(f=>({vertices:f.vertices,uv:f.uv,texture:f.texture}))};}
let untouched=0;for(const e of old.elements){
  if(m.removedParts.includes(e.name)){assert(!byName.has(e.name));continue;}
  assert(byName.has(e.name),'Missing original part '+e.name);
  if(!m.changedParts.includes(e.name)){assert.deepEqual(geo(byName.get(e.name)),geo(e),'Unexpected geometry change '+e.name);untouched++;}
}
for(const t of m.towers){
  assert.equal(sha(t.sourcePath),t.sourceSha256);const source=read(t.sourcePath);
  for(const src of source.elements){const e=byName.get(t.id+' '+src.name);assert(e);assert.equal(Object.keys(e.vertices).length,Object.keys(src.vertices).length);
    for(const[k,p]of Object.entries(src.vertices)){
      const expected=[p[0]/16*t.scaleX+t.x,p[1]/16+t.position.y,p[2]/16*t.scaleZ+t.z];
      expected.forEach((v,i)=>assert(Math.abs(e.vertices[k][i]/16-v)<1e-5,'Tower changed beyond horizontal massing: '+t.id));
    }
  }
}
assert.equal(m.lowTowers.length,10);
for(const t of m.lowTowers){
  const radius=Math.hypot(t.x,t.z);assert(radius-t.footprintRadius>m.rings.inner.outerBase);assert(radius+t.footprintRadius<m.rings.outer.innerBase);
  assert(byName.has('Outer low tower '+t.id+' stone foot')&&byName.has('Outer low tower '+t.id+' broad blade'));
  for(const e of native.elements.filter(e=>e.name.startsWith('Residential wing '))){const v=Object.values(e.vertices),x=v.reduce((s,p)=>s+p[0]/16,0)/v.length,z=v.reduce((s,p)=>s+p[2]/16,0)/v.length;assert(Math.hypot(x-t.x,z-t.z)>=t.footprintRadius+90-1e-5,'House overlaps low tower');}
}
for(const[label,r]of Object.entries(m.rings)){
  const e=byName.get(label==='inner'?'Inner inclined enclosure':'Outer substantial enclosure');assert(e);
  const v=Object.values(e.vertices).map(p=>p.map(n=>n/16));
  for(const[y,lo,hi]of[[r.baseY,r.innerBase,r.outerBase],[r.topY,r.innerTop,r.outerTop]]){
    const radii=v.filter(p=>Math.abs(p[1]-y)<1e-5).map(p=>Math.hypot(p[0],p[2]));
    assert(Math.abs(Math.min(...radii)-lo)<1e-5&&Math.abs(Math.max(...radii)-hi)<1e-5);
  }
}
assert.equal(native.elements.length,m.parts);assert.equal(triangles,m.triangles);assert(m.nativeReload&&m.maximumReloadDelta<1e-4);
const report={passed:true,parts:native.elements.length,triangles,boundsMetres:bounds,untouchedOriginalParts:untouched,closedOrientedComponents:true,paletteAssigned:true,opaquePalette:true,
  oldSourcesAndPalettePreserved:true,mainTowerHeightsAndAnchorsPreserved:true,inwardThickenedRings:true,lowerOuterTowers:10,clearedHomes:m.clearedHomes.length,scope:'Technical checks, not artistic approval.'};
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report,null,2));
