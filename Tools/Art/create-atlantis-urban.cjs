const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {makeMesh,exportModels}=require('./atlantis-native-kit.cjs');
const root=path.resolve(__dirname,'../..'),evidence=process.argv[2];if(!evidence)throw Error('Pass durable evidence directory.');
const art='Assets/Art/Environment/Atlantis/UrbanStudy',folder=path.join(root,art),sourcePath='Assets/Art/Environment/Atlantis/MassingStudy/Sources/AtlantisMassingStudy.bbmodel';
const source=JSON.parse(fs.readFileSync(path.join(root,sourcePath))),massing=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Atlantis/MassingStudy/Massing.json')));
const sha=p=>crypto.createHash('sha256').update(fs.readFileSync(path.join(root,p))).digest('hex');
const shape=(w,d)=>[[-.36*w,-.5*d],[.36*w,-.5*d],[.5*w,-.32*d],[.5*w,.32*d],[.36*w,.5*d],[-.36*w,.5*d],[-.5*w,.32*d],[-.5*w,-.32*d]];
let parts=[];
function add(name,v,f,s){const e=makeMesh(name,v,f,s);parts.push(e);return e;}
function block(name,w,d,lo,hi,slot,x=0,z=0){const p=shape(w,d),n=p.length,v=[...p.map(([u,t])=>[u+x,lo,t+z]),...p.map(([u,t])=>[u+x,hi,t+z])],f=[[...Array(n).keys()].reverse(),[...Array(n).keys()].map(i=>i+n)];for(let i=0;i<n;i++){const j=(i+1)%n;f.push([i,j,j+n,i+n]);}return add(name,v,f,slot);}
function frame(name,outer,inner,lo,hi,slot){const n=outer.length,v=[],f=[];for(const y of[lo,hi])for(const p of[outer,inner])for(const[x,z]of p)v.push([x,y,z]);
  for(let i=0;i<n;i++){const j=(i+1)%n;f.push([j,i,n+i,n+j],[i,j,2*n+j,2*n+i],[n+j,n+i,3*n+i,3*n+j],[2*n+i,2*n+j,3*n+j,3*n+i]);}return add(name,v,f,slot);}
function transform(list,angle,x,z){const co=Math.cos(angle),si=Math.sin(angle);for(const e of list)for(const p of Object.values(e.vertices)){const u=p[0]/16,v=p[2]/16;p[0]=(x+co*u-si*v)*16;p[2]=(z+si*u+co*v)*16;}}
function prism(name,p,depth,slot,z=0){const n=p.length,v=[...p.map(([x,y])=>[x,y,z-depth/2]),...p.map(([x,y])=>[x,y,z+depth/2])],f=[[...Array(n).keys()].reverse(),[...Array(n).keys()].map(i=>i+n)];for(let i=0;i<n;i++){const j=(i+1)%n;f.push([i,j,j+n,i+n]);}return add(name,v,f,slot);}
function window(name,x,y,z,w,h,angle=0){const first=parts.length;
  const profile=(ww,hh,yy)=>[[-ww/2,yy],[ww/2,yy],[ww/2,yy+hh*.82],[ww*.2,yy+hh],[-ww*.2,yy+hh],[-ww/2,yy+hh*.82]];
  const outer=profile(w+2,h+2,y-1),inner=profile(w,h,y),n=outer.length,v=[],f=[];
  for(const zz of[-2,.5])for(const p of[outer,inner])for(const[u,t]of p)v.push([u,t,zz]);
  for(let i=0;i<n;i++){const j=(i+1)%n;f.push([j,i,n+i,n+j],[i,j,2*n+j,2*n+i],[n+j,n+i,3*n+i,3*n+j],[2*n+i,2*n+j,3*n+j,3*n+i]);}
  add(name+' stone reveal',v,f,0);prism(name+' opaque inset',inner,2,6,-.6);
  transform(parts.slice(first),angle,x,z);
}
function curved(name,w,d,r,lo,hi,slot,origin=r){const n=16,span=w/r,v=[],f=[];
  for(const[y,rr]of[[lo,r+d/2],[hi,r+d/2],[lo,r-d/2],[hi,r-d/2]])for(let i=0;i<=n;i++){const a=-span/2+span*i/n;v.push([Math.sin(a)*rr,y,origin-Math.cos(a)*rr]);}
  const k=n+1;for(let i=0;i<n;i++){const j=i+1;f.push([i,j,k+j,k+i],[k+i,k+j,3*k+j,3*k+i],[2*k+j,2*k+i,3*k+i,3*k+j],[j,i,2*k+i,2*k+j]);}
  f.push([0,k,3*k,2*k],[n,2*k+n,3*k+n,k+n]);return add(name,v,f,slot);}
