const fs = require('node:fs'), path = require('node:path');
const {spawn, execFileSync} = require('node:child_process');
const {PNG} = require('pngjs');
const {connect} = require('./create-c1-blockbench-pilot.cjs');
const root = path.resolve(__dirname, '../..');
const folder = path.join(root, 'Assets/Art/Environment/Chapter01/MariErmi');
const evidence = process.argv[2];
if (!evidence) throw Error('Pass a durable evidence directory.');
const source = path.join(folder, 'Sources/MariErmiHouse.bbmodel');
const parts = [], faces = [[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
const box = (name, from, to, material, uvWall) => parts.push({name, from, to, material, uvWall});
const prism = (name, vertices, polygons, material) => parts.push({name, vertices, faces:polygons, material});
box('Fondazione continua', [-3.05,-.22,-3.55], [3.05,.04,3.55], 0);
box('Pavimento interno', [-2.65,.04,-3.15], [2.65,.12,3.15], 7);

// Wall cells share boundaries, leaving real recesses for the opaque joinery.
function wall(name, axis, sign, lo, hi, holes) {
  const surface = axis === 0 ? 3 : 3.5;
  const u = [...new Set([lo,hi,...holes.flatMap(h=>[h.u-h.w/2,h.u+h.w/2])])].sort((a,b)=>a-b);
  const y = [...new Set([.04,.9,2.75,...holes.flatMap(h=>[h.bottom,h.top])])].sort((a,b)=>a-b);
  const piece = (label, a,b,c,d,out0,out1,mat,uvWall) => {
    const p = axis === 0 ? [sign*(surface+out0),b,a] : [a,b,sign*(surface+out0)];
    const q = axis === 0 ? [sign*(surface+out1),d,c] : [c,d,sign*(surface+out1)];
    box(name+' '+label,p.map((v,i)=>Math.min(v,q[i])),p.map((v,i)=>Math.max(v,q[i])),mat,uvWall);
  };
  for(let i=0;i<u.length-1;i++) for(let j=0;j<y.length-1;j++) {
    const mid=(u[i]+u[i+1])/2, height=(y[j]+y[j+1])/2;
    if(holes.some(h=>Math.abs(mid-h.u)<h.w/2&&height>h.bottom&&height<h.top)) continue;
    piece('muratura '+i+' '+j,u[i],y[j],u[i+1],y[j+1],-.35,0,height<.9?0:1,{axis:axis===0?2:0,origin:lo});
  }
  for(const h of holes.filter(h=>!h.door)) {
    const a=h.u-h.w/2,b=h.u+h.w/2;
    piece('fondo finestra opaco '+h.u,a,h.bottom,b,h.top,-.20,-.16,6);
    piece('stipite sinistro '+h.u,a-.055,h.bottom-.04,a+.025,h.top+.055,-.06,.085,7);
    piece('stipite destro '+h.u,b-.025,h.bottom-.04,b+.055,h.top+.055,-.06,.085,7);
    piece('architrave finestra '+h.u,a-.055,h.top-.025,b+.055,h.top+.055,-.06,.085,7);
    piece('davanzale '+h.u,a-.09,h.bottom-.09,b+.09,h.bottom-.015,-.06,.15,8);
    for(let k=0;k<6;k++) {
      const width=(h.w-.09)/6;
      piece('imposta chiusa '+h.u+' '+k,a+.04+k*width+.005,h.bottom+.04,a+.04+(k+1)*width-.005,h.top-.04,-.10,-.035,5);
    }
    for(const end of [-1,1]) piece('traverso imposta '+h.u+' '+end,a+.045,end<0?h.bottom+.14:h.top-.20,b-.045,end<0?h.bottom+.19:h.top-.15,-.035,.005,7);
  }
}
const window = (u,w=1.05) => ({u,w,bottom:1.30,top:2.22});
wall('Facciata',2,-1,-3,3,[{u:0,w:1.32,bottom:.04,top:2.18,door:true},window(-1.85,.94),window(1.85,.94)]);
wall('Retro',2,1,-3,3,[window(0)]);
wall('Fianco sinistro',0,-1,-3.15,3.15,[window(.15)]);
wall('Fianco destro',0,1,-3.15,3.15,[window(.15)]);
for(const end of [-1,1]) {
  const z=end<0?-3.5:3.15,base=4.5-3*1.72/3.4;
  box('Raccordo intonacato sottotetto '+end,[-3,2.75,z],[3,base,z+.35],1);
  prism('Timpano intonacato '+end,[[-3,base,z],[3,base,z],[0,4.5,z],[-3,base,z+.35],[3,base,z+.35],[0,4.5,z+.35]],[[0,2,1],[3,4,5],[0,1,4,3],[1,2,5,4],[2,0,3,5]],1);
}
box('Fondo porta opaco',[-.65,.08,-3.50],[.65,2.18,-3.46],6);
for(let i=0;i<7;i++) box('Tavola porta '+i,[-.61+i*1.22/7+.003,.12,-3.59],[-.61+(i+1)*1.22/7-.003,2.15,-3.53],3);
for(const x of [-.73,.66]) box('Stipite porta '+x,[x,.04,-3.64],[x+.08,2.25,-3.50],7);
box('Architrave porta',[-.73,2.20,-3.64],[.74,2.31,-3.50],7);
box('Soglia',[-.74,.04,-3.78],[.74,.12,-3.43],8);
box('Piastra maniglia',[.34,1.03,-3.615],[.48,1.23,-3.59],4);
for(const y of [.47,1.78]) box('Cardine '+y,[-.62,y,-3.615],[-.47,y+.11,-3.59],4);
for(let i=0;i<12;i++) {
  const a=i*Math.PI/6,b=(i+1)*Math.PI/6,r=.065,t=.009;
  const ring=(angle,radius,z)=>[.41+Math.cos(angle)*radius,1.095+Math.sin(angle)*radius,z];
  prism('Anello in ferro '+i,[ring(a,r-t,-3.65),ring(b,r-t,-3.65),ring(b,r+t,-3.65),ring(a,r+t,-3.65),ring(a,r-t,-3.63),ring(b,r-t,-3.63),ring(b,r+t,-3.63),ring(a,r+t,-3.63)],faces,4);
}
box('Colmo in legno',[-.095,4.27,-3.8],[.095,4.44,3.8],7);
for(const z of [-3.65,-2.2,-.8,.8,2.2,3.65]) for(const sign of [-1,1]) {
  const x0=sign<0?-3.35:0,x1=sign<0?0:3.35,y0=sign<0?2.65:4.35,y1=sign<0?4.35:2.65;
  const v=[[x0,y0,z-.07],[x1,y1,z-.07],[x1,y1+.13,z-.07],[x0,y0+.13,z-.07]];
  prism('Trave tetto '+sign+' '+z,[...v,...v.map(p=>[p[0],p[1],z+.07])],faces,7);
}
for(const sign of [-1,1]) {
  const x0=sign<0?-3.4:0,x1=sign<0?0:3.4,y0=sign<0?2.78:4.5,y1=sign<0?4.5:2.78;
  const v=[[x0,y0,-3.9],[x1,y1,-3.9],[x1,y1+.15,-3.9],[x0,y0+.15,-3.9]];
  prism('Copertura integra in paglia '+sign,[...v,...v.map(p=>[p[0],p[1],3.9])],faces,2);
}

async function evaluate(client,expression) {
  const r=await client.call('Runtime.evaluate',{expression,awaitPromise:true,returnByValue:true});
  if(r.exceptionDetails) throw Error(JSON.stringify(r.exceptionDetails)); return r.result.value;
}
(async()=>{
  for(const dir of ['Sources','Exports','Textures']) fs.mkdirSync(path.join(folder,dir),{recursive:true});
  fs.mkdirSync(evidence,{recursive:true});
  const image=new PNG({width:384,height:384});
  const colors=[[120,126,127],[204,204,194],[160,149,108],[101,85,65],[55,60,60],[112,103,81],[34,41,39],[82,73,56],[141,145,141]];
  for(let y=0;y<384;y++) for(let x=0;x<384;x++) {
    const index=Math.floor(x/128)+Math.floor(y/128)*3,u=x%128,v=y%128;
    let grain=((x*17+y*23+x*y)%31<3?-3:0);
    if(index===0&&((v%38<2)||((u+(Math.floor(v/38)%2)*8)%16<1))) grain=-23;
    if([2,3,5,7].includes(index)&&((u*3+Math.floor(v/21))%13<1)) grain-=8;
    image.data.set([...colors[index].map(c=>c+grain),255],(y*384+x)*4);
  }
  const bytes=PNG.sync.write(image),palette=path.join(folder,'Textures/MariErmiHousePalette.png');
  let client,app;
  try {
    try {await fetch('http://127.0.0.1:9333/json/list');throw Error('Blockbench port occupied.');}catch(e){if(e.message.includes('occupied'))throw e;}
    const install=execFileSync('flatpak',['info','--show-location','net.blockbench.Blockbench'],{encoding:'utf8'}).trim();
    app=spawn(path.join(install,'files/bin/Blockbench/blockbench'),['--no-sandbox','--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader','--remote-debugging-port=9333','--user-data-dir='+path.join(evidence,'HouseBlockbench')],{stdio:'ignore'});
    for(let i=0;i<120;i++){try{client=await connect();if(await evaluate(client,"typeof Codecs!=='undefined'&&typeof newProject==='function'&&!!Interface.tab_bar"))break;client.close();client=null;}catch{}await new Promise(r=>setTimeout(r,200));}
    if(!client)throw Error('Cannot start isolated Blockbench.');
    if(fs.existsSync(source)) await evaluate(client,`Codecs.project.load(${fs.readFileSync(source,'utf8')},{path:${JSON.stringify(source)},no_file:true});true;`);
    else {
      fs.writeFileSync(palette,bytes);
      await evaluate(client,`(async()=>{
        newProject(Formats.free);Project.name='MariErmiHouse';Project.texture_width=384;Project.texture_height=384;
        const texture=new Texture({name:'MariErmiHousePalette.png',uv_width:384,uv_height:384}).fromDataURL(${JSON.stringify('data:image/png;base64,'+bytes.toString('base64'))}).add(false);
        if(!texture.img.complete||!texture.img.naturalWidth)await new Promise(r=>texture.img.addEventListener('load',r,{once:true}));
        const groups={}; const quantize=v=>Number((v*16).toFixed(4));
        for(const part of ${JSON.stringify(parts)}){
          const category=/tetto|Copertura|Colmo|Timpano/.test(part.name)?'Copertura e timpani':/imposta|finestra|davanzale|stipite|architrave/i.test(part.name)?'Finestre opache':/porta|Anello|Cardine|maniglia|Soglia/.test(part.name)?'Porta e ferramenta':'Corpo e zoccolo';
          const group=groups[category]??=(new Group({name:category}).init());
          const tx=(part.material%3)*128,ty=Math.floor(part.material/3)*128;
          if(part.vertices){
            const vertices=Object.fromEntries(part.vertices.map((p,i)=>['v'+i,p.map(quantize)]));
            const mesh=new Mesh({name:part.name,vertices,faces:{}}).addTo(group).init();
            for(const face of part.faces){const keys=face.map(i=>'v'+i);mesh.addFaces(new MeshFace(mesh,{vertices:keys,uv:Object.fromEntries(keys.map((k,i)=>[k,[tx+4+(i===1||i===2?118:0),ty+4+(i>=2?118:0)]])),texture:texture.uuid}));}
            const centre=[0,1,2].map(i=>Object.values(vertices).reduce((s,p)=>s+p[i],0)/part.vertices.length);
            for(const face of Object.values(mesh.faces)){const pts=face.getSortedVertices().map(k=>mesh.vertices[k]),mid=[0,1,2].map(i=>pts.reduce((s,p)=>s+p[i],0)/pts.length);if(face.getNormal(true).reduce((s,v,i)=>s+v*(mid[i]-centre[i]),0)<0)face.vertices.reverse();}
          }else{
            const cube=new Cube({name:part.name,from:part.from.map(quantize),to:part.to.map(quantize),autouv:0,box_uv:false}).addTo(group).init();
            for(const [side,face]of Object.entries(cube.faces)){
              face.texture=texture.uuid;
              if(part.material===0&&part.uvWall&&side!=='up'&&side!=='down') {
                const a=part.uvWall.axis;face.uv=[tx+4+(part.from[a]-part.uvWall.origin)*17,ty+4+(.9-part.to[1])*128,tx+4+(part.to[a]-part.uvWall.origin)*17,ty+4+(.9-part.from[1])*128];
              }else face.uv=[tx+5,ty+5,tx+119,ty+119];
            }
          }
        }
        return true;
      })()`);
    }
    if(process.argv.includes('--seal-gables'))await evaluate(client,`(()=>{
      const y=Number(((4.5-3*1.72/3.4)*16).toFixed(4)),texture=Project.textures[0];
      for(const end of [-1,1]){
        const mesh=Outliner.elements.find(e=>e.name==='Timpano intonacato '+end);
        if(!mesh)throw Error('Missing canonical gable.');
        for(const v of Object.values(mesh.vertices))v[1]=Math.abs(v[0])<.01?72:y;
        const name='Raccordo intonacato sottotetto '+end;
        if(!Outliner.elements.some(e=>e.name===name)){
          const z=end<0?-3.5:3.15;
          const cube=new Cube({name,from:[-48,44,z*16],to:[48,y,(z+.35)*16],autouv:0,box_uv:false}).addTo(mesh.parent).init();
          for(const f of Object.values(cube.faces)){f.texture=texture.uuid;f.uv=[132,4,250,122];}
        }
      }return true;
    })()`);
    const compile="(()=>{settings.model_export_scale.value=16;settings.obj_face_export_mode.value='tris';Canvas.updateAll();scene.updateMatrixWorld(true);const o=Codecs.obj.compile({all_files:true,mtl_name:'MariErmiHouse.mtl'});return {project:Codecs.project.compile({absolute_paths:false}),obj:o.obj,mtl:o.mtl,version:Blockbench.version,elements:Outliner.elements.length};})()";
    const out=await evaluate(client,compile);
    await evaluate(client,`Codecs.project.load(${out.project},{path:${JSON.stringify(source)},no_file:true});true;`);
    const round=await evaluate(client,compile),a=out.obj.trim().split(/\s+/),b=round.obj.trim().split(/\s+/);
    if(a.length!==b.length||!a.every((v,i)=>v===b[i]||Number.isFinite(+v)&&Math.abs(+v-+b[i])<1e-7))throw Error('House native round-trip changed geometry.');
    fs.writeFileSync(source,JSON.stringify(JSON.parse(out.project),null,2));
    fs.writeFileSync(path.join(folder,'Exports/MariErmiHouse.obj'),out.obj);
    fs.writeFileSync(path.join(folder,'Exports/MariErmiHouse.mtl'),out.mtl.replace(/^map_Kd .*$/gm,'map_Kd ../Textures/MariErmiHousePalette.png'));
    const report={schema:'mari-ermi-house-r1',nativeRoundtrip:true,version:out.version,elements:out.elements,wallFootprint:[6,7],roofFootprint:[6.8,7.8],height:4.65,windows:5,lowerBand:'grey_block_masonry',gable:'same_light_plaster_as_walls',door:'wood_with_iron_ring',status:'intact_mother_model_for_review_not_in_campaign',reference:'Sa domu de Mari Ermi Background.jpg'};
    fs.writeFileSync(path.join(folder,'House.json'),JSON.stringify(report,null,2)+'\n');
    fs.writeFileSync(path.join(evidence,'HouseNative.json'),JSON.stringify(report,null,2)+'\n');
    console.log(JSON.stringify(report));
  }finally{if(client){await evaluate(client,'Project.saved=true;true').catch(()=>{});client.close();}if(app)app.kill();}
})().catch(error=>{console.error(error);process.exitCode=1;});
