const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),art='Assets/Art/Environment/Atlantis/UrbanStudy',read=p=>JSON.parse(fs.readFileSync(path.join(root,p))),sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const data=read(art+'/Urban.json'),old=read(data.sourcePath),massing=read('Assets/Art/Environment/Atlantis/MassingStudy/Massing.json');
assert.equal(sha(data.sourcePath),data.sourceSha256);assert.equal(sha('Assets/Art/Environment/Atlantis/MassingStudy/Massing.json'),data.massingSha256);
const palette=fs.readFileSync(path.join(root,art+'/Textures/AtlantisUrbanPalette.png'));assert(palette.equals(fs.readFileSync(path.join(root,'Assets/Art/Environment/Atlantis/MassingStudy/Textures/AtlantisMassingPalette.png'))));
const png=PNG.sync.read(palette);for(let i=3;i<png.data.length;i+=4)assert.equal(png.data[i],255);
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),reports=[],projects=[];
for(const m of [...data.prototypes,data.city]){
  const native=read(art+'/Sources/'+m.name+'.bbmodel');projects.push(native);assert.equal(native.textures.length,1);
  assert(Buffer.from(native.textures[0].source.split(',')[1],'base64').equals(palette));let triangles=0;
  for(const e of native.elements){const edges=new Map();let volume=0;
    for(const f of Object.values(e.faces)){const p=f.vertices.map(k=>e.vertices[k]);assert(p.every(v=>v&&v.every(Number.isFinite)));
      assert(Math.hypot(...cross(sub(p[1],p[0]),sub(p[2],p[0])))>1e-6,'Degenerate '+e.name);
      assert(native.textures[f.texture]||native.textures.some(t=>t.uuid===f.texture));assert.equal(Object.keys(f.uv).length,f.vertices.length);
      assert(Object.values(f.uv).every(uv=>uv.length===2&&uv.every(v=>Number.isFinite(v)&&v>=0&&v<=256)));
      for(let i=1;i<p.length-1;i++){volume+=dot(p[0],cross(p[i],p[i+1]))/6;triangles++;}
      for(let i=0;i<f.vertices.length;i++){const a=f.vertices[i],b=f.vertices[(i+1)%f.vertices.length],key=[a,b].sort().join(':');const v=edges.get(key)||{count:0,balance:0};v.count++;v.balance+=a<b?1:-1;edges.set(key,v);}
    }assert(volume>0,'Inverted '+e.name);assert([...edges.values()].every(e=>e.count===2&&e.balance===0),'Open '+e.name);
  }assert.equal(native.elements.length,m.parts);assert.equal(triangles,m.triangles);assert(m.nativeReload&&m.maximumReloadDelta<1e-4);reports.push({name:m.name,parts:m.parts,triangles,closedOrientedComponents:true,paletteAssigned:true});
}
const city=projects.at(-1),byName=new Map(city.elements.map(e=>[e.name,e]));assert.equal(byName.size,city.elements.length);
function geo(e){return{vertices:e.vertices,faces:Object.values(e.faces).map(f=>({vertices:f.vertices,uv:f.uv,texture:f.texture}))};}
let preserved=0;for(const e of old.elements){if(data.removedParts.includes(e.name)){assert(!byName.has(e.name));continue;}assert.deepEqual(geo(byName.get(e.name)),geo(e),'Unexpected existing city change '+e.name);preserved++;}
const homes=old.elements.filter(e=>e.name.startsWith('Residential wing ')).map(e=>Number(e.name.split(' ').pop()));
assert.deepEqual(data.outer.flatMap(p=>p.sourceHomes).sort((a,b)=>a-b),homes.sort((a,b)=>a-b));assert.equal(new Set(data.outer.flatMap(p=>p.sourceHomes)).size,113);
assert(!city.elements.some(e=>/^(Residential wing|Residential roof|Balcony) /.test(e.name)));
function hull(points){const p=[...new Map(points.map(v=>[v.join(','),v])).values()].sort((a,b)=>a[0]-b[0]||a[1]-b[1]);const cross=(o,a,b)=>(a[0]-o[0])*(b[1]-o[1])-(a[1]-o[1])*(b[0]-o[0]),lo=[],hi=[];
  for(const v of p){while(lo.length>1&&cross(lo.at(-2),lo.at(-1),v)<=0)lo.pop();lo.push(v);}for(const v of [...p].reverse()){while(hi.length>1&&cross(hi.at(-2),hi.at(-1),v)<=0)hi.pop();hi.push(v);}return[...lo.slice(0,-1),...hi.slice(0,-1)];}
