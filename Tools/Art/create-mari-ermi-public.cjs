const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const {spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi');
const evidence=process.argv[2];if(!evidence)throw Error('Pass a durable evidence directory.');
const palette=fs.readFileSync(path.join(folder,'Textures/MariErmiHousePalette.png'));
const planPath=path.join(root,'Docs/Design/Territorio_1a1/Mari_Ermi_12.json');
const plan=JSON.parse(fs.readFileSync(planPath));
const faces=[[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
let parts=[];
const box=(name,from,to,material,wallUV)=>parts.push({name,from,to,material,wallUV});
const prism=(name,vertices,polygons,material)=>parts.push({name,vertices,faces:polygons,material});
function window(u,w=1.05,bottom=1.4,top=2.35){return {u,w,bottom,top};}
function wall(name,axis,sign,surface,lo,hi,height,holes){
  const u=[...new Set([lo,hi,...holes.flatMap(h=>[h.u-h.w/2,h.u+h.w/2])])].sort((a,b)=>a-b);
  const ys=[...new Set([.04,.9,height,...holes.flatMap(h=>[h.bottom,h.top])])].sort((a,b)=>a-b);
  const piece=(label,a,b,c,d,out0,out1,mat,uv)=>{
    const p=axis===0?[sign*(surface+out0),b,a]:[a,b,sign*(surface+out0)];
    const q=axis===0?[sign*(surface+out1),d,c]:[c,d,sign*(surface+out1)];
    box(name+' '+label,p.map((v,i)=>Math.min(v,q[i])),p.map((v,i)=>Math.max(v,q[i])),mat,uv);
  };
  for(let i=0;i<u.length-1;i++)for(let j=0;j<ys.length-1;j++){
    const mid=(u[i]+u[i+1])/2,y=(ys[j]+ys[j+1])/2;
    if(holes.some(h=>Math.abs(mid-h.u)<h.w/2&&y>h.bottom&&y<h.top))continue;
    piece('muratura '+i+' '+j,u[i],ys[j],u[i+1],ys[j+1],-.30,0,y<.9?0:1,{axis:axis===0?2:0,origin:lo,scale:112/(hi-lo)});
  }
  for(const h of holes.filter(h=>!h.door)){
    const a=h.u-h.w/2,b=h.u+h.w/2;
    piece('fondo finestra opaco '+h.u,a,h.bottom,b,h.top,-.20,-.16,6);
    piece('stipite sinistro '+h.u,a-.055,h.bottom-.04,a+.025,h.top+.055,-.06,.085,7);
    piece('stipite destro '+h.u,b-.025,h.bottom-.04,b+.055,h.top+.055,-.06,.085,7);
    piece('architrave finestra '+h.u,a-.055,h.top-.025,b+.055,h.top+.055,-.06,.085,7);
    piece('davanzale '+h.u,a-.09,h.bottom-.09,b+.09,h.bottom-.015,-.06,.15,8);
    for(let i=0;i<6;i++){const w=(h.w-.09)/6;piece('imposta chiusa '+h.u+' '+i,a+.04+i*w+.004,h.bottom+.04,a+.04+(i+1)*w-.004,h.top-.04,-.10,-.035,5);}
    for(const y of [h.bottom+.14,h.top-.20])piece('traverso imposta '+h.u+' '+y,a+.045,y,b-.045,y+.05,-.035,.005,7);
  }
}
function ring(name,x,y,z){
  box(name+' piastra',[x-.07,y-.075,z+.025],[x+.07,y+.125,z+.05],4);
  for(let i=0;i<12;i++){
    const a=i*Math.PI/6,b=(i+1)*Math.PI/6,r=.065,t=.009;
    const p=(angle,radius,depth)=>[x+Math.cos(angle)*radius,y+Math.sin(angle)*radius,depth];
    prism(name+' anello '+i,[p(a,r-t,z),p(b,r-t,z),p(b,r+t,z),p(a,r+t,z),p(a,r-t,z+.02),p(b,r-t,z+.02),p(b,r+t,z+.02),p(a,r+t,z+.02)],faces,4);
  }
}
function doubleDoor(name,z,width,bottom,top,reinforced){
  box(name+' fondo opaco',[-width/2,bottom,z+.10],[width/2,top,z+.14],6);
  for(const side of [-1,1]){
    const lo=side<0?-width/2+.04:.018,hi=side<0?-.018:width/2-.04;
    for(let i=0;i<6;i++)box(name+' anta '+side+' tavola '+i,[lo+(hi-lo)*i/6+.003,bottom+.025,z-.085],[lo+(hi-lo)*(i+1)/6-.003,top-.025,z-.035],3);
    for(const y of [bottom+.35,top-.35])box(name+' traverso '+side+' '+y,[lo,y,z-.13],[hi,y+.10,z-.085],7);
    if(reinforced){
      const x0=lo+.08,x1=hi-.08,y0=bottom+.48,y1=top-.38;
      prism(name+' saetta '+side,[[x0,y0,z-.13],[x1,y1,z-.13],[x1,y1+.12,z-.13],[x0,y0+.12,z-.13],[x0,y0,z-.16],[x1,y1,z-.16],[x1,y1+.12,z-.16],[x0,y0+.12,z-.16]],faces,7);
    }
    const hx=side*(width/2-.075);
    for(const y of [bottom+.38,top-.4])box(name+' cardine '+side+' '+y,[hx-.06,y,z-.12],[hx+.06,y+.12,z-.085],4);
    ring(name+' maniglia '+side,side*.18,bottom+1.05,z-.18);
  }
  for(const x of [-width/2-.08,width/2])box(name+' stipite '+x,[x,bottom-.02,z-.14],[x+.08,top+.08,z+.03],7);
  box(name+' architrave',[-width/2-.08,top,z-.14],[width/2+.08,top+.10,z+.03],7);
}
function gabledRoof(name,halfWidth,z0,z1,eave,ridge,bodyHalf,wallTop,front,back){
  const yAtWall=eave+(ridge-eave)*(1-bodyHalf/halfWidth);
  for(const [id,z]of [['frontale',front],['posteriore',back-.30]]){
    box(name+' raccordo timpano '+id,[-bodyHalf,wallTop,z],[bodyHalf,yAtWall,z+.30],1);
    prism(name+' timpano intonacato '+id,[[-bodyHalf,yAtWall,z],[bodyHalf,yAtWall,z],[0,ridge,z],[-bodyHalf,yAtWall,z+.30],[bodyHalf,yAtWall,z+.30],[0,ridge,z+.30]],[[0,2,1],[3,4,5],[0,1,4,3],[1,2,5,4],[2,0,3,5]],1);
  }
  for(const side of [-1,1]){
    const x0=side<0?-halfWidth:0,x1=side<0?0:halfWidth,y0=side<0?eave:ridge,y1=side<0?ridge:eave;
    const v=[[x0,y0,z0],[x1,y1,z0],[x1,y1+.14,z0],[x0,y0+.14,z0]];
    prism(name+' copertura in paglia '+side,[...v,...v.map(p=>[p[0],p[1],z1])],faces,2);
    for(const z of [z0+.10,(z0+z1)/2,z1-.10]){
      const a=[[x0,y0-.14,z-.06],[x1,y1-.14,z-.06],[x1,y1-.025,z-.06],[x0,y0-.025,z-.06]];
      prism(name+' trave '+side+' '+z,[...a,...a.map(p=>[p[0],p[1],z+.06])],faces,7);
    }
  }
}
function civic(){
  parts=[];
  box('CC fondazione e portico',[-4,-.18,-4.15],[4,.18,3.95],0);
  box('CC gradino ingresso',[-1.45,.02,-4.45],[1.45,.095,-4.14],8);
  box('CC pavimento interno',[-3.6,.18,-2.35],[3.6,.22,3.55],7);
  wall('CC facciata',2,-1,2.65,-3.9,3.9,3,[{u:0,w:1.95,bottom:.18,top:2.55,door:true},window(-2.6,1.12),window(2.6,1.12)]);
  wall('CC retro',2,1,3.85,-3.9,3.9,3,[window(-1.8),window(1.8)]);
  wall('CC fianco ovest',0,-1,3.9,-2.35,3.55,3,[window(.6)]);
  wall('CC fianco est',0,1,3.9,-2.35,3.55,3,[window(.6)]);
  doubleDoor('CC portale',-2.65,1.95,.18,2.55,false);
  gabledRoof('CC tetto',4.35,-3.05,4.30,3.02,5.10,3.9,3,-2.65,3.85);
  const z0=-4.40,z1=-2.65,y0=2.65,y1=3.10;
  const v=[[-3.75,y0,z0],[-3.75,y1,z1],[-3.75,y1+.12,z1],[-3.75,y0+.12,z0]];
  prism('CC portico copertura',[...v,...v.map(p=>[3.75,p[1],p[2]])],faces,2);
  box('CC portico trave frontale',[-3.35,2.62,-4.00],[3.35,2.78,-3.80],7);
  for(const x of [-3.2,3.2]){
    box('CC portico plinto '+x,[x-.20,.18,-4.10],[x+.20,.38,-3.70],0);
    box('CC portico palo '+x,[x-.105,.38,-4.005],[x+.105,2.62,-3.795],7);
  }
  return parts;
}
function market(){
  parts=[];
  box('ME basamento aperto',[-6.4,-.12,-2.65],[6.4,.04,2.65],0);
  for(const x of [-5.8,-1.95,1.95,5.8])for(const z of [-2.15,2.15]){
    box('ME plinto '+x+' '+z,[x-.22,.04,z-.22],[x+.22,.24,z+.22],0);
    box('ME palo '+x+' '+z,[x-.115,.24,z-.115],[x+.115,2.45,z+.115],7);
  }
  for(const z of [-2.15,2.15])box('ME trave longitudinale '+z,[-6.15,2.45,z-.10],[6.15,2.595,z+.10],7);
  for(const side of [-1,1]){
    const z0=side<0?-2.72:0,z1=side<0?0:2.72,y0=side<0?2.40:3.35,y1=side<0?3.35:2.40;
    const v=[[-6.48,y0,z0],[-6.48,y1,z1],[-6.48,y1+.14,z1],[-6.48,y0+.14,z0]];
    prism('ME copertura aperta '+side,[...v,...v.map(p=>[6.48,p[1],p[2]])],faces,2);
    for(const x of [-6.05,-1.95,1.95,6.05]){
      const a=[[x-.07,y0-.14,z0],[x-.07,y1-.14,z1],[x-.07,y1-.02,z1],[x-.07,y0-.02,z0]];
      prism('ME capriata '+side+' '+x,[...a,...a.map(p=>[x+.07,p[1],p[2]])],faces,7);
    }
  }
  for(const x of [-4,0,4]){
    box('ME banco piano '+x,[x-1.35,.98,-1.3],[x+1.35,1.06,-.45],3);
    for(const dx of [-1.15,1.15])for(const z of [-1.18,-.57])box('ME banco gamba '+x+' '+dx+' '+z,[x+dx-.065,.04,z-.065],[x+dx+.065,.98,z+.065],7);
    box('ME banco ripiano '+x,[x-1.20,.35,-1.22],[x+1.20,.42,-.53],7);
    box('ME banco fascia '+x,[x-1.20,.77,-1.30],[x+1.20,.94,-1.23],7);
  }
  return parts;
}
function store(){
  parts=[];
  box('DP fondazione',[-3.60,-.18,-3.4],[3.6,.04,3.4],0);
  box('DP pavimento',[-3.20,.04,-2.95],[3.2,.12,2.95],7);
  wall('DP facciata',2,-1,3.25,-3.5,3.5,2.7,[{u:0,w:2.70,bottom:.12,top:2.55,door:true}]);
  wall('DP retro',2,1,3.25,-3.5,3.5,2.7,[]);
  wall('DP fianco ovest',0,-1,3.5,-2.95,2.95,2.7,[window(.2,.88,1.75,2.42)]);
  wall('DP fianco est',0,1,3.5,-2.95,2.95,2.7,[window(.2,.88,1.75,2.42)]);
  doubleDoor('DP portone rinforzato',-3.25,2.7,.12,2.55,true);
  box('DP soglia',[-1.48,.04,-3.55],[1.48,.12,-3.20],8);
  const roofY=z=>3.35+z*.9/7.8;
  for(const [id,z]of [['frontale',-3.25],['posteriore',2.95]]){
    const a=[[-3.5,2.7,z],[-3.5,2.7,z+.30],[-3.5,roofY(z+.30),z+.30],[-3.5,roofY(z),z]];
    prism('DP sopraluce legno '+id,[...a,...a.map(p=>[3.5,p[1],p[2]])],faces,7);
  }
  for(const sign of [-1,1]){
    const x0=sign<0?-3.5:3.20,x1=x0+.30;
    const v=[[x0,2.7,-2.95],[x0,2.7,2.95],[x0,roofY(2.95),2.95],[x0,roofY(-2.95),-2.95]];
    prism('DP tamponamento legno '+sign,[...v,...v.map(p=>[x1,p[1],p[2]])],faces,7);
  }
  const v=[[-3.9,2.9,-3.9],[-3.9,3.8,3.9],[-3.9,3.94,3.9],[-3.9,3.04,-3.9]];
  prism('DP falda unica in paglia',[...v,...v.map(p=>[3.9,p[1],p[2]])],faces,2);
  for(const x of [-3.75,0,3.75]){
    const a=[[x-.07,2.76,-3.9],[x-.07,3.66,3.9],[x-.07,3.79,3.9],[x-.07,2.89,-3.9]];
    prism('DP trave copertura '+x,[...a,...a.map(p=>[x+.07,p[1],p[2]])],faces,7);
  }
  return parts;
}
const models=[
  {id:'ME',name:'MariErmiMarket',label:'Mercato',parts:market(),open:true,windows:0},
  {id:'CC',name:'MariErmiCivicHouse',label:'Casa comune',parts:civic(),open:false,windows:6},
  {id:'DP',name:'MariErmiFishingStore',label:'Deposito della pesca',parts:store(),open:false,windows:2},
];
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  fs.mkdirSync(evidence,{recursive:true});let client,app;
  try{
    try{await fetch('http://127.0.0.1:9333/json/list');throw Error('Blockbench port occupied.');}catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'PublicBlockbench')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&typeof newProject==='function'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    const records=[];
    for(const model of models){
      const source=path.join(folder,'Sources',model.name+'.bbmodel');
      if(fs.existsSync(source)&&!process.argv.includes('--update-design'))await evaluate(client,`Project.saved=true;Codecs.project.load(${fs.readFileSync(source,'utf8')},{path:${JSON.stringify(source)},no_file:true});true;`);
      else await evaluate(client,`(async()=>{
        if(typeof Project!=='undefined')Project.saved=true;newProject(Formats.free);Project.name=${JSON.stringify(model.name)};Project.texture_width=384;Project.texture_height=384;
        const texture=new Texture({name:'MariErmiHousePalette.png',uv_width:384,uv_height:384}).fromDataURL(${JSON.stringify('data:image/png;base64,'+palette.toString('base64'))}).add(false);
        if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
        const groups={},q=v=>Number((v*16).toFixed(4));
        for(const part of ${JSON.stringify(model.parts)}){
          const category=/banco/.test(part.name)?'Banchi':/copertura|tetto|falda|timpano|capriata/.test(part.name)?'Copertura':/imposta|finestra|davanzale|stipite|architrave/.test(part.name)?'Infissi':/portale|portone|maniglia|soglia/.test(part.name)?'Ingresso e ferramenta':/portico|palo|plinto|trave/.test(part.name)?'Struttura di legno':'Corpo';
          const group=groups[category]??=(new Group({name:category}).init()),tx=(part.material%3)*128,ty=Math.floor(part.material/3)*128;
          if(part.vertices){
            const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(q)]));
            const mesh=new Mesh({name:part.name,vertices,faces:{}}).addTo(group).init();
            for(const face of part.faces){const keys=face.map(i=>'v'+i);mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv:Object.fromEntries(keys.map((k,i)=>[k,[tx+4+(i===1||i===2?118:0),ty+4+(i>=2?118:0)]])),texture:texture.uuid}));}
            const centre=[0,1,2].map(i=>Object.values(vertices).reduce((s,p)=>s+p[i],0)/part.vertices.length);
            for(const f of Object.values(mesh.faces)){const pp=f.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(i=>pp.reduce((s,p)=>s+p[i],0)/pp.length);if(f.getNormal(true).reduce((s,v,i)=>s+v*(mid[i]-centre[i]),0)<0)f.vertices.reverse();}
          }else{
            const cube=new Cube({name:part.name,from:part.from.map(q),to:part.to.map(q),autouv:0,box_uv:false}).addTo(group).init();
            for(const [side,f]of Object.entries(cube.faces)){
              f.texture=texture.uuid;
              if(part.material===0&&part.wallUV&&side!=='up'&&side!=='down'){const a=part.wallUV.axis,u=part.wallUV;f.uv=[tx+4+(part.from[a]-u.origin)*u.scale,ty+4+(.9-part.to[1])*128,tx+4+(part.to[a]-u.origin)*u.scale,ty+4+(.9-part.from[1])*128];}
              else f.uv=[tx+5,ty+5,tx+119,ty+119];
            }
          }
        }return true;
      })()`);
      const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const o=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(model.name+'.mtl')}});return {project:Codecs.project.compile({absolute_paths:false}),obj:o.obj,mtl:o.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()`;
      const out=await evaluate(client,compile);
      await evaluate(client,`Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});true;`);
      const round=await evaluate(client,compile),a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
      if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error(model.name+' changed in native round-trip.');
      fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2));
      fs.writeFileSync(path.join(folder,'Exports',model.name+'.obj'),out.obj);
      fs.writeFileSync(path.join(folder,'Exports',model.name+'.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/MariErmiHousePalette.png'));
      const plot=plan.buildings.find(b=>b.id===model.id);
      records.push({id:model.id,name:model.name,label:model.label,footprint:[plot.w,plot.d],nativeRoundtrip:true,version:out.version,elements:out.elements,intentionallyOpen:model.open,opaqueWindows:model.windows});
      console.log(model.name+': native Blockbench round-trip passed.');
    }
    const report={schema:'mari-ermi-public-buildings-r1',status:'intact_prototypes_for_review_not_in_world',approvedLayout:true,approvedHouse:true,planSha256:crypto.createHash('sha256').update(fs.readFileSync(planPath)).digest('hex'),paletteSha256:crypto.createHash('sha256').update(palette).digest('hex'),models:records};
    fs.writeFileSync(path.join(folder,'PublicBuildings.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeRoundtrip.json'),JSON.stringify(report,null,2)+'\n');
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(error=>{console.error(error);process.exitCode=1;});
