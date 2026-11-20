// One canonical terminal, authored and exported through the native Blockbench codec.
const {authorModels,box,faces}=require('./create-veins-arrival.cjs');
const model=[
  box('Supported terminal plinth',[-1.1,0,-.55],[1.1,.14,.45],2),
  box('Left stone housing',[-1,.14,-.43],[-.72,1.04,.36],0),
  box('Right stone housing',[.72,.14,-.43],[1,1.04,.36],0),
  box('Recessed hydraulic cabinet',[-.72,.25,-.27],[.72,.92,.28],1),
  box('Lower bronze service band',[-.73,.31,-.286],[.73,.37,-.27],3),
  box('Display stone backing',[-1.04,1.10,.10],[1.04,1.86,.42],0),
  box('Inset reading surface',[-.86,1.28,.063],[.86,1.68,.10],1),
  box('Left bronze display rim',[-.94,1.20,.037],[-.86,1.77,.10],3),
  box('Right bronze display rim',[.86,1.20,.037],[.94,1.77,.10],3),
  box('Lower bronze display rim',[-.86,1.20,.037],[.86,1.28,.10],3),
  box('Upper bronze display rim',[-.86,1.68,.037],[.86,1.77,.10],3),
  {name:'Sloped command desk',material:3,vertices:[[-1.06,.82,-.57],[1.06,.82,-.57],[1.06,.95,-.57],[-1.06,.95,-.57],
    [-1.06,1.03,.10],[1.06,1.03,.10],[1.06,1.16,.10],[-1.06,1.16,.10]],faces},
];
for(const [x,height]of [[-.56,.19],[0,.29],[.56,.13]]){
  model.push(box('Carved hydraulic gauge',[x-.045,1.32,.042],[x+.045,1.32+height,.063],7));
  model.push(box('Gauge footing',[x-.10,1.32,.04],[x+.10,1.35,.063],2));
}
for(const x of [-.61,.61]){
  model.push(box('Pressure key stone surround',[x-.17,1.018,-.34],[x+.17,1.075,-.12],2));
  model.push(box('Bronze pressure key',[x-.10,1.07,-.285],[x+.10,1.115,-.175],3));
}
model.push(box('Central command socket',[-.18,1.03,-.35],[.18,1.09,-.13],0),
  box('Central command grip',[-.055,1.08,-.30],[.055,1.17,-.18],3));
module.exports={model};
if(require.main===module)authorModels({VeinsConsole:model},null,process.argv.includes('--replace-console')).catch(error=>{console.error(error);process.exitCode=1;});
