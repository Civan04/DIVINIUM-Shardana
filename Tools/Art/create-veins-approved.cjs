const fs=require('node:fs'),path=require('node:path');
const {authorModels,box,faces}=require('./create-veins-arrival.cjs');
const root=path.resolve(__dirname,'../..');
const document=JSON.parse(fs.readFileSync(path.join(root,'Docs/Design/Pianta_Vene_2026_11_06.json'),'utf8'));
if(!document.drawing_proposal_2026_11_18.approved)throw Error('The plan must be approved.');
const p=document.implementation_geometry,S=.25,cells=new Map(),models={},origins={},surfaces={};
const names={A:'VeinsArrivalRoom',B:'VeinsFirstServiceRoom',B1:'VeinsPatrolCacheRoom',C:'VeinsPatrolGallery',D:'VeinsCollectorShell',E:'VeinsColonyRoom',F:'VeinsBlobPantry',G:'VeinsReserveRoom',H:'VeinsDryStore',I:'VeinsPressureGallery',L:'VeinsCheckpointRoom',M:'VeinsInfestedStore',N:'VeinsThreeCurrents',Q:'VeinsDamCrown',K:'VeinsReturnRamp',O:'VeinsHiddenService',P:'VeinsSealGallery',R:'VeinsBoccheVestibule',channel:'VeinsChannelStraight'};
const inside=(b,x,y)=>x>=b[0]&&x<b[0]+b[2]&&y>=b[1]&&y<b[1]+b[3];
const inK=(x,y)=>inside([76,98,26,4],x,y)||inside([76,100,4,10],x,y);
const inO=(x,y)=>p.passages.slice(-7,-3).some(b=>inside(b,x,y));
const levels={arrivo:0,D:-1.5,I:-3,L:-4.5};
const world=(x,y,h=height(x,y))=>[x-45.5,h,133.5-y];
function height(x,y){
  if(inK(x,y)){const d=y>102?22+y-102:Math.max(0,Math.min(22,102-x));return -4.5+3*d/30;}
  if(y<20&&x>98)return -9.3;
  const room=p.rooms.find(r=>inside(r.box,x,y));if(room)return levels[room.level];
  if(x<34&&y>=121||inside([10,91,8,103],x,y)||x<10)return 0;
  if(x>=34&&x<39&&y>=134&&y<=142)return -(x-34)*1.5/5;
  if(x>=94&&x<100&&y>=134&&y<=142)return -1.5-(x-94)*1.5/6;
  if(x>=128&&y>=100){if(y<106)return -4.5;if(y<111)return -4.5+(y-106)*1.5/5;return -3;}
  if(x>=124&&y>=134)return -3;
  if(y<106&&x>=92||x>=108&&x<=116&&y<118)return -4.5;
  return -1.5;
}
const waterRects=[...p.pools.map(v=>({...v})),...p.channels.map(v=>({...v})),{id:'N',box:p.nodeWater.box}];
const covered=[];
function coveredRun(run,id='channel'){
  const w=p.standardChannelWidth;
  for(let i=1;i<run.length;i++){
    const [a,b]=[run[i-1],run[i]];
    covered.push({id,box:a[0]===b[0]?[a[0]-w/2,Math.min(a[1],b[1]),w,Math.abs(a[1]-b[1])]:[Math.min(a[0],b[0]),a[1]-w/2,Math.abs(a[0]-b[0]),w]});
  }
  for(const b of run.slice(1,-1))covered.push({id,box:[b[0]-w/2,b[1]-w/2,w,w]});
}
// These hydraulic paths were already drawn below the masonry in the approved plan.
for(const [i,run]of p.underWater.slice(0,6).entries())coveredRun(run,i===4?'E':i===5?'G':'channel');
for(const run of p.iCoveredChannels)coveredRun(run);
for(const run of p.nodeCoveredChannels)coveredRun(run,'N');
coveredRun([[122,100],[112,100],[112,95]]);
for(const run of p.waterRuns)for(let i=1;i<run.length;i++){
  const [a,b]=[run[i-1],run[i]],w=p.standardChannelWidth;
  waterRects.push({id:'channel',box:a[0]===b[0]?[a[0]-w/2,Math.min(a[1],b[1]),w,Math.abs(a[1]-b[1])]:[Math.min(a[0],b[0]),a[1]-w/2,Math.abs(a[0]-b[0]),w]});
}
// A square join fills the outer quarter of each right-angle turn.
for(const run of p.waterRuns)for(let i=1;i<run.length-1;i++){
  const [a,b,c]=[run[i-1],run[i],run[i+1]],w=p.standardChannelWidth;
  if((a[0]===b[0])!==(b[0]===c[0]))waterRects.push({id:'channel',box:[b[0]-w/2,b[1]-w/2,w,w]});
}
const tails=[[13,91,2,3],[13,188,2,3]],alcove=[-1.5,176.5,1,3];
for(const b of tails)waterRects.push({id:'channel',box:b});
function openWaterAt(x,y){
  if(p.nodeWater.bridgeStubs.some(b=>inside(b,x,y)))return null;
  if(inside([98,20,28,18],x,y)&&((y<=24)||((x-112)**2+(y-24)**2<14**2)))return 'Q';
  if(y<20&&x>=102.5&&x<121.5)return 'Q';
  return waterRects.find(r=>inside(r.box,x,y))?.id||null;
}
const coveredAt=(x,y)=>covered.find(r=>inside(r.box,x,y))?.id||null;
const waterAt=(x,y)=>coveredAt(x,y)?null:openWaterAt(x,y);
function owner(x,y){
  if(inK(x,y))return 'K';
  if(inO(x,y))return 'O';
  if(y<20&&x>98)return 'R';
  if(x>=124&&x<136&&y>=96&&y<146)return y>=111?'I':'L';
  const room=p.rooms.find(r=>inside(r.box,x,y));if(room)return room.id;
  if(inside([10,91,8,103],x,y)||x<10)return x<10?'A':'channel';
  if(y>=44&&y<64&&x>=108&&x<116)return 'P';
  return [...p.rooms].sort((a,b)=>Math.hypot(x-a.at[0],y-a.at[1])-Math.hypot(x-b.at[0],y-b.at[1]))[0].id;
}
const rectangles=[...p.rooms.map(r=>r.box),...p.passages,...tails,alcove];
for(const [x,y,w,h]of rectangles)for(let i=Math.round(x/S);i<Math.round((x+w)/S);i++)for(let j=Math.round(y/S);j<Math.round((y+h)/S);j++){
  const cx=(i+.5)*S,cy=(j+.5)*S,key=i+','+j;
  if(!cells.has(key))cells.set(key,{i,j,x:i*S,y:j*S,owner:owner(cx,cy),water:waterAt(cx,cy),conduit:coveredAt(cx,cy),floor:height(cx,cy),distance:0});
}
for(const [id,name] of Object.entries(names)){
  const room=p.rooms.find(r=>r.id===id),c=room?[room.box[0]+room.box[2]/2,room.box[1]+room.box[3]/2]:({K:[89,100],O:[112,76],P:[112,52],R:[112,17],channel:[14,141]})[id];
  origins[id]=world(c[0],c[1]);models[name]=[];
}
function quad(id,tag,vertices,material=0){
  const key=id+'/'+tag+'/'+material;
  let part=surfaces[key];if(!part){part={name:tag,material,vertices:[],faces:[],preserveWinding:true};
    if(['channel','F'].includes(id)&&['Continuous enclosing wall','Damp wall foundation'].includes(tag)){
      part.wallUvAnchor=128;part.wallUvFoundation=tag==='Damp wall foundation';
    }
    surfaces[key]=part;models[names[id]].push(part);}
  const n=part.vertices.length;part.vertices.push(...vertices.map(v=>v.map((a,i)=>a-origins[id][i])));part.faces.push([n,n+1,n+2,n+3]);
}
function block(id,name,a,b,material=0){const part=box(name,a.map((v,i)=>v-origins[id][i]),b.map((v,i)=>v-origins[id][i]),material);
  if(name.startsWith('Hydraulic mouth')||name.startsWith('Low outlet'))part.wallUvAnchor=128;
  models[names[id]].push(part);}
