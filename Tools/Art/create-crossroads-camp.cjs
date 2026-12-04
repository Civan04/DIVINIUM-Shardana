const fs = require('node:fs');
const path = require('node:path');
const {spawn,execFileSync} = require('node:child_process');
const {PNG} = require('pngjs');
const {connect} = require('./create-c1-blockbench-pilot.cjs');
const folder = path.resolve(__dirname,'../../Assets/Art/Environment/Chapter01/Crossroads');
const evidence = process.argv[2];
if(!evidence) throw Error('Pass a durable evidence directory.');
const parts = [];
function box(name,from,to,material,rotation=0,origin=[0,0,0]) {parts.push({name,from,to,material,rotation,origin});}
box('Old ash bed',[-.58,.01,-.58],[.58,.055,.58],2);
for(let i=0;i<10;i++) {
  const a=i*Math.PI/5,x=Math.cos(a)*.77,z=Math.sin(a)*.77;
  box('Fire ring stone '+i,[x-.18,0,z-.14],[x+.18,.20+(i%3)*.025,z+.14],0,i*36,[x,0,z]);
}
for(const [i,x,z,angle] of [[0,-.15,-.1,28],[1,.13,.12,-38],[2,-.07,.05,83]])
  box('Charred log '+i,[x-.48,.06+i*.065,z-.08],[x+.48,.18+i*.065,z+.08],1,angle,[x,0,z]);
box('Abandoned timber',[-1.25,.02,.5],[-.4,.13,.67],3,-14,[-.8,0,.6]);
box('Broken timber',[-1.05,.02,.73],[-.47,.12,.85],3,17,[-.75,0,.8]);
async function evaluate(client,expression) {
  const result=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});
  if(result.exceptionDetails)throw Error(JSON.stringify(result.exceptionDetails));
  return result.result.value;
}
(async()=>{
  const source=path.join(folder,'Sources/CoastalColdCamp.bbmodel');
  if(fs.existsSync(source))throw Error('Edit the existing canonical camp; do not create versioned copies.');
  for(const dir of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(folder,dir),{recursive:true});
  const png=new PNG({width:128,height:128}),colors=[[122,128,117],[49,51,45],[72,76,71],[102,98,79]];
  for(let y=0;y<128;y++)for(let x=0;x<128;x++){
    const color=colors[(x>=64?1:0)+(y>=64?2:0)],grain=((x*17+y*31)%13)-6;
    png.data.set([...color.map(v=>v+grain),255],(y*128+x)*4);
  }
  const texture=PNG.sync.write(png);
  let app,client;
  try{
    try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Occupied Blockbench port');}catch(e){if(e.message==='Occupied Blockbench port')throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'BlockbenchProfile')],{stdio:'ignore'});
    for(let i=0;i<100;i++){
      try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}
      await new Promise(r=>setTimeout(r,200));
    }
    if(!client)throw Error('Cannot start isolated Blockbench.');
    await evaluate(client,`(()=>{
      newProject(Formats.free);Project.name='CoastalColdCamp';Project.texture_width=128;Project.texture_height=128;
      const texture=new Texture({name:'CoastalCampPalette.png',uv_width:128,uv_height:128}).fromDataURL(${JSON.stringify('data:image/png;base64,'+texture.toString('base64'))}).add(false);
      const group=new Group({name:'Cold camp - decorative, no fire'}).init();
      for(const p of ${JSON.stringify(parts)}){
        const cube=new Cube({name:p.name,from:p.from.map(v=>v*16),to:p.to.map(v=>v*16),origin:p.origin.map(v=>v*16),rotation:[0,p.rotation,0],autouv:0,box_uv:false}).addTo(group).init();
        const x=(p.material%2)*64,y=Math.floor(p.material/2)*64;
        for(const face of Object.values(cube.faces)){face.texture=texture.uuid;face.uv=[x+2,y+2,x+60,y+60];}
      }return true;
    })()`);
    for(let i=0;i<100;i++){
      if(await evaluate(client,"Texture.all.length===1&&Texture.all[0].img.complete&&Texture.all[0].img.naturalWidth===128"))break;
      if(i===99)throw Error('Camp texture did not load.');
      await new Promise(r=>setTimeout(r,100));
    }
    const compile="(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const obj=Codecs.obj.compile({all_files:true,mtl_name:'CoastalColdCamp.mtl'});return {project:Codecs.project.compile({absolute_paths:false}),obj:obj.obj,mtl:obj.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()";
    const out=await evaluate(client,compile);
    await evaluate(client,`(()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});return true;})()`);
    const round=await evaluate(client,compile),a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
    // Native decimal serialization of rotated cubes can move vertices by sub-micrometres.
    const tolerance=1e-6;
    if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<tolerance)){
      const differences=a.map((v,i)=>({i,a:v,b:b[i]})).filter(d=>d.a!==d.b&&!(Number.isFinite(+d.a)&&Math.abs(+d.a-+d.b)<tolerance)).slice(0,8);
      throw Error('Native camp round-trip changed geometry: '+JSON.stringify({lengths:[a.length,b.length],differences}));
    }
    fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2)+'\n');
    fs.writeFileSync(path.join(folder,'Exports/CoastalColdCamp.obj'),out.obj);
    fs.writeFileSync(path.join(folder,'Exports/CoastalColdCamp.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/CoastalCampPalette.png'));
    fs.writeFileSync(path.join(folder,'Textures/CoastalCampPalette.png'),texture);
    const report={version:out.version,elements:out.elements,nativeRoundtrip:true,toleranceMetres:tolerance,interactive:false};
    fs.writeFileSync(path.join(evidence,'CampModel.json'),JSON.stringify(report,null,2));console.log(JSON.stringify(report));
  }finally{
    if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}
    if(app)app.kill();
  }
})().catch(e=>{console.error(e);process.exitCode=1;});
