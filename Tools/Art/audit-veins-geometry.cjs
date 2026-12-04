const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const sub = (a, b) => a.map((v, i) => v - b[i]);
const dot = (a, b) => a.reduce((s, v, i) => s + v * b[i], 0);
const cross = (a, b) => [a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0]];
function rotate(v, angles) {
  let [x,y,z]=v;
  for(const axis of [2,0,1]) {
    const t=angles[axis]*Math.PI/180,c=Math.cos(t),s=Math.sin(t);
    if(axis===0)[y,z]=[y*c-z*s,y*s+z*c];
    else if(axis===1)[x,z]=[x*c+z*s,-x*s+z*c];
    else [x,y]=[x*c-y*s,x*s+y*c];
  }
  return [x,y,z];
}
function vertices(e) {
  if(e.type==='mesh')return Object.values(e.faces).filter(f=>f.texture!==null).map(f=>f.vertices.map(k=>e.vertices[k]));
  const [a,b,c]=e.from,[d,f,g]=e.to;
  const points={north:[[d,b,c],[a,b,c],[a,f,c],[d,f,c]],south:[[a,b,g],[d,b,g],[d,f,g],[a,f,g]],
    west:[[a,b,c],[a,b,g],[a,f,g],[a,f,c]],east:[[d,b,g],[d,b,c],[d,f,c],[d,f,g]],
    up:[[a,f,g],[d,f,g],[d,f,c],[a,f,c]],down:[[a,b,c],[d,b,c],[d,b,g],[a,b,g]]};
  return Object.entries(points).filter(([k])=>e.faces[k]?.texture!==null).map(([,v])=>v);
}
const area = p => p.reduce((s,a,i)=>{const b=p[(i+1)%p.length];return s+a[0]*b[1]-b[0]*a[1];},0)/2;
function overlap(a,b) {
  let out=a;const sign=Math.sign(area(b));
  for(let i=0;i<b.length&&out.length;i++) {
    const c=b[i],d=b[(i+1)%b.length],input=out;out=[];
    const side=p=>sign*((d[0]-c[0])*(p[1]-c[1])-(d[1]-c[1])*(p[0]-c[0]));
    for(let j=0;j<input.length;j++) {
      const p=input[j],q=input[(j+1)%input.length],sp=side(p),sq=side(q);
      if(sp>=-1e-8)out.push(p);
      if((sp>0&&sq<0)||(sp<0&&sq>0)){const t=sp/(sp-sq);out.push(p.map((v,k)=>v+(q[k]-v)*t));}
    }
  }
  return out.length>2?Math.abs(area(out)):0;
}
function* candidatePairs(group) {
  const bins=new Map();
  for(let i=0;i<group.length;i++){
    const face=group[i],seen=new Set();
    for(let x=Math.floor(face.min[0]);x<=Math.floor(face.max[0]-1e-6);x++)
    for(let y=Math.floor(face.min[1]);y<=Math.floor(face.max[1]-1e-6);y++){
      const key=x+','+y,prior=bins.get(key)||[];
      for(const j of prior)if(!seen.has(j)){seen.add(j);yield [group[j],face];}
      prior.push(i);bins.set(key,prior);
    }
  }
}
function audit(inspection) {
  const buckets=new Map(),faces=[],degenerate=[];
  for(const [instanceIndex,instance] of inspection.instances.entries()) {
    const name=path.basename(instance.prefab,'.prefab');
    const source=path.join(root,'Assets/Art/Environment/Chapter01/Veins/Sources',name+'.bbmodel');
    if(!fs.existsSync(source))throw Error('Missing native source '+name);
    const model=JSON.parse(fs.readFileSync(source));
    const transform=p=>{
      const v=rotate(p.map((x,i)=>x/16*instance.scale[['x','y','z'][i]]),['x','y','z'].map(k=>instance.rotation[k]));
      return v.map((x,i)=>x+instance.position[['x','y','z'][i]]);
    };
    for(const element of model.elements.filter(e=>e.export!==false))for(const points of vertices(element)) {
      const origin=element.origin||[0,0,0],rotation=element.rotation||[0,0,0];
      const p=points.map(v=>transform(rotate(sub(v,origin),rotation).map((x,i)=>x+origin[i])));
      let n=cross(sub(p[1],p[0]),sub(p[2],p[0])),length=Math.hypot(...n);
      if(length<1e-8){degenerate.push({model:name,element:element.name});continue;}
      n=n.map(v=>v/length);const original=n;
      if(n.find(v=>Math.abs(v)>1e-5)<0)n=n.map(v=>-v);
      const distance=dot(n,p[0]),axis=n.map(Math.abs).indexOf(Math.max(...n.map(Math.abs)));
      const polygon=p.map(v=>v.filter((_,i)=>i!==axis));
      const key=[...n,distance].map(v=>Math.round(v*1e4)).join(',');
      const f={model:name,element:element.name,instance:instance.path+' #'+instanceIndex,normal:original,plane:[...n,distance],polygon,
        min:[0,1].map(i=>Math.min(...polygon.map(v=>v[i]))),max:[0,1].map(i=>Math.max(...polygon.map(v=>v[i])))};
      faces.push(f);if(!buckets.has(key))buckets.set(key,[]);buckets.get(key).push(f);
    }
  }
  const overlaps=[];
  for(const group of buckets.values())for(const [a,b] of candidatePairs(group)) {
    if(dot(a.normal,b.normal)<.999||a.instance===b.instance&&a.element===b.element||[0,1].some(k=>Math.min(a.max[k],b.max[k])-Math.max(a.min[k],b.min[k])<1e-5))continue;
    const size=overlap(a.polygon,b.polygon);
    if(size>1e-5)overlaps.push({a:{model:a.model,element:a.element,instance:a.instance},b:{model:b.model,element:b.element,instance:b.instance},area:size,plane:a.plane});
  }
  return {instances:inspection.instances.length,faces:faces.length,degenerate,overlaps};
}
function auditApproved() {
  const crypto=require('node:crypto');
  const manifest=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Veins/ApprovedLayout.json')));
  const report={models:0,faces:0,missingTextures:[],invalidUv:[],degenerate:[],sameSidedDuplicates:[],unpairedFoundations:[],nonOpaqueTextures:[]};
  const occupied=new Map(),checkedTextures=new Set();
  const details=path.join(root,'Assets/Art/Environment/Chapter01/Veins/AmbientDetails.json');
  const props=['VeinsLamp','VeinsServiceDoor','VeinsWallCommand','VeinsWallWinch','VeinsConsole','VeinsFinalGateLeaf','VeinsPatrolGrate','VeinsChestBase','VeinsChestLid','VeinsCollectorLightBand',...(fs.existsSync(details)?JSON.parse(fs.readFileSync(details)).models:[])];
  for(const entry of [...manifest.models,...props.map(name=>({name,origin:[0,0,0]}))]){
    const source=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Veins/Sources',entry.name+'.bbmodel')));
    report.models++;
    for(const texture of source.textures||[])if(!checkedTextures.has(texture.source)){
      checkedTextures.add(texture.source);
      if(!texture.source?.startsWith('data:image/png;base64,'))throw Error('Expected embedded native palette: '+entry.name);
      const png=require('pngjs').PNG.sync.read(Buffer.from(texture.source.slice('data:image/png;base64,'.length),'base64'));
      for(let i=3;i<png.data.length;i+=4)if(png.data[i]!==255){report.nonOpaqueTextures.push(entry.name);break;}
    }
    for(const element of source.elements.filter(e=>e.export!==false)){
      const foundation=new Map();
      for(const [key,face]of Object.entries(element.faces||{})){
        report.faces++;
        const label=entry.name+'/'+element.name+'/'+key;
        if(face.texture===null||face.texture===undefined){if(report.missingTextures.length<10)report.missingTextures.push(label);continue;}
        const texture=source.textures[face.texture]||source.textures.find(t=>t.uuid===face.texture);
        if(!texture){if(report.missingTextures.length<10)report.missingTextures.push(label);continue;}
        const width=texture.uv_width||source.resolution.width,height=texture.uv_height||source.resolution.height;
        const uv=element.type==='mesh'?Object.values(face.uv):[face.uv.slice(0,2),face.uv.slice(2)];
        if(uv.some(p=>p.length!==2||!p.every(Number.isFinite)||p[0]<-.001||p[1]<-.001||p[0]>width+.001||p[1]>height+.001)&&report.invalidUv.length<10)report.invalidUv.push(label);
        if(element.type!=='mesh')continue;
        const points=face.vertices.map(id=>element.vertices[id]);
        if(points.some(p=>!p||!p.every(Number.isFinite))){report.degenerate.push(label);continue;}
        const normal=cross(sub(points[1],points[0]),sub(points[2],points[0])),length=Math.hypot(...normal);
        if(length<1e-7){report.degenerate.push(label);continue;}
        const orientation=normal.map(v=>Math.round(v/length*10000)).join(',');
        const local=points.map(p=>p.map(v=>Math.round(v*10000)).join(',')).sort().join('|');
        if(element.name==='Damp wall foundation')foundation.set(local,(foundation.get(local)||0)+1);
        const world=points.map(p=>p.map((v,i)=>Math.round((v/16+entry.origin[i])*100000)).join(',')).sort().join('|');
        const signature=crypto.createHash('sha1').update(world+'|'+orientation).digest('base64');
        if(occupied.has(signature)&&report.sameSidedDuplicates.length<10)report.sameSidedDuplicates.push({a:occupied.get(signature),b:label});else occupied.set(signature,label);
      }
      if(element.name==='Damp wall foundation'&&[...foundation.values()].some(count=>count!==2))report.unpairedFoundations.push(entry.name);
    }
  }
  report.opaquePalette=report.nonOpaqueTextures.length===0;report.palettes=checkedTextures.size;
  report.passed=report.opaquePalette&&['missingTextures','invalidUv','degenerate','sameSidedDuplicates','unpairedFoundations'].every(k=>report[k].length===0);
  return report;
}
module.exports={audit,auditApproved};
if(require.main===module) {
  const result=process.argv[2]==='--approved'?auditApproved():audit(JSON.parse(fs.readFileSync(process.argv[2])));
  fs.writeFileSync(process.argv[3],JSON.stringify(result,null,2));
  if(process.argv[2]==='--approved'){console.log(JSON.stringify(result));if(!result.passed)process.exitCode=1;}
  else console.log(JSON.stringify({instances:result.instances,faces:result.faces,degenerate:result.degenerate.length,overlaps:result.overlaps.length}));
}