const get=(i,j)=>cells.get(i+','+j),walk=(x,y)=>!waterAt(x,y)||p.bridges.some(b=>inside(b.box,x,y));
function floorPlane(c,x,y){
  const cx=c.x+S/2,cy=c.y+S/2;
  const dx=(height(cx+.01,cy)-height(cx-.01,cy))/.02,dy=(height(cx,cy+.01)-height(cx,cy-.01))/.02;
  return c.floor+dx*(x-cx)+dy*(y-cy);
}
const queue=[];
for(const c of cells.values())if([[1,0],[-1,0],[0,1],[0,-1]].some(([di,dj])=>!get(c.i+di,c.j+dj))){c.distance=1;queue.push(c);}
for(let q=0;q<queue.length;q++){const c=queue[q];for(const [di,dj]of [[1,0],[-1,0],[0,1],[0,-1]]){const n=get(c.i+di,c.j+dj);if(n&&!n.distance){n.distance=c.distance+1;queue.push(n);}}}
const roofVertex=(i,j)=>{
  const neighbors=[get(i-1,j-1),get(i,j-1),get(i-1,j),get(i,j)].filter(Boolean),x=i*S,y=j*S;
  return neighbors.reduce((s,c)=>s+floorPlane(c,x,y),0)/neighbors.length+3.6+Math.min(2.5,Math.max(0,Math.min(...neighbors.map(c=>c.distance))-1)*S*.38);
};
const water={},barriers=[],ground=[];
for(const c of cells.values()){
  const {x,y,owner:id,i,j}=c,h=c.floor;
  const hydraulic=c.water||c.conduit,bed=c.water==='Q'?-9.3:h-1.5,top=c.water?bed:h;
  const points=[[x,y],[x+S,y],[x+S,y+S],[x,y+S]];
  const floorPts=points.map(([a,b])=>world(a,b,c.water==='Q'?-9.3:floorPlane(c,a,b)-(c.water?1.5:0)));
  quad(id,c.water?'Basin founded bed':'Continuous dry floor',floorPts, c.water?1:0);
  if(c.conduit){
    quad(id,'Covered conduit bed',points.map(([a,b])=>world(a,b,floorPlane(c,a,b)-1.5)),1);
    quad(id,'Masonry deck underside',points.slice().reverse().map(([a,b])=>world(a,b,floorPlane(c,a,b)-.3)),0);
  }
  const ceiling=points.map(([a,b])=>world(a,b,roofVertex(Math.round(a/S),Math.round(b/S))));
  quad(id,'Continuous supported roof',[ceiling[3],ceiling[2],ceiling[1],ceiling[0]]);
  quad(id,'Opaque outer roof',ceiling);
  ground.push({x,y,width:S,height:S,floor:h,water:c.water||'',bed:top,...(c.conduit?{covered:c.conduit}:{})});
  if(hydraulic&&id!=='R'){
    const zone=hydraulic==='E'?'E':hydraulic==='G'?'G':hydraulic==='Q'?'Q':x>=111&&x<113&&y<64?'P':h>=-.01?'arrival':h>=-1.51?'collector':h>=-3.01?'gallery':'lower';
    const surface=hydraulic==='Q'?-4.55:h-(hydraulic==='G'?.05:.65);
    (water[zone]??=[]).push({x,y,width:S,height:S,yLevel:surface,bed,heights:points.map(([a,b])=>hydraulic==='Q'?-4.55:floorPlane(c,a,b)-(hydraulic==='G'?.05:.65))});
    if(c.water==='E'&&[[54,110,1.5,1.5],[59,114,1.5,1.5],[55,116,1.5,1.5]].some(b=>inside(b,x+S/2,y+S/2)))
      (water.E_pozze??=[]).push({x,y,width:S,height:S,yLevel:bed+.07,bed,heights:[bed+.07,bed+.07,bed+.07,bed+.07]});
  }
  for(const [di,dj,edge]of [[0,-1,[0,1]],[1,0,[1,2]],[0,1,[2,3]],[-1,0,[3,0]]]){
    const n=get(i+di,j+dj),[a,b]=edge.map(k=>points[k]);
    const [pa,pb]=[world(a[0],a[1],floorPlane(c,a[0],a[1])),world(b[0],b[1],floorPlane(c,b[0],b[1]))];
    if(!n){
      if(id==='R'&&y<14.1&&dj===-1)continue;
      const roofA=world(a[0],a[1],roofVertex(Math.round(a[0]/S),Math.round(a[1]/S))),roofB=world(b[0],b[1],roofVertex(Math.round(b[0]/S),Math.round(b[1]/S)));
      quad(id,'Continuous enclosing wall',[pa,pb,roofB,roofA]);
      quad(id,'Continuous enclosing wall',[roofA,roofB,pb,pa]);
      const mouth=id==='F'&&di===1&&Math.abs(x+S-105)<.001&&y>=113&&y<115;
      const lowA=mouth?pa[1]-.35:c.water==='Q'?-9.7:pa[1]-(c.water?1.9:.4),lowB=mouth?pb[1]-.35:c.water==='Q'?-9.7:pb[1]-(c.water?1.9:.4);
      const footing=[[pa[0],lowA,pa[2]],[pb[0],lowB,pb[2]],pb,pa];
      quad(id,'Damp wall foundation',footing,1);
      quad(id,'Damp wall foundation',[...footing].reverse(),1);
    }else if(!c.water&&n.water){
      const lowerA=c.conduit?pa[1]-.3:n.water==='Q'?-9.3:n.floor-1.5,lowerB=c.conduit?pb[1]-.3:n.water==='Q'?-9.3:n.floor-1.5;
      quad(id,'Water channel continuous bank',[[pa[0],lowerA,pa[2]],[pb[0],lowerB,pb[2]],pb,pa],1);
      quad(id,'Water channel continuous bank',[pa,pb,[pb[0],lowerB,pb[2]],[pa[0],lowerA,pa[2]]],1);
      const mid=[(a[0]+b[0])/2,(a[1]+b[1])/2];
      if(!p.bridges.some(v=>inside([v.box[0]-.1,v.box[1]-.1,v.box[2]+.2,v.box[3]+.2],...mid)))
        barriers.push({a,b,floor:h,zone:n.water,stairEntry:n.water==='Q'&&mid[0]>=108.5&&mid[0]<=113.5&&mid[1]>=37.5||n.water==='G'&&mid[0]>=94&&mid[0]<=96&&mid[1]===158});
    }else if(c.conduit&&!n.water&&!n.conduit){
      const v=[[pa[0],pa[1]-1.5,pa[2]],[pb[0],pb[1]-1.5,pb[2]],[pb[0],pb[1]-.3,pb[2]],[pa[0],pa[1]-.3,pa[2]]];
      quad(id,'Covered conduit side',v,1);quad(id,'Covered conduit side',[...v].reverse(),1);
    }
  }
}
// High-level walls conceal the old grate recesses; only the low hydraulic mouth remains.
for(const [y,sign]of [[94,-1],[188,1]]){
  const ceiling=roofVertex(56,Math.round(y/S))+.04;
  for(let x=13;x<15;x+=S){
    block('channel','Hydraulic mouth wall-matched stone',world(x,Math.max(y,y+sign*.3),0),world(x+S,Math.min(y,y+sign*.3),ceiling),0);
    block('channel','Hydraulic mouth damp foundation',world(x,Math.max(y,y+sign*.3),-.35),world(x+S,Math.min(y,y+sign*.3),0),1);
  }
}
// F continues only below its existing wall, with a closed, textured recess rather than a walkable annex.
block('F','Low outlet soffit',world(105,115,-1.85),world(105.75,113,-1.5),1);
block('F','Low outlet bed',world(105,115,-3.15),world(105.75,113,-3),1);
block('F','Low outlet north side',world(105,113,-3),world(105.75,112.9,-1.85),1);
block('F','Low outlet south side',world(105,115.1,-3),world(105.75,115,-1.85),1);
block('F','Low outlet distant closure',world(105.7,115,-3),world(105.8,113,-1.85),1);
for(let x=105;x<105.7-.001;x+=.25){const width=Math.min(.25,105.7-x);(water.collector??=[]).push({x,y:113,width,height:2,yLevel:-2.15,bed:-3,heights:[-2.15,-2.15,-2.15,-2.15]});}
// The bridge decks are separate from the flooded bed, with no invisible floor over water.
for(const b of p.bridges){const [x,y,w,h]=b.box,id=owner(x+w/2,y+h/2),f=height(x+w/2,y+h/2);
  for(let a=x;a<x+w;a+=.25)block(id,'Wood crossing '+b.id,world(a,y+h,f-.12),world(a+.235,y,f+.025),6);
}
for(const gate of p.gates){
  const dx=gate.b[0]-gate.a[0],dy=gate.b[1]-gate.a[1],len=Math.hypot(dx,dy),steps=Math.ceil(len/S);
  for(let k=0;k<steps;k++){
    const a=[gate.a[0]+dx*k/steps,gate.a[1]+dy*k/steps],b=[gate.a[0]+dx*(k+1)/steps,gate.a[1]+dy*(k+1)/steps];
    const mid=[(a[0]+b[0])/2,(a[1]+b[1])/2],id=owner(...mid),low=height(...mid)+3.15;
    const high=v=>roofVertex(Math.round(v[0]/S),Math.round(v[1]/S))+.03;
    const v=[world(...a,low),world(...b,low),world(...b,high(b)),world(...a,high(a))];
    if(v.every(a=>a.every(Number.isFinite))){quad(id,'Full vault seal diaphragm',v,2);quad(id,'Full vault seal diaphragm',[...v].reverse(),2);}
  }
}
// Supported steps remain submerged until their respective outlet is drained.
for(const [kind,x,y,length,high,low]of [['BC',34,134,5,0,-1.5],['DI',94,134,6,-1.5,-3]])
  for(const bankY of [y,y+5])for(let k=0;k<10;k++){
    const id=owner(x+(k+.5)*length/10,bankY+1.5),floor=high+(low-high)*k/10;
    block(id,kind+' supported bank step '+k,world(x+k*length/10,bankY+3,low-.5),world(x+(k+1)*length/10,bankY,floor),2);
  }
