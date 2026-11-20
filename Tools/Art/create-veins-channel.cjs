const { authorModels, box, wall, vault, faces } = require('./create-veins-arrival.cjs');
const shift = (parts, x, z) => parts.map(p => ({ ...p, vertices: p.vertices.map(v => [v[0]+x, v[1], v[2]+z]) }));

function endCap(z) {
  return Array.from({length: 12}, (_, i) => {
    const a = i*Math.PI/12, b = (i+1)*Math.PI/12;
    const edge = [[4+4*Math.cos(a),3.6,z], [4+4*Math.cos(a),3.6+1.95*Math.sin(a),z],
      [4+4*Math.cos(b),3.6+1.95*Math.sin(b),z], [4+4*Math.cos(b),3.6,z]];
    return {name:'Closed vault cap '+z+' '+i, material:0, vertices:[...edge,...edge.map(v=>[v[0],v[1],v[2]+.25])],faces};
  });
}
const channel = [
  ...[0,7].flatMap(z=>[
    box('West bank foundation '+z,[0,-1.8,z],[3.25,.025,z+7]),
    box('East bank foundation '+z,[5.25,-1.8,z],[8,.025,z+7]),
    box('Channel bed '+z,[3.25,-1.8,z],[5.25,-1.6,z+7],1),
    box('West limestone edge '+z,[3,.025,z],[3.25,.10,z+7],2),
    box('East limestone edge '+z,[5.25,.025,z],[5.5,.10,z+7],2),
    ...wall('East main wall '+z,[8,0,z],[8.6,3.6,z+7]),
    ...shift(vault(8,7,3.6,1.95),4,z+3.5)
  ]),
  ...wall('West inlet wall',[-.6,0,0],[0,3.6,2.75]),
  ...wall('West main wall lower',[-.6,0,5.25],[0,3.6,9.625]),
  ...wall('West main wall upper',[-.6,0,9.625],[0,3.6,14]),
  box('Room doorway lintel',[-.6,3,2.75],[0,3.6,5.25],2),
  ...endCap(0),
  box('Local moss west',[.005,.1,6.5],[.025,.55,8],4),
  box('Local moss east',[7.975,.1,9],[7.995,.65,10.5],4),
  box('West waterline deposits',[3.25,-.9,2],[3.27,-.6,6],5),
  box('East waterline deposits',[5.23,-.8,9],[5.25,-.5,12],5)
];
const inlet = [
  ...wall('Upstream west closure',[0,0,-.6],[3.25,3.6,0]),
  ...wall('Upstream east closure',[5.25,0,-.6],[8,3.6,0]),
  box('Upstream lintel',[3.25,3,-.6],[5.25,3.6,0],2),
  box('Upstream bed',[3.25,-1.8,-3],[5.25,-1.6,0],1),
  box('Upstream left reveal',[3,-1.8,-3],[3.25,3,0],1),
  box('Upstream right reveal',[5.25,-1.8,-3],[5.5,3,0],1),
  box('Upstream roof',[3,3,-3],[5.5,3.3,0]),
  box('Recessed network closure',[3,-1.8,-3.3],[5.5,3.3,-3],1)
];
for(let i=0;i<7;i++) inlet.push(box('Inlet bar '+i,[3.33+i*.3,-1.6,-.16],[3.39+i*.3,3,-.08],3));
for(const y of [-.35,1.4,2.8]) inlet.push(box('Inlet tie '+y,[3.25,y,-.18],[5.25,y+.09,-.06],7));
const crossing = [];
for(let i=0;i<12;i++) crossing.push(box('Wood plank '+i,[-1.5+i*.25+.012,-.14,-1.25],[-1.5+(i+1)*.25-.012,.025,1.25],6));
for(const z of [-1.1,1.0]) crossing.push(box('Supported crossbeam '+z,[-1.52,-.34,z],[1.52,-.14,z+.1],6));
for(const x of [-1.35,1.25]) for(const z of [-1.1,1.03])
  crossing.push(box('Bronze pin '+x+' '+z,[x,.025,z],[x+.07,.05,z+.07],3));
const outlet = [box('Transition foundation',[0,-.25,14],[3,.025,18.5]),
  ...wall('Transition left wall',[-.3,0,14],[0,3.1,18.5]),
  ...wall('Transition right wall',[3,0,14],[3.3,3.1,18.5]),
  ...shift(vault(3,4.5,3.1,.8),1.5,16.25).map(p=>({...p,
    vertices:p.vertices.map(v=>[v[0],v[1],14.25+(v[2]-14)*4.25/4.5])})),
  ...wall('Retained sector west closure',[-4.5,0,18.5],[0,3.1,18.8]),
  ...wall('Retained sector east closure',[3,0,18.5],[6.5,3.1,18.8])];
const specs={VeinsChannelStraight:channel,VeinsChannelInlet:inlet,VeinsWoodCrossing:crossing,VeinsChannelOutlet:outlet};
const outletOnly=process.argv.includes('--outlet-only');
const straightOnly=process.argv.includes('--straight-only');
authorModels(straightOnly?{VeinsChannelStraight:channel}:outletOnly?{VeinsChannelOutlet:outlet}:specs,
  straightOnly||outletOnly?null:'ChannelKit.json', process.argv.includes('--update-channel'))
  .catch(error=>{console.error(error);process.exitCode=1;});