function sectorPlan(w,d,r){const front=[],rear=[],span=w/r;for(let i=0;i<=16;i++){const a=-span/2+span*i/16;
  front.push([Math.sin(a)*(r+d/2),r-Math.cos(a)*(r+d/2)]);rear.push([Math.sin(a)*(r-d/2),r-Math.cos(a)*(r-d/2)]);}
  return[...front,...rear.reverse()];}
function project(name,elements){const p=structuredClone(source);p.name=name;p.elements=elements;p.outliner=[{name,uuid:crypto.randomUUID(),origin:[0,0,0],rotation:[0,0,0],children:elements.map(e=>e.uuid)}];return p;}
function model(name,build){parts=[];build();return{name,project:project(name,parts)};}
const models=[];
models.push(model('AtlantisTerracedPalazzo',()=>{
  block('Continuous stone podium',202,138,0,5,1);block('Lower chamfered residence',190,126,5,53,0);
  block('Lower projecting cornice',198,134,53,57,0);frame('Terrace parapet',shape(194,130),shape(186,122),57,64,0);
  block('Upper set-back residence',128,82,57,98,0,0,12);block('Upper green stone roof',134,88,98,102,2,0,12);
  const outer=shape(138,92).map(([x,z])=>[x,z+12]),inner=shape(132,86).map(([x,z])=>[x,z+12]);frame('Upper crown parapet',outer,inner,102,108,0);
  frame('Restrained bronze roof line',outer,shape(137,91).map(([x,z])=>[x,z+12]),108,108.6,4);
  for(const x of[-65,-32,0,32,65])window('Lower facade '+x,x,19,-63,9,x===0?28:23);
  for(const x of[-39,0,39])window('Upper facade '+x,x,68,-29,8,21);
  for(const x of[-53,53])window('Rear facade '+x,x,23,63,8,20,Math.PI);
}));
models.push(model('AtlantisCurvedHabitat',()=>{
  const r=360,w=250,d=94;
  curved('Curved continuous podium',w+10,d+10,r,0,5,1);curved('Curved residential wing',w,d,r,5,62,0);
  curved('Curved upper cornice',w+6,d+6,r,62,66,0);curved('Jade terrace paving',w-10,d-10,r,66,67,2);
  frame('Continuous curved parapet',sectorPlan(w+4,d+4,r),sectorPlan(w-4,d-4,r),66,74,0);
  for(let i=0;i<7;i++){const a=(i-3)*.085,rr=r+d/2;window('Curved reveal '+i,Math.sin(a)*rr,22,r-Math.cos(a)*rr,8,26,a);}
  for(const i of[-2,0,2]){const a=i*.085,rr=r-d/2;window('Curved rear reveal '+i,Math.sin(a)*rr,23,r-Math.cos(a)*rr,8,25,a+Math.PI);}
  curved('Thin bronze facade band',(w+4)*(r+d/2+.6)/r,1,r+d/2+.6,59,59.6,4,r);
}));
models.push(model('AtlantisCourtyardPavilion',()=>{
  block('Court stone platform',226,178,0,5,1);block('Open courtyard paving',102,128,5,5.4,2,0,-12);
  for(const s of[-1,1]){
    block('Side wing '+s,54,104,5,51,0,s*78,-28);block('Side wing cornice '+s,58,108,51,55,0,s*78,-28);
    block('Side wing terrace '+s,50,100,55,56,2,s*78,-28);
    frame('Side wing parapet '+s,shape(56,106).map(([x,z])=>[x+s*78,z-28]),shape(50,100).map(([x,z])=>[x+s*78,z-28]),56,62,0);
    window('Front side portal '+s,s*78,17,-80,10,26);
    window('Court side reveal '+s,s*51,20,-28,8,22,s===1?-Math.PI/2:Math.PI/2);
    window('Exterior side reveal '+s,s*105,20,-28,8,22,s===1?Math.PI/2:-Math.PI/2);
  }
  block('Rear connecting hall',210,56,5,69,0,0,52);block('Rear cornice',216,62,69,73,0,0,52);
  block('Rear jade roof',204,50,73,74,2,0,52);frame('Rear parapet',shape(212,58).map(([x,z])=>[x,z+52]),shape(206,52).map(([x,z])=>[x,z+52]),74,81,0);
  for(const x of[-65,-32,0,32,65])window('Court hall reveal '+x,x,28,24,8,28);
  for(const x of[-65,0,65])window('Rear hall reveal '+x,x,28,80,8,28,Math.PI);
  const r=25,t=8,spring=35;for(const side of[-1,1])block('Entrance pier '+side,t,10,5,spring,0,side*(r+t/2),-83);
  for(let i=0;i<12;i++){const a=Math.PI-i*Math.PI/12,b=Math.PI-(i+1)*Math.PI/12;
    prism('Entrance arch segment '+i,[[Math.cos(a)*r,spring+Math.sin(a)*r],[Math.cos(b)*r,spring+Math.sin(b)*r],[Math.cos(b)*(r+t),spring+Math.sin(b)*(r+t)],[Math.cos(a)*(r+t),spring+Math.sin(a)*(r+t)]],10,0,-83);}
}));
function points(m){return m.project.elements.flatMap(e=>Object.values(e.vertices).map(p=>p.map(v=>v/16)));}
function bounds(p){return{min:[0,1,2].map(k=>Math.min(...p.map(v=>v[k]))),max:[0,1,2].map(k=>Math.max(...p.map(v=>v[k])))};}
function hull(points){const p=[...new Map(points.map(v=>[v.join(','),v])).values()].sort((a,b)=>a[0]-b[0]||a[1]-b[1]);
  const cross=(o,a,b)=>(a[0]-o[0])*(b[1]-o[1])-(a[1]-o[1])*(b[0]-o[0]),lo=[],hi=[];
  for(const v of p){while(lo.length>1&&cross(lo.at(-2),lo.at(-1),v)<=0)lo.pop();lo.push(v);}for(const v of [...p].reverse()){while(hi.length>1&&cross(hi.at(-2),hi.at(-1),v)<=0)hi.pop();hi.push(v);}return[...lo.slice(0,-1),...hi.slice(0,-1)];}
