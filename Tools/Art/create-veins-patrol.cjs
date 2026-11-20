const {authorModels,box,wall,vault,faces}=require('./create-veins-arrival.cjs');
const shift=(parts,x,z)=>parts.map(p=>({...p,name:'Patrol '+p.name,vertices:p.vertices.map(v=>[v[0]+x,v[1],v[2]+z])}));
function caps(width,cx,spring,rise,z,name){return Array.from({length:12},(_,i)=>{
 const a=i*Math.PI/12,b=(i+1)*Math.PI/12;
 const p=[[cx+width/2*Math.cos(a),spring,z],[cx+width/2*Math.cos(a),spring+rise*Math.sin(a),z],
 [cx+width/2*Math.cos(b),spring+rise*Math.sin(b),z],[cx+width/2*Math.cos(b),spring,z]];
 return{name:name+' roof end '+i,material:0,vertices:[...p,...p.map(v=>[v[0],v[1],z+.3])],faces};});}
const gallery=[];
for(const z of [0,8])gallery.push(box('Main dry bank '+z,[0,-1.8,z],[7.25,.025,z+8]),
 box('Service bank '+z,[9.25,-1.8,z],[12,.025,z+8]),box('Channel bed '+z,[7.25,-1.8,z],[9.25,-1.6,z+8],1),
 box('Main limestone curb '+z,[7,.025,z],[7.25,.10,z+8],2),box('Service limestone curb '+z,[9.25,.025,z],[9.5,.10,z+8],2),
 ...wall('East wall '+z,[12,0,z],[12.6,3.6,z+8]),...shift(vault(12,8,3.6,2.1),6,z+4));
gallery.push(...wall('West wall before cache',[-.6,0,0],[0,3.6,3.75]),
 ...wall('West wall after cache',[-.6,0,6.25],[0,3.6,16]),
 box('Cache doorway lintel',[-.6,2.8,3.75],[0,3.6,6.25],2),
 ...wall('South wall west',[-.6,0,-.6],[2,3.6,0]),...wall('South wall middle',[4.5,0,-.6],[7.25,3.6,0]),
 ...wall('South service closure',[9.25,0,-.6],[12.6,3.6,0]),
 box('Arrival lintel',[2,3.1,-.6],[4.5,3.6,0],2),box('Inlet lintel',[7.25,3,-.6],[9.25,3.6,0],2),
 box('Inlet bed',[7.25,-1.8,-3],[9.25,-1.6,0],1),
 box('Inlet west reveal',[7,-1.8,-3],[7.25,3,0],1),box('Inlet east reveal',[9.25,-1.8,-3],[9.5,3,0],1),
 box('Inlet roof',[7,3,-3],[9.5,3.3,0]),box('Network end',[7,-1.8,-3.3],[9.5,3.3,-3],1),
 ...Array.from({length:7},(_,i)=>box('Fixed inlet grate '+i,[7.32+i*.3,-1.6,-2.1],[7.38+i*.3,3,-2.02],3)),
 box('Fixed inlet tie',[7.25,1.25,-2.15],[9.25,1.35,-1.98],7),
 ...wall('Screening buttress',[0,0,7],[3.5,3.6,8]),
 box('Buttress limestone cap',[0,3.4,7],[3.6,3.6,8.1],2),
 ...wall('North west pier',[0,0,15.5],[3.5,3.6,16]),
 box('North gate lintel',[3.5,3.1,15.5],[7,3.6,16],2),
 box('North culvert face',[7,0,15.5],[9.5,3.6,16]),box('Service gate upper beam',[9.5,3.1,15.5],[12,3.6,16],2),
 box('Culvert bed',[7.25,-1.8,16],[9.25,-1.6,19.5],1),
 box('Culvert west wall',[7,-1.8,16],[7.25,.025,19.5],1),box('Culvert east wall',[9.25,-1.8,16],[9.5,.025,19.5],1),
 box('Culvert end',[7,-1.8,19.5],[9.5,.025,19.8],1),
 ...caps(12,6,3.6,2.1,-.3,'South'),...caps(12,6,3.6,2.1,15.8,'North'),
 box('West wall moss',[-.01,.05,10],[.01,.75,11.5],4),box('East damp streak',[11.98,.1,4],[12,.7,5.7],1));
