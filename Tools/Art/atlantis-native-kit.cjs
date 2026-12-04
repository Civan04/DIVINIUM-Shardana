const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),assert=require('node:assert/strict');
const {spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
function makeMesh(name,v,faces,slots){
  const tris=[],materials=[];faces.forEach((f,j)=>{for(let i=1;i<f.length-1;i++){tris.push([f[0],f[i],f[i+1]]);materials.push(Array.isArray(slots)?slots[j]:slots);}});
  if(tris.reduce((s,f)=>s+dot(v[f[0]],cross(v[f[1]],v[f[2]]))/6,0)<0)tris.forEach(f=>f.reverse());
  const e={name,type:'mesh',uuid:crypto.randomUUID(),origin:[0,0,0],rotation:[0,0,0],vertices:Object.fromEntries(v.map((p,i)=>['v'+i,p.map(n=>n*16)])),faces:{}};
  tris.forEach((f,i)=>{const p=f.map(k=>v[k]),n=cross(sub(p[1],p[0]),sub(p[2],p[0])),drop=n.map(Math.abs).indexOf(Math.max(...n.map(Math.abs))),axes=[0,1,2].filter(k=>k!==drop);
    const lo=axes.map(k=>Math.min(...p.map(v=>v[k]))),hi=axes.map(k=>Math.max(...p.map(v=>v[k]))),slot=materials[i],uv={};
    for(const k of f)uv['v'+k]=axes.map((a,j)=>(j?Math.floor(slot/4)*128:slot%4*64)+(j?8:4)+(v[k][a]-lo[j])/Math.max(1e-8,hi[j]-lo[j])*(j?112:56));
    e.faces['f'+i]={vertices:f.map(k=>'v'+k),uv,texture:0};});return e;
}
function audit(project){let triangles=0;for(const e of project.elements){const edges=new Map();let volume=0;
  for(const f of Object.values(e.faces)){const v=f.vertices.map(k=>e.vertices[k]);assert(v.every(v=>v&&v.every(Number.isFinite)));
    assert(Math.hypot(...cross(sub(v[1],v[0]),sub(v[2],v[0])))>1e-6,'Degenerate '+e.name);
    assert(project.textures[f.texture]||project.textures.some(t=>t.uuid===f.texture),'Missing texture '+e.name);
    assert(Object.values(f.uv).every(uv=>uv.length===2&&uv.every(v=>Number.isFinite(v)&&v>=0&&v<=256)),'Invalid UV '+e.name);
    for(let i=1;i<v.length-1;i++){volume+=dot(v[0],cross(v[i],v[i+1]))/6;triangles++;}
    for(let i=0;i<f.vertices.length;i++){const a=f.vertices[i],b=f.vertices[(i+1)%f.vertices.length],key=[a,b].sort().join(':');const p=edges.get(key)||{count:0,balance:0};p.count++;p.balance+=a<b?1:-1;edges.set(key,p);}
  }assert(volume>0,'Inverted '+e.name);assert([...edges.values()].every(p=>p.count===2&&p.balance===0),'Open '+e.name);
}return triangles;}
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
async function exportModels(models,folder,evidence,paletteName){
  fs.mkdirSync(evidence,{recursive:true});let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'BlockbenchProfile')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    const reports=[];
    for(const model of models){
      const count=audit(model.project);model.project.textures[0].name=paletteName;
      await evaluate(client,`(()=>{if(Project)Project.saved=true;Codecs.project.load(${JSON.stringify(model.project)},{path:'${model.name}.bbmodel',no_file:true});return true;})()`);
      for(let i=0;i<100;i++){if(await evaluate(client,"Texture.all[0].img.complete&&Texture.all[0].img.naturalWidth===256"))break;if(i===99)throw Error('Texture failed');await new Promise(r=>setTimeout(r,100));}
      const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const f=Codecs.obj.compile({all_files:true,mtl_name:'${model.name}.mtl'});return{native:Codecs.project.compile({absolute_paths:false}),obj:f.obj,mtl:f.mtl,version:Blockbench.version};})()`;
      const first=await evaluate(client,compile),native=JSON.parse(first.native);assert.equal(audit(native),count);
      await evaluate(client,`(()=>{Codecs.project.load(${first.native},{path:'${model.name}.bbmodel',no_file:true});return true;})()`);
      const second=await evaluate(client,compile),a=first.obj.trim().split('\n'),b=second.obj.trim().split('\n');assert.equal(a.length,b.length);let delta=0;
      for(let i=0;i<a.length;i++)if(a[i]!==b[i]){const aa=a[i].split(/\s+/),bb=b[i].split(/\s+/);assert(['v','vn','vt'].includes(aa[0])&&aa[0]===bb[0]&&aa.length===bb.length);for(let j=1;j<aa.length;j++){const d=Math.abs(+aa[j]-+bb[j]);assert(Number.isFinite(d)&&d<1e-4);delta=Math.max(delta,d);}}
      for(const d of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,d),{recursive:true});
      fs.writeFileSync(path.join(folder,'Sources',model.name+'.bbmodel'),JSON.stringify(native)+'\n');fs.writeFileSync(path.join(folder,'Exports',model.name+'.obj'),first.obj);
      fs.writeFileSync(path.join(folder,'Exports',model.name+'.mtl'),first.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/'+paletteName));
      fs.writeFileSync(path.join(folder,'Textures',paletteName),Buffer.from(native.textures[0].source.split(',')[1],'base64'));
      reports.push({name:model.name,parts:native.elements.length,triangles:count,nativeReload:true,maximumReloadDelta:delta,blockbench:first.version});
    }return reports;
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
}
module.exports={makeMesh,audit,exportModels};
