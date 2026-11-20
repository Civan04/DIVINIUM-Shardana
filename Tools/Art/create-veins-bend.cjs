const { authorModels, box, wall, vault, faces } = require('./create-veins-arrival.cjs');
// Local origin matches the centre of the turn; incoming north, outgoing east.
const point=(r,a,y)=>[-r*Math.cos(a),y,r*Math.sin(a)];
function prism(name, corners, bottom, top, material=0) {
  return {name,material,vertices:[...corners.map(p=>[p[0],bottom,p[1]]),...corners.map(p=>[p[0],top,p[1]])],faces};
}
const parts=[];
for(let i=0;i<12;i++){
  const a=i*Math.PI/24,b=(i+1)*Math.PI/24;
  const sector=(name,r0,r1,y0,y1,material)=>parts.push(prism(name+' '+i,
    [point(r0,a,0),point(r1,a,0),point(r1,b,0),point(r0,b,0)].map(p=>[p[0],p[2]]),y0,y1,material));
  sector('Outer bank',5,8,-1.8,.025,0);
  sector('Outer limestone curb',4.75,5,-1.8,.10,2);
  sector('Channel bed',2.75,4.75,-1.8,-1.6,1);
  sector('Inner limestone curb',2.5,2.75,-1.8,.10,2);
  sector('Inner bank',0,2.5,-1.8,.025,0);
  const edge=t=>point(8/Math.max(Math.cos(t),Math.sin(t)),t,0);
  const corners=[point(8,a,0),edge(a),edge(b),point(8,b,0)].map(p=>[p[0],p[2]]);
  parts.push(prism('Outer corner paving '+i,corners,-1.8,.025));
}
parts.push(...wall('West wall',[-8.6,0,0],[-8,3.6,8]),
  ...wall('North wall',[-8,0,8],[0,3.6,8.6]),
  ...vault(8,8,3.6,1.95).map(p=>({...p,name:'Bend '+p.name,vertices:p.vertices.map(v=>[v[0]-4,v[1],v[2]+4])})),
  // The north face is closed above the service opening, not left open over its lintel.
  ...Array.from({length:12},(_,i)=>{
    const a=i*Math.PI/12,b=(i+1)*Math.PI/12;
    const edge=[[-4+4*Math.cos(a),3.6,8],[-4+4*Math.cos(a),3.6+1.95*Math.sin(a),8],
      [-4+4*Math.cos(b),3.6+1.95*Math.sin(b),8],[-4+4*Math.cos(b),3.6,8]];
    return {name:'North roof closure '+i,material:0,vertices:[...edge,...edge.map(v=>[v[0],v[1],8.3])],faces};
  }),
  box('Bend moss west',[-7.99,.1,2],[-7.97,.55,3.5],4),
  box('Bend sediment north',[-4.5,.1,7.97],[-3,.35,7.99],5));
authorModels({VeinsChannelBend:parts},'BendKit.json',process.argv.includes('--update-bend'))
  .catch(error=>{console.error(error);process.exitCode=1;});
