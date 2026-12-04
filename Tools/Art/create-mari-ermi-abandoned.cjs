const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi');
const evidence=process.argv[2];if(!evidence)throw Error('Pass a durable evidence directory.');
const clone=o=>JSON.parse(JSON.stringify(o)),q=v=>Number((v*16).toFixed(4));
const hash=b=>crypto.createHash('sha256').update(b).digest('hex');
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0),mean=p=>[0,1,2].map(i=>p.reduce((s,v)=>s+v[i],0)/p.length);
const boxFaces=[[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
const isRoof=e=>/Copertura integra|copertura in paglia|copertura aperta|falda unica|portico copertura/.test(e.name);
let extras=[];
function mesh(name,points,polygons,material){
  const vertices=Object.fromEntries(points.map((p,i)=>['v'+i,p.map(q)])),centre=mean(Object.values(vertices)),faces={};
  const tx=material%3*128,ty=Math.floor(material/3)*128;
  for(const [i,ids]of polygons.entries()){
    let keys=ids.map(i=>'v'+i),pp=keys.map(k=>vertices[k]),n=cross(sub(pp[1],pp[0]),sub(pp[2],pp[0]));
    if(dot(n,sub(mean(pp),centre))<0){keys.reverse();pp=keys.map(k=>vertices[k]);n=cross(sub(pp[1],pp[0]),sub(pp[2],pp[0]));}
    const dominant=n.map(Math.abs).indexOf(Math.max(...n.map(Math.abs))),axes=[0,1,2].filter(i=>i!==dominant);
    const limits=axes.map(a=>[Math.min(...pp.map(p=>p[a])),Math.max(...pp.map(p=>p[a]))]);
    const uv=Object.fromEntries(keys.map(k=>[k,axes.map((a,j)=>(j===0?tx:ty)+5+114*(vertices[k][a]-limits[j][0])/(limits[j][1]-limits[j][0]||1))]));
    faces['f'+i]={vertices:keys,uv,texture:0};
  }
  const e={name,type:'mesh',uuid:crypto.randomUUID(),origin:[0,0,0],rotation:[0,0,0],vertices,faces,export:true,visibility:true,shading:'flat'};extras.push(e);return e;
}
function box(name,from,to,material){
  const tx=material%3*128,ty=Math.floor(material/3)*128;
  const faces=Object.fromEntries(['north','south','east','west','up','down'].map(side=>[side,{uv:[tx+5,ty+5,tx+119,ty+119],texture:0}]));
  const e={name,type:'cube',uuid:crypto.randomUUID(),from:from.map(q),to:to.map(q),origin:[0,0,0],rotation:[0,0,0],faces,box_uv:false,autouv:0,export:true};extras.push(e);return e;
}
function timber(name,x,z,length,yaw,base=.12,width=.14){
  const a=yaw*Math.PI/180,c=Math.cos(a),s=Math.sin(a);
  const points=[];for(const y of [base,base+width])for(const [u,v]of [[-length/2,-width/2],[length/2,-width/2],[length/2,width/2],[-length/2,width/2]])points.push([x+u*c+v*s,y,z-u*s+v*c]);
  mesh(name,points,boxFaces,7);
}
function rubble(name,x,z,r,height,base=.12,material=8){
  const points=[];for(const [top,y]of [[false,base],[true,base+height]])for(let i=0;i<5;i++){
    const a=(i*72+17)*Math.PI/180,k=[1,.86,1.05,.91,.98][i]*(top?.62:1);points.push([x+Math.cos(a)*r*k,y,z+Math.sin(a)*r*k]);
  }
  mesh(name,points,[[4,3,2,1,0],[5,6,7,8,9],...[0,1,2,3,4].map(i=>[i,(i+1)%5,(i+1)%5+5,i+5])],material);
}
function scatter(prefix,positions,base=.12){
  positions.forEach(([x,z],i)=>rubble(prefix+' '+i,x,z,.13+(i%4)*.055,.10+(i%3)*.055,base));
}
function straw(prefix,positions,base=.12){
  positions.forEach(([x,z],i)=>rubble(prefix+' '+i,x,z,.20+(i%3)*.06,.035+(i%2)*.02,base,2));
}
function plasterChip(name,axis,sign,surface,u,y,w,h){
  const outline=[[-.50,-.32],[-.34,-.5],[.28,-.44],[.50,-.06],[.37,.40],[-.14,.5],[-.45,.22]];
  const points=[];
  for(const depth of [.004,.012])for(const [a,b]of outline){
    const p=axis===0?[sign*(surface+depth),y+b*h,u+a*w]:[u+a*w,y+b*h,sign*(surface+depth)];points.push(p);
  }
  const n=outline.length,faces=[Array.from({length:n},(_,i)=>n-1-i),Array.from({length:n},(_,i)=>n+i),...outline.map((_,i)=>[i,(i+1)%n,(i+1)%n+n,i+n])];
  mesh('Intonaco deteriorato '+name,points,faces,8);
}
function roofGeometry(e){
  const a=e.vertices.v0.map(v=>v/16),b=e.vertices.v1.map(v=>v/16),d=e.vertices.v4.map(v=>v/16);
  const across=Math.abs(b[0]-a[0])>.1?0:2,along=across===0?2:0;
  return {across,along,s0:Math.min(a[across],b[across]),s1:Math.max(a[across],b[across]),t0:Math.min(a[along],d[along]),t1:Math.max(a[along],d[along]),thick:(e.vertices.v2[1]-e.vertices.v1[1])/16,
    point:(s,t)=>{const p=[0,a[1]+(b[1]-a[1])*(s-a[across])/(b[across]-a[across]),0];p[across]=s;p[along]=t;return p;}};
}
function slab(e,poly,name){
  const r=roofGeometry(e),bottom=poly.map(([s,t])=>r.point(s,t));
  mesh(e.name+' - frammento '+name,[...bottom,...bottom.map(p=>[p[0],p[1]+r.thick,p[2]])],boxFaces,2);
}
function roofHole(e,relS0,relS1,relT0,relT1){
  const r=roofGeometry(e),a=r.s0+(r.s1-r.s0)*relS0,b=r.s0+(r.s1-r.s0)*relS1,c=r.t0+(r.t1-r.t0)*relT0,d=r.t0+(r.t1-r.t0)*relT1;
  const ampS=Math.min(.26,(b-a)*.14,(a-r.s0)*.45,(r.s1-b)*.45),ampT=Math.min(.32,(d-c)*.16,(c-r.t0)*.45,(r.t1-d)*.45);
  const cuts=[r.s0,a,a+(b-a)*.34,a+(b-a)*.68,b,r.s1],front=[c,c,c-ampT,c-ampT*.45,c,c],back=[d,d,d+ampT*.5,d+ampT,d,d];
  for(let i=0;i<cuts.length-1;i++){
    slab(e,[[cuts[i],r.t0],[cuts[i+1],r.t0],[cuts[i+1],front[i+1]],[cuts[i],front[i]]],'iniziale '+i);
    slab(e,[[cuts[i],back[i]],[cuts[i+1],back[i+1]],[cuts[i+1],r.t1],[cuts[i],r.t1]],'finale '+i);
  }
  const left=[a,a-ampS*.7,a-ampS*.4,a],right=[b,b+ampS*.5,b+ampS,b];
  for(let i=0;i<3;i++){
    const t=c+(d-c)*i/3,u=c+(d-c)*(i+1)/3;
    if(a>r.s0+.15)slab(e,[[r.s0,t],[left[i],t],[left[i+1],u],[r.s0,u]],'sinistro '+i);
    if(b<r.s1-.15)slab(e,[[right[i],t],[r.s1,t],[r.s1,u],[right[i+1],u]],'destro '+i);
  }
}
function roofBandCollapse(e){
  const r=roofGeometry(e),c=r.t0+(r.t1-r.t0)*.31,d=r.t0+(r.t1-r.t0)*.70;
  const offsets=[0,.20,-.15,.12,-.19,0];
  for(let i=0;i<5;i++){
    const a=r.s0+(r.s1-r.s0)*i/5,b=r.s0+(r.s1-r.s0)*(i+1)/5;
    slab(e,[[a,r.t0],[b,r.t0],[b,c+offsets[i+1]],[a,c+offsets[i]]],'fronte '+i);
    slab(e,[[a,d+offsets[i]],[b,d+offsets[i+1]],[b,r.t1],[a,r.t1]],'retro '+i);
  }
}
function finalize(model,name){
  const present=new Set(model.elements.map(e=>e.uuid));
  const prune=node=>typeof node==='string'?(present.has(node)?node:null):{...node,children:node.children.map(prune).filter(Boolean)};
  model.outliner=model.outliner.map(prune).filter(Boolean);
  const group=crypto.randomUUID();model.groups.push({name:'Cedimenti e macerie',uuid:group,origin:[0,0,0],rotation:[0,0,0],export:true,visibility:true,children:[]});
  model.outliner.push({uuid:group,isOpen:false,children:extras.map(e=>e.uuid)});model.elements.push(...extras);
  model.name=name;model.model_identifier=name;return model;
}
function derive(base,name,kind){
  extras=[];const m=clone(base),remove=new Set();
  const replaceRoof=(match,fn)=>{for(const e of m.elements.filter(match)){remove.add(e.uuid);fn(e);}};
  if(kind==='repairable'){
    replaceRoof(e=>e.name==='Copertura integra in paglia 1',e=>roofHole(e,.58,.9,.80,.95));
    scatter('Detriti presso il retro',[[2.3,2.8],[2.05,2.55],[2.4,2.15],[1.9,2.85]]);
    timber('Asse caduta sul retro',1.5,2.6,1.15,18);
    plasterChip('fianco riparabile',0,-1,3,-2.35,1.20,.42,.40);
    plasterChip('retro riparabile',2,1,3.5,2.45,1.25,.40,.45);
  }
  if(kind==='weathered'){
    replaceRoof(e=>e.name==='Copertura integra in paglia -1',e=>roofHole(e,.15,.87,.38,.76));
    for(const e of m.elements){
      if(e.name==='Trave tetto -1 0.8'||e.name==='Facciata imposta chiusa -1.85 1'||e.name==='Facciata imposta chiusa -1.85 2')remove.add(e.uuid);
    }
    scatter('Macerie sotto il cedimento',[[-2.2,1.1],[-1.6,.8],[-2.4,1.5]]);
    straw('Paglia sotto il cedimento',[[-2,.8],[-1.8,1.2],[-1.8,1.65],[-1.4,1.4]]);
    timber('Trave caduta sotto il foro',-1.5,.7,2.1,24);
    plasterChip('facciata lesionata',2,-1,3.5,-2.63,1.23,.55,.50);
    plasterChip('fianco lesionato',0,-1,3,-2.2,1.34,.70,.65);
    plasterChip('fianco retro lesionato',0,-1,3,2,1.5,.80,.80);
  }
  if(kind==='collapsed'){
    replaceRoof(isRoof,roofBandCollapse);
    for(const e of m.elements){if(/^Trave tetto .* (-0.8|0.8)$/.test(e.name)||e.name==='Colmo in legno')remove.add(e.uuid);}
    box('Colmo anteriore rimasto',[-.095,4.27,-3.8],[.095,4.44,-1.5],7);
    box('Colmo posteriore rimasto',[-.095,4.27,1.75],[.095,4.44,3.8],7);
    scatter('Macerie della copertura',[[-2.3,0],[-1.6,.3],[2.4,-.5]]);
    straw('Paglia della copertura',[[-2,-.6],[-1.2,-.4],[-.6,.2],[.1,.8],[.65,.5],[1.2,.2],[1.6,.8],[2.1,.2],[1.2,-.8]]);
    timber('Trave lunga caduta',-.3,.2,3.2,-18);timber('Trave spezzata a terra',1.5,.9,1.5,37,.12,.19);
    plasterChip('facciata ceduta sinistra',2,-1,3.5,-2.64,1.20,.56,.44);
    plasterChip('facciata ceduta destra',2,-1,3.5,2.64,1.27,.54,.52);
    plasterChip('fianco ceduto',0,-1,3,-1.95,1.44,1.15,.90);
    plasterChip('fianco retro ceduto',0,-1,3,2.0,1.6,.85,1.0);
  }
  if(kind==='ruin'){
    for(const e of m.elements){
      if(!/muratura|Fondazione|Pavimento|Soglia/.test(e.name)){remove.add(e.uuid);continue;}
      if(!e.name.includes('muratura'))continue;
      const x=(e.from[0]+e.to[0])/32,z=(e.from[2]+e.to[2])/32;
      const cap=.97+(.5+.5*Math.sin(x*2.4+z*.8))*.65;
      if(e.from[1]/16>=cap-.025)remove.add(e.uuid);
      else if(e.to[1]/16>cap){
        remove.add(e.uuid);const a=e.from.map(v=>v/16),b=e.to.map(v=>v/16),along=b[0]-a[0]>b[2]-a[2]?0:2;
        const level=p=>Math.max(a[1]+.025,cap+(p[along]-(a[along]+b[along])/2)/(b[along]-a[along])*.16);
        const bottom=[[a[0],a[1],a[2]],[b[0],a[1],a[2]],[b[0],a[1],b[2]],[a[0],a[1],b[2]]];
        mesh(e.name+' - rottura',[...bottom,...bottom.map(p=>[p[0],level(p),p[2]])],boxFaces,1);
      }
    }
    scatter('Pietrame nel rudere',[[-2.4,2.5],[-2,2.6],[-2.2,2.1],[-1.8,2],[-1.6,2.5],[-1.4,2.2],[2.2,-2.3],[2,-1.9],[2.4,-1.7],[1.7,-2.4],[1.6,-1.9],[2.3,-1.2],[-.9,.9],[-.2,1.3],[.6,.8],[1.1,.4]]);
    timber('Trave residua del tetto',-.5,.4,3.1,27);timber('Asse spezzata nel rudere',1.5,1.7,1.4,-29,.12,.11);
  }
  if(kind==='market'){
    const roof=m.elements.find(e=>e.name==='ME copertura aperta -1');remove.add(roof.uuid);
    const r=roofGeometry(roof);slab(roof,[[r.s0,r.t0],[r.s1,r.t0],[r.s1,2.95],[r.s0,2.75]],'campate rimaste');
    for(const e of m.elements){
      if(e.name==='ME palo 5.8 -2.15'||e.name==='ME capriata -1 6.05'||/^ME banco .* 4(?: |$)/.test(e.name))remove.add(e.uuid);
      if(e.name==='ME trave longitudinale -2.15')e.to[0]=q(2.85);
    }
    timber('Palo del mercato caduto',4.5,1.3,2.21,9,.04,.23);
    timber('Trave frontale caduta',4.5,-2.2,3.2,0,.04,.15);
    box('Banco crollato piano a terra',[2.65,.04,-1.3],[5.35,.12,-.45],3);
    timber('Gamba del banco caduta',4.1,.05,.90,18,.04,.13);timber('Seconda gamba del banco',5.15,.4,.65,-13,.04,.13);
    scatter('Frammenti presso il plinto',[[5.5,-1.8],[5.9,-1.65],[5.6,-1.4]],.04);
  }
  if(kind==='civic'){
    replaceRoof(e=>e.name==='CC tetto copertura in paglia -1',e=>roofHole(e,.12,.88,.45,.87));
    replaceRoof(e=>e.name==='CC portico copertura',e=>roofHole(e,.15,.75,.03,.23));
    for(const e of m.elements)if(e.name==='CC fianco ovest imposta chiusa 0.6 1'||e.name==='CC fianco ovest imposta chiusa 0.6 2')remove.add(e.uuid);
    scatter('Macerie sul retro della casa comune',[[-3.1,2.6],[-2.7,2.9],[-2.3,2.3],[-2.7,1.9],[-2,1.8],[-1.5,2.2],[-2.9,1.5]],.22);
    timber('Trave caduta della casa comune',-2.1,2,2.6,-18,.22,.17);
    plasterChip('casa comune fronte',2,-1,2.65,-3.48,1.25,.46,.52);
    plasterChip('casa comune lato',0,-1,3.9,2.65,1.5,.95,.85);
  }
  if(kind==='store'){
    replaceRoof(e=>e.name==='DP falda unica in paglia',e=>roofHole(e,.26,.78,.12,.52));
    for(const e of m.elements){
      if(e.name.startsWith('DP portone rinforzato anta -1 tavola')&&/ [12]$/.test(e.name))e.from[1]=q(.45);
      if(e.name==='DP fianco ovest imposta chiusa 0.2 2')remove.add(e.uuid);
    }
    scatter('Macerie nel deposito',[[-2.6,-.5],[-2.35,-.1],[-2.15,.4],[-1.6,.1],[-1.8,1],[-2.5,1.3],[-2.7,.8]],.12);
    timber('Asse caduta del deposito',-1.5,.7,2.2,-23,.12,.14);
    plasterChip('deposito fronte',2,-1,3.25,-2.55,1.25,.75,.55);
    plasterChip('deposito lato',0,-1,3.5,-1.85,1.3,.90,.70);
  }
  m.elements=m.elements.filter(e=>!remove.has(e.uuid));return finalize(m,name);
}
const specs=[
  {name:'MariErmiHouseRepairable',base:'MariErmiHouse',kind:'repairable',label:'Casa riparabile',condition:'riparabile'},
  {name:'MariErmiHouseWeathered',base:'MariErmiHouse',kind:'weathered',label:'Casa lesionata',condition:'lesionata'},
  {name:'MariErmiHouseCollapsedRoof',base:'MariErmiHouse',kind:'collapsed',label:'Casa con tetto ceduto',condition:'tetto ceduto'},
  {name:'MariErmiHouseRuin',base:'MariErmiHouse',kind:'ruin',label:'Rudere',condition:'rudere'},
  {name:'MariErmiMarketAbandoned',base:'MariErmiMarket',kind:'market',label:'Mercato abbandonato',plot:'ME'},
  {name:'MariErmiCivicHouseAbandoned',base:'MariErmiCivicHouse',kind:'civic',label:'Casa comune abbandonata',plot:'CC'},
  {name:'MariErmiFishingStoreAbandoned',base:'MariErmiFishingStore',kind:'store',label:'Deposito abbandonato',plot:'DP'},
];
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  fs.mkdirSync(evidence,{recursive:true});let client,app;
  try{
    try{await fetch('http://127.0.0.1:9333/json/list');throw Error('Blockbench port occupied.');}catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'AbandonedBlockbench')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&typeof newProject==='function'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot open isolated Blockbench.');
    const records=[];
    for(const spec of specs){
      const basePath=path.join(folder,'Sources',spec.base+'.bbmodel'),source=path.join(folder,'Sources',spec.name+'.bbmodel');
      const model=fs.existsSync(source)&&!process.argv.includes('--update-design')?JSON.parse(fs.readFileSync(source)):derive(JSON.parse(fs.readFileSync(basePath)),spec.name,spec.kind);
      await evaluate(client,`Project.saved=true;Codecs.project.load(${JSON.stringify(model)},{path:${JSON.stringify(source)},no_file:true});Project.name=${JSON.stringify(spec.name)};true;`);
      const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const o=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(spec.name+'.mtl')}});return {project:Codecs.project.compile({absolute_paths:false}),obj:o.obj,mtl:o.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()`;
      const out=await evaluate(client,compile);await evaluate(client,`Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});true;`);
      const round=await evaluate(client,compile),a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
      if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error(spec.name+' changed in native round-trip.');
      fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2));
      fs.writeFileSync(path.join(folder,'Exports',spec.name+'.obj'),out.obj);
      fs.writeFileSync(path.join(folder,'Exports',spec.name+'.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/MariErmiHousePalette.png'));
      records.push({...spec,baseSha256:hash(fs.readFileSync(basePath)),nativeRoundtrip:true,version:out.version,elements:out.elements});console.log(spec.name+': native round-trip passed.');
    }
    const plan=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Territorio_1a1/Mari_Ermi_12.json')));
    const bindings=plan.buildings.map(b=>({id:b.id,model:b.kind==='house'?specs.find(s=>s.condition===b.condition).name:specs.find(s=>s.plot===b.id).name}));
    const report={schema:'mari-ermi-abandoned-r1',status:'derived_variants_for_review_not_assembled',approvedIntactModels:true,sharedPalette:'MariErmiHousePalette.png',models:records,bindings};
    fs.writeFileSync(path.join(folder,'AbandonedBuildings.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeRoundtrip.json'),JSON.stringify(report,null,2)+'\n');
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(error=>{console.error(error);process.exitCode=1;});