function separated(a,b,margin){for(const poly of[a,b])for(let i=0;i<poly.length;i++){const p=poly[i],q=poly[(i+1)%poly.length],dx=q[0]-p[0],dz=q[1]-p[1],len=Math.hypot(dx,dz),n=[-dz/len,dx/len];
  const aa=a.map(v=>v[0]*n[0]+v[1]*n[1]),bb=b.map(v=>v[0]*n[0]+v[1]*n[1]);if(Math.max(...aa)+margin<Math.min(...bb)||Math.max(...bb)+margin<Math.min(...aa))return true;}return false;}
const modelBounds=models.map(m=>bounds(points(m))),city=structuredClone(source),placements=[],occupied=[];
function place(modelIndex,id,x,z,y,w,d,h,angle,radial=0){const m=models[modelIndex],b=modelBounds[modelIndex],sx=w/(b.max[0]-b.min[0]),sz=d/(b.max[2]-b.min[2]),sy=h/b.max[1],co=Math.cos(angle),si=Math.sin(angle),elements=[];
  for(const src of m.project.elements){const e=structuredClone(src);e.uuid=crypto.randomUUID();e.name=id+' '+src.name;
    for(const p of Object.values(e.vertices)){const u=p[0]/16*sx,v=p[2]/16*sz;
      if(radial){const a=angle+u/radial,rr=radial+v;p[0]=Math.cos(a)*rr*16;p[2]=Math.sin(a)*rr*16;}
      else{p[0]=(x+co*u-si*v)*16;p[2]=(z+si*u+co*v)*16;}p[1]=(y+p[1]/16*sy)*16;
    }if(radial)for(const f of Object.values(e.faces))f.vertices.reverse();elements.push(e);
  }
  const footprint=hull(elements.flatMap(e=>Object.values(e.vertices).map(p=>[p[0]/16,p[2]/16])));
  return{id,model:m.name,modelIndex,x,z,y,width:w,depth:d,height:h,angle,radial,footprint,elements};
}
const homes=source.elements.filter(e=>e.name.startsWith('Residential wing ')).map(e=>{const p=Object.values(e.vertices),x=p.reduce((s,v)=>s+v[0]/16,0)/p.length,z=p.reduce((s,v)=>s+v[2]/16,0)/p.length,r=Math.hypot(x,z),a=(Math.atan2(z,x)+2*Math.PI)%(2*Math.PI);
  return{id:Number(e.name.split(' ').pop()),x,z,r,a,row:Math.round((r-(massing.rings.inner.outerBase-2+115))/150)};});
