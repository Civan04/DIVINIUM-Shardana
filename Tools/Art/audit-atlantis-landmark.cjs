const fs=require('node:fs'),path=require('node:path'),{PNG}=require('pngjs');
const folder=path.resolve(__dirname,'../../Assets/Art/Environment/Atlantis');
const report={models:[],missingTextures:[],invalidUv:[],degenerate:[],openEdges:[],invertedParts:[],transparentPalettes:[]};
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
for(const name of ['AtlantisLandmark','AtlantisCauseway','AtlantisCausewayJoint']){
  const model=JSON.parse(fs.readFileSync(path.join(folder,'Sources',name+'.bbmodel')));
  let faceCount=0,triangles=0;
  for(const texture of model.textures){
    const png=PNG.sync.read(Buffer.from(texture.source.split(',')[1],'base64'));
    for(let i=3;i<png.data.length;i+=4)if(png.data[i]!==255){report.transparentPalettes.push(name);break;}
  }
  for(const element of model.elements){
    const edges=new Map();let volume=0;
    for(const face of Object.values(element.faces)){
      faceCount++;triangles+=face.vertices.length-2;
      const label=name+'/'+element.name,points=face.vertices.map(k=>element.vertices[k]);
      const texture=model.textures[face.texture]||model.textures.find(t=>t.uuid===face.texture);
      if(!texture)report.missingTextures.push(label);
      if(Object.values(face.uv).some(p=>p.length!==2||p.some(v=>!Number.isFinite(v)||v<0||v>256)))report.invalidUv.push(label);
      if(points.some(p=>!p||p.some(v=>!Number.isFinite(v)))||Math.hypot(...cross(sub(points[1],points[0]),sub(points[2],points[0])))<1e-8)report.degenerate.push(label);
      for(let i=1;i<points.length-1;i++)volume+=dot(points[0],cross(points[i],points[i+1]))/6;
      for(let i=0;i<face.vertices.length;i++){
        const a=face.vertices[i],b=face.vertices[(i+1)%face.vertices.length],key=[a,b].sort().join('|');
        const edge=edges.get(key)||{count:0,balance:0};edge.count++;edge.balance+=a<b?1:-1;edges.set(key,edge);
      }
    }
    if([...edges.values()].some(e=>e.count!==2||e.balance!==0))report.openEdges.push(name+'/'+element.name);
    if(volume<=0)report.invertedParts.push(name+'/'+element.name);
  }
  report.models.push({name,parts:model.elements.length,faces:faceCount,triangles});
}
report.passed=Object.entries(report).every(([key,value])=>key==='models'||value.length===0);
if(process.argv[2])fs.writeFileSync(process.argv[2],JSON.stringify(report,null,2));
console.log(JSON.stringify(report));if(!report.passed)process.exitCode=1;
