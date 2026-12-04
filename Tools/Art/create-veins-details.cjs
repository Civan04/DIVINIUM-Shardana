const fs=require('node:fs'),path=require('node:path');
const {authorModels,box}=require('./create-veins-arrival.cjs');
const root=path.resolve(__dirname,'../..');
const models={};
const shelf=[];
for(const x of [-.72,.64])for(const z of [0,.36])shelf.push(box('Open shelf upright',[x,0,z],[x+.08,1.16,z+.08],6));
for(const y of [.13,.64])for(let i=0;i<5;i++)shelf.push(box('Open shelf slat',[-.72+i*.285+(i===0?.015:0),y,.02],[-.455+i*.285,y+.065,.42],6));
shelf.push(box('Rear cross brace',[-.64,.91,.015],[.64,1.02,.075],3));
for(let i=0;i<3;i++)shelf.push(box('Spare stone tile',[-.5+i*.32,.705,.12],[-.24+i*.32,.76,.35],2));
models.VeinsMaintenanceShelf=shelf;
const tools=[];
for(const x of [-.54,0,.54]){
  tools.push(box('Bronze wall fixing',[x-.07,1.05,0],[x+.07,1.19,.045],3));
  tools.push(box('Supported hanging hook',[x-.025,.99,.025],[x+.025,1.09,.16],3));
  tools.push(box('Maintenance tool handle',[x-.035,x===.54?.29:.22,.105],[x+.035,1.07,.175],6));
}
tools.push(box('Scraper head',[-.72,.12,.09],[-.36,.22,.19],3));
tools.push(box('Fork central stem',[-.12,.12,.1],[.12,.22,.18],3));
for(const x of [-.1,.075])tools.push(box('Fork tine',[x,-.03,.1],[x+.025,.12,.18],3));
tools.push(box('Worn mallet head',[.38,.12,.08],[.70,.29,.20],2));
models.VeinsWallTools=tools;
function wedge(name,inner,outer,low,high,a,b,material){
  const vertices=[low,high].flatMap(y=>[outer,inner].flatMap(r=>[a,b].map(t=>[r*Math.cos(t),y,r*Math.sin(t)])));
  return {name,vertices,material,faces:[[0,1,5,4],[3,2,6,7],[2,0,4,6],[1,3,7,5],[4,5,7,6],[2,3,1,0]]};
}
const rope=[];
for(const radius of [.18,.27,.36])for(let i=0;i<12;i++)rope.push(wedge('Coiled fibre rope',radius-.045,radius,0,.055,i*Math.PI/6,(i+1)*Math.PI/6,5));
rope.push(box('Rope loose end',[.32,.005,-.035],[.65,.05,.035],5));
models.VeinsRopeCoil=rope;
const pottery=[];
for(const i of [0,1,2,5,6,7])pottery.push(wedge('Broken storage jar',.24,.30,.02,.30+(i%3)*.055,i*Math.PI/4,(i+1)*Math.PI/4,2));
pottery.push(box('Pottery base',[-.21,0,-.21],[.21,.045,.21],2));
pottery.push(box('Fallen rim shard',[.34,.005,.02],[.52,.05,.18],2));
pottery.push(box('Dark ceramic fragment',[-.47,.005,.12],[-.31,.04,.24],1));
models.VeinsBrokenPottery=pottery;
const seep=[];
for(const [x,y,w,h,material]of [[-.65,.02,.3,.74,1],[-.27,.25,.24,.96,7],[.08,.08,.39,.57,1],[.48,.10,.15,.78,7]]){
  const outline=[[x,y],[x+w*.8,y+.05],[x+w,y+h*.42],[x+w*.66,y+h],[x+w*.28,y+h*.91],[x-w*.05,y+h*.37]];
  const vertices=[0,.018].flatMap(z=>outline.map(([a,b])=>[a,b,z]));
  seep.push({name:'Irregular mineral runoff',material,vertices,faces:[[5,4,3,2,1,0],[6,7,8,9,10,11],...Array.from({length:6},(_,i)=>[i,(i+1)%6,(i+1)%6+6,i+6])]});
}
models.VeinsMineralSeep=seep;
const pantry=[box('Discarded tray base',[-.47,0,-.31],[.47,.055,.31],6)];
for(const [a,b]of [[[-.47,.055,-.31],[.47,.13,-.25]],[[-.47,.055,.25],[.47,.13,.31]],[[-.47,.055,-.25],[-.41,.13,.25]],[[.41,.055,-.25],[.47,.13,.25]]])pantry.push(box('Broken tray rim',a,b,6));
for(const [x,z,s,mat]of [[-.21,-.12,.19,2],[.12,.06,.21,2],[.26,-.16,.12,4],[-.12,.19,.10,1]])pantry.push(box('Dried organic residue',[x-s/2,.055,z-s/2],[x+s/2,.11+s*.2,z+s/2],mat));
models.VeinsPantryRemains=pantry;

