const {authorModels,box,wall,vault,faces}=require('./create-veins-arrival.cjs');
const move=(parts,x,z)=>parts.map(p=>({...p,vertices:p.vertices.map(v=>[v[0]+x,v[1],v[2]+z])}));
const gallery=[];
for(const x of [0,7])gallery.push(
  box('South bank '+x,[x,-1.8,0],[x+7,.025,2.75]),
  box('North bank '+x,[x,-1.8,4.75],[x+7,.025,8]),
  box('Water bed '+x,[x,-1.8,2.75],[x+7,-1.6,4.75],1),
  box('South limestone curb '+x,[x,.025,2.5],[x+7,.10,2.75],2),
  box('North limestone curb '+x,[x,.025,4.75],[x+7,.10,5],2),
  ...wall('South wall '+x,[x,0,-.6],[x+7,3.6,0]),
  ...vault(8,7,3.6,1.95).map(p=>({...p,name:'Gallery '+x+' '+p.name,vertices:p.vertices.map(v=>[v[2]+x+3.5,v[1],v[0]+4])}))
);
gallery.push(...wall('Opaque service front',[2.5,0,8],[7,3.6,8.6]),
  ...wall('North gallery wall',[7,0,8],[11.5,3.6,8.6]),
  box('Side access header',[0,3,8],[2.5,3.6,8.6],2),
  box('Descent header',[11.5,3,8],[14,3.6,8.6],2),
  ...wall('East south closure',[14,0,-.6],[14.6,3.6,2.75]),
  ...wall('East north closure',[14,0,4.75],[14.6,3.6,8.6]),
  box('Outfall header',[14,3,2.75],[14.6,3.6,4.75],2),
  box('Outfall bed',[14,-1.8,2.75],[17,-1.6,4.75],1),
  box('Outfall south reveal',[14,-1.8,2.5],[17,3,2.75],1),
  box('Outfall north reveal',[14,-1.8,4.75],[17,3,5],1),
  box('Outfall ceiling',[14,3,2.5],[17,3.3,5]),
  box('Network depth closure',[17,-1.8,2.5],[17.3,3.3,5],1),
  ...Array.from({length:7},(_,i)=>box('Network grate '+i,[16.8,-1.6,2.83+i*.3],[16.88,3,2.89+i*.3],3)),
  box('Network grate tie',[16.78,1.3,2.75],[16.9,1.4,4.75],7),
  ...wall('Seal south pier',[10.65,0,0],[11.35,3.6,.35]),
  ...wall('Seal north pier',[10.65,0,7.65],[11.35,3.6,8]),
  box('Seal upper beam',[10.65,3.1,.35],[11.35,3.6,7.65],2),
  box('Seal south guide',[10.75,-1.7,2.5],[11.25,3.6,2.75],3),
  box('Seal north guide',[10.75,-1.7,4.75],[11.25,3.6,5],3),
  box('Gallery moss',[4.5,.05,7.97],[5.7,.45,7.99],4),
  box('South sediment',[8,.05,.01],[9.5,.3,.025],5));
for(let i=0;i<12;i++){
  const a=i*Math.PI/12,b=(i+1)*Math.PI/12;
  const edge=[[14,3.6,4+4*Math.cos(a)],[14,3.6+1.95*Math.sin(a),4+4*Math.cos(a)],
    [14,3.6+1.95*Math.sin(b),4+4*Math.cos(b)],[14,3.6,4+4*Math.cos(b)]];
  gallery.push({name:'East vault closure '+i,material:0,vertices:[...edge,...edge.map(v=>[v[0]+.3,v[1],v[2]])],faces});
}
const service=[
  box('Side corridor foundation',[0,-.25,8],[2.5,.025,12.6]),
  box('Room foundation',[2.5,-.25,8.6],[8.6,.025,13.2]),
  ...wall('Corridor west wall',[-.6,0,8],[0,3,13.2]),
  ...wall('Corridor north wall',[0,0,12.6],[3,3,13.2]),
  ...wall('Inner access elbow',[2.5,0,8.6],[3,3,10.1]),
  box('Elbow passage header',[2.5,2.8,10.1],[3,3,12.6],2),
  ...wall('Room east wall',[8,0,8.6],[8.6,3.1,13.2]),
  ...wall('Room back wall',[3,0,12.6],[8,3.1,13.2]),
  ...move(vault(2.5,4.6,3,.7),1.25,10.3),
  ...move(vault(5.6,4.6,3.1,1),5.8,10.9),
  box('Gate left frame',[0,0,9],[.2,3,9.5],3),
  box('Gate right frame',[2.3,0,9],[2.5,3,9.5],3),
  box('Gate left catch',[.12,2.9,9.1],[.35,3.25,9.4],7),
  box('Gate right catch',[2.15,2.9,9.1],[2.38,3.25,9.4],7)
];
// Close the small vaults above their walls; no open roof ends or floating arch bands.
for(const [width,cx,spring,rise,z,name] of [[2.5,1.25,3,.7,12.6,'Corridor'],[5.6,5.8,3.1,1,12.9,'Room']])
  for(let i=0;i<12;i++){
    const a=i*Math.PI/12,b=(i+1)*Math.PI/12;
    const p=[[cx+width/2*Math.cos(a),spring,z],[cx+width/2*Math.cos(a),spring+rise*Math.sin(a),z],
      [cx+width/2*Math.cos(b),spring+rise*Math.sin(b),z],[cx+width/2*Math.cos(b),spring,z]];
    service.push({name:name+' roof end '+i,material:0,vertices:[...p,...p.map(v=>[v[0],v[1],z+.3])],faces});
  }
const leaf=[box('Bronze sluice panel',[-1.5,0,-.10],[1.5,3.1,.10],3),
  box('Upper reinforcement',[-1.45,2.7,.10],[1.45,2.85,.17],7),
  box('Lower reinforcement',[-1.45,.4,.10],[1.45,.55,.17],7),
  box('Centre bronze reinforcement',[-.08,.55,.10],[.08,2.7,.17],3)];
const command=[box('Command mount',[-.20,-.27,-.08],[.20,.27,.04],3),
  box('Inset pressure surface',[-.13,-.18,-.115],[.13,.18,-.08],7),
  box('Grip',[-.05,-.08,-.16],[.05,.08,-.115],3)];
const corners=[[11.5,8],[14,8],[14,11.5],[11.5,11.5]];
const ramp={name:'Supported sloping descent',material:0,vertices:[...corners.map(([x,z])=>[x,(z-8)*-1.5/3.5-.25,z]),
  ...corners.map(([x,z])=>[x,(z-8)*-1.5/3.5+.025,z])],faces};
const descent=[ramp];
for(const x of [11.2,14]){
  const p=[[x,0,8],[x,-1.5,11.5],[x,1.6,11.5],[x,3.1,8]];
  descent.push({name:'Descent side '+x,material:0,vertices:[...p,...p.map(v=>[v[0]+.3,v[1],v[2]])],faces});
}
descent.push({name:'Descent roof',material:0,vertices:[[11.2,3.1,8],[14.3,3.1,8],[14.3,1.6,11.5],[11.2,1.6,11.5],
  [11.2,3.4,8],[14.3,3.4,8],[14.3,1.9,11.5],[11.2,1.9,11.5]],faces});
authorModels({VeinsFirstGallery:gallery,VeinsFirstServiceRoom:service,VeinsSluiceLeaf:leaf,VeinsWallCommand:command,VeinsFirstDescent:descent},
  'FirstGalleryKit.json',process.argv.includes('--update-gallery')).catch(e=>{console.error(e);process.exitCode=1;});
