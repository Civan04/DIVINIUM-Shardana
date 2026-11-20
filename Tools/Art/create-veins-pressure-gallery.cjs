// Canonical I/J/K/L sources. Existing edited projects are only exported, not replaced.
const {authorModels,box,vault,faces}=require('./create-veins-arrival.cjs');
const O=[22,-1.5,2],F=-1.475,U=.025,BED=-3;
const parts={};
function add(name,...items){(parts[name]??=[]).push(...items.flat());}
function wall(name,a,b,f=F){return [box(name+' damp foundation',[a[0],f-2.2,a[1]],[b[0],f+.55,b[1]],1),box(name+' mineral stone',[a[0],f+.55,a[1]],[b[0],f+3.6,b[1]])];}
function roof(name,r,f=F,axis='x',rise=1.15){
  const width=axis==='x'?r[3]-r[1]:r[2]-r[0],depth=axis==='x'?r[2]-r[0]:r[3]-r[1];
  return vault(width,depth,f+3.6,rise).map(p=>({...p,name:name+' '+p.name,vertices:p.vertices.map(([x,y,z])=>axis==='x'?[z+(r[0]+r[2])/2,y,x+(r[1]+r[3])/2]:[x+(r[0]+r[2])/2,y,z+(r[1]+r[3])/2])}));
}
function cap(name,r,f,axis,rise,at,thickness=.5){
  const lo=axis==='x'?r[1]:r[0],hi=axis==='x'?r[3]:r[2],center=(lo+hi)/2;
  const profile=[[center,f+3.6],...Array.from({length:13},(_,i)=>[center+(hi-lo)/2*Math.cos(i*Math.PI/12),f+3.6+rise*Math.sin(i*Math.PI/12)])];
  const points=[at,at+thickness].flatMap(t=>profile.map(([a,y])=>axis==='x'?[t,y,a]:[a,y,t]));
  const side=[[1,13,27,15]];for(let i=1;i<=12;i++)side.push([0,i+1,i],[14,i+14,i+15],[i,i+1,i+15,i+14]);
  return {name,material:0,vertices:points,faces:side};
}
function shell(model,r,f,doors={},axis='x',rise=1.15,floor=true,roofRange=null){
  if(floor)add(model,box(model+' supported floor',[r[0],f-.7,r[1]],[r[2],f,r[3]]));
  for(const side of ['w','e','s','n']){
    const vertical=side==='w'||side==='e',start=vertical?r[1]:r[0],end=vertical?r[3]:r[2],cut=doors[side]||[];
    let at=start;
    const segment=(a,b,header=false)=>{
      if(b-a<.001)return;
      const x0=vertical?(side==='w'?r[0]-.5:r[2]):a,x1=vertical?(side==='w'?r[0]:r[2]+.5):b;
      const z0=vertical?a:(side==='s'?r[1]-.5:r[3]),z1=vertical?b:(side==='s'?r[1]:r[3]+.5);
      if(header)add(model,box(model+' '+side+' portal lintel '+a,[x0,f+3.05,z0],[x1,f+3.6,z1],2));
      else add(model,wall(model+' '+side+' '+a,[x0,z0],[x1,z1],f));
    };
    for(const [a,b]of cut){segment(at,a);segment(a,b,true);at=b;}segment(at,end);
  }
  const rr=[r[0]-.5,r[1],r[2]+.5,r[3]];
  if(axis==='z'){rr[0]=r[0];rr[2]=r[2];rr[1]-=.5;rr[3]+=.5;}
  if(roofRange){rr[axis==='x'?0:1]=roofRange[0];rr[axis==='x'?2:3]=roofRange[1];}
  add(model,roof(model+' complete vault',rr,f,axis,rise));
  const start=axis==='x'?r[0]-.5:r[1]-.5,end=axis==='x'?r[2]:r[3];
  if(!roofRange)add(model,cap(model+' first supported roof end',r,f,axis,rise,start),cap(model+' last supported roof end',r,f,axis,rise,end));
}
function cylinder(name,x,y,z,r,h,material){
  const points=[y,y+h].flatMap(b=>Array.from({length:8},(_,i)=>[x+r*Math.cos(i*Math.PI/4),b,z+r*Math.sin(i*Math.PI/4)]));
  return {name,material,vertices:points,faces:[...Array.from({length:8},(_,i)=>[i,(i+1)%8,(i+1)%8+8,i+8]),[0,1,2,3,4,5,6,7],[15,14,13,12,11,10,9,8]]};
}
function incline(p,axis,start,end,low,high){
  const v=p.vertices||[[p.from[0],p.from[1],p.from[2]],[p.to[0],p.from[1],p.from[2]],[p.to[0],p.to[1],p.from[2]],[p.from[0],p.to[1],p.from[2]],
    [p.from[0],p.from[1],p.to[2]],[p.to[0],p.from[1],p.to[2]],[p.to[0],p.to[1],p.to[2]],[p.from[0],p.to[1],p.to[2]]];
  return {name:p.name,material:p.material,faces:p.faces||faces,vertices:v.map(a=>a.map((n,i)=>i===1?n+low+(a[axis]-start)/(end-start)*(high-low):n))};
}
shell('VeinsPressureEntry',[22,6,28,10],F,{w:[[6,10]],e:[[6,10]],n:[[24,27]]},'x',.9,true,[22.61,27.49]);
shell('VeinsPressureGallery',[28,2,52,14],F,{w:[[6,10]],e:[[10,14]]},'x',1.5,false);
add('VeinsPressureGallery',box('I channel founded bed',[28,BED-.4,2],[52,BED,14],1),
  box('I northern continuous bank',[28,BED-.4,10],[52,F,14]),box('I entrance dry platform',[28,BED-.4,6],[31,F,10]),
  box('I west service buttress',[28,BED-.4,2],[31,F+3.6,6]),
  box('I bank water curb',[31,F,9.8],[52,F+.2,10],2),box('I entrance water curb',[30.8,F,6],[31,F+.2,9.8],2));
