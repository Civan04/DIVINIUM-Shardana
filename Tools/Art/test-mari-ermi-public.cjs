const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {PNG}=require('pngjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi'),evidence=process.argv[2];
if(!evidence)throw Error('Pass the evidence directory.');
const manifest=JSON.parse(fs.readFileSync(path.join(folder,'PublicBuildings.json'))),plan=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Territorio_1a1/Mari_Ermi_12.json')));
const bytes=fs.readFileSync(path.join(folder,'Textures/MariErmiHousePalette.png')),png=PNG.sync.read(bytes),hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),mean=p=>[0,1,2].map(i=>p.reduce((s,v)=>s+v[i],0)/p.length);
const checks={same_approved_palette:hash(bytes)===manifest.paletteSha256,opaque_shared_palette:png.data.every((v,i)=>i%4!==3||v===255),same_plan:hash(fs.readFileSync(path.join(root,'Docs/Design/Territorio_1a1/Mari_Ermi_12.json')))===manifest.planSha256};
const models=[],invalid=[];
for(const info of manifest.models){
  const m=JSON.parse(fs.readFileSync(path.join(folder,'Sources',info.name+'.bbmodel'))),vertices=[];
  const errors=[];
  for(const e of m.elements){
    const vv=e.type==='mesh'?Object.values(e.vertices):[e.from,e.to];vertices.push(...vv);
    if(e.type==='cube'&&e.from.some((v,i)=>v>=e.to[i]))errors.push(e.name+': empty cube');
    const centre=mean(vv),edges=new Map();
    for(const f of Object.values(e.faces)){
      if(f.texture!==0)errors.push(e.name+': untextured face');
      const uv=e.type==='cube'?f.uv:Object.values(f.uv).flat();if(uv.some(v=>!Number.isFinite(v)||v<0||v>384))errors.push(e.name+': invalid UV');
      if(e.type!=='mesh')continue;
      const pp=f.vertices.map(k=>e.vertices[k]);if(dot(cross(sub(pp[1],pp[0]),sub(pp[2],pp[0])),sub(mean(pp),centre))<=1e-7)errors.push(e.name+': inward or degenerate face');
      for(let i=0;i<f.vertices.length;i++){const key=f.vertices[i]+'|'+f.vertices[(i+1)%f.vertices.length];edges.set(key,(edges.get(key)||0)+1);}
    }
    if(e.type==='mesh')for(const [key,n]of edges)if(edges.get(key.split('|').reverse().join('|'))!==n)errors.push(e.name+': open edge');
  }
  const min=[0,1,2].map(i=>Math.min(...vertices.map(v=>v[i]/16))),max=[0,1,2].map(i=>Math.max(...vertices.map(v=>v[i]/16))),plot=plan.buildings.find(b=>b.id===info.id);
  checks[info.id+'_solid_textured_components']=errors.length===0;
  checks[info.id+'_within_approved_plot']=min[0]>=-plot.w/2-.001&&max[0]<=plot.w/2+.001&&min[2]>=-plot.d/2-.001&&max[2]<=plot.d/2+.001;
  checks[info.id+'_same_embedded_palette']=m.textures.length===1&&hash(Buffer.from(m.textures[0].source.split(',')[1],'base64'))===hash(bytes);
  checks[info.id+'_native_roundtrip']=info.nativeRoundtrip;
  checks[info.id+'_opaque_windows']=m.elements.filter(e=>e.name.includes('fondo finestra opaco')).length===info.opaqueWindows;
  if(info.id==='ME')checks.open_market_has_three_benches_and_eight_posts=m.elements.filter(e=>e.name.startsWith('ME banco piano')).length===3&&m.elements.filter(e=>e.name.startsWith('ME palo ')).length===8&&!m.elements.some(e=>e.name.includes('muratura'));
  if(info.id==='CC')checks.civic_has_portico_and_double_door=m.elements.filter(e=>e.name.startsWith('CC portico palo')).length===2&&m.elements.filter(e=>e.name.startsWith('CC portale anta')).length===12;
  if(info.id==='DP')checks.store_has_single_pitch_and_wide_reinforced_door=m.elements.some(e=>e.name==='DP falda unica in paglia')&&m.elements.filter(e=>e.name.startsWith('DP portone rinforzato saetta')).length===2;
  models.push({id:info.id,name:info.name,elements:m.elements.length,min,max});invalid.push(...errors);
}
const report={passed:Object.values(checks).filter(Boolean).length,total:Object.keys(checks).length,checks,models,invalid};
fs.writeFileSync(path.join(evidence,'NativeGeometry.json'),JSON.stringify(report,null,2)+'\n');console.log(JSON.stringify(report,null,2));if(Object.values(checks).some(v=>!v))process.exit(1);
