const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto');
const {spawn, execFileSync} = require('node:child_process');
const {connect} = require('./create-c1-blockbench-pilot.cjs');
const root = path.resolve(__dirname, '../..'), art = 'Assets/Art/Environment/Chapter01/MariErmi';
const name = 'MariErmiFoliageShrub', evidence = process.argv[2];
if (!evidence) throw Error('Pass a durable evidence directory.');
const input = [
  'Assets/ThirdParty/StylizedTrees/Textures/T_Leaf_01_Mask.png',
  'Assets/ThirdParty/StylizedTrees/Textures/T_Trunk_BaseColor.png',
  'Assets/ThirdParty/StylizedTrees/Shaders/Leaves.shadergraph',
  'Assets/Art/Environment/TerritoryStudy/Unity/DressingLeaves.mat',
  'Assets/Art/Environment/TerritoryStudy/Unity/DressingTrunk.mat'
];
const hash = f => crypto.createHash('sha256').update(fs.readFileSync(path.join(root,f))).digest('hex');
const plus = (a,b) => a.map((v,i)=>v+b[i]), times = (a,s) => a.map(v=>v*s);
const norm = a => times(a,1/Math.hypot(...a));
const cross = (a,b) => [a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
let seed = 28731;
const random = () => ((seed = (Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
function geometry() {
  const wood = {name:'BasalBranches', texture:1, vertices:[], faces:[], uv:[]};
  const leaves = {name:'LeafCanopy', texture:0, vertices:[], faces:[], uv:[]};
  function tube(points,radii) {
    const first = wood.vertices.length, sides = 8;
    for (let j=0;j<points.length;j++) {
      const direction = norm(points[Math.min(j+1,points.length-1)].map((v,k)=>v-points[Math.max(0,j-1)][k]));
      const right = norm(cross(direction,Math.abs(direction[1])<.9?[0,1,0]:[1,0,0])), up = cross(direction,right);
      for (let i=0;i<sides;i++) {
        const a=i*Math.PI*2/sides;
        wood.vertices.push(plus(points[j],plus(times(right,Math.cos(a)*radii[j]),times(up,Math.sin(a)*radii[j]))));
      }
    }
    for (let j=0;j<points.length-1;j++) for(let i=0;i<sides;i++) {
      wood.faces.push([first+j*sides+i,first+j*sides+(i+1)%sides,first+(j+1)*sides+(i+1)%sides,first+(j+1)*sides+i]);
      wood.uv.push([[i/sides,j*.45],[(i+1)/sides,j*.45],[(i+1)/sides,(j+1)*.45],[i/sides,(j+1)*.45]]);
    }
    wood.faces.push(Array.from({length:sides},(_,i)=>first+sides-1-i));
    wood.faces.push(Array.from({length:sides},(_,i)=>first+(points.length-1)*sides+i));
    for(let k=0;k<2;k++) wood.uv.push(Array.from({length:sides},(_,i)=>[.5+.4*Math.cos(i*Math.PI*2/sides),.5+.4*Math.sin(i*Math.PI*2/sides)]));
  }
  tube([[0,.005,0],[.01,.12,.01]],[.065,.047]);
  for(let i=0;i<7;i++) {
    const a=i*Math.PI*2/7+.23, reach=.55+random()*.15, height=.54+random()*.16;
    const end=[Math.cos(a)*reach,height,Math.sin(a)*reach*.8];
    tube([[Math.cos(a)*.035,.04,Math.sin(a)*.035],[Math.cos(a)*.22,.25+random()*.06,Math.sin(a)*.18],end],[.04,.026,.008]);
    for(const sign of [-1,1]) tube([times(end,.78),end.map((v,k)=>v+(k===1?.17:k===0?sign*.16:sign*.09))],[.012,.0035]);
  }
  const count=280;
  for(let i=0;i<count;i++) {
    const y=1-2*(i+.5)/count, a=i*2.39996323, horizontal=Math.sqrt(1-y*y);
    const unit=[Math.cos(a)*horizontal,y,Math.sin(a)*horizontal];
    const radius=i%4===0?.35+random()*.45:.82+random()*.18;
    const centre=[unit[0]*.87*radius,.65+unit[1]*.36*radius,unit[2]*.74*radius];
    centre[0]+=.06*Math.sin(i*.7); centre[1]+=.04*Math.sin(i*1.3);
    const direction=norm(plus(unit,[random()*.55-.275,random()*.55-.275,random()*.55-.275]));
    let right=norm(cross(Math.abs(direction[1])<.9?[0,1,0]:[1,0,0],direction)), up=cross(direction,right);
    const turn=random()*Math.PI*2, r=plus(times(right,Math.cos(turn)),times(up,Math.sin(turn)));
    up=plus(times(right,-Math.sin(turn)),times(up,Math.cos(turn))); right=r;
    const width=.54+random()*.20,height=.56+random()*.22,first=leaves.vertices.length;
    for(let row=0;row<3;row++) for(let col=0;col<3;col++) {
      const u=col/2,v=row/2, bend=(1-Math.pow(u*2-1,2))*(1-Math.pow(v*2-1,2))*.075;
      leaves.vertices.push(plus(centre,plus(plus(times(right,(u-.5)*width),times(up,(v-.5)*height)),times(direction,bend))));
    }
    for(let row=0;row<2;row++) for(let col=0;col<2;col++) {
      leaves.faces.push([first+row*3+col,first+row*3+col+1,first+(row+1)*3+col+1,first+(row+1)*3+col]);
      leaves.uv.push([[col/2,row/2],[(col+1)/2,row/2],[(col+1)/2,(row+1)/2],[col/2,(row+1)/2]]);
    }
  }
  // The shared tree shader culls back faces; paired faces keep the new cards visible from both sides.
  leaves.faces.push(...leaves.faces.map(face=>[...face].reverse()));
  leaves.uv.push(...leaves.uv.map(uv=>[...uv].reverse()));
  return [wood,leaves];
}
async function evaluate(client,expression) {
  const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});
  if(r.exceptionDetails)throw Error(JSON.stringify(r.exceptionDetails)); return r.result.value;
}
(async()=>{
  let app,client; fs.mkdirSync(evidence,{recursive:true});
  const parts=geometry(),file=path.join(root,art,'Sources',name+'.bbmodel');
  try {
    try { await fetch('http://127.0.0.1:9333/json/list');throw Error('Blockbench port occupied.'); }
    catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'NativeBlockbench')],{stdio:'ignore'});
    for(let i=0;i<120;i++) {
      try { client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&!!Interface.tab_bar"))break;client.close();client=null; } catch {}
      await new Promise(r=>setTimeout(r,200));
    }
    if(!client)throw Error('Cannot open isolated Blockbench.');
    if(fs.existsSync(file)&&!process.argv.includes('--update-design'))
      await evaluate(client,`Project.saved=true;Codecs.project.load(${fs.readFileSync(file,'utf8')},{path:${JSON.stringify(file)},no_file:true});true;`);
    else {
      const textures=input.slice(0,2).map(p=>({name:path.basename(p),data:'data:image/png;base64,'+fs.readFileSync(path.join(root,p)).toString('base64')}));
      await evaluate(client,`(async()=>{
        if(typeof Project!=='undefined')Project.saved=true;newProject(Formats.free);Project.name=${JSON.stringify(name)};
        Project.texture_width=512;Project.texture_height=512;
        const textures=[];
        for(const t of ${JSON.stringify(textures)}){
          const texture=new Texture({name:t.name,uv_width:512,uv_height:512}).fromDataURL(t.data).add(false);
          if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
          textures.push(texture);
        }
        const group=new Group({name:'Low spreading branches and alpha-tested leaf cards; not a scaled tree'}).init();
        for(const part of ${JSON.stringify(parts)}){
          const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(v=>Number((v*16).toFixed(5)))]));
          const mesh=new Mesh({name:part.name,vertices,faces:{}}).addTo(group).init();
          for(const [j,face]of part.faces.entries()){
            const keys=face.map(i=>'v'+i);
            mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv:Object.fromEntries(keys.map((k,i)=>[k,part.uv[j][i].map(v=>v*512)])),texture:textures[part.texture].uuid}));
          }
        }return true;
      })()`);
    }
    const compile=`(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const o=Codecs.obj.compile({all_files:true,mtl_name:${JSON.stringify(name+'.mtl')}});return{project:Codecs.project.compile({absolute_paths:false}),obj:o.obj,mtl:o.mtl,version:Blockbench.version};})()`;
    const out=await evaluate(client,compile);
    await evaluate(client,`Codecs.project.load(${out.project},{path:${JSON.stringify(file)},no_file:true});true;`);
    const round=await evaluate(client,compile),a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
    if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error('Native round-trip changed the model.');
    fs.writeFileSync(file,JSON.stringify(JSON.parse(out.project),null,2)+'\n');
    fs.writeFileSync(path.join(root,art,'Exports',name+'.obj'),out.obj);
    fs.writeFileSync(path.join(root,art,'Exports',name+'.mtl'),out.mtl.replace(/^map_Kd (.*)$/gm,(_,p)=>'map_Kd ../../../../../ThirdParty/StylizedTrees/Textures/'+path.basename(p.trim())));
    const all=parts.flatMap(p=>p.vertices),min=[0,1,2].map(k=>Math.min(...all.map(p=>p[k]))),max=[0,1,2].map(k=>Math.max(...all.map(p=>p[k])));
    const manifest=path.join(root,art,'FoliageShrubPrototype.json');
    const previous=fs.existsSync(manifest)?JSON.parse(fs.readFileSync(manifest)):{};
    const preserve=!process.argv.includes('--update-design'),approved=preserve&&previous.approved===true;
    const report={schema:'mari-ermi-foliage-shrub-r1',name,approved,placedInVillage:preserve&&previous.placedInVillage===true,nativeRoundtrip:true,blockbenchVersion:out.version,
      leafCards:280,meshParts:2,basalBranches:7,min,max,dimensions:max.map((v,i)=>v-min[i]),
      foliageSurface:'Curved cards with paired front/back faces, alpha-clipped by the unchanged tree shader; no opaque canopy hull.',
      sourceInputs:input.map(p=>({path:p,sha256:hash(p)})),
      rejectedPreviousForms:['CoastalScrub','MariErmiCompactShrub','MariErmiSpreadingShrub']};
    fs.writeFileSync(path.join(root,art,'FoliageShrubPrototype.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'NativeModel.json'),JSON.stringify(report,null,2)+'\n');
    console.log(JSON.stringify(report,null,2));
  } finally {
    if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();} if(app)app.kill();
  }
})().catch(error=>{console.error(error);process.exitCode=1;});
