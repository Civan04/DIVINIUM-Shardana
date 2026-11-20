const fs=require('node:fs'),path=require('node:path');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const {authorModels}=require('./create-veins-arrival.cjs');
const folder=path.resolve(__dirname,'../../Assets/Art/Environment/Chapter01/Veins');
// Bounds are world metres. Floors remain continuous through the existing portal walls.
const patches=[
  {name:'VeinsColonyWestRamp',origin:[-31,-3,1],clips:[['West ramp sloped',0,-16.49,-6.61]],remove:['West ramp E upper closure vault end cap']},
  {name:'VeinsColonyReturn',origin:[-31,-3,1],clips:[['North ramp sloped',2,14.61,20],['Return flat west gallery',0,-17.49,-2]],remove:['Return F upper closure vault end cap']},
  {name:'VeinsColonyChannel',origin:[-31,-3,1],clips:[['EF Vault segment',2,11.51,18.49]],remove:['EF south vault end cap','EF north vault end cap']},
  {name:'VeinsReserveRamp',origin:[2,-3,-31],clips:[['G entry ramp vault',2,-20.49,-10.61]]},
  {name:'VeinsDryStoreHall',origin:[2,-3,-31],clips:[['H corridor vault',0,22.61,27.49]],cubes:[['H corridor south',0,22.6,27.5],['H corridor north',0,22.6,27.5]]},
  {name:'VeinsObservation',origin:[2,-3,-31],clips:[['S supported roof',2,14.61,18.5]],profileClip:true},
  {name:'VeinsReserveRoom',origin:[2,-3,-31],reserve:true},
  {name:'VeinsDryConnector',origin:[-39,0,-44.5],clips:[['Vault segment',0,-38.5,-36.01]],cubes:[['Connector south',0,-38.5,-36],['Connector north',0,-38.5,-36]]},
  {name:'VeinsPatrolCacheRoom',origin:[-18,-1.5,-23],clips:[['Side connection Vault',0,-19.39,-18.61]],cubes:[['Connection south',0,-19.4,-18.6],['Connection north',0,-19.4,-18.6]]},
  {name:'VeinsPatrolConnector',origin:[-18,-1.5,-23],clips:[['Raccordo Vault',0,-14.5,-6.61]],cubes:[['Raccordo north side',0,-14.5,-6.6]],remove:['Raccordo south side damp foot','Raccordo south side mineral stone']},
  {name:'VeinsFirstDescent',origin:[-27.5,0,-34.5],sloped:[['Descent side',2,-25.89,-23.61],['Descent roof',2,-25.89,-23.61]],pitch:-1.5/3.5}
];
const surfaceDetails=[
  {name:'VeinsReserveRoom',origin:[2,-3,-31],details:[
    {name:'G west localized moss',face:'east'},
    {name:'G south drainage inset',face:'south',to:{2:-28.245}}]},
  {name:'VeinsColonyChannel',origin:[-31,-3,1],details:[
    {name:'EF west damp moss',face:'east',from:{0:-27.5},to:{0:-27.48}}]},
  {name:'VeinsCollectorShell',origin:[-6,-1.5,-10],details:[
    {name:'North wall bronze fastening',face:'north'},
    {name:'North wall occasional moss',face:'north'},
    {name:'West wall mineral deposit',face:'east'},
    {name:'East wall occasional moss',face:'west',from:{2:1.3},to:{2:2.7}}]}
];
async function main(){
  const audit=process.argv[2];if(!audit)throw Error('Supply the current audit directory.');
  const selection=process.argv.find(a=>a.startsWith('--model='))?.slice(8);
  const chosen=(process.argv.includes('--water-details')?surfaceDetails:patches).filter(p=>!selection||p.name===selection);if(!chosen.length)throw Error('Unknown model '+selection);
  const client=await connect();const report=[];
  try {
    for(const spec of chosen){
      const file=path.join(folder,'Sources',spec.name+'.bbmodel');
      fs.mkdirSync(path.join(audit,'NativeBefore'),{recursive:true});
      const backup=path.join(audit,'NativeBefore',spec.name+'.bbmodel');if(!fs.existsSync(backup))fs.copyFileSync(file,backup);
      const before=JSON.parse(fs.readFileSync(process.argv.includes('--reapply')?backup:file));
      const result=await client.call('Runtime.evaluate',{returnByValue:true,expression:`(()=>{
        Codecs.project.load(${JSON.stringify(before)},{path:${JSON.stringify(file)},no_file:true});
        const spec=${JSON.stringify(spec)};
        for(const detail of spec.details||[]){
          const cube=Cube.all.find(c=>c.name===detail.name);if(!cube)throw Error('Missing surface detail '+detail.name);
          for(const bound of ['from','to'])for(const [axis,value]of Object.entries(detail[bound]||{}))cube[bound][axis]=(value-spec.origin[axis])*16;
          for(const [side,face]of Object.entries(cube.faces))if(side!==detail.face)face.texture=null;
        }
        for(const [prefix,axis,min,max]of spec.clips||[]){
          const meshes=Mesh.all.filter(m=>m.name.startsWith(prefix));if(!meshes.length)throw Error('Missing vault '+prefix);
          for(const m of meshes){const original=Object.fromEntries(Object.entries(m.vertices).map(([k,v])=>[k,[...v]]));
            const low=Math.min(...Object.values(original).map(v=>v[axis])),high=Math.max(...Object.values(original).map(v=>v[axis]));
            const lo=(min-spec.origin[axis])*16,hi=(max-spec.origin[axis])*16;
            for(const[k,p]of Object.entries(original)){
              const value=Math.max(lo,Math.min(hi,p[axis]));if(Math.abs(value-p[axis])<1e-6)continue;
              // The endpoint pair preserves the pitch of a sloped vault as its length is shortened.
              if(spec.profileClip){m.vertices[k][axis]=value;continue;}
              const keys=Object.keys(original),index=keys.indexOf(k);
              const opposite=original[keys[(index+4)%8]];
              if(keys.length!==8)throw Error('Unexpected native vault topology '+m.name);
              if(!opposite)throw Error('Cannot trim vault '+m.name);
              const t=(value-p[axis])/(opposite[axis]-p[axis]);
              m.vertices[k]=p.map((v,i)=>i===axis?value:v+(opposite[i]-v)*t);
            }
          }
        }
        for(const name of spec.remove||[]){const e=Outliner.elements.find(e=>e.name===name);if(!e)throw Error('Missing redundant cap '+name);e.remove();}
        for(const[prefix,axis,min,max]of spec.cubes||[])for(const e of Cube.all.filter(e=>e.name.startsWith(prefix))){
          e.from[axis]=Math.max(e.from[axis],(min-spec.origin[axis])*16);
          e.to[axis]=Math.min(e.to[axis],(max-spec.origin[axis])*16);
          if(e.to[axis]<=e.from[axis])throw Error('Collapsed wall '+e.name);
        }
        for(const[prefix,axis,min,max]of spec.sloped||[])for(const m of Mesh.all.filter(m=>m.name.startsWith(prefix)))
          for(const p of Object.values(m.vertices)){
            const next=Math.max((min-spec.origin[axis])*16,Math.min((max-spec.origin[axis])*16,p[axis]));
            p[1]+=(next-p[axis])*spec.pitch;p[axis]=next;
          }
        if(spec.reserve){
          for(const e of [...Outliner.elements]){
            if(e.name==='G descent side railing 11'||e.name.startsWith('G descent anchored post 11 ')){e.remove();continue;}
            if(e.name==='G descent side railing 8.9')for(const v of Object.values(e.vertices))v[0]-=.12*16;
            if(e.name.startsWith('G descent anchored post 8.9 ')){
              e.from[0]-=.12*16;e.to[0]-=.12*16;
              const z=e.from[2]/16+spec.origin[2];e.from[1]=((z< -24.25?-4.075:-2.975)-spec.origin[1])*16;
            }
            if(e.name.startsWith('G low drain bar ')){e.faces.up.texture=null;e.faces.down.texture=null;}
          }
        }
        for(const m of Mesh.all)for(const[key,face]of Object.entries(m.faces)){
          let keys=face.getSortedVertices();
          const norm=(a,b,c)=>{const u=b.map((v,i)=>v-a[i]),v=c.map((x,i)=>x-a[i]);return Math.hypot(u[1]*v[2]-u[2]*v[1],u[2]*v[0]-u[0]*v[2],u[0]*v[1]-u[1]*v[0]);};
          let changed=true;while(keys.length>=3&&changed){changed=false;for(let i=0;i<keys.length;i++)
            if(norm(m.vertices[keys[(i+keys.length-1)%keys.length]],m.vertices[keys[i]],m.vertices[keys[(i+1)%keys.length]])<1e-7){keys.splice(i,1);changed=true;break;}}
          if(keys.length<3)delete m.faces[key];else if(keys.length!==face.vertices.length)face.vertices=keys;
        }
        Canvas.updateAll();Project.saved=true;return Codecs.project.compile({absolute_paths:false});})()`});
      if(result.exceptionDetails)throw Error(JSON.stringify(result.exceptionDetails));
      const after=JSON.parse(result.result.value);fs.writeFileSync(file,JSON.stringify(after,null,2)+'\n');
      const old=new Map(before.elements.map(e=>[e.uuid,e]));
      report.push({model:spec.name,removed:before.elements.filter(e=>!after.elements.some(a=>a.uuid===e.uuid)).map(e=>e.name),
        changed:after.elements.filter(e=>JSON.stringify(e)!==JSON.stringify(old.get(e.uuid))).map(e=>e.name),added:after.elements.filter(e=>!old.has(e.uuid)).map(e=>e.name)});
    }
  }finally{client.close();}
  const previousKit=fs.existsSync(path.join(folder,'RefinementKit.json'))?JSON.parse(fs.readFileSync(path.join(folder,'RefinementKit.json'))):{modules:[]};
  await authorModels(Object.fromEntries(chosen.map(s=>[s.name,[]])),'RefinementKit.json',false);
  const updates=JSON.parse(fs.readFileSync(path.join(folder,'RefinementKit.json'))).modules;
  previousKit.modules=previousKit.modules.filter(m=>!updates.some(u=>u.name===m.name)).concat(updates);
  fs.writeFileSync(path.join(folder,'RefinementKit.json'),JSON.stringify({...previousKit,canonical:true,units:'metres'},null,2)+'\n');
  for(const kit of ['BranchesKit.json','ColonyKit.json','CollectorKit.json','ArrivalKit.json','PatrolKit.json','FirstGalleryKit.json']){
    const p=path.join(folder,kit),data=JSON.parse(fs.readFileSync(p));
    data.modules=data.modules.map(m=>updates.find(u=>u.name===m.name)||m);fs.writeFileSync(p,JSON.stringify(data,null,2)+'\n');
    if(process.argv.includes('--water-details')&&kit==='BranchesKit.json'){
      data.modules=data.modules.filter(m=>m.name!=='VeinsReserveGate');fs.writeFileSync(p,JSON.stringify(data,null,2)+'\n');
    }
  }
  const reportPath=path.join(audit,'NativeChanges.json');
  const prior=fs.existsSync(reportPath)?JSON.parse(fs.readFileSync(reportPath)):[];
  fs.writeFileSync(reportPath,JSON.stringify(prior.filter(p=>!report.some(r=>r.model===p.model)).concat(report),null,2));
  console.log(JSON.stringify(report.map(r=>({model:r.model,changed:r.changed.length,removed:r.removed.length,added:r.added.length}))));
}
main().catch(e=>{console.error(e);process.exitCode=1;});