let outerIndex=0;
function outer(group){const r=group.reduce((s,h)=>s+h.r,0)/group.length,a=group.reduce((s,h)=>s+h.a,0)/group.length;
  const span=group.length===2?(group[1].a-group[0].a)*r+106:104,w=span-10,d=82+group[0].row*4,h=48+(outerIndex%3)*12+group[0].row*5;
  const p=place(outerIndex%3,'U'+(outerIndex+1),Math.cos(a)*r,Math.sin(a)*r,24,w,d,h,a,r);
  const radius=Math.max(...p.footprint.map(v=>Math.hypot(v[0]-p.x,v[1]-p.z)));
  const clear=massing.lowTowers.every(t=>Math.hypot(t.x-p.x,t.z-p.z)>t.footprintRadius+radius+18);
  if(!clear&&group.length===2){outer([group[0]]);outer([group[1]]);return;}
  assert(clear,'Single housing parcel too close to outer tower');
  for(const v of p.footprint){const rr=Math.hypot(...v);assert(rr>massing.rings.inner.outerBase+12&&rr<massing.rings.outer.innerBase-12);}
  p.sourceHomes=group.map(h=>h.id);placements.push(p);outerIndex++;
}
for(let row=0;row<3;row++){const list=homes.filter(h=>h.row===row).sort((a,b)=>a.a-b.a);for(let i=0;i<list.length;i++){if(i+1<list.length&&list[i+1].a-list[i].a<.115){outer([list[i],list[++i]]);}else outer([list[i]]);}}
function lowHull(elements,maxY){const p=[];for(const e of elements){for(const v of Object.values(e.vertices))if(v[1]/16<=maxY)p.push([v[0]/16,v[2]/16]);
  for(const f of Object.values(e.faces))for(let i=0;i<f.vertices.length;i++){const a=e.vertices[f.vertices[i]],b=e.vertices[f.vertices[(i+1)%f.vertices.length]],ay=a[1]/16,by=b[1]/16;if((ay<maxY&&by>maxY)||(ay>maxY&&by<maxY)){const t=(maxY-ay)/(by-ay);p.push([(a[0]+(b[0]-a[0])*t)/16,(a[2]+(b[2]-a[2])*t)/16]);}}}return hull(p);}
