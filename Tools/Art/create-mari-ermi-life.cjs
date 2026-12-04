const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),art=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi');
const evidence=process.argv[2];if(!evidence)throw Error('Pass a durable evidence directory.');
const palette=fs.readFileSync(path.join(art,'Textures/MariErmiHousePalette.png'));
const faces=[[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
const sub=(a,b)=>a.map((v,i)=>v-b[i]),cross=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]],dot=(a,b)=>a.reduce((s,v,i)=>s+v*b[i],0);
function kit(){
  const models=[];let parts=[];
  const box=(name,from,to,material=7)=>parts.push({name,from,to,material});
  const prism=(name,vertices,polygons=faces,material=7)=>parts.push({name,vertices,faces:polygons,material});
  function beam(name,a,b,r,material=7){
    const d=sub(b,a),length=Math.hypot(...d),n=d.map(v=>v/length);
    let u=cross(n,Math.abs(n[1])<.9?[0,1,0]:[1,0,0]);const l=Math.hypot(...u);u=u.map(v=>v/l*r);
    const v=cross(n,u);prism(name,[...[-1,1].flatMap(x=>[-1,1].map(y=>a.map((a,i)=>a+u[i]*x+v[i]*y))),...[-1,1].flatMap(x=>[-1,1].map(y=>b.map((a,i)=>a+u[i]*x+v[i]*y)))],[[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]],material);
  }
  function tube(name,cx,cy,cz,r,thickness,material=3){
    for(let i=0;i<16;i++){
      const a=i*Math.PI/8,b=(i+1)*Math.PI/8;
      const p=(t,r,y)=>[cx+Math.cos(t)*r,y,cz+Math.sin(t)*r];
      prism(name+' '+i,[p(a,r-thickness/2,cy),p(b,r-thickness/2,cy),p(b,r+thickness/2,cy),p(a,r+thickness/2,cy),p(a,r-thickness/2,cy+thickness),p(b,r-thickness/2,cy+thickness),p(b,r+thickness/2,cy+thickness),p(a,r+thickness/2,cy+thickness)],faces,material);
    }
  }
  function save(name,label,collision=true){models.push({name:'MariErmi'+name,label,collision,parts});parts=[];}
  for(const broken of [false,true]){
    for(let row=0;row<3;row++)for(let i=0;i<4;i++){
      const x=-1+i*.5+(row===1?.12:0),top=broken?[.42,.59,.34,.19][i]:[.57,.60,.56,.58][i];
      const bottom=row*.18-.12;if(bottom>=top)continue;
      box('Pietra '+row+' '+i,[x,bottom,-.19],[Math.min(1,x+.48),Math.min(top,bottom+.174),.19],8);
    }
    if(broken){box('Pietra caduta 1',[.62,-.11,.23],[.95,.035,.48],8);box('Pietra caduta 2',[-.37,-.12,-.38],[-.08,.02,-.21],8);}
    save('CourtWall'+(broken?'Broken':''),broken?'Muretto ceduto':'Muretto di corte');
  }
  for(const broken of [false,true]){
    for(const x of [-1.1,1.1])box('Palo '+x,[x-.065,-.20,-.07],[x+.065,broken&&x>0?.32:1.03,.07]);
    if(!broken)for(const y of [.33,.72])beam('Traverso '+y,[-1.1,y,.035],[1.1,y-.055,.035],.045);
    else {beam('Traverso spezzato',[-1.1,.72,.035],[-.22,.64,.035],.045);beam('Asse caduta',[-.68,.025,.26],[.98,.055,.45],.045);}
    save('Fence'+(broken?'Broken':''),broken?'Recinto spezzato':'Recinto consumato');
  }
  for(const x of [-1.35,1.35]){
    box('Palo rete '+x,[x-.065,-.22,-.07],[x+.065,2.08,.07]);
    beam('Saetta '+x,[x,.48,0],[x,.02,.53],.055);
  }
  box('Traverso rete',[-1.49,1.91,-.08],[1.49,2.06,.08]);
  for(let i=0;i<15;i++){
    const x=-1.22+i*.174,lowest=i>8&&i<12?.9:.38+(i%3)*.05;
    beam('Ordito rete '+i,[x,1.94,0],[x+.035,lowest,.10],.009,2);
  }
  for(let j=0;j<9;j++){
    const y=.48+j*.16;
    if(j<3){beam('Trama integra '+j,[-1.2,y,.08],[.18,y,.08],.009,2);beam('Trama lacerata '+j,[.83,y,.08],[1.22,y,.08],.009,2);}
    else beam('Trama '+j,[-1.2,y,.08],[1.22,y,.08],.009,2);
  }
  tube('Corda alla base',.64,.015,.35,.20,.035,2);
  save('NetRack','Telaio delle reti abbandonato');

  for(const x of [-.90,.90])for(const z of [-.29,.29])box('Gamba '+x+' '+z,[x-.065,-.14,z-.065],[x+.065,.87,z+.065]);
  for(const z of [-.29,.29])box('Longherone '+z,[-1.01,.67,z-.05],[1.01,.82,z+.05]);
  for(let i=0;i<5;i++)box('Tavola banco '+i,[-1.1,.87,-.425+i*.17],[i===4?.67:1.1,.95,-.267+i*.17],3);
  beam('Saetta banco',[-.89,.10,.31],[.89,.68,.31],.045);
  tube('Gassa dimenticata',-.45,.95,.08,.18,.035,2);
  box('Galleggiante legno',[.3,.95,-.05],[.66,1.06,.08],3);
  save('WorkBench','Banco di lavoro consumato');

  for(const x of [-.45,.45])for(const z of [-.29,.29])box('Montante cassetta '+x+' '+z,[x-.04,-.07,z-.04],[x+.04,.59,z+.04]);
  for(let i=0;i<5;i++)box('Fondo cassetta '+i,[-.48,-.06,-.33+i*.135],[.48,.01,-.207+i*.135],3);
  for(const z of [-.31,.31])for(let row=0;row<3;row++){
    if(z<0&&row===2)box('Listello rotto',[-.46,.41,z-.024],[-.10,.53,z+.024],3);
    else box('Listello cassetta '+z+' '+row,[-.46,.03+row*.19,z-.024],[.46,.15+row*.19,z+.024],3);
  }
  for(const x of [-.45,.45])for(let row=0;row<3;row++)box('Testata '+x+' '+row,[x-.024,.03+row*.19,-.29],[x+.024,.15+row*.19,.29],3);
  save('FishingCrate','Cassetta vuota e rovinata');

  for(const x of [-.45,.45]){
    beam('Supporto attrezzi '+x,[x,-.10,-.22],[x,1.30,.10],.045);
    beam('Gamba sostegno '+x,[x,1.1,.05],[x,-.10,.35],.045);
  }
  beam('Appoggio attrezzi',[-.56,1.1,.05],[.56,1.1,.05],.045);
  for(const x of [-.24,.23]){
    beam('Manico attrezzo '+x,[x,-.06,-.33],[x,1.32,.12],.026,3);
    if(x<0)box('Lama zappa arrugginita',[x-.19,-.04,-.43],[x+.19,.035,-.25],4);
    else prism('Lama vanga',[[x-.11,-.06,-.39],[x+.11,-.06,-.39],[x+.13,.27,-.39],[x-.13,.27,-.39],[x-.11,-.06,-.36],[x+.11,-.06,-.36],[x+.13,.27,-.36],[x-.13,.27,-.36]],faces,4);
  }
  save('ToolRest','Rastrelliera degli attrezzi');

  for(let i=0;i<12;i++){
    const a=i*Math.PI/6+.009,b=(i+1)*Math.PI/6-.009,r=.37;
    const p=(angle,r,y)=>[Math.cos(angle)*r,y,Math.sin(angle)*r];
    const h=i===2?.61:.91;
    prism('Doga botte '+i,[p(a,r-.055,-.08),p(b,r-.055,-.08),p(b,r,-.08),p(a,r,-.08),p(a,r-.055,h),p(b,r-.055,h),p(b,r,h),p(a,r,h)],faces,3);
  }
  for(const y of [.19,.60])tube('Cerchio ferro '+y,0,y,0,.379,.025,4);
  for(let i=0;i<5;i++)box('Coperchio incompleto '+i,[-.27,.87,-.26+i*.103],[i===3?.05:.27,.92,-.168+i*.103],3);
  box('Fondo botte',[-.27,-.08,-.27],[.27,-.035,.27],3);
  save('WeatheredBarrel','Botte dismessa');

  for(let i=0;i<4;i++)tube('Giro corda '+i,0,.012+i*.025,0,.16+i*.045,.026,2);
  beam('Estremita corda',[.28,.018,0],[.46,.019,-.18],.013,2);
  save('RopeCoil','Cordame abbandonato',false);
  return models;
}
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  fs.mkdirSync(evidence,{recursive:true});let client,app;
  try{
    try{await fetch('http://127.0.0.1:9333/json/list');throw Error('Blockbench port occupied.');}catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'Blockbench')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&typeof newProject==='function'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    const records=[];
    for(const model of kit()){
      const source=path.join(art,'Sources',model.name+'.bbmodel');
      if(fs.existsSync(source)&&!process.argv.includes('--update-design'))await evaluate(client,`Project.saved=true;Codecs.project.load(${fs.readFileSync(source,'utf8')},{path:${JSON.stringify(source)},no_file:true});true;`);
      else await evaluate(client,`(async()=>{
        if(typeof Project!=='undefined')Project.saved=true;newProject(Formats.free);Project.name=${JSON.stringify(model.name)};Project.texture_width=384;Project.texture_height=384;
        const texture=new Texture({name:'MariErmiHousePalette.png',uv_width:384,uv_height:384}).fromDataURL(${JSON.stringify('data:image/png;base64,'+palette.toString('base64'))}).add(false);
        if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
        const group=new Group({name:${JSON.stringify(model.label)}}).init(),q=v=>Number((v*16).toFixed(4));
        for(const part of ${JSON.stringify(model.parts)}){
          const tx=(part.material%3)*128,ty=Math.floor(part.material/3)*128;
          if(part.vertices){
            const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(q)]));
            const mesh=new Mesh({name:part.name,vertices,faces:{}}).addTo(group).init();
            for(const face of part.faces){const keys=face.map(i=>'v'+i);mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv:Object.fromEntries(keys.map((k,i)=>[k,[tx+8+(i===1||i===2?108:0),ty+8+(i>=2?108:0)]])),texture:texture.uuid}));}
            const centre=[0,1,2].map(i=>Object.values(vertices).reduce((s,p)=>s+p[i],0)/part.vertices.length);
            for(const f of Object.values(mesh.faces)){const pp=f.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(i=>pp.reduce((s,p)=>s+p[i],0)/pp.length);if(f.getNormal(true).reduce((s,v,i)=>s+v*(mid[i]-centre[i]),0)<0)f.vertices.reverse();}
          }else{
            const cube=new Cube({name:part.name,from:part.from.map(q),to:part.to.map(q),autouv:0,box_uv:false}).addTo(group).init();
            for(const f of Object.values(cube.faces)){f.texture=texture.uuid;f.uv=[tx+6,ty+6,tx+120,ty+120];}
          }
        }return true;
      })()`);
      const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const o=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(model.name+'.mtl')}});return {project:Codecs.project.compile({absolute_paths:false}),obj:o.obj,mtl:o.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()`;
      const output=await evaluate(client,compile);
      await evaluate(client,`Codecs.project.load(${output.project},{path:${JSON.stringify(source)},no_file:true});true;`);
      const round=await evaluate(client,compile),a=output.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
      if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error(model.name+' native round-trip changed.');
      fs.writeFileSync(source,JSON.stringify(JSON.parse(output.project),null,2)+'\n');
      fs.writeFileSync(path.join(art,'Exports',model.name+'.obj'),output.obj);
      fs.writeFileSync(path.join(art,'Exports',model.name+'.mtl'),output.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/MariErmiHousePalette.png'));
      const vertices=model.parts.flatMap(p=>p.vertices??[p.from,p.to]);
      records.push({name:model.name,label:model.label,collision:model.collision,parts:output.elements,nativeRoundtrip:true,version:output.version,
        min:[0,1,2].map(i=>Math.min(...vertices.map(p=>p[i]))),max:[0,1,2].map(i=>Math.max(...vertices.map(p=>p[i])))});
      console.log(model.name+': native round-trip passed.');
    }
    const report={schema:'mari-ermi-life-kit-r16',paletteSha256:crypto.createHash('sha256').update(palette).digest('hex'),models:records};
    fs.writeFileSync(path.join(art,'VillageLifeKit.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeRoundtrip.json'),JSON.stringify(report,null,2)+'\n');
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(error=>{console.error(error);process.exitCode=1;});
