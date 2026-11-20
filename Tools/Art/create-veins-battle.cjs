// Canonical native Blockbench set, behind a continuous dry combat platform.
const {authorModels,box,faces}=require('./create-veins-arrival.cjs');
const parts=[];
// Split broad planes into contiguous tiles to retain the dungeon's texel scale.
function foundation(name,x0,x1,z0,z1,y0,y1,material=0){
  for(let x=x0;x<x1;x+=6)for(let z=z0;z<z1;z+=6)parts.push(box(name+' '+x+' '+z,[x,y0,z],[Math.min(x+6,x1),y1,Math.min(z+6,z1)],material));
}
foundation('Founded channel bed',-42.3,42.3,-32,24.2,-2.2,-1.4,1);
foundation('Dry combat quay',-42,42,-32,7.5,-1.4,0,0);
foundation('Rear maintenance quay',-42,42,13.5,24,-1.4,0,0);
for(const [a,b]of [[-42,-39],[39,42]])foundation('Channel side closure',a,b,7.5,13.5,-1.4,0,1);
for(let x=-42;x<42;x+=6){
  const end=Math.min(x+6,42);
  parts.push(box('Front canal curb '+x,[x,0,7.3],[end,.16,7.5],2),box('Back canal curb '+x,[x,0,13.5],[end,.16,13.7],2));
  parts.push(box('Rear damp wall '+x,[x,0,23.6],[end,1,24.2],1),box('Rear mineral wall '+x,[x,1,23.6],[end,8.5,24.2],0));
}
for(const side of [-1,1]){
  const x=side*42;
  parts.push(box('Side closure '+x,[side<0?x-.3:x,-1.4,-32],[side<0?x:x+.3,8.5,24.2],0));
}
const centers=[];for(let x=-36;x<=36;x+=6)centers.push(x);
for(const center of centers){
  for(const side of [-1,1]){
    const x=center+side*2.55;
    parts.push(box('Arcade founded plinth '+center+' '+side,[x-.45,0,18.1],[x+.45,.35,19.1],2),
      box('Arcade pier '+center+' '+side,[x-.4,.35,18.25],[x+.4,3,18.95],0));
  }
  for(let i=0;i<12;i++){
    const a=Math.PI*i/12,b=Math.PI*(i+1)/12;
    const p=[[center+Math.cos(a)*2.2,3+Math.sin(a)*1.3,18.25],
      [center+Math.cos(a)*2.55,3+Math.sin(a)*1.65,18.25],
      [center+Math.cos(b)*2.55,3+Math.sin(b)*1.65,18.25],
      [center+Math.cos(b)*2.2,3+Math.sin(b)*1.3,18.25]];
    parts.push({name:'Founded arch '+center+' segment '+i,material:i%4===0?2:0,
      vertices:[...p,...p.map(v=>[v[0],v[1],18.95])],faces});
  }
  parts.push(box('Arcade roof '+center,[center-3,4.65,18.25],[center+3,5,24],0));
}
const models={VeinsBattleBackdrop:parts};
module.exports={models};
if(require.main===module)authorModels(models,'BattleBackdropKit.json',process.argv.includes('--replace-battle')).catch(e=>{console.error(e);process.exitCode=1;});
