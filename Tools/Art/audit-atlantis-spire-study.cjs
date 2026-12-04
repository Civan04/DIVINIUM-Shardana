const fs=require('node:fs'),path=require('node:path'),assert=require('node:assert/strict'),crypto=require('node:crypto');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Atlantis/SpireStudy');
const manifest=JSON.parse(fs.readFileSync(path.join(folder,'SpireStudy.json')));
const hash=p=>crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
assert.equal(hash(path.join(root,'Assets/Art/Environment/Atlantis/City/Sources/AtlantisCity.bbmodel')),manifest.originalCitySha256);
const models=[];
for(const expected of manifest.models){
  const model=JSON.parse(fs.readFileSync(path.join(folder,'Sources',expected.name+'.bbmodel')));
  const bounds=[[Infinity,Infinity,Infinity],[-Infinity,-Infinity,-Infinity]];let triangles=0;
  assert.equal(model.textures.length,1);
  const png=PNG.sync.read(Buffer.from(model.textures[0].source.split(',')[1],'base64'));
  for(let i=3;i<png.data.length;i+=4)assert.equal(png.data[i],255,'Transparent palette');
  assert(fs.readFileSync(path.join(folder,'Textures',expected.name+'Palette.png')).equals(PNG.sync.write(png)),'Exported palette differs from native source');
  for(const part of model.elements){
    const edges=new Map();let volume=0;
    for(const p of Object.values(part.vertices))for(let i=0;i<3;i++){assert(Number.isFinite(p[i]));bounds[0][i]=Math.min(bounds[0][i],p[i]/16);bounds[1][i]=Math.max(bounds[1][i],p[i]/16);}
    for(const f of Object.values(part.faces)){
      assert(f.vertices.length>=3);if(expected.name==='AtlantisMainSpire')assert.equal(f.vertices.length,3,'Expected native triangulation');
      triangles+=f.vertices.length-2;
      const points=f.vertices.map(v=>part.vertices[v]);assert(points.every(Boolean),'Undefined vertex');
      assert(model.textures[f.texture]||model.textures.some(t=>t.uuid===f.texture),'Unassigned face');
      assert.equal(Object.keys(f.uv).length,f.vertices.length);assert(Object.values(f.uv).every(p=>p.length===2&&p.every(v=>Number.isFinite(v)&&v>=0&&v<=256)),'Invalid UV');
      assert(Math.hypot(...cross(sub(points[1],points[0]),sub(points[2],points[0])))>1e-6,'Degenerate face');
      for(let i=1;i<points.length-1;i++)volume+=dot(points[0],cross(points[i],points[i+1]))/6;
      for(let i=0;i<f.vertices.length;i++){const a=f.vertices[i],b=f.vertices[(i+1)%f.vertices.length],key=[a,b].sort().join(':');
        const e=edges.get(key)||{count:0,balance:0};e.count++;e.balance+=a<b?1:-1;edges.set(key,e);}
    }
    assert(volume>0,'Inverted component: '+part.name);
    assert([...edges.values()].every(e=>e.count===2&&e.balance===0),'Open component: '+part.name);
  }
  assert.equal(triangles,expected.triangles);assert.equal(model.elements.length,expected.parts);
  assert(Math.abs(bounds[1][1]-2400)<.001);assert(expected.nativeReload&&expected.maximumReloadDelta<1e-4);
  models.push({name:expected.name,parts:expected.parts,triangles,boundsMetres:bounds,closedOrientedComponents:true,opaquePalette:true});
}
const report={passed:true,models,originalCityUnchanged:true,scope:'Native geometry and assigned materials; not artistic approval.'};
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(report,null,2)+'\n');
console.log(JSON.stringify(report,null,2));
