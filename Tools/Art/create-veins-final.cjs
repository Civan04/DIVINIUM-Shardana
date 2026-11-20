// One canonical Blockbench source per module; edited sources are preserved on reruns.
const {authorModels,box,vault,faces}=require('./create-veins-arrival.cjs');
const F=-1.475,U=.025,D=-2.975,parts={};
const add=(m,...p)=>(parts[m]??=[]).push(...p.flat());
function endCap(name,r,f,axis,at,rise){
  const lo=axis==='x'?r[1]:r[0],hi=axis==='x'?r[3]:r[2],mid=(lo+hi)/2;
  const p=[[mid,f+3.6],...Array.from({length:13},(_,i)=>[mid+(hi-lo)/2*Math.cos(i*Math.PI/12),f+3.6+rise*Math.sin(i*Math.PI/12)])];
  const vertices=[at,at+.6].flatMap(t=>p.map(([a,y])=>axis==='x'?[t,y,a]:[a,y,t]));
  const fs=[];for(let i=1;i<=12;i++)fs.push([0,i+1,i],[14,i+14,i+15],[i,i+1,i+15,i+14]);
  fs.push([1,13,27,15]);return{name,material:0,vertices,faces:fs};
}
function shell(m,r,f,doors={},axis='x',rise=1.1,floor=true){
  if(floor)add(m,box(m+' founded dry floor '+r,[r[0],f-.65,r[1]],[r[2],f,r[3]]));
  for(const side of ['w','e','s','n']){
    const vertical=side==='w'||side==='e',lo=vertical?r[1]:r[0],hi=vertical?r[3]:r[2];let at=lo;
    function wall(a,b,header=false){if(b-a<.0001)return;
      const x0=vertical?(side==='w'?r[0]-.6:r[2]):a,x1=vertical?(side==='w'?r[0]:r[2]+.6):b;
      const z0=vertical?a:(side==='s'?r[1]-.6:r[3]),z1=vertical?b:(side==='s'?r[1]:r[3]+.6);
      if(header)add(m,box(m+' '+side+' full portal header '+a,[x0,f+3.05,z0],[x1,f+3.6,z1],2));
      else add(m,box(m+' '+side+' damp footing '+a,[x0,f-1.6,z0],[x1,f+.5,z1],1),box(m+' '+side+' mineral wall '+a,[x0,f+.5,z0],[x1,f+3.6,z1]));
    }
    for(const [a,b]of doors[side]||[]){wall(at,a);wall(a,b,true);at=b;}wall(at,hi);
  }
  const width=axis==='x'?r[3]-r[1]:r[2]-r[0],depth=axis==='x'?r[2]-r[0]:r[3]-r[1];
  // Adjacent modules meet at the same end plane; no overlapping roof strips.
  add(m,vault(width,depth,f+3.6,rise).map(p=>({...p,name:m+' roof '+r+' '+p.name,vertices:p.vertices.map(([x,y,z])=>axis==='x'?[z+(r[0]+r[2])/2,y,x+(r[1]+r[3])/2]:[x+(r[0]+r[2])/2,y,z+(r[1]+r[3])/2])})));
  for(const [side,at]of axis==='x'?[['w',r[0]-.6],['e',r[2]]]:[['s',r[1]-.6],['n',r[3]]])add(m,endCap(m+' roof end '+r+' '+side,r,f,axis,at,rise));
}
function slope(m,r,axis,start,end,y0,y1,doors){
  const local={};parts.__slope=[];shell('__slope',r,0,doors,axis===0?'x':'z',.9);
  add(m,parts.__slope.map(p=>{const v=p.vertices||[[p.from[0],p.from[1],p.from[2]],[p.to[0],p.from[1],p.from[2]],[p.to[0],p.to[1],p.from[2]],[p.from[0],p.to[1],p.from[2]],[p.from[0],p.from[1],p.to[2]],[p.to[0],p.from[1],p.to[2]],[p.to[0],p.to[1],p.to[2]],[p.from[0],p.to[1],p.to[2]]];return{name:p.name.replace('__slope',m),material:p.material,faces:p.faces||faces,vertices:v.map(a=>a.map((n,i)=>i===1?n+y0+(a[axis]-start)/(end-start)*(y1-y0):n))};}));delete parts.__slope;
}
shell('VeinsFinalFork',[52,46,64,50],U,{w:[[46,50]],e:[[46,50]],s:[[52,56]]});
shell('VeinsFinalFork',[64,46,68,50],U,{w:[[46,50]],e:[[46,50]]});
shell('VeinsFinalFork',[42,46,52,50],U,{e:[[46,50]],n:[[42,46]]});
shell('VeinsInfestedStore',[68,44,78,52],U,{w:[[46,50]]},'x',1.4);
add('VeinsInfestedStore',box('Store low founded shelf',[76.8,U,50.5],[77.7,U+1.15,51.6],6),box('Store side empty crate',[69,U,44.4],[70.4,U+.8,45.4],6),box('Store wall moss',[77.97,U+.3,46],[77.99,U+1,47.2],4,'west'));
slope('VeinsNodeDescent',[42,50,46,58],2,50,58,U,F,{s:[[42,46]],n:[[42,46]]});
shell('VeinsNodeDescent',[42,58,46,62],F,{s:[[42,46]],n:[[42,46]]},'z',.9);
shell('VeinsThreeCurrents',[24,62,48,80],F,{w:[[76,80]],e:[[63,66],[76,79]],s:[[42,46]]},'x',2,false);
add('VeinsThreeCurrents',box('Node founded basin',[24,-3.45,62],[48,-3,80],1),box('Node south bank',[24,-3,62],[48,F,66]),box('Node north bank',[24,-3,76],[48,F,80]),
  box('Node broken bridge south founded',[42,-3,66],[46,F,68],2),box('Node broken bridge north founded',[42,-3,73],[46,F,76],2));
