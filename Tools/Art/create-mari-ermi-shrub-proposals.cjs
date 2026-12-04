const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{spawn,execFileSync}=require('node:child_process');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),art=path.join(root,'Assets/Art/Environment/Chapter01/MariErmi');
const evidence=process.argv[2];if(!evidence)throw Error('Pass a durable evidence directory.');
const palette=fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Crossroads/Textures/CoastalScrubPalette.png'));
const proposals=[{name:'MariErmiCompactShrub',label:'Macchia compatta',radius:.95,height:.88},{name:'MariErmiSpreadingShrub',label:'Macchia bassa espansa',radius:1.2,height:.64}];
function geometry(spec){
  const parts=[],spread=spec.height<.8;
  function lobe(cx,cy,cz,rx,ry,rz,index){
    const n=10,rings=5,vertices=[[cx,cy-ry,cz]],faces=[];
    for(let row=0;row<rings;row++){
      const latitude=-Math.PI/2+(row+1)*Math.PI/(rings+1);
      for(let i=0;i<n;i++){
        const a=i*Math.PI*2/n+index*.47,ripple=1+.08*Math.sin(i*2.7+row*1.7+index);
        vertices.push([cx+Math.cos(a)*Math.cos(latitude)*rx*ripple,cy+Math.sin(latitude)*ry,
          cz+Math.sin(a)*Math.cos(latitude)*rz*ripple]);
      }
    }
    vertices.push([cx,cy+ry,cz]);
    for(let i=0;i<n;i++){
      faces.push([0,1+(i+1)%n,1+i]);
      for(let row=0;row<rings-1;row++)faces.push([1+row*n+i,1+row*n+(i+1)%n,1+(row+1)*n+(i+1)%n,1+(row+1)*n+i]);
      faces.push([vertices.length-1,1+(rings-1)*n+i,1+(rings-1)*n+(i+1)%n]);
    }
    parts.push({name:'Chioma continua '+index,vertices,faces});
    for(let i=0;i<7;i++){
      const a=i*2.39996+index*.47,r=.55,from=[cx+Math.cos(a)*rx*r,cy+ry*.75,cz+Math.sin(a)*rz*r];
      const to=[from[0]+Math.cos(a)*.14,from[1]+.045,from[2]+Math.sin(a)*.14];
      const mid=from.map((v,k)=>(v+to[k])/2),side=[-Math.sin(a)*.04,0,Math.cos(a)*.04];
      parts.push({name:'Foglia '+index+' '+i,vertices:[from,to,mid.map((v,k)=>v+side[k]),mid.map((v,k)=>v-side[k]),[mid[0],mid[1]+.018,mid[2]],[mid[0],mid[1]-.018,mid[2]]],
        faces:[[0,2,4],[2,1,4],[1,3,4],[3,0,4],[2,0,5],[1,2,5],[3,1,5],[0,3,5]]});
    }
  }
  const outer=spread?12:9;
  for(let i=0;i<outer;i++){
    const a=i*Math.PI*2/outer,r=(spread?.65:.57)*spec.radius;
    lobe(Math.cos(a)*r,spec.height*.33,Math.sin(a)*r*.85,spec.radius*.37,spec.height*(.27+.025*Math.sin(i*2)),spec.radius*.32,i);
  }
  for(let i=0;i<5;i++){
    const a=i*Math.PI*2/5;
    lobe(Math.cos(a)*spec.radius*.27,spec.height*(.61+.025*Math.sin(i*1.7)),Math.sin(a)*spec.radius*.23,
      spec.radius*.42,spec.height*.32,spec.radius*.36,outer+i);
  }
  lobe(.03,spec.height*.69,0,spec.radius*.38,spec.height*.31,spec.radius*.34,outer+5);
  return parts;
}
async function evaluate(c,expression){const r=await c.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  let app,client;fs.mkdirSync(evidence,{recursive:true});
  try{
    try{await fetch('http://127.0.0.1:9333/json/list');throw Error('Blockbench port occupied.');}catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'ShrubBlockbench')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot open isolated Blockbench.');
    const records=[];
    for(const model of proposals){
      const file=path.join(art,'Sources',model.name+'.bbmodel');
      if(fs.existsSync(file)&&!process.argv.includes('--update-design'))await evaluate(client,`Project.saved=true;Codecs.project.load(${fs.readFileSync(file,'utf8')},{path:${JSON.stringify(file)},no_file:true});true;`);
      else await evaluate(client,`(async()=>{
        if(typeof Project!=='undefined')Project.saved=true;newProject(Formats.free);Project.name=${JSON.stringify(model.name)};Project.texture_width=64;Project.texture_height=64;
        const texture=new Texture({name:'CoastalScrubPalette.png',uv_width:64,uv_height:64}).fromDataURL(${JSON.stringify('data:image/png;base64,'+palette.toString('base64'))}).add(false);
        if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
        const group=new Group({name:${JSON.stringify(model.label)}}).init();
        for(const [index,part] of ${JSON.stringify(geometry(model))}.entries()){
          const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(v=>Number((v*16).toFixed(4)))]));
          const mesh=new Mesh({name:part.name,vertices,faces:{}}).addTo(group).init();
          for(const [j,face]of part.faces.entries()){
            const shade=part.name.startsWith('Foglia')?1:((index+j*17)%19===0?2:0),tx=shade%2*32,ty=Math.floor(shade/2)*32,keys=face.map(i=>'v'+i);
            mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv:Object.fromEntries(keys.map((k,i)=>[k,[tx+4+(i===1||i===2?23:0),ty+4+(i>=2?23:0)]])),texture:texture.uuid}));
          }
          const centre=[0,1,2].map(i=>Object.values(vertices).reduce((s,p)=>s+p[i],0)/part.vertices.length);
          for(const f of Object.values(mesh.faces)){const p=f.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(i=>p.reduce((s,v)=>s+v[i],0)/p.length);if(f.getNormal(true).reduce((s,v,i)=>s+v*(mid[i]-centre[i]),0)<0)f.vertices.reverse();}
        }return true;
      })()`);
      const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const o=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(model.name+'.mtl')}});return{project:Codecs.project.compile({absolute_paths:false}),obj:o.obj,mtl:o.mtl,version:Blockbench.version};})()`;
      const out=await evaluate(client,compile);await evaluate(client,`Codecs.project.load(${out.project},{path:${JSON.stringify(file)},no_file:true});true;`);
      const round=await evaluate(client,compile),a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
      if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error('Proposal native round-trip changed.');
      fs.writeFileSync(file,JSON.stringify(JSON.parse(out.project),null,2)+'\n');fs.writeFileSync(path.join(art,'Exports',model.name+'.obj'),out.obj);
      fs.writeFileSync(path.join(art,'Exports',model.name+'.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../../Crossroads/Textures/CoastalScrubPalette.png'));
      records.push({...model,nativeRoundtrip:true,version:out.version});
    }
    const report={schema:'mari-ermi-shrub-proposals-r17',approved:false,placedInVillage:false,paletteSha256:crypto.createHash('sha256').update(palette).digest('hex'),models:records};
    fs.writeFileSync(path.join(art,'ShrubProposals.json'),JSON.stringify(report,null,2)+'\n');fs.writeFileSync(path.join(evidence,'ShrubNative.json'),JSON.stringify(report,null,2)+'\n');
    console.log('Two native shrub proposals exported; not placed in the village.');
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