function separated(a,b,margin){for(const poly of[a,b])for(let i=0;i<poly.length;i++){const p=poly[i],q=poly[(i+1)%poly.length],len=Math.hypot(q[0]-p[0],q[1]-p[1]),n=[-(q[1]-p[1])/len,(q[0]-p[0])/len];const aa=a.map(v=>dot(v,n)),bb=b.map(v=>dot(v,n));if(Math.max(...aa)+margin<Math.min(...bb)||Math.max(...bb)+margin<Math.min(...aa))return true;}return false;}
const placed=[];
for(const p of [...data.outer,...data.inner]){
  const source=projects[p.modelIndex],all=[];const bounds=data.prototypes[p.modelIndex].bounds,sx=p.width/(bounds.max[0]-bounds.min[0]),sz=p.depth/(bounds.max[2]-bounds.min[2]),sy=p.height/bounds.max[1];
  for(const src of source.elements){const e=byName.get(p.id+' '+src.name);assert(e);for(const[k,v]of Object.entries(src.vertices)){
    const u=v[0]/16*sx,w=v[2]/16*sz,co=Math.cos(p.angle),si=Math.sin(p.angle);
    const expected=p.radial?[Math.cos(p.angle+u/p.radial)*(p.radial+w),p.y+v[1]/16*sy,Math.sin(p.angle+u/p.radial)*(p.radial+w)]:[p.x+co*u-si*w,p.y+v[1]/16*sy,p.z+si*u+co*w];
    expected.forEach((v,i)=>assert(Math.abs(e.vertices[k][i]/16-v)<1e-5,'Placement mismatch '+p.id));all.push([e.vertices[k][0]/16,e.vertices[k][2]/16]);
  }}
  const fp=hull(all);assert.equal(fp.length,p.footprint.length);fp.forEach((v,i)=>v.forEach((n,k)=>assert(Math.abs(n-p.footprint[i][k])<1e-5)));
  if(p.y===24){for(const v of fp){const r=Math.hypot(...v);assert(r>massing.rings.inner.outerBase+12&&r<massing.rings.outer.innerBase-12);}
    const radius=Math.max(...fp.map(v=>Math.hypot(v[0]-p.x,v[1]-p.z)));assert(massing.lowTowers.every(t=>Math.hypot(t.x-p.x,t.z-p.z)>t.footprintRadius+radius+18));
  }else{assert.equal(p.y,126);assert(fp.every(v=>Math.hypot(...v)<massing.rings.inner.innerBase-28));}
  placed.push({...p,fp});
}
for(let i=0;i<placed.length;i++)for(let j=i+1;j<placed.length;j++)assert(separated(placed[i].fp,placed[j].fp,1),'New urban footprints overlap: '+placed[i].id+' / '+placed[j].id);
function belowPlane(elements,y){const points=[];for(const e of elements){for(const p of Object.values(e.vertices))if(p[1]/16<=y)points.push([p[0]/16,p[2]/16]);
  for(const f of Object.values(e.faces))for(let i=0;i<f.vertices.length;i++){const a=e.vertices[f.vertices[i]],b=e.vertices[f.vertices[(i+1)%f.vertices.length]],ay=a[1]/16,by=b[1]/16;
    if((ay<y&&by>y)||(ay>y&&by<y)){const t=(y-ay)/(by-ay);points.push([(a[0]+(b[0]-a[0])*t)/16,(a[2]+(b[2]-a[2])*t)/16]);}}}return hull(points);}
for(const p of placed.filter(p=>p.y===126)){
  const blockers=massing.towers.map(t=>belowPlane(old.elements.filter(e=>e.name.startsWith(t.id+' ')),p.y+p.height+20));
  for(const e of old.elements.filter(e=>e.name.startsWith('Peripheral crystal ')))blockers.push(belowPlane([e],p.y+p.height+20));
  assert(blockers.every(b=>b.length<3||separated(p.fp,b,29.99)),'Inner pavilion intersects existing low geometry: '+p.id);
}
const report={passed:true,models:reports,preservedOriginalParts:preserved,housingLots:113,outerBlocks:data.outer.length,innerPavilions:data.inner.length,paletteUnchanged:true,noOldHousingParts:true,placementsVerified:true,noNewFootprintOverlap:true,
  scope:'Native technical and placement checks, not artistic approval or future playable interiors.'};
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report,null,2));