// The opposite maintenance ledge is not an alternate route around the patrol.
for(let i=0;i<8;i++)gallery.push(box('Service ledge closure '+i,[9.53+i*.34,0,15.6],[9.60+i*.34,3.1,15.75],3));
const cache=[box('Cache floor',[-7.6,-.25,1.9],[-1.4,.025,8.1]),
 ...wall('Cache west',[-7.6,0,1.9],[-7,3.1,8.1]),...wall('Cache south',[-7,0,1.9],[-2,3.1,2.5]),
 ...wall('Cache north',[-7,0,7.5],[-2,3.1,8.1]),...wall('Cache east south',[-2,0,2.5],[-1.4,3.1,3.75]),
 ...wall('Cache east north',[-2,0,6.25],[-1.4,3.1,7.5]),box('Cache doorway header',[-2,2.8,3.75],[-1.4,3.1,6.25],2),
 box('Side connection floor',[-1.4,-.25,3.75],[0,.025,6.25]),
 ...wall('Connection south',[-2,0,3.45],[0,3,3.75]),...wall('Connection north',[-2,0,6.25],[0,3,6.55]),
 ...shift(vault(5,5,3.1,1),-4.5,5),...caps(5,-4.5,3.1,1,2.2,'Cache south'),...caps(5,-4.5,3.1,1,7.5,'Cache north'),
 ...vault(2.5,2,3,.7).map(p=>({...p,name:'Side connection '+p.name,vertices:p.vertices.map(v=>[v[2]-1,v[1],v[0]+5])})),
 box('Dry storage ledge',[-3.2,.025,6.8],[-2.2,.35,7.35],6),box('Cache mineral variation',[-6.99,.1,3.5],[-6.97,.65,5],5)];
const connector=[box('Raccordo supported floor',[3.5,-.25,16],[14,.025,19.5]),
 ...wall('Raccordo west end',[3.2,0,16],[3.5,3.1,19.5]),...wall('Raccordo south side',[12,0,15.7],[14,3.1,16]),
 ...wall('Raccordo north side',[3.5,0,19.5],[14,3.1,19.8]),
 ...vault(3.5,10.5,3.1,.95).map(p=>({...p,name:'Raccordo '+p.name,vertices:p.vertices.map(v=>[v[2]+8.75,v[1],v[0]+17.75])})),
 ...caps(3.5,17.75,3.1,.95,0,'Raccordo cap').map(p=>({...p,vertices:p.vertices.map(v=>[3.2+v[2],v[1],v[0]])})),
 ...wall('Retained collector west join',[12,0,19.5],[12.6,3.6,23]),
 box('Raccordo wall patina',[8,.1,19.48],[9.5,.5,19.5],1)];
const grate=[box('Grate left frame',[-1.75,0,-.16],[-1.6,3.1,.16],3),box('Grate right frame',[1.6,0,-.16],[1.75,3.1,.16],3),
 box('Grate upper frame',[-1.75,2.95,-.16],[1.75,3.1,.16],3),box('Grate middle tie',[-1.6,1.35,-.12],[1.6,1.48,.12],7),
 ...Array.from({length:10},(_,i)=>box('Grate bar '+i,[-1.5+i*.33,.025,-.075],[-1.43+i*.33,2.95,.075],3))];
authorModels({VeinsPatrolGallery:gallery,VeinsPatrolCacheRoom:cache,VeinsPatrolConnector:connector,VeinsPatrolGrate:grate},'PatrolKit.json',process.argv.includes('--update-patrol'))
 .catch(e=>{console.error(e);process.exitCode=1;});
