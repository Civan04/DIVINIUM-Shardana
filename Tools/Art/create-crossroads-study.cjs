const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..');
const d3=require(process.argv[2]);
const plan=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Crocevia/Pianta_01.json')));
const geography=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Crocevia/Territorio_Reale_01.geojson')));
const folder=path.join(root,'Assets/Art/Environment/Chapter01/Crossroads');
fs.mkdirSync(folder,{recursive:true});
const projection=d3.geoMercator().center(plan.points.find(p=>p.id==='C').at).translate([0,0])
  .scale(6371000*Math.cos(39.966*Math.PI/180)/40);
const at=point=>{let [x,y]=projection(point);return {x:+x.toFixed(4),z:+(-y).toFixed(4)};};
const features=structuredClone(geography.features);
for(const f of features)if(f.geometry.type==='Polygon'&&d3.geoArea(f)>Math.PI*2)f.geometry.coordinates.forEach(r=>r.reverse());
const land=features.find(f=>f.properties.kind==='land');
const waters=features.filter(f=>['water','wetland'].includes(f.properties.kind));
const beaches=features.filter(f=>f.properties.kind==='beach');
const bounds=new Map([land,...waters,...beaches].map(f=>[f,d3.geoBounds(f)]));
function contains(feature,point){
  const [[w,s],[e,n]]=bounds.get(feature),[lon,lat]=point;
  return lat>=s&&lat<=n&&(w<=e?lon>=w&&lon<=e:lon>=w||lon<=e)&&d3.geoContains(feature,point);
}
const routes=plan.paths.map(r=>({id:r.id,points:r.coordinates.map(at)}));
const grid={x:-95,z:-72,step:1,columns:285,rows:154};
function distance(p,a,b){let dx=b.x-a.x,dz=b.z-a.z,t=Math.max(0,Math.min(1,((p.x-a.x)*dx+(p.z-a.z)*dz)/(dx*dx+dz*dz)));return Math.hypot(p.x-a.x-t*dx,p.z-a.z-t*dz);}
const mask=[],sand=[],heights=[],surfaces=[];
for(let row=0;row<=grid.rows;row++)for(let col=0;col<=grid.columns;col++){
  const p={x:grid.x+col*grid.step,z:grid.z+row*grid.step},geo=projection.invert([p.x,-p.z]);
  mask.push(contains(land,geo)&&!waters.some(w=>contains(w,geo))?1:0);
  sand.push(beaches.some(b=>contains(b,geo))?1:0);
}
for(let row=0;row<=grid.rows;row++)for(let col=0;col<=grid.columns;col++){
  const i=row*(grid.columns+1)+col,p={x:grid.x+col*grid.step,z:grid.z+row*grid.step};let nearby=0,count=0;
  for(let dy=-1;dy<=1;dy++)for(let dx=-1;dx<=1;dx++){
    let r=Math.max(0,Math.min(grid.rows,row+dy)),c=Math.max(0,Math.min(grid.columns,col+dx));
    nearby+=mask[r*(grid.columns+1)+c];count++;
  }
  const height=-1.35+2.15*nearby/count+(mask[i]?Math.sin(p.x*.12)*Math.cos(p.z*.09)*.13:0);
  heights.push(+height.toFixed(4));
  const road=Math.min(...routes.flatMap(r=>r.points.slice(1).map((v,n)=>distance(p,r.points[n],v))));
  surfaces.push(road<1.45?2:sand[i]||nearby/count<.95?1:0);
}
const dryCache=new Map();
function worldDry(x,z){
  const key=x+','+z;if(dryCache.has(key))return dryCache.get(key);
  const geo=projection.invert([x,-z]);
  const value=contains(land,geo)&&!waters.some(w=>contains(w,geo))?1:0;
  dryCache.set(key,value);return value;
}
function coordinates(min,count,marginBefore,marginAfter){
  const max=min+count,values=[];
  for(let v=min-marginBefore;v<min;v+=8)values.push(v);
  for(let v=min;v<=max;v++)values.push(v);
  for(let v=max+8;v<=max+marginAfter;v+=8)values.push(v);
  return values;
}
const sx=coordinates(grid.x,grid.columns,720,720),sz=coordinates(grid.z,grid.rows,720,720),sh=[];
for(const z of sz)for(const x of sx){
  if(x>=grid.x&&x<=grid.x+grid.columns&&z>=grid.z&&z<=grid.z+grid.rows){sh.push(heights[(z-grid.z)*(grid.columns+1)+x-grid.x]);continue;}
  let nearby=0;for(let dz=-1;dz<=1;dz++)for(let dx=-1;dx<=1;dx++)nearby+=worldDry(x+dx,z+dz);
  sh.push(+(-1.35+2.15*nearby/9+(worldDry(x,z)?Math.sin(x*.12)*Math.cos(z*.09)*.13:0)).toFixed(4));
}
const data={revision:2,studyOnly:true,metresPerRealMetre:1/40,geographicNorth:'positive Z',
  elevations:'Authored low-relief study surface, not measured elevation data',grid,heights,surfaces,dry:mask,
  points:plan.points.map(p=>({id:p.id,name:p.name,...at(p.at)})),routes,atlantide:at(plan.atlantide.at),
  surroundings:{purpose:'Non-playable geographic continuation; authored heights, no new routes or campaign access',x:sx,z:sz,heights:sh}};
fs.writeFileSync(path.join(folder,'CrossroadsStudy.json'),JSON.stringify(data));
console.log(JSON.stringify({gridVertices:heights.length,grid,points:data.points,atlantide:data.atlantide}));
