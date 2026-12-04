const fs=require('node:fs'),path=require('node:path'),{spawn,execFileSync}=require('node:child_process');
const {PNG}=require('pngjs');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Chapter01/Crossroads');
const evidence=process.argv[2];
if(!evidence)throw Error('Pass the durable evidence directory.');
const faces=[[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
const parts=[];
const box=(name,from,to,material)=>parts.push({name,from,to,material});
const prism=(name,vertices,polygons,material)=>parts.push({name,vertices,faces:polygons,material});
box('Stone foundation',[-3.05,-.22,-3.55],[3.05,.04,3.55],0);
box('Interior floor',[-2.65,.04,-3.1],[2.65,.12,3.1],3);
for(const side of [-1,1]){
  const a=side<0?-3:2.65,b=side<0?-2.65:3;
  box('Stone side foot '+side,[a,.04,-3.5],[b,.9,3.5],0);
  box('Worn plaster side '+side,[a,.9,-3.5],[b,2.75,3.5],1);
}
for(const end of [-1,1]){
  const z=end<0?-3.5:3.15;
  if(end<0){box('Front left stone',[-3,.04,z],[-.66,2.75,z+.35],0);box('Front right stone',[.66,.04,z],[3,2.75,z+.35],0);box('Door lintel',[-.66,2.18,z],[.66,2.75,z+.35],0);}
  else box('Rear wall',[-3,.04,z],[3,2.75,z+.35],1);
  prism('Gable '+end,[[-3,2.75,z],[3,2.75,z],[0,4.3,z],[-3,2.75,z+.35],[3,2.75,z+.35],[0,4.3,z+.35]],[[0,2,1],[3,4,5],[0,1,4,3],[1,2,5,4],[2,0,3,5]],0);
}
box('Closed weathered door',[-.61,.12,-3.53],[.61,2.15,-3.42],3);
for(const x of [-.73,.66])box('Door frame '+x,[x,.04,-3.6],[x+.08,2.25,-3.49],3);
box('Door timber lintel',[-.73,2.2,-3.6],[.74,2.31,-3.49],3);
box('Ridge timber',[-.1,4.22,-3.8],[.1,4.4,3.8],3);
for(const z of [-3.65,-2.2,-.8,.8,2.2,3.65])for(const sign of [-1,1]){
  const x0=sign<0?-3.35:0,x1=sign<0?0:3.35,y0=sign<0?2.65:4.35,y1=sign<0?4.35:2.65;
  const p=[[x0,y0,z-.07],[x1,y1,z-.07],[x1,y1+.13,z-.07],[x0,y0+.13,z-.07]];
  prism('Exposed roof rafter '+sign+' '+z,[...p,...p.map(v=>[v[0],v[1],z+.07])],faces,3);
}
for(const sign of [-1,1])for(const [index,z0,z1] of [[0,-3.9,-1.55],[1,1.55,3.9]]){
  const x0=sign<0?-3.4:0,x1=sign<0?0:3.4,y0=sign<0?2.78:4.5,y1=sign<0?4.5:2.78;
  const p=[[x0,y0,z0],[x1,y1,z0],[x1,y1+.15,z0],[x0,y0+.15,z0]];
  prism('Remaining straw roof '+sign+' '+index,[...p,...p.map(v=>[v[0],v[1],z1])],faces,2);
}
// Small masonry relief stays outside the continuous wall, not coplanar with it.
for(let row=0;row<4;row++)for(let col=0;col<7;col++){
  const x=-2.9+col*.82+(row%2)*.12;if(Math.abs(x+.35)<.85)continue;
  box('Front fieldstone '+row+' '+col,[x,.12+row*.55,-3.58],[Math.min(2.94,x+.73),.57+row*.55,-3.505],0);
}
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  for(const dir of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,dir),{recursive:true});
  const texture=new PNG({width:512,height:512}),colors=[[122,125,116],[183,166,136],[164,151,104],[79,78,62]];
  for(let y=0;y<512;y++)for(let x=0;x<512;x++){
    let i=(x>=256?1:0)+(y>=256?2:0),grain=(x*17+y*23+x*y)%97,d=grain<3?-10:grain>94?9:0;
    if(i===0&&((y%40<3)||((x+(Math.floor(y/40)%2)*33)%72<2)))d=-25;
    if(i===2&&x%9<2)d-=12;
    texture.data.set([...colors[i].map(v=>v+d),255],(y*512+x)*4);
  }
  const png=PNG.sync.write(texture);fs.writeFileSync(path.join(folder,'Textures/CoastalHousePalette.png'),png);
  let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    const profile=path.join(evidence,'BlockbenchProfile');fs.mkdirSync(profile,{recursive:true});
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+profile],{stdio:'ignore'});
    for(let i=0;i<100;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&typeof newProject==='function'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench');
    const source=path.join(folder,'Sources/CoastalHouse.bbmodel');
    if(fs.existsSync(source))throw Error('Edit the existing canonical house rather than overwrite it.');
    await evaluate(client,`(async()=>{
      newProject(Formats.free);Project.name='CoastalHouse';Project.texture_width=512;Project.texture_height=512;
      const texture=new Texture({name:'CoastalHousePalette.png',uv_width:512,uv_height:512}).fromDataURL(${JSON.stringify('data:image/png;base64,'+png.toString('base64'))}).add(false);
      if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
      const group=new Group({name:'CoastalHouse'}).init();
      for(const part of ${JSON.stringify(parts)}){
        const tx=(part.material%2)*256,ty=Math.floor(part.material/2)*256;
        if(part.vertices){
          const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(v=>v*16)]));
          const mesh=new Mesh({name:part.name,vertices,faces:{}}).addTo(group).init();
          for(const face of part.faces){const keys=face.map(i=>'v'+i),uv={};keys.forEach((k,i)=>uv[k]=[tx+(i===1||i===2?210:4),ty+(i>=2?210:4)]);mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv,texture:texture.uuid}));}
          const center=[0,1,2].map(i=>part.vertices.reduce((s,p)=>s+p[i]*16,0)/part.vertices.length);
          for(const face of Object.values(mesh.faces)){const points=face.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(i=>points.reduce((s,p)=>s+p[i],0)/points.length);if(face.getNormal(true).reduce((s,v,i)=>s+v*(mid[i]-center[i]),0)<0)face.vertices.reverse();}
        }else{
          const cube=new Cube({name:part.name,from:part.from.map(v=>v*16),to:part.to.map(v=>v*16),autouv:0,box_uv:false}).addTo(group).init();
          for(const [side,face]of Object.entries(cube.faces)){const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];face.texture=texture.uuid;face.uv=[tx+2,ty+2,tx+2+Math.min(250,(part.to[axes[0]]-part.from[axes[0]])*32),ty+2+Math.min(250,(part.to[axes[1]]-part.from[axes[1]])*32)];}
        }
      }return true;
    })()`);
    const compile="(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const obj=Codecs.obj.compile({all_files:true,mtl_name:'CoastalHouse.mtl'});return {project:Codecs.project.compile({absolute_paths:false}),obj:obj.obj,mtl:obj.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()";
    const out=await evaluate(client,compile);
    await evaluate(client,`(()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});return true;})()`);
    const round=await evaluate(client,compile);
    const a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
    if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error('House native round-trip changed geometry');
    fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2));
    fs.writeFileSync(path.join(folder,'Exports/CoastalHouse.obj'),out.obj);
    fs.writeFileSync(path.join(folder,'Exports/CoastalHouse.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/CoastalHousePalette.png'));
    fs.writeFileSync(path.join(folder,'HouseStudy.json'),JSON.stringify({reference:'Sa domu de Mari Ermi Background.jpg',version:out.version,elements:out.elements,nativeRoundtrip:true,status:'structural_study_not_final_art'},null,2));
    console.log(JSON.stringify({version:out.version,elements:out.elements,nativeRoundtrip:true}));
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