const items=[];
const add=(id,room,model,x,y,wall='',lift=0,yaw=0)=>items.push({id,room,model,x,y,wall,lift,yaw});
add('a_tools','A','VeinsWallTools',5.9,174,'N',.65);
add('a_pottery','A','VeinsBrokenPottery',6.5,180.8);
add('a_shelf','A','VeinsMaintenanceShelf',1.25,174,'N');
add('a_seep','A','VeinsMineralSeep',-.5,180.3,'W',.05);
add('b_rope','B','VeinsRopeCoil',25.4,129.8);
add('b_tools','B','VeinsWallTools',24.5,128.5,'W',.7);
add('c_tools','C','VeinsWallTools',43,132,'N',.75);
add('c_seep','C','VeinsMineralSeep',57.95,143,'E',-.35);
add('b1_shelf','B1','VeinsMaintenanceShelf',53,148.2,'E');
add('b1_rope','B1','VeinsRopeCoil',45.8,152.8);
add('d_tools','D','VeinsWallTools',67,124,'N',.7);
add('d_rope','D','VeinsRopeCoil',65.1,125.3);
add('d_pottery','D','VeinsBrokenPottery',90.6,150.6);
add('d_seep_w','D','VeinsMineralSeep',64,148,'W',-.4);
add('d_seep_e','D','VeinsMineralSeep',92,127,'E',-.4);
add('e_seep_w','E','VeinsMineralSeep',51,110,'W',-.35);
add('e_seep_n','E','VeinsMineralSeep',60,107,'N',-.35);
add('e_pottery','E','VeinsBrokenPottery',64.25,107.8);
add('f_pantry','F','VeinsPantryRemains',103.6,107.36);
add('f_pottery','F','VeinsBrokenPottery',91.55,120.35);
add('f_seep','F','VeinsMineralSeep',99.7,107,'N',-.35);
add('g_tools','G','VeinsWallTools',103,155,'N',.65);
add('g_seep','G','VeinsMineralSeep',105,167,'E',-.4);
add('h_shelf','H','VeinsMaintenanceShelf',54,155,'N');
add('h_tools','H','VeinsWallTools',62.7,155,'N',.7);
add('h_rope','H','VeinsRopeCoil',63.9,167.7);
add('h_pottery','H','VeinsBrokenPottery',52,156);
add('i_seep_w','I','VeinsMineralSeep',100,133,'W',-.4);
add('i_seep_e','I','VeinsMineralSeep',124,143,'E',-.4);
add('i_tools','I','VeinsWallTools',121.5,144,'S',.7);
add('l_tools','L','VeinsWallTools',106,105,'S',.7);
add('l_rope','L','VeinsRopeCoil',120.7,104.1);
add('m_shelf','M','VeinsMaintenanceShelf',108,115.7,'W');
add('m_pottery','M','VeinsBrokenPottery',115,111);
add('n_seep_w','N','VeinsMineralSeep',100,70,'W',-.4);
add('n_seep_e','N','VeinsMineralSeep',124,82,'E',-.4);
add('q_seep_w','Q','VeinsMineralSeep',98,23,'W',-.4);
add('q_seep_e','Q','VeinsMineralSeep',126,23,'E',-.4);
add('q_rope','Q','VeinsRopeCoil',100,42.3);
add('channel_pottery','channel','VeinsBrokenPottery',10.5,96.5);
add('channel_tools','channel','VeinsWallTools',18,164,'E',.7);

const output={schemaVersion:1,layoutRevision:9,models:Object.keys(models),items};
if(require.main===module){
  const destination=path.join(root,'Assets/Art/Environment/Chapter01/Veins/AmbientDetails.json');
  if(!fs.existsSync(destination))fs.writeFileSync(destination,JSON.stringify(output,null,2)+'\n');
  authorModels(models,null,false).catch(error=>{console.error(error);process.exitCode=1;});
}
module.exports={models,output};
