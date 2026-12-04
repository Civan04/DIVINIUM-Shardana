const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),art=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi'),evidence=process.argv[2];
if(!evidence)throw Error('Pass the evidence directory.');
const manifest=JSON.parse(fs.readFileSync(path.join(art,'AbandonedBuildings.json'))),plan=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Territorio_1a1/Mari_Ermi_12.json')));
const bytes=fs.readFileSync(path.join(art,'Textures/MariErmiHousePalette.png')),hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),mean=p=>[0,1,2].map(i=>p.reduce((s,v)=>s+v[i],0)/p.length);
const allVertices=m=>m.elements.flatMap(e=>e.type==='mesh'?Object.values(e.vertices):[e.from,e.to]);
const bounds=m=>{const v=allVertices(m);return {min:[0,1,2].map(i=>Math.min(...v.map(v=>v[i]/16))),max:[0,1,2].map(i=>Math.max(...v.map(v=>v[i]/16)))};};
function roofArea(m){
  let sum=0;
  for(const e of m.elements.filter(e=>e.type==='mesh'&&/Copertura integra|copertura in paglia|copertura aperta|falda unica|portico copertura/.test(e.name)))for(const f of Object.values(e.faces)){
    const pp=f.vertices.map(k=>e.vertices[k]);if(cross(sub(pp[1],pp[0]),sub(pp[2],pp[0]))[1]<=1e-8)continue;
    sum+=Math.abs(pp.reduce((s,p,i)=>{const b=pp[(i+1)%pp.length];return s+p[0]*b[2]-b[0]*p[2];},0))/512;
  }
  return sum;
}
const checks={seven_derived_variants:manifest.models.length===7,all_fifteen_buildings_bound:manifest.bindings.length===15&&plan.buildings.every(b=>manifest.bindings.some(x=>x.id===b.id)),shared_palette_opaque:PNG.sync.read(bytes).data.every((v,i)=>i%4!==3||v===255)};
const ratios={},models=[],errors=[];
for(const spec of manifest.models){
  const file=path.join(art,'Sources',spec.name+'.bbmodel'),baseFile=path.join(art,'Sources',spec.base+'.bbmodel'),m=JSON.parse(fs.readFileSync(file)),base=JSON.parse(fs.readFileSync(baseFile));
  const invalid=[];
  for(const e of m.elements){
    if(e.type==='cube'&&e.from.some((v,i)=>v>=e.to[i]))invalid.push(e.name+': empty cube');
    const centre=e.type==='mesh'?mean(Object.values(e.vertices)):null,edges=new Map();
    for(const f of Object.values(e.faces)){
      if(f.texture!==0)invalid.push(e.name+': missing texture');
      const uv=e.type==='cube'?f.uv:Object.values(f.uv).flat();if(uv.some(v=>!Number.isFinite(v)||v<0||v>384))invalid.push(e.name+': invalid UV');
      if(e.type!=='mesh')continue;
      const pp=f.vertices.map(k=>e.vertices[k]);if(dot(cross(sub(pp[1],pp[0]),sub(pp[2],pp[0])),sub(mean(pp),centre))<=1e-7)invalid.push(e.name+': inward or degenerate face');
      for(let i=0;i<f.vertices.length;i++){const k=f.vertices[i]+'|'+f.vertices[(i+1)%f.vertices.length];edges.set(k,(edges.get(k)||0)+1);}
    }
    if(e.type==='mesh')for(const [key,n]of edges)if(edges.get(key.split('|').reverse().join('|'))!==n)invalid.push(e.name+': open edge');
  }
  const b=bounds(m),old=bounds(base);ratios[spec.kind]=roofArea(m)/roofArea(base);
  checks[spec.kind+'_closed_textured_faces']=invalid.length===0;
  checks[spec.kind+'_same_source_palette']=m.textures.length===1&&hash(Buffer.from(m.textures[0].source.split(',')[1],'base64'))===hash(bytes);
  checks[spec.kind+'_approved_base_unchanged']=hash(fs.readFileSync(baseFile))===spec.baseSha256;
  checks[spec.kind+'_within_original_envelope']=[0,2].every(i=>b.min[i]>=old.min[i]-.005&&b.max[i]<=old.max[i]+.005);
  checks[spec.kind+'_native_roundtrip']=spec.nativeRoundtrip;
  if(spec.kind==='repairable'){
    const oldIds=new Set(base.elements.map(e=>e.uuid));
    const debris=m.elements.filter(e=>!oldIds.has(e.uuid)).filter(e=>{const v=e.type==='mesh'?Object.values(e.vertices):[e.from,e.to];return Math.max(...v.map(p=>p[1]/16))<1;});
    checks.repairable_entrance_clear=debris.every(e=>{const bb=bounds({elements:[e]});return bb.max[0]<-1||bb.min[0]>1||bb.max[2]<-3.9||bb.min[2]>-2.6;});
  }
  if(spec.kind==='ruin')checks.ruin_has_low_walls_and_no_floating_joinery=b.max[1]<1.7&&!m.elements.some(e=>/imposta|stipite|architrave|fondo finestra|Timpano|Trave tetto/i.test(e.name));
  if(spec.kind==='market')checks.market_collapse_has_fallen_structure=m.elements.filter(e=>/^ME banco piano/.test(e.name)).length===2&&!m.elements.some(e=>e.name==='ME palo 5.8 -2.15')&&m.elements.some(e=>e.name==='Palo del mercato caduto');
  models.push({name:spec.name,elements:m.elements.length,roofRatio:ratios[spec.kind],bounds:b});errors.push(...invalid);
}
checks.house_roof_loss_is_progressive=ratios.repairable>.95&&ratios.weathered<.94&&ratios.weathered>.75&&ratios.collapsed<.70&&ratios.collapsed>.4&&ratios.ruin===0;
checks.public_structures_keep_some_roof=Object.values({market:ratios.market,civic:ratios.civic,store:ratios.store}).every(r=>r>.5&&r<.97);
const report={passed:Object.values(checks).filter(Boolean).length,total:Object.keys(checks).length,checks,models,errors};
fs.writeFileSync(path.join(evidence,'NativeGeometry.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report,null,2));if(Object.values(checks).some(v=>!v))process.exit(1);