const stairId='VeinsDamDescent';models[stairId]=[];names.Qstairs=stairId;origins.Qstairs=[0,0,0];
for(let f=0;f<4;f++){
  const x=f%2===0?110.5:112.3,start=f%2===0?36.9:34.5,direction=f%2===0?-1:1;
  for(let k=0;k<8;k++){
    const a=start+direction*k*.3,b=a+direction*.3,h=-4.5-f*1.2-(k+1)*.15+(f===3&&k===7?.02:0);
    block('Qstairs','Q compact flight '+f+' tread '+k,world(x,Math.max(a,b),h-.15),world(x+1.2,Math.min(a,b),h),2);
  }
  for(const edge of [x-.06,x+1.2]){
    const h0=-4.5-f*1.2+.9,h1=h0-1.2;
    const vertices=[[edge,h0,start],[edge+.06,h0,start],[edge+.06,h0+.07,start],[edge,h0+.07,start],
      [edge,h1,start+direction*2.4],[edge+.06,h1,start+direction*2.4],[edge+.06,h1+.07,start+direction*2.4],[edge,h1+.07,start+direction*2.4]].map(([a,h,b])=>world(a,b,h));
    models[stairId].push({name:'Q compact flight handrail',material:3,vertices,faces});
    for(const k of [0,4,8]){const y=start+direction*k*.3,h=-4.5-f*1.2-k*.15;block('Qstairs','Q handrail support',world(edge,y+.03,h-.15),world(edge+.06,y-.03,h+.9),3);}
  }
}
for(let level=0;level<=4;level++){
  const y=level%2===0?36.9:33.4,h=-4.5-level*1.2+(level===4?.02:0);
  block('Qstairs','Q compact landing '+level,world(110.5,y+1.1,h-.18),world(113.5,y,h),2);
  if(level<4){
    const posts=new Set();
    const rail=(x0,y0,x1,y1)=>{
      block('Qstairs','Q landing handrail',world(Math.min(x0,x1)-.03,Math.max(y0,y1)+.03,h+.9),world(Math.max(x0,x1)+.03,Math.min(y0,y1)-.03,h+.97),3);
      for(const [x,z]of [[x0,y0],[x1,y1]])if(!posts.has(x+','+z)){posts.add(x+','+z);block('Qstairs','Q landing rail post',world(x-.03,z+.03,h),world(x+.03,z-.03,h+.9),3);}
    };
    rail(110.47,y,110.47,y+1.1);rail(113.53,y,113.53,y+1.1);
    if(level!==0)rail(110.47,level%2?y:y+1.1,113.53,level%2?y:y+1.1);
    rail(111.73,level%2?y+1.1:y,level===0?113.53:112.27,level%2?y+1.1:y);
  }
}
for(const x of [110.35,113.55])for(const y of [33.3,38])block('Qstairs','Q fixed scaffold support',world(x,y+.1,-9.45),world(x+.1,y,-3.5),3);
for(let k=0;k<10;k++)block('G','G submerged supported step '+k,world(94,158+(k+1)*.4,-3.25),world(96,158+k*.4,-1.5-(k+1)*.15),2);
// Fixed hydraulic collectors share I's silhouette; N has two vertical rows of three.
for(const c of p.hydraulicCollectors)for(const [x,y]of c.centres){
  const id=c.room,base=height(x,y)-1.5,top=height(x,y)+1.3;
  for(const [r,lo,hi,mat]of [[1,base,base+.25,2],[.8,base+.25,top,7],[.9,top,top+.2,3]]){
    const pts=[lo,hi].flatMap(h=>Array.from({length:8},(_,i)=>world(x+r*Math.cos(i*Math.PI/4),y+r*Math.sin(i*Math.PI/4),h)));
    models[names[id]].push({name:'Fixed hydraulic collector',material:mat,vertices:pts.map(v=>v.map((a,i)=>a-origins[id][i])),faces:[...Array.from({length:8},(_,i)=>[i,(i+1)%8,(i+1)%8+8,i+8]),[0,1,2,3,4,5,6,7],[15,14,13,12,11,10,9,8]]});
  }
}
const existingA=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Veins/Sources/VeinsArrivalRoom.bbmodel'),'utf8'));
for(const e of existingA.elements||[])if(e.type!=='mesh'&&/^(North wall ledge|Local moss|Local sediment|Wall bronze fastening|Settled debris)/.test(e.name)){
  const face=Object.values(e.faces||{}).find(f=>f.texture!==null&&f.uv);
  const mat=face?Math.floor(face.uv[0]/256)+Math.floor(face.uv[1]/256)*4:0;
  const a=e.from.map(v=>v/16),b=e.to.map(v=>v/16);
  if(/North wall ledge|Wall bronze fastening/.test(e.name)){const shift=4-b[2];a[2]+=shift;b[2]+=shift;}
  if(/Local moss west/.test(e.name)){const shift=-3.98-a[0];a[0]+=shift;b[0]+=shift;}
  if(/Local sediment east/.test(e.name)){const shift=3.98-b[0];a[0]+=shift;b[0]+=shift;}
  models.VeinsArrivalRoom.push(box(e.name,a,b,mat));
}
for(const [key,parts]of Object.entries(models))if(!parts.length)delete models[key];
const barrierRuns=new Map();
for(const b of barriers){const vertical=b.a[0]===b.b[0],fixed=vertical?b.a[0]:b.a[1],key=[b.zone,b.stairEntry,b.floor.toFixed(3),vertical,fixed].join('|');
  (barrierRuns.get(key)||barrierRuns.set(key,[]).get(key)).push({...b,vertical,fixed,start:Math.min(b.a[vertical?1:0],b.b[vertical?1:0]),end:Math.max(b.a[vertical?1:0],b.b[vertical?1:0])});}
