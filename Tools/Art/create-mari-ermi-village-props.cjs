const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),art=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi');
const evidence=process.argv[2];if(!evidence)throw Error('Pass a durable evidence directory.');
const palette=fs.readFileSync(path.join(art,'Textures/MariErmiHousePalette.png'));
const boxFaces=[[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
const sub=(a,b)=>a.map((v,i)=>v-b[i]);
const cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const norm=a=>a.map(v=>v/Math.hypot(...a));
function models(){
  let parts=[];const result=[];
  function prism(name,vertices,faces,material,glass=false){parts.push({name,vertices,faces,material,glass});}
  function box(name,a,b,material=7,glass=false){
    prism(name,[[a[0],a[1],a[2]],[b[0],a[1],a[2]],[b[0],b[1],a[2]],[a[0],b[1],a[2]],
      [a[0],a[1],b[2]],[b[0],a[1],b[2]],[b[0],b[1],b[2]],[a[0],b[1],b[2]]],boxFaces,material,glass);
  }
  function rod(name,a,b,r1,r2=r1,material=4,sides=8){
    const n=norm(sub(b,a)),u=norm(cross(n,Math.abs(n[1])<.9?[0,1,0]:[1,0,0])),v=cross(n,u);
    const vertices=[a,b].flatMap((p,j)=>Array.from({length:sides},(_,i)=>{
      const t=i*Math.PI*2/sides,r=j===0?r1:r2;return p.map((c,k)=>c+r*(Math.cos(t)*u[k]+Math.sin(t)*v[k]));
    }));
    const faces=[];for(let i=0;i<sides;i++)faces.push([i,(i+1)%sides,sides+(i+1)%sides,sides+i]);
    faces.push(Array.from({length:sides},(_,i)=>sides-1-i),Array.from({length:sides},(_,i)=>sides+i));
    prism(name,vertices,faces,material);
  }
  function ring(name,centre,radius,thickness,from=0,to=Math.PI*2,segments=16){
    for(let i=0;i<segments;i++){
      const a=from+(to-from)*i/segments,b=from+(to-from)*(i+1)/segments;
      rod(name+' '+i,[centre[0]+radius*Math.cos(a),centre[1]+radius*Math.sin(a),centre[2]],
        [centre[0]+radius*Math.cos(b),centre[1]+radius*Math.sin(b),centre[2]],thickness,thickness,6,6);
    }
  }
  function stake(name,x,height,radius,phase){
    const vertices=[];
    for(const y of [-.12,height-.19])for(let i=0;i<8;i++){
      const a=i*Math.PI/4+phase;vertices.push([x+Math.cos(a)*radius,y,Math.sin(a)*radius]);
    }
    vertices.push([x+.025,height,-.012]);
    const faces=[];for(let i=0;i<8;i++)faces.push([i,(i+1)%8,8+(i+1)%8,8+i]);
    faces.push(Array.from({length:8},(_,i)=>7-i));
    for(let i=0;i<8;i++)faces.push([8+i,8+(i+1)%8,16]);
    prism(name,vertices,faces,3);
  }
  for(let i=0;i<9;i++){
    const x=-1.28+i*.32,h=[1.93,2.01,1.87,1.98,2.04,1.90,1.99,1.92,2.02][i];
    stake('Palo di difesa '+i,x,h,.145,i*.045);
    for(const y of [.57,1.31])rod('Chiodo traversa '+i+' '+y,[x,y,-.132],[x,y,-.161],.017,.017,6);
  }
  stake('Montante sinistro',-1.6,2.12,.155,.1);stake('Montante destro',1.6,2.07,.155,-.08);
  for(const y of [.57,1.31]){
    box('Traversa continua '+y,[-1.68,y-.065,.10],[1.68,y+.065,.22],7);
    for(const x of [-1.6,1.6])box('Staffa montante '+x+' '+y,[x-.16,y-.035,-.16],[x+.16,y+.035,-.145],4);
  }
  result.push({name:'MariErmiPalisadeIntact',label:'Campata di palizzata integra',parts});parts=[];

  rod('Palo portante ottagonale',[0,-.12,0],[0,2.95,0],.115,.085,7);
  box('Piede di ferro',[-.125,-.10,-.125],[.125,.19,.125],4);
  for(const y of [2.28,2.73]){
    box('Collare posteriore '+y,[-.108,y-.04,-.11],[.108,y+.04,-.095],6);
    box('Collare anteriore '+y,[-.108,y-.04,.095],[.108,y+.04,.11],6);
    for(const x of [-.108,.095])box('Fianchi collare '+x+' '+y,[x,y-.04,-.10],[x+.013,y+.04,.10],6);
    rod('Ribattino collare '+y,[.04,y,-.11],[.04,y,-.125],.018,.018,4);
  }
  rod('Braccio in ferro',[.02,2.77,0],[.68,2.77,0],.028,.028,6);
  rod('Controvento in ferro',[.08,2.31,0],[.55,2.75,0],.021,.021,6);
  ring('Gancio terminale',[.63,2.715,0],.055,.011,-Math.PI/2,Math.PI*.85,10);
  ring('Anello sospensione',[.63,2.59,0],.06,.011);
  const cx=.63;
  box('Fondo della lanterna',[cx-.20,2.025,-.20],[cx+.20,2.065,.20],6);
  box('Cornice inferiore',[cx-.205,2.065,-.205],[cx+.205,2.085,.205],4);
  for(const x of [-.185,.185])for(const z of [-.185,.185])box('Montante gabbia '+x+' '+z,[cx+x-.014,2.075,z-.014],[cx+x+.014,2.45,z+.014],6);
  for(const z of [-.19,.175])box('Traversa superiore '+z,[cx-.20,2.43,z],[cx+.20,2.455,z+.015],4);
  for(const x of [-.20,.185])box('Traversa superiore laterale '+x,[cx+x,2.43,-.19],[cx+x+.015,2.455,.19],4);
  prism('Cappello antipioggia',[[cx-.24,2.455,-.24],[cx+.24,2.455,-.24],[cx+.24,2.455,.24],[cx-.24,2.455,.24],
    [cx-.052,2.56,-.052],[cx+.052,2.56,-.052],[cx+.052,2.56,.052],[cx-.052,2.56,.052]],
    [[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]],6);
  box('Sfiato superiore',[cx-.045,2.56,-.045],[cx+.045,2.59,.045],4);
  rod('Serbatoio olio',[cx,2.085,0],[cx,2.155,0],.105,.09,4,12);
  rod('Boccola stoppino',[cx,2.155,0],[cx,2.18,0],.032,.032,2);
  rod('Stoppino spento',[cx,2.18,0],[cx,2.202,0],.009,.008,6);
  rod('Cerniera sportello',[cx-.185,2.19,-.205],[cx-.185,2.35,-.205],.014,.014,4);
  box('Piastra chiusura sportello',[cx+.11,2.23,-.203],[cx+.185,2.31,-.181],4);
  rod('Chiusura sportello',[cx+.15,2.27,-.181],[cx+.15,2.27,-.223],.016,.016,2);
  // Glazing has real thickness and a dedicated material slot; the structural cage remains opaque.
  for(const z of [-.176,.168])box('Vetro frontale posteriore '+z,[cx-.168,2.09,z],[cx+.168,2.427,z+.008],8,true);
  for(const x of [-.176,.168])box('Vetro laterale '+x,[cx+x,2.09,-.168],[cx+x+.008,2.427,.168],8,true);
  result.push({name:'MariErmiOilLanternPostIntact',label:'Lampione a olio integro e spento',parts,lightSocket:[cx,2.24,0]});
  return result;
}
function damageModels(){
  const [fence,lamp]=models(),clone=v=>JSON.parse(JSON.stringify(v));
  function brokenStake(part,height){
    const p=clone(part);p.vertices=p.vertices.slice(0,16);
    for(let i=8;i<16;i++)p.vertices[i][1]=height+Math.sin(i*2.7)*.055;
    p.faces=[...Array.from({length:8},(_,i)=>[i,(i+1)%8,8+(i+1)%8,8+i]),
      Array.from({length:8},(_,i)=>7-i),Array.from({length:8},(_,i)=>8+i)];
    return p;
  }
  const broken=clone(fence);broken.name='MariErmiPalisadeBroken';broken.label='Palizzata - pali spezzati';
  broken.parts=broken.parts.flatMap(p=>{
    const stake=p.name.match(/^Palo di difesa (\d+)$/),nail=p.name.match(/^Chiodo traversa (\d+) (.+)$/);
    if(stake&&+stake[1]>=2&&+stake[1]<=5)return[brokenStake(p,[.72,1.04,.83,1.12][+stake[1]-2])];
    if(nail&&+nail[1]>=2&&+nail[1]<=5&&+nail[2]>1)return[];
    return[p];
  });
  const fallen={name:'MariErmiPalisadeFallen',label:'Palizzata - campata ceduta verso esterno',parts:[]};
  for(const p of fence.parts){
    if(/^(Palo di difesa|Montante)/.test(p.name))fallen.parts.push(brokenStake(p,.33+fallen.parts.length%3*.065));
    if(p.name.startsWith('Montante')||p.name.startsWith('Staffa'))continue;
    const top=clone(p);top.name='Campata caduta - '+p.name;
    if(p.name.startsWith('Palo di difesa'))for(let i=0;i<8;i++)top.vertices[i][1]=.42;
    top.vertices=top.vertices.map(([x,y,z])=>[x,z+.19,-(y-.42)-.25]);
    fallen.parts.push(top);
  }
  const missing=clone(lamp);missing.name='MariErmiOilLanternPostMissing';missing.label='Lampione - lanterna mancante';delete missing.lightSocket;
  const lanternStart=missing.parts.findIndex(p=>p.name.startsWith('Anello sospensione'));
  missing.parts=missing.parts.slice(0,lanternStart);
  for(const p of missing.parts.filter(p=>p.name.startsWith('Gancio terminale')))
    p.vertices=p.vertices.map(([x,y,z])=>[x+(y-2.67)*.45,y,z+(x-.63)*.4]);
  const snapped={name:'MariErmiOilLanternPostFallen',label:'Lampione - palo spezzato e lanterna a terra',parts:[]};
  for(const p of lamp.parts){
    if(p.name.startsWith('Piede')){snapped.parts.push(clone(p));continue;}
    if(p.name.startsWith('Palo portante')){
      const stub=clone(p);stub.name='Moncone del palo';
      for(let i=8;i<16;i++)stub.vertices[i][1]=.39+Math.sin(i*2.1)*.045;
      snapped.parts.push(stub);
    }
    if(p.glass&&!p.name.startsWith('Vetro laterale 0.168'))continue;
    const top=clone(p);top.name='Parte caduta - '+p.name;
    if(p.name.startsWith('Palo portante'))for(let i=0;i<8;i++)top.vertices[i][1]=.44;
    top.vertices=top.vertices.map(([x,y,z])=>[y-.14,z+.25,(x-.35)*.6]);
    snapped.parts.push(top);
  }
  return[broken,fallen,missing,snapped];
}
async function evaluate(c,expression){const r=await c.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  fs.mkdirSync(evidence,{recursive:true});let client,app;const records=[];
  try{
    try{await fetch('http://127.0.0.1:9333/json/list');throw Error('Blockbench port occupied.');}catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'NativeBlockbench')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot open isolated Blockbench.');
    const damage=process.argv.includes('--damage');
    for(const model of damage?damageModels():models()){
      const file=path.join(art,'Sources',model.name+'.bbmodel');
      if(fs.existsSync(file)&&!process.argv.includes('--update-design'))await evaluate(client,`Project.saved=true;Codecs.project.load(${fs.readFileSync(file,'utf8')},{path:${JSON.stringify(file)},no_file:true});true;`);
      else await evaluate(client,`(async()=>{
        if(typeof Project!=='undefined')Project.saved=true;newProject(Formats.free);Project.name=${JSON.stringify(model.name)};Project.texture_width=384;Project.texture_height=384;
        const textures=[];
        for(const name of ['MariErmiHousePalette.png','MariErmiGlassPalette.png']){
          const texture=new Texture({name,uv_width:384,uv_height:384}).fromDataURL(${JSON.stringify('data:image/png;base64,'+palette.toString('base64'))}).add(false);
          if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));textures.push(texture);
        }
        const structure=new Group({name:'Struttura - parti modificabili'}).init();
        const glazing=new Group({name:'Vetri - materiale separato, nessuna emissione'}).init();
        for(const part of ${JSON.stringify(model.parts)}){
          const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(v=>Number((v*16).toFixed(5)))]));
          const mesh=new Mesh({name:part.name,vertices,faces:{}}).addTo(part.glass?glazing:structure).init();
          const tx=(part.material%3)*128,ty=Math.floor(part.material/3)*128;
          for(const face of part.faces){
            const keys=face.map(i=>'v'+i),uv={};
            for(let i=0;i<keys.length;i++)uv[keys[i]]=keys.length<=4?[tx+8+(i===1||i===2?108:0),ty+8+(i>=2?108:0)]:[tx+64+50*Math.cos(i*Math.PI*2/keys.length),ty+64+50*Math.sin(i*Math.PI*2/keys.length)];
            mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv,texture:textures[part.glass?1:0].uuid}));
          }
          const centre=[0,1,2].map(k=>Object.values(vertices).reduce((s,p)=>s+p[k],0)/part.vertices.length);
          for(const f of Object.values(mesh.faces)){const p=f.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(k=>p.reduce((s,v)=>s+v[k],0)/p.length);if(f.getNormal(true).reduce((s,v,k)=>s+v*(mid[k]-centre[k]),0)<0)f.vertices.reverse();}
        }return true;
      })()`);
      const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const o=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(model.name+'.mtl')}});return{project:Codecs.project.compile({absolute_paths:false}),obj:o.obj,mtl:o.mtl,version:Blockbench.version};})()`;
      const output=await evaluate(client,compile);await evaluate(client,`Codecs.project.load(${output.project},{path:${JSON.stringify(file)},no_file:true});true;`);
      const round=await evaluate(client,compile),a=output.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
      if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error(model.name+' native round-trip changed.');
      fs.writeFileSync(file,JSON.stringify(JSON.parse(output.project),null,2)+'\n');
      fs.writeFileSync(path.join(art,'Exports',model.name+'.obj'),output.obj);
      fs.writeFileSync(path.join(art,'Exports',model.name+'.mtl'),output.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/MariErmiHousePalette.png'));
      const vertices=model.parts.flatMap(p=>p.vertices),min=[0,1,2].map(k=>Math.min(...vertices.map(p=>p[k]))),max=[0,1,2].map(k=>Math.max(...vertices.map(p=>p[k])));
      records.push({name:model.name,label:model.label,nativeRoundtrip:true,version:output.version,parts:model.parts.length,materialSlots:model.parts.some(p=>p.glass)?2:1,lightSocket:model.lightSocket??null,min,max,dimensions:max.map((v,i)=>v-min[i])});
      console.log(model.name+': native round-trip passed.');
    }
    const manifest=path.join(art,damage?'VillageBoundaryDamage.json':'VillageBoundaryProps.json');
    const previous=fs.existsSync(manifest)?JSON.parse(fs.readFileSync(manifest)):{};
    const preserve=!process.argv.includes('--update-design');
    const approved=preserve&&(damage?JSON.parse(fs.readFileSync(path.join(art,'VillageBoundaryProps.json'))).approved===true:previous.approved===true);
    const report={schema:damage?'mari-ermi-village-boundary-damage-r18':'mari-ermi-village-boundary-props-r1',approved,
      placedInVillage:preserve&&previous.placedInVillage===true,brokenVariantsCreated:damage||preserve&&previous.brokenVariantsCreated===true,
      paletteSha256:crypto.createHash('sha256').update(palette).digest('hex'),models:records};
    fs.writeFileSync(manifest,JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeModels.json'),JSON.stringify(report,null,2)+'\n');
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(error=>{console.error(error);process.exitCode=1;});