for(const x of [33,39,45])add('VeinsPressureGallery',box('I accumulator '+x+' grounded base',[x-1,BED,2.8],[x+1,F-.15,4.8],2),
  cylinder('I accumulator '+x+' body',x,F-.15,3.8,.8,2.1,7),cylinder('I accumulator '+x+' top ring',x,F+1.85,3.8,.9,.2,3),
  box('I accumulator '+x+' attached rear pipe',[x-.15,F+.6,2],[x+.15,F+.9,3.8],3));
for(const x of [48,51])add('VeinsPressureGallery',box('I gate '+x+' header',[x-.25,F+2.7,2],[x+.25,F+3.6,14],2),
  box('I gate '+x+' hydraulic crown',[x-.25,BED+1.9,2],[x+.25,F+2.7,10],2),
  box('I gate '+x+' bank guide',[x-.22,F,13.8],[x+.22,F+2.7,14],3),box('I gate '+x+' water guide',[x-.22,BED,2],[x+.22,F+2.7,2.2],3),
  cap('I gate '+x+' vault diaphragm',[28,2,52,14],F,'x',1.5,x-.25));
add('VeinsPressureGallery',box('I localized damp mineral',[40,F+.15,13.98],[41.5,F+.65,14.01],4,'north'));

shell('VeinsGalleryRise',[52,10,56,14],F,{w:[[10,14]],n:[[52,56]]},'z',.9);
const ramp=[];for(let i=0;i<16;i++)ramp.push(box('IJ supported visual tread '+i,[52,F-1,14+i*.5],[56,F+(i+1)*1.5/16,14+(i+1)*.5],2));
const riseSides=[...wall('IJ west ramp',[51.5,14],[52,22],0),...wall('IJ east ramp',[56,14],[56.5,22],0),...roof('IJ sloped roof',[52,14.5,56,21.5],0,'z',.9)];
add('VeinsGalleryRise',ramp,riseSides.map(p=>incline(p,2,14,22,F,U)),
  cap('IJ lower roof closure',[52,14,56,22],F,'z',.9,14),cap('IJ upper roof closure',[52,14,56,22],U-.09375,'z',.9,21.5));

shell('VeinsReturnRooms',[50,22,58,30],U,{s:[[52,56]],n:[[52,56]],w:[[24,28]]},'x',1.2);
shell('VeinsReturnRooms',[38,24,50,28],U,{w:[[24,28]],e:[[24,28]]},'x',.9,true,[38.51,49.49]);
shell('VeinsReturnRooms',[30,22,38,30],U,{w:[[24,28]],e:[[24,28]]},'x',1.2);
shell('VeinsReturnRooms',[24,24,30,28],U,{e:[[24,28]],s:[[24,27]]},'x',.9,true,[23.5,29.49]);
shell('VeinsReturnRamp',[24,10,27,16],F,{s:[[24,27]],n:[[24,27]]},'z',.8,true,[10.51,15.5]);
const back=[box('KD continuous supported slope',[24,-.7,16],[27,0,24]),
  ...wall('KD west', [23.5,16],[24,24],0),...wall('KD east',[27,16],[27.5,24],0),...roof('KD slope roof',[24,16.5,27,23.5],0,'z',.8)];