const merged=[];for(const run of barrierRuns.values()){run.sort((a,b)=>a.start-b.start);let last;for(const b of run){if(last&&Math.abs(last.end-b.start)<.001)last.end=b.end;else{last={...b};merged.push(last);}}}
const compactBarriers=merged.map(b=>({a:b.vertical?[b.fixed,b.start]:[b.start,b.fixed],b:b.vertical?[b.fixed,b.end]:[b.end,b.fixed],floor:b.floor,zone:b.zone,stairEntry:b.stairEntry}));
const output={revision:9,surfaceRevision:2,models:Object.keys(models).map(name=>({name,origin:origins[Object.keys(names).find(k=>names[k]===name)]})),ground,water:Object.entries(water).map(([id,tiles])=>({id,tiles})),barriers:compactBarriers,plan:p};
// The canonical lamp is a supported wall sconce, not a floor brazier suspended in air.
models.VeinsLamp=[
  box('Bronze wall backplate',[-.14,0,-.04],[.14,.72,.055],3),
  box('Bronze support arm',[-.065,.12,.035],[.065,.22,.34],3),
  box('Bronze cup support',[-.065,.20,.255],[.065,.42,.355],3),
  box('Oil cup base',[-.21,.40,.10],[.21,.46,.52],3),
  box('Cup front rim',[-.23,.46,.48],[.23,.55,.54],3),
  box('Cup rear rim',[-.23,.46,.08],[.23,.55,.14],3),
  box('Cup left rim',[-.23,.46,.14],[-.17,.55,.48],3),
  box('Cup right rim',[.17,.46,.14],[.23,.55,.48],3),
  box('Charcoal bed',[-.165,.46,.145],[.165,.49,.475],1)
];
fs.writeFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Veins/ApprovedLayout.json'),JSON.stringify(output));
if(require.main===module){
  if(!process.argv.includes('--author'))console.log(JSON.stringify({cells:cells.size,models:Object.keys(models).length,parts:Object.values(models).map(a=>a.length).reduce((a,b)=>a+b,0),waterTiles:Object.values(water).flat().length,barriers:barriers.length}));
  else authorModels(models,'ApprovedNativeKit.json',true).catch(e=>{console.error(e);process.exitCode=1;});
}
module.exports={height,waterAt,owner,models,output};