for(const [a,b]of [[24,42],[46,48]])add('VeinsThreeCurrents',box('Node south water curb '+a,[a,F,65.8],[b,F+.18,66],2),box('Node north water curb '+a,[a,F,76],[b,F+.18,76.2],2));
for(const [x,z]of [[31,70.5],[35,72],[39,70.5]])add('VeinsThreeCurrents',box('Regulator founded plinth '+x,[x-.8,-3,z-.7],[x+.8,-2.1,z+.7],2),box('Regulator bronze piston '+x,[x-.35,-2.1,z-.35],[x+.35,-.65,z+.35],3),box('Regulator grounded crown '+x,[x-.6,-.65,z-.6],[x+.6,-.4,z+.6],7));
function grate(m,name,x,z,axis,f){for(let i=-.8;i<=.8;i+=.32)add(m,box(name+' bar '+i,axis==='x'?[x-.05,f-.9,z+i]:[x+i,f-.9,z-.05],axis==='x'?[x+.05,f+.15,z+i+.08]:[x+i+.08,f+.15,z+.05],3));}
grate('VeinsThreeCurrents','Node west intake',24.04,71,'x',-2.2);grate('VeinsThreeCurrents','Node west outlet',24.04,74,'x',-2.2);grate('VeinsThreeCurrents','Node east intake',47.96,72,'x',-2.2);grate('VeinsThreeCurrents','Node north intake',36,75.96,'z',-2.2);
shell('VeinsHiddenService',[48.6,63,52.6,80],F,{w:[[63,66],[76,79]]},'z',.85);
for(const z of [63,76])add('VeinsHiddenService',box('Service dry wall throat '+z,[48,F-.6,z],[48.6,F,z+3]),box('Service throat header '+z,[48,F+3.05,z],[48.6,F+3.6,z+3],2));
shell('VeinsSealGallery',[20,76,24,80],F,{w:[[76,80]],e:[[76,80]]});
shell('VeinsSealGallery',[8,76,20,80],F,{w:[[76,80]],e:[[76,80]]});
shell('VeinsOutletPresidio',[-6,72,8,84],F,{w:[[76,80]],e:[[76,80]]},'x',1.5);
for(const x of [-4,4])add('VeinsOutletPresidio',box('Presidio fixed wall seal '+x,[x-.5,F+1.2,83.94],[x+.5,F+2.1,83.99],3));
slope('VeinsDamDescent',[-14,76,-6,80],0,-14,-6,D,F,{w:[[76,80]],e:[[76,80]]});
shell('VeinsDamDescent',[-18,76,-14,80],D,{w:[[76,80]],e:[[76,80]]});
shell('VeinsBoccheHall',[-40,72,-18,86],D,{e:[[76,80]],n:[[-32,-28]]},'x',2.1,false);
add('VeinsBoccheHall',box('Dam founded bed',[-40,-5,72],[-18,-4.6,86],1),box('Dam south structure',[-40,-4.6,72],[-18,D,74]),box('Dam west bank',[-40,-4.6,74],[-37,D,80]),box('Dam east bank',[-21,-4.6,74],[-18,D,80]),box('Dam north platform',[-40,-4.6,80],[-18,D,86]),
  box('Dam south water curb',[-37,D,73.8],[-21,D+.18,74],2),box('Dam west water curb',[-37.2,D,74],[-37,D+.18,80],2),box('Dam east water curb',[-21,D,74],[-20.8,D+.18,80],2),box('Dam north water curb',[-37,D,80],[-21,D+.18,80.2],2));
for(const x of [-37,-34,-22])add('VeinsBoccheHall',box('Dam fixed indicator mount '+x,[x-.45,D+1.5,85.92],[x+.45,D+2.1,86],3));
grate('VeinsBoccheHall','Dam outlet',-36.96,77,'x',-3.7);
shell('VeinsBoccheVestibule',[-32,86,-28,94],D,{s:[[-32,-28]],w:[[90,94]]},'z',1);
shell('VeinsBoccheVestibule',[-40,90,-32,94],D,{e:[[90,94]],n:[[-40,-36]]});
shell('VeinsBoccheVestibule',[-40,94,-36,102],D,{s:[[-40,-36]],n:[[-40,-36]]},'z',1);
shell('VeinsBoccheVestibule',[-42,102,-34,108],D,{s:[[-40,-36]],n:[[-40,-36]]},'z',1.4);
parts.VeinsNodeSupportLeaf=[box('Heavy service slab',[-.16,0,-1.5],[.16,3.05,1.5],2),box('Oxidized slab clasp',[-.2,.45,-1.4],[.2,.7,1.4],3)];
parts.VeinsFinalGateLeaf=[box('Bocche bronze leaf',[-.15,0,-2],[.15,2.9,2],3),box('Bocche leaf lower brace',[-.18,.3,-1.9],[.18,.55,1.9],7)];
module.exports={models:parts};
if(require.main===module)authorModels(parts,'FinalSectorsKit.json',process.argv.includes('--replace-final')).catch(e=>{console.error(e);process.exitCode=1;});