add('VeinsReturnRamp',back.map(p=>incline(p,2,16,24,F,U)),
  cap('KD lower roof closure',[24,16,27,24],F,'z',.8,16),cap('KD upper roof closure',[24,16,27,24],U-.09375,'z',.8,23.5),
  incline(box('KD gate full lintel',[24,2.7,21.8],[27,3.6,22.2],2),2,16,24,F,U),
  cap('KD gate vault diaphragm',[24,16,27,24],-.35,'z',.8,21.8,.4));
shell('VeinsCheckpointApproach',[52,30,56,36],U,{s:[[52,56]],n:[[52,56]]},'z',.9,true,[30.51,35.49]);
shell('VeinsCheckpointRoom',[48,36,60,46],U,{s:[[52,56]],n:[[52,56]]},'z',1.5);
add('VeinsCheckpointRoom',box('L exit full lintel',[52,U+2.7,45.85],[56,U+3.05,46.5],2));
// These short joins keep the still-provisional M/N sectors reachable, not redesigned rooms.
shell('VeinsGalleryLegacyLink',[52,46,56,50],U,{s:[[52,56]],w:[[46,50]],e:[[46,50]]},'z',.9);
shell('VeinsGalleryLegacyLink',[56,46,64,50],U,{w:[[46,50]],s:[[60,64]]},'x',.9);
const legacySlope=[box('LN supported slope',[48,-.7,46],[52,0,50]),
  ...wall('LN south',[48,45.5],[51.5,46],0),...wall('LN north',[48,50],[51.5,50.5],0),...roof('LN roof',[48,46,51.5,50],0,'x',.9)];
add('VeinsGalleryLegacyLink',legacySlope.map(p=>incline(p,0,48,52,F,U)),box('LN low joining floor',[45,F-.7,46],[48,F,51]),
  wall('LN lower south return',[45,45.5],[48,46],F),wall('LN lower west return',[44.5,46],[45,49],F),
  roof('LN low joining roof',[45,46,48,51],F,'z',.8));

const locals=Object.fromEntries(Object.entries(parts).map(([name,items])=>[name,items.map(p=>p.vertices?{...p,vertices:p.vertices.map(v=>v.map((a,i)=>a-O[i]))}:{...p,from:p.from.map((a,i)=>a-O[i]),to:p.to.map((a,i)=>a-O[i])})]));
function leaf(name,width,height){const list=[box(name+' bronze face',[-.13,0,-width/2],[.13,height,width/2],3)];
  for(const z of [-width/2+.15,width/2-.25])list.push(box(name+' reinforced edge '+z,[-.17,.1,z],[.17,height-.1,z+.1],7));return list;}
locals.VeinsPressurePedestrianLeaf=leaf('Pedestrian sluice',4,2.7);
locals.VeinsPressureWaterLeaf=leaf('Water sluice',8,1.9);
locals.VeinsPressureBeam=[box('Supported stone beam',[-.25,0,-2],[.25,.35,2],2),box('Oxidized bronze brace',[-.28,.1,-.3],[.28,.25,.3],3)];
const winch=[box('Winch wall backing',[-.38,-.35,-.09],[.38,.38,.02],2),box('Winch bronze hub',[-.08,-.08,.02],[.08,.08,.19],3)];
for(let i=0;i<8;i++){
  const a=i*Math.PI/4,b=(i+1)*Math.PI/4;
  const v=[.19,.27].flatMap(r=>[.09,.16].flatMap(z=>[[r*Math.cos(a),r*Math.sin(a),z],[r*Math.cos(b),r*Math.sin(b),z]]));
  winch.push({name:'Winch metal wheel '+i,material:3,vertices:v,faces:[[0,1,3,2],[4,6,7,5],[0,4,5,1],[2,3,7,6],[0,2,6,4],[1,5,7,3]]});
}
winch.push(box('Winch crank grip',[.2,-.06,.15],[.28,.06,.33],7));locals.VeinsWallWinch=winch;
module.exports={models:locals};
if(require.main===module)authorModels(locals,'PressureGalleryKit.json',process.argv.includes('--update-pressure-gallery')).catch(e=>{console.error(e);process.exitCode=1;});
