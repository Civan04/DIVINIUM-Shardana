const {authorModels}=require('./create-veins-arrival.cjs');
const fs=require('node:fs'),path=require('node:path');
const root=path.resolve(__dirname,'../..');

const bands=[];
for(const height of [.42,1.06]) {
  const radius=.816;
  const vertices=[height-.025,height+.025].flatMap(y=>Array.from({length:8},(_,i)=>[
    radius*Math.cos(i*Math.PI/4),y,radius*Math.sin(i*Math.PI/4)]));
  bands.push({name:'Inset luminous ring',vertices,
    faces:Array.from({length:8},(_,i)=>[i,(i+1)%8,(i+1)%8+8,i+8]),material:7});
}
const models={VeinsCollectorLightBand:bands};
if(require.main===module){
  const plan=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Pianta_Vene_2026_11_06.json'))).implementation_geometry;
  const anchors=plan.hydraulicCollectors.flatMap(c=>c.centres.map(([x,y])=>({room:c.room,x,y})));
  fs.writeFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Veins/CollectorLightAnchors.json'),JSON.stringify({layoutRevision:9,anchors},null,2)+'\n');
  authorModels(models,null,true).catch(error=>{console.error(error);process.exitCode=1;});
}
module.exports={models};
