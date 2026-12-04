const fs = require('node:fs'), path = require('node:path'), {spawn, execFileSync} = require('node:child_process');
const {PNG} = require('pngjs');
const {connect} = require('./create-c1-blockbench-pilot.cjs');
const root = path.resolve(__dirname, '../..'), folder = path.join(root, 'Assets/Art/Environment/Chapter01/Crossroads');
const evidence = process.argv[2];
if (!evidence) throw Error('Pass the durable verification directory.');
const source = path.join(folder, 'Sources/CoastalScrub.bbmodel');
const palette = path.join(folder, 'Textures/CoastalScrubPalette.png');
const png = new PNG({width:64,height:64});
const colors = [[48,72,32],[75,96,42],[104,120,61],[93,83,58]];
for (let y=0;y<64;y++) for(let x=0;x<64;x++) {
  const shade=colors[(x>=32?1:0)+(y>=32?2:0)], grain=((x*17+y*23)%13)-6;
  png.data.set([...shade.map(v=>v+grain),255],(y*64+x)*4);
}
const bytes=PNG.sync.write(png);
const clusters=[[-.36,.37,-.2,.33,.34],[.34,.40,-.24,.36,.38],[0,.52,.02,.41,.43],[-.3,.4,.31,.34,.32],[.34,.35,.3,.3,.31]];
async function evaluate(client,expression){const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
(async()=>{
  let app,client;
  try {
    try { await fetch('http://127.0.0.1:9333/json/list'); throw Error('Blockbench port is already occupied.'); }
    catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    const profile=path.join(evidence,'ScrubBlockbench');fs.mkdirSync(profile,{recursive:true});
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+profile],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&typeof newProject==='function'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot open isolated Blockbench.');
    if(fs.existsSync(source))await evaluate(client,`Codecs.project.load(${fs.readFileSync(source,'utf8')},{path:${JSON.stringify(source)},no_file:true});true;`);
    else {
      fs.writeFileSync(palette,bytes);
      await evaluate(client,`(async()=>{
        newProject(Formats.free);Project.name='CoastalScrub';Project.texture_width=64;Project.texture_height=64;
        const texture=new Texture({name:'CoastalScrubPalette.png',uv_width:64,uv_height:64}).fromDataURL(${JSON.stringify('data:image/png;base64,'+bytes.toString('base64'))}).add(false);
        if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
        const group=new Group({name:'CoastalScrub - low multi-stem scrub, not a scaled tree'}).init();
        for(const [index,[x,y,z,r,h]]of ${JSON.stringify(clusters)}.entries()){
          const pts=[[x,y+h,z],[x,y-h*.72,z]];
          for(let i=0;i<8;i++){const a=i*Math.PI/4;pts.push([x+Math.cos(a)*r,y,z+Math.sin(a)*r*.78]);}
          const vertices=Object.fromEntries(pts.map((p,i)=>['v'+i,p.map(v=>Number((v*16).toFixed(4)))]));
          const mesh=new Mesh({name:'Scrub foliage '+index,vertices,faces:{}}).addTo(group).init();
          for(let i=0;i<8;i++)for(const ids of [[0,i+2,(i+1)%8+2],[1,(i+1)%8+2,i+2]]){
            const keys=ids.map(i=>'v'+i),color=(index+i)%3,tx=(color%2)*32,ty=Math.floor(color/2)*32;
            mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv:Object.fromEntries(keys.map((k,j)=>[k,[tx+3+(j===1?24:0),ty+3+(j===2?24:0)]])),texture:texture.uuid}));
          }
          const center=[x*16,y*16,z*16];
          for(const face of Object.values(mesh.faces)){const pp=face.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(j=>pp.reduce((s,p)=>s+p[j],0)/pp.length);if(face.getNormal(true).reduce((s,v,j)=>s+v*(mid[j]-center[j]),0)<0)face.vertices.reverse();}
          const stem=new Cube({name:'Short basal shoot '+index,from:[x-.035,0,z-.035].map(v=>v*16),to:[x+.035,y,z+.035].map(v=>v*16),autouv:0,box_uv:false}).addTo(group).init();
          for(const face of Object.values(stem.faces)){face.texture=texture.uuid;face.uv=[34,34,60,60];}
        }
        return true;
      })()`);
    }
    const compile="(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const obj=Codecs.obj.compile({all_files:true,mtl_name:'CoastalScrub.mtl'});return {project:Codecs.project.compile({absolute_paths:false}),obj:obj.obj,mtl:obj.mtl,version:Blockbench.version};})()";
    const out=await evaluate(client,compile);
    await evaluate(client,`Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});true;`);
    const round=await evaluate(client,compile);
    const a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
    if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7)){
      fs.writeFileSync(path.join(evidence,'ScrubBefore.obj'),out.obj);fs.writeFileSync(path.join(evidence,'ScrubReloaded.obj'),round.obj);
      const i=a.findIndex((v,i)=>v!==b[i]&&!(Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7));
      throw Error('Scrub round-trip difference at token '+i+': '+a.slice(i-4,i+5).join(' ')+' / '+b.slice(i-4,i+5).join(' '));
    }
    fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2));
    fs.writeFileSync(path.join(folder,'Exports/CoastalScrub.obj'),out.obj);
    fs.writeFileSync(path.join(folder,'Exports/CoastalScrub.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/CoastalScrubPalette.png'));
    fs.writeFileSync(path.join(evidence,'ScrubNative.json'),JSON.stringify({version:out.version,nativeRoundtrip:true,source,foliageClusters:5,basalShoots:5,heightMetres:.95},null,2));
    console.log('CoastalScrub: native Blockbench round-trip passed.');
  } finally {if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(e=>{console.error(e);process.exitCode=1;});
