// Updates the canonical sources through an isolated native Blockbench session.
const fs=require('node:fs'),path=require('node:path'),os=require('node:os');
const {spawn,execFileSync}=require('node:child_process');
const {PNG}=require('pngjs');
const {connect}=require('./create-c1-blockbench-pilot.cjs');
const at=process.argv.indexOf('--project');
const root=at<0?path.resolve(__dirname,'../..'):path.resolve(process.argv[at+1]);
const base=path.join(root,'Assets/Art/Environment/Chapter01');
const clamp=v=>Math.max(0,Math.min(255,v));
function recolor(file,fn){const p=PNG.sync.read(fs.readFileSync(file));for(let y=0;y<p.height;y++)for(let x=0;x<p.width;x++){const i=(y*p.width+x)*4;const c=fn(x,y,[...p.data.subarray(i,i+3)]);for(let k=0;k<3;k++)p.data[i+k]=clamp(c[k]);}fs.writeFileSync(file,PNG.sync.write(p));}
function propsPalette(){
 const p=new PNG({width:256,height:256}),colors=[[79,87,88],[161,123,73],[119,91,61],[125,137,127],[165,156,133],[240,193,104]];
 for(let y=0;y<256;y++)for(let x=0;x<256;x++){const t=Math.min(2,Math.floor(x/85))+(y>=128?3:0);const grain=(x*13+y*19+x*y*3)%97;const d=grain===0?-9:grain===96?7:0;const wood=t===2?((Math.floor(x/5)%5===0)?-13:(Math.floor(y/20)%3===0?4:0)):0;p.data.set([...colors[t].map(v=>clamp(v+d+wood)),255],(y*256+x)*4);}return PNG.sync.write(p);
}
function chestPalette(){
 const p=new PNG({width:256,height:256});for(let y=0;y<256;y++)for(let x=0;x<256;x++){
 const wood=y<144,grain=(x*17+y*31+x*y*7)&63;
 const c=wood?[126,91,56]:[153,117,69];let d=grain<3?-7:grain>61?6:0;
 if(wood)d+=(Math.floor(x/7)%7===0?-15:0)+(y%34<2?-9:0);
 p.data.set([...c.map(v=>clamp(v+d)),255],(y*256+x)*4);}return PNG.sync.write(p);
}
function firePalette(){const p=new PNG({width:32,height:32}),colors=[[211,84,35],[239,141,44],[255,198,86],[255,233,161]];for(let y=0;y<32;y++)for(let x=0;x<32;x++){const i=Math.min(3,Math.floor(x/8));p.data.set([...colors[i],255],(y*32+x)*4);}return PNG.sync.write(p);}
async function evaluate(c,expression){const r=await c.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails));return r.result.value;}
async function main(){
 const cells=path.join(base,'Cells'),veins=path.join(base,'Veins'),fire=path.join(root,'Assets/Art/Environment/Shared/Fire');
 if(fs.existsSync(path.join(fire,'Sources/LowPolyFlame.bbmodel')))throw Error('Refinement already applied: edit the canonical source instead of regenerating.');
 for(const d of ['Sources','Exports','Textures'])fs.mkdirSync(path.join(fire,d),{recursive:true});
 const originalStone=PNG.sync.read(fs.readFileSync(path.join(cells,'Textures/CellsPalette.png')));
 recolor(path.join(cells,'Textures/CellsPalette.png'),(x,y,c)=>y<144?c.map((v,k)=>v+[12,14,18][k]):c);
 fs.writeFileSync(path.join(cells,'Textures/CellsPropsPalette.png'),propsPalette());
 recolor(path.join(veins,'Textures/VeinsArrivalPalette.png'),(x,y,c)=>Math.floor(x/256)+Math.floor(y/256)*4===6?c.map((v,k)=>v+[19,5,-10][k]):c);
 fs.writeFileSync(path.join(veins,'Textures/VeinsChestPalette.png'),chestPalette());
 fs.writeFileSync(path.join(fire,'Textures/FirePalette.png'),firePalette());
 const replacements={};for(const [kit,texture]of [['Cells','CellsPalette'],['Cells','CellsPropsPalette'],['Veins','VeinsArrivalPalette']])replacements[texture+'.png']=fs.readFileSync(path.join(base,kit,'Textures',texture+'.png'));
 // Keep the embedded preview palette synchronized without changing geometry or UVs.
 const changed=[];for(const kit of ['Cells','Veins'])for(const name of fs.readdirSync(path.join(base,kit,'Sources')).filter(n=>n.endsWith('.bbmodel'))){const f=path.join(base,kit,'Sources',name),p=JSON.parse(fs.readFileSync(f));let dirty=false;for(const t of p.textures)if(replacements[t.name]){t.source='data:image/png;base64,'+replacements[t.name].toString('base64');dirty=true;}if(dirty){fs.writeFileSync(f,JSON.stringify(p,null,2)+'\n');changed.push(path.relative(root,f));}}
 let app,c;const report=[];
 try{
  try{if((await fetch('http://127.0.0.1:9333/json/list')).ok)throw Error('Debug port already occupied.');}catch(e){if(e.message==='Debug port already occupied.')throw e;}
  const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
  const profile=fs.mkdtempSync(path.join(os.tmpdir(),'divinium-fire-blockbench-'));
  app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+profile],{stdio:['ignore','ignore','ignore']});
  for(let i=0;i<100;i++){try{c=await connect();break;}catch{}await new Promise(r=>setTimeout(r,200));}if(!c)throw Error('Blockbench did not start.');
  for(let i=0;i<100;i++){if(await evaluate(c,"typeof Codecs!=='undefined' && typeof newProject==='function' && !!Interface.tab_bar"))break;if(i===99)throw Error('Blockbench did not mount.');await new Promise(r=>setTimeout(r,100));}
  const tasks=[['Cells','CellsWallLamp'],['Veins','VeinsLamp'],['Veins','VeinsChestBase'],['Veins','VeinsChestLid'],['Fire','LowPolyFlame']];
  for(const [kit,name]of tasks){
   const folder=kit==='Fire'?fire:path.join(base,kit),source=path.join(folder,'Sources',name+'.bbmodel');
   const texture=kit==='Fire'?'FirePalette':name.startsWith('VeinsChest')?'VeinsChestPalette':name==='VeinsLamp'?'CellsPropsPalette':'CellsPropsPalette';
   const texFile=kit==='Fire'?path.join(fire,'Textures/FirePalette.png'):name.startsWith('VeinsChest')?path.join(veins,'Textures/VeinsChestPalette.png'):path.join(cells,'Textures/CellsPropsPalette.png');
   const dataURL='data:image/png;base64,'+fs.readFileSync(texFile).toString('base64');
   const project=fs.existsSync(source)?JSON.parse(fs.readFileSync(source)):null;
   await evaluate(c,`(async()=>{
    ${project?`Codecs.project.load(${JSON.stringify(project)},{path:${JSON.stringify(source)},no_file:true});`:`newProject(Formats.free);Project.name=${JSON.stringify(name)};`}
    let texture=Texture.all[0];if(!texture)texture=new Texture({name:${JSON.stringify(texture+'.png')}}).add(false);
    texture.name=${JSON.stringify(texture+'.png')};texture.fromDataURL(${JSON.stringify(dataURL)});
    texture.uv_width=Project.texture_width=${kit==='Fire'?32:256};texture.uv_height=Project.texture_height=${kit==='Fire'?32:256};
    if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
    const name=${JSON.stringify(name)},group=Group.all[0]||new Group({name}).init();
    const box=(label,a,b,material='bronze')=>{const cube=new Cube({name:label,from:a.map(v=>v*16),to:b.map(v=>v*16),autouv:0,box_uv:false}).addTo(group).init();const band=material==='stone'?[0,0]:material==='wood'?[170,0]:material==='coal'?[0,0]:[85,0];for(const [side,f] of Object.entries(cube.faces)){const axes=side==='up'||side==='down'?[0,2]:side==='east'||side==='west'?[2,1]:[0,1];f.texture=texture.uuid;f.uv=[...band,band[0]+(b[axes[0]]-a[axes[0]])*32,band[1]+(b[axes[1]]-a[axes[1]])*32];}return cube;};
    if(name==='CellsWallLamp'){
      for(const e of [...Outliner.elements])if(e.name==='Matte light inset'||e.name==='Shield cap')e.remove();
      box('Oil cup base',[-.14,.29,-.29],[.14,.33,-.04]);
      box('Cup front rim',[-.14,.33,-.29],[.14,.40,-.255]);
      box('Cup left rim',[-.14,.33,-.255],[-.105,.40,-.04]);box('Cup right rim',[.105,.33,-.255],[.14,.40,-.04]);
      box('Charcoal bed',[-.103,.33,-.25],[.103,.35,-.055],'coal');
    }else if(name==='VeinsLamp'){
      for(const e of [...Outliner.elements])e.remove();
      box('Stone plinth',[-.24,0,-.24],[.24,.12,.24],'stone');
      box('Stone support',[-.16,.12,-.16],[.16,.37,.16],'stone');
      box('Bronze collar',[-.19,.34,-.19],[.19,.40,.19]);
      box('Oil cup base',[-.31,.4,-.31],[.31,.45,.31]);
      box('Cup front rim',[-.33,.45,-.33],[.33,.53,-.27]);box('Cup rear rim',[-.33,.45,.27],[.33,.53,.33]);
      box('Cup left rim',[-.33,.45,-.27],[-.27,.53,.27]);box('Cup right rim',[.27,.45,-.27],[.33,.53,.27]);
      box('Charcoal bed',[-.265,.45,-.265],[.265,.47,.265],'coal');
    }else if(name.startsWith('VeinsChest')){
      for(const e of Cube.all){if(e.name==='Stone chest base')e.name='Timber chest body';}
    }else{
      const vertices={},rings=[[0,.09,0],[.16,.16,0],[.5,.105,-.04],[.76,.055,.025]];
      for(let r=0;r<rings.length;r++)for(let i=0;i<8;i++){const a=i*Math.PI/4;vertices['r'+r+'v'+i]=[16*(Math.cos(a)*rings[r][1]+rings[r][2]),16*rings[r][0],16*Math.sin(a)*rings[r][1]];}
      vertices.tip=[1.7,16,.35];vertices.base=[0,0,0];
      const mesh=new Mesh({name:'Faceted flame',vertices,faces:{}}).addTo(group).init();
      const add=(keys,band)=>{const uv={};keys.forEach((k,i)=>uv[k]=[band*8+2+(i%2)*3,2+(i>1?12:0)]);const triangles=keys.length===4?[[keys[0],keys[1],keys[2]],[keys[0],keys[2],keys[3]]]:[keys];for(const tri of triangles)mesh.addFaces(new MeshFace(mesh,{vertices:tri,uv,texture:texture.uuid}));};
      for(let i=0;i<8;i++){const j=(i+1)%8;add(['base','r0v'+j,'r0v'+i],0);for(let r=0;r<3;r++)add(['r'+r+'v'+i,'r'+r+'v'+j,'r'+(r+1)+'v'+j,'r'+(r+1)+'v'+i],r===1&&(i===1||i===2)?3:r===0?2:1);add(['r3v'+i,'r3v'+j,'tip'],1);}
      for(const face of Object.values(mesh.faces)){const p=face.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(k=>p.reduce((s,v)=>s+v[k],0)/p.length);if(face.getNormal(true).reduce((s,v,k)=>s+v*(mid[k]-(k===1?6:0)),0)<0)face.vertices.reverse();}
    }
    Canvas.updateAll();return true;
   })()`);
   const exportExpression=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const out=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}});return{project:Codecs.project.compile({absolute_paths:false}),obj:out.obj,mtl:out.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()`;
   const out=await evaluate(c,exportExpression);
   await evaluate(c,`(async()=>{Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});for(const t of Texture.all)if(!t.img.complete||!t.img.naturalWidth)await new Promise(r=>t.img.addEventListener('load',r,{once:true}));return true;})()`);
   const round=await evaluate(c,exportExpression);const a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
   if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Number.isFinite(+b[i])&&Math.abs(+v-+b[i])<1e-5)){fs.writeFileSync(path.join(root,'FireRoundtripFirst.obj'),out.obj);fs.writeFileSync(path.join(root,'FireRoundtripSecond.obj'),round.obj);throw Error('Native roundtrip failed: '+name);}
   fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2)+'\n');
   fs.writeFileSync(path.join(folder,'Exports',name+'.obj'),out.obj+'\n');
   const textureRelative=path.relative(path.join(folder,'Exports'),texFile).split(path.sep).join('/');
   fs.writeFileSync(path.join(folder,'Exports',name+'.mtl'),out.mtl.split('\n').map(s=>s.startsWith('map_Kd ')?'map_Kd '+textureRelative:s).join('\n')+'\n');
   report.push({name,version:out.version,elements:out.elements,nativeRoundtrip:true});console.log(name+' authored and re-opened');
  }
  fs.writeFileSync(path.join(root,'FirePaletteAuthoring.json'),JSON.stringify({models:report,synchronizedEmbeddedPalettes:changed.length,previousStoneSize:[originalStone.width,originalStone.height]},null,2));
 }finally{if(c)c.close();if(app){app.kill();await new Promise(r=>{if(app.exitCode!==null)return r();app.once('exit',r);setTimeout(r,5000);});}}
}
main().catch(e=>{console.error(e);process.exitCode=1;});
