const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Atlantis/SpireKit');
const manifest=JSON.parse(fs.readFileSync(path.join(folder,'Kit.json'))),hash=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const layout=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/TerritoryStudy/ScaleStudy.json')));
assert.equal(hash('Assets/Art/Environment/TerritoryStudy/ScaleStudy.json'),manifest.layoutSha256);
assert.equal(hash('Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel'),manifest.citySourceSha256);
assert.equal(hash('Assets/Art/Environment/Atlantis/SpireStudy/Sources/AtlantisMainSpire.bbmodel'),manifest.approvedMainGeometrySha256);
const palette=fs.readFileSync(path.join(folder,'Textures/AtlantisSpirePalette.png'));
assert(palette.equals(fs.readFileSync(path.join(root,'Assets/Art/Environment/Atlantis/City/Textures/AtlantisCityPalette.png'))));
const png=PNG.sync.read(palette);for(let i=3;i<png.data.length;i+=4)assert.equal(png.data[i],255);
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),reports=[],shapes=[];
function geometry(model){return model.elements.map(e=>{const keys=Object.keys(e.vertices);return{name:e.name,vertices:keys.map(k=>e.vertices[k]),faces:Object.values(e.faces).map(f=>f.vertices.map(k=>keys.indexOf(k)))};});}
for(const m of [...manifest.models,manifest.reviewShell]){
  const native=JSON.parse(fs.readFileSync(path.join(folder,'Sources',m.name+'.bbmodel')));
  assert.equal(native.textures.length,1);assert(Buffer.from(native.textures[0].source.split(',')[1],'base64').equals(palette));
  let triangles=0;const bounds=[[Infinity,Infinity,Infinity],[-Infinity,-Infinity,-Infinity]];
  for(const p of native.elements){const edges=new Map();let volume=0;
    for(const v of Object.values(p.vertices))for(let k=0;k<3;k++){assert(Number.isFinite(v[k]));bounds[0][k]=Math.min(bounds[0][k],v[k]/16);bounds[1][k]=Math.max(bounds[1][k],v[k]/16);}
    for(const f of Object.values(p.faces)){
      assert(f.vertices.length>=3);if(!m.shell)assert.equal(f.vertices.length,3);triangles+=f.vertices.length-2;const v=f.vertices.map(k=>p.vertices[k]);assert(v.every(Boolean));
      assert(Math.hypot(...cross(sub(v[1],v[0]),sub(v[2],v[0])))>1e-6,'Degenerate '+p.name);
      assert(native.textures[f.texture]||native.textures.some(t=>t.uuid===f.texture));
      assert.equal(Object.keys(f.uv).length,f.vertices.length);assert(Object.values(f.uv).every(uv=>uv.length===2&&uv.every(v=>Number.isFinite(v)&&v>=0&&v<=256)));
      for(let i=1;i<v.length-1;i++)volume+=dot(v[0],cross(v[i],v[i+1]))/6;
      for(let i=0;i<f.vertices.length;i++){const a=f.vertices[i],b=f.vertices[(i+1)%f.vertices.length],key=[a,b].sort().join(':');const e=edges.get(key)||{count:0,balance:0};e.count++;e.balance+=a<b?1:-1;edges.set(key,e);}
    }
    assert(volume>0,'Inverted '+p.name);assert([...edges.values()].every(e=>e.count===2&&e.balance===0),'Open '+p.name);
  }
  if(!m.shell){const anchor=layout.spires.find(s=>s.id===m.id);assert.deepEqual(m.position,anchor.position);assert.equal(m.height,anchor.height);
    assert.equal(bounds[0][1],0);assert(Math.abs(bounds[1][1]-m.height)<1e-6);
    shapes.push(JSON.stringify(geometry(native).map(p=>p.vertices.map(v=>v.map(n=>Math.round(n/m.height*1e6))))));
  }else{
    const old=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel')));
    old.elements=old.elements.filter(e=>!/^T[1-9] /.test(e.name));assert.equal(m.removedOldParts,45);
    assert.deepEqual(geometry(native),geometry(old),'Unrelated city geometry changed in study shell');
  }
  assert.equal(triangles,m.triangles);assert.equal(native.elements.length,m.parts);
  assert(m.nativeReload&&m.maximumReloadDelta<1e-4);
  if(m.id==='T1')assert.deepEqual(geometry(native),geometry(JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Atlantis/SpireStudy/Sources/AtlantisMainSpire.bbmodel')))),'Approved geometry changed');
  if(m.id==='T2'||m.id==='T8'){
    const base=Object.values(native.elements.find(e=>e.name==='Bevelled stone footing').vertices).filter(v=>Math.abs(v[1]/16-35)<1e-5);
    const wing=Object.values(native.elements.find(e=>e.name==='Descending arch buttress').vertices),minY=Math.min(...wing.map(v=>v[1]));
    for(const v of wing.filter(v=>Math.abs(v[1]-minY)<1e-5)){
      const signs=base.map((a,i)=>{const b=base[(i+1)%base.length];return(b[0]-a[0])*(v[2]-a[2])-(b[2]-a[2])*(v[0]-a[0]);});
      assert(signs.every(s=>s>=-1e-4)||signs.every(s=>s<=1e-4),'Arch foot outside the stone footing: '+m.id);
    }
  }
  reports.push({id:m.id,shell:m.shell||false,parts:m.parts,triangles,boundsMetres:bounds,closedOrientedComponents:true,paletteAssigned:true});
}
assert.equal(manifest.models.length,9);assert.equal(new Set(shapes).size,9,'Uniformly scaled duplicates');
const report={passed:true,models:reports.filter(m=>!m.shell),reviewShell:reports.find(m=>m.shell),triangles:reports.filter(m=>!m.shell).reduce((s,m)=>s+m.triangles,0),samePreviousAtlas:true,approvedMainGeometryPreserved:true,anchorsAndHeightsPreserved:true,opaquePalette:true,scope:'Native technical checks; artistic approval remains separate.'};
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report,null,2));
