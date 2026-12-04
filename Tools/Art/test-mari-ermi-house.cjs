const fs=require('node:fs'),path=require('node:path');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi');
const evidence=process.argv[2];if(!evidence)throw Error('Pass the evidence directory.');
const model=JSON.parse(fs.readFileSync(path.join(folder,'Sources/MariErmiHouse.bbmodel')));
const palette=PNG.sync.read(fs.readFileSync(path.join(folder,'Textures/MariErmiHousePalette.png')));
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const dot=(a,b)=>a.reduce((sum,v,i)=>sum+v*b[i],0);
const average=points=>[0,1,2].map(i=>points.reduce((sum,p)=>sum+p[i],0)/points.length);
const invalid=[];
for(const e of model.elements){
  if(e.type==='cube'&&e.from.some((v,i)=>v>=e.to[i]))invalid.push(e.name+': empty cube');
  const edges=new Map(),centre=e.type==='mesh'?average(Object.values(e.vertices)):null;
  for(const f of Object.values(e.faces)){
    if(f.texture!==0)invalid.push(e.name+': missing texture');
    const uv=e.type==='cube'?f.uv:Object.values(f.uv).flat();
    if(uv.some(v=>!Number.isFinite(v)||v<0||v>384))invalid.push(e.name+': invalid UV');
    if(e.type!=='mesh')continue;
    const points=f.vertices.map(v=>e.vertices[v]);
    if(dot(cross(sub(points[1],points[0]),sub(points[2],points[0])),sub(average(points),centre))<=1e-7)invalid.push(e.name+': inward or degenerate face');
    for(let i=0;i<f.vertices.length;i++){
      const key=f.vertices[i]+'|'+f.vertices[(i+1)%f.vertices.length];edges.set(key,(edges.get(key)||0)+1);
    }
  }
  if(e.type==='mesh')for(const [key,count]of edges)if(edges.get(key.split('|').reverse().join('|'))!==count)invalid.push(e.name+': open edge');
}
const checks={
  native_source_and_one_embedded_palette:model.meta.model_format==='free'&&model.textures.length===1,
  opaque_palette:palette.data.every((v,i)=>i%4!==3||v===255),
  assigned_uvs_closed_outward_components:invalid.length===0,
  five_closed_window_recesses:model.elements.filter(e=>e.name.includes('fondo finestra opaco')).length===5,
  two_plastered_gables:model.elements.filter(e=>e.name.startsWith('Timpano intonacato')).length===2,
  complete_roof:model.elements.filter(e=>e.name.startsWith('Copertura integra')).length===2,
  iron_ring_and_mount:model.elements.filter(e=>e.name.startsWith('Anello in ferro')).length===12&&model.elements.some(e=>e.name==='Piastra maniglia'),
  no_old_front_brick_relief:!model.elements.some(e=>e.name.includes('Front fieldstone')),
};
const report={passed:Object.values(checks).filter(Boolean).length,total:Object.keys(checks).length,checks,invalid,elements:model.elements.length};
fs.writeFileSync(path.join(evidence,'HouseNativeAudit.json'),JSON.stringify(report,null,2)+'\n');
console.log(JSON.stringify(report,null,2));if(Object.values(checks).some(v=>!v))process.exit(1);