const desired=[[0,1100],[-850,650],[850,650],[-900,-950],[200,-1100]],inner=[];
const prototypeFootprints=models.map(m=>hull(points(m).map(p=>[p[0],p[2]])));
for(let i=0;i<5;i++){
  const modelIndex=[2,0,1,0,2][i],w=[300,270,330,250,280][i],d=[215,185,180,180,200][i],h=[135,120,110,115,130][i];
  const blockers=massing.towers.map(t=>lowHull(source.elements.filter(e=>e.name.startsWith(t.id+' ')),126+h+20));
  for(const e of source.elements.filter(e=>e.name.startsWith('Peripheral crystal ')))blockers.push(lowHull([e],126+h+20));
  const candidates=[];for(let x=-1300;x<=1300;x+=65)for(let z=-1300;z<=1300;z+=65){if(Math.hypot(x,z)>1400)continue;
    const angle=Math.atan2(z,x)+Math.PI/2,b=modelBounds[modelIndex],sx=w/(b.max[0]-b.min[0]),sz=d/(b.max[2]-b.min[2]),co=Math.cos(angle),si=Math.sin(angle);
    const p={x,z,angle,footprint:prototypeFootprints[modelIndex].map(([u,v])=>[x+co*u*sx-si*v*sz,z+si*u*sx+co*v*sz])};
    if(p.footprint.some(v=>Math.hypot(...v)>massing.rings.inner.innerBase-28))continue;
    if(blockers.some(b=>b.length>=3&&!separated(p.footprint,b,30)))continue;
    if(inner.some(b=>!separated(p.footprint,b.footprint,40)))continue;
    candidates.push({p,score:Math.hypot(x-desired[i][0],z-desired[i][1])});
  }
  assert(candidates.length,'No safe inner pavilion position');candidates.sort((a,b)=>a.score-b.score);const best=candidates[0].p;
  inner.push(place(modelIndex,'I'+(i+1),best.x,best.z,126,w,d,h,best.angle));
}
const removedParts=city.elements.filter(e=>/^(Residential wing|Residential roof|Balcony) /.test(e.name)).map(e=>e.name),removed=new Set(removedParts);
city.elements=city.elements.filter(e=>!removed.has(e.name));const ids=new Set(city.elements.map(e=>e.uuid));
function clean(list){return list.filter(e=>typeof e!=='string'||ids.has(e)).map(e=>typeof e==='string'?e:{...e,children:clean(e.children||[])}).filter(e=>typeof e==='string'||e.children.length);}
city.outliner=clean(city.outliner);
for(const p of [...placements,...inner]){city.elements.push(...p.elements);city.outliner.push({name:p.id+' '+p.model,uuid:crypto.randomUUID(),origin:[0,0,0],rotation:[0,0,0],children:p.elements.map(e=>e.uuid)});}
city.name='AtlantisUrbanStudy';models.push({name:city.name,project:city});
(async()=>{
  if(fs.existsSync(path.join(folder,'Urban.json'))&&!process.argv.includes('--update'))throw Error('Existing study; explicit --update required.');
  const reports=await exportModels(models,folder,evidence,'AtlantisUrbanPalette.png');
  const strip=p=>Object.fromEntries(Object.entries(p).filter(([k])=>k!=='elements'));
  const report={schema:'atlantis-urban-r27',studyOnly:true,cityAndCampaignReplaced:false,artisticApproval:false,sourcePath,sourceSha256:sha(sourcePath),massingSha256:sha('Assets/Art/Environment/Atlantis/MassingStudy/Massing.json'),
    prototypes:reports.slice(0,3).map((m,i)=>({...m,bounds:modelBounds[i]})),city:reports.at(-1),outer:placements.map(strip),inner:inner.map(strip),removedParts,originalHousingLots:homes.length,paletteUnchanged:true};
  fs.writeFileSync(path.join(folder,'Urban.json'),JSON.stringify(report,null,2)+'\n');fs.writeFileSync(path.join(evidence,'NativeModel.json'),JSON.stringify(report,null,2)+'\n');
  console.log(JSON.stringify({models:reports.map(m=>({name:m.name,parts:m.parts,triangles:m.triangles})),housingLots:homes.length,outerBlocks:placements.length,innerPavilions:inner.map(strip)}));
})().catch(e=>{console.error(e);process.exitCode=1;});
