const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{PNG}=require('pngjs');
const {makeMesh,exportModels}=require('./atlantis-native-kit.cjs');
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Assets/Art/Environment/Chapter01/SaDomu'),evidence=process.argv[2];
if(!evidence)throw Error('Pass the durable evidence directory.');
const house=PNG.sync.read(fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/MariErmi/Textures/MariErmiHousePalette.png')));
const palette=new PNG({width:256,height:256}),tiles=[0,1,3,4,5,6,7,8];
for(let y=0;y<256;y++)for(let x=0;x<256;x++){
  const tile=tiles[Math.floor(x/64)+Math.floor(y/128)*4],sx=(tile%3)*128+(x%64)*2,sy=Math.floor(tile/3)*128+y%128;
  house.data.copy(palette.data,(y*256+x)*4,(sy*384+sx)*4,(sy*384+sx)*4+4);
}
const texture=PNG.sync.write(palette),faces=[[0,3,2,1],[4,5,6,7],[0,1,5,4],[1,2,6,5],[2,3,7,6],[3,0,4,7]];
let parts=[];
function box(name,a,b,color){const [x,y,z]=a,[X,Y,Z]=b;parts.push(makeMesh(name,[[x,y,z],[X,y,z],[X,Y,z],[x,Y,z],[x,y,Z],[X,y,Z],[X,Y,Z],[x,Y,Z]],faces,color));}
function project(){return{meta:{format_version:'5.0',model_format:'free',box_uv:false},name:'Sa domu interior',model_identifier:'',resolution:{width:256,height:256},elements:parts,
 outliner:parts.map(e=>e.uuid),textures:[{path:'',name:'SaDomuPalette.png',uuid:crypto.randomUUID(),id:'0',uv_width:256,uv_height:256,source:'data:image/png;base64,'+texture.toString('base64')} ]};}
const models=[];
box('Pavimento interno',[-1.5,-.18,-2],[7.5,0,6],6);
box('Soglia di servizio',[1.9,-.18,-7.8],[4.1,0,-2],7);
for(const x of[1.7,4.1])box('Fianco ingresso '+x,[x,0,-7.8],[x+.2,2.7,-2.2],1);
box('Porta esterna chiusa',[1.9,0,-7.9],[4.1,2.7,-7.8],2);
for(const side of[-1,1]){
 const x=side<0?-1.7:7.5;
 box('Parete laterale intonacata '+side,[x,.75,-2.2],[x+.2,3.2,6.2],1);
 for(let row=0;row<3;row++)for(let i=0;i<8;i++)box('Pietra basamento '+side+' '+row+' '+i,[x,row*.25,-2.2+i*1.05],[x+.2,(row+1)*.25-.008,-2.2+(i+1)*1.05-.012],0);
 box('Trave laterale '+side,[x-.02,3.18,-2.2],[x+.23,3.34,6.2],6);
}
box('Parete di fondo',[ -1.5,.75,6],[7.5,3.2,6.22],1);
for(let row=0;row<3;row++)for(let i=0;i<9;i++)box('Basamento fondo '+row+' '+i,[-1.5+i,row*.25,6],[-.512+i,(row+1)*.25-.008,6.22],0);
for(const [a,b]of[[-1.7,1.9],[4.1,7.7]]){
 box('Fronte intonacato '+a,[a,.75,-2.22],[b,3.2,-2],1);
 box('Basamento fronte '+a,[a,0,-2.22],[b,.75,-2],0);
}
box('Architrave ingresso',[1.86,2.38,-2.25],[4.14,3.2,-1.98],6);
for(const x of[1.9,3.95])box('Stipite ingresso '+x,[x,0,-2.3],[x+.15,2.45,-1.95],6);
for(const z of[-1.8,.65,3.1,5.8])box('Trave di copertura '+z,[-1.5,3.22,z],[7.5,3.36,z+.13],6);
box('Soffitto opaco',[-1.7,3.36,-2.25],[7.7,3.52,6.25],6);
box('Soffitto ingresso',[1.7,2.7,-7.9],[4.3,2.86,-2.2],6);
for(const x of[.1,4.65]){
 box('Imposta chiusa '+x,[x,1.15,5.91],[x+1.25,2.45,5.99],4);
 for(const y of[1.1,2.45])box('Cornice finestra '+x+' '+y,[x-.08,y,5.84],[x+1.33,y+.08,6],6);
 for(const xx of[x-.08,x+1.25])box('Montante finestra '+xx,[xx,1.1,5.84],[xx+.08,2.53,6],6);
}
models.push({name:'SaDomuInterior',project:project()});parts=[];
for(const x of[-.62,.52])for(const z of[-.9,.8])box('Piede letto '+x+' '+z,[x,0,z],[x+.1,.33,z+.1],6);
box('Telaio letto',[-.7,.26,-1],[.7,.37,1],2);
for(let i=0;i<8;i++)box('Asse giaciglio '+i,[-.65,.37,-.95+i*.24],[.65,.43,-.73+i*.24],6);
box('Stuoia',[-.62,.43,-.92],[.62,.52,.9],4);box('Cuscino',[-.52,.52,.48],[.52,.65,.82],1);
box('Testiera',[-.7,.35,.9],[.7,.88,1],6);
models.push({name:'SaDomuBed',project:project()});parts=[];
for(const x of[-1.15,1.03])for(const z of[-.45,.33])box('Gamba tavolo '+x+' '+z,[x,0,z],[x+.12,.8,z+.12],6);
for(let i=0;i<6;i++)box('Tavola '+i,[-1.3,.8,-.6+i*.2],[1.3,.92,-.412+i*.2],2);
box('Traverso',[-1.12,.25,-.06],[1.15,.36,.06],6);
models.push({name:'SaDomuTable',project:project()});
parts=[];
box('Palo segnavia',[-.08,0,-.08],[.08,2.1,.08],6);
const board=[[-.12,1.65],[1.98,1.65],[2.28,1.825],[1.98,2],[-.12,2]],v=[...board.map(p=>[p[0],p[1],-.06]),...board.map(p=>[p[0],p[1],.06])];
parts.push(makeMesh('Freccia in legno',v,[[0,4,3,2,1],[5,6,7,8,9],[0,1,6,5],[1,2,7,6],[2,3,8,7],[3,4,9,8],[4,0,5,9]],2));
models.push({name:'MariErmiRouteSign',project:project()});
parts=[];
for(const side of[-1,1]){
 const x=side*3.75;
 box('Pilastro cancello '+side,[x-.35,-.35,-.4],[x+.35,3.25,.4],0);
 box('Cappello pilastro '+side,[x-.42,3.25,-.46],[x+.42,3.42,.46],7);
}
for(let i=0;i<24;i++){
 const x=-3.48+i*.294;
 box('Asse cancello '+i,[x,.14,-.13],[x+.268,2.86,.13],2);
}
for(const side of[-1,1])for(const y of[.5,2.2]){
 const a=side<0?-3.5:.05,b=side<0?-.05:3.5;
 box('Traverso cancello '+side+' '+y,[a,y,-.19],[b,y+.18,-.135],6);
}
for(const x of[-.16,.09])box('Maniglia cancello '+x,[x,1.35,-.25],[x+.07,1.65,-.19],0);
box('Chiavistello',[-.42,1.12,-.27],[.42,1.22,-.19],0);
models.push({name:'MariErmiRouteGate',project:project()});parts=[];
box('Nucleo e fondazione del muro',[-2,-.35,-.25],[2,2.16,.25],0);
for(let row=0;row<8;row++)for(let i=-1;i<8;i++){
 const raw=-2+i*.5+(row%2)*.25,a=Math.max(-2,raw),b=Math.min(2,raw+.488);
 if(b>a)box('Pietra muro '+row+' '+i,[a,row*.27,-.28],[b,(row+1)*.27-.008,.28],0);
}
box('Copertina muro',[-2,2.16,-.33],[2,2.32,.33],7);
models.push({name:'MariErmiRoadWall',project:project()});parts=[];
box('Piastra lucerna',[-.13,-.25,-.025],[.13,.25,.025],0);
box('Sostegno lucerna',[-.035,-.14,-.25],[.035,-.08,0],6);
box('Base lucerna',[-.16,-.08,-.42],[.16,-.015,-.15],0);
box('Corpo lucerna',[-.1,-.015,-.36],[.1,.22,-.2],1);
box('Cappello lucerna',[-.15,.22,-.41],[.15,.28,-.15],0);
for(const x of[-.11,.08])box('Montante lucerna '+x,[x,-.015,-.37],[x+.03,.22,-.19],6);
models.push({name:'SaDomuWallLamp',project:project()});
(async()=>{
 const only=process.argv.find(v=>v.startsWith('--model='))?.slice(8);
 const selected=only?models.filter(m=>m.name===only):process.argv.includes('--refine')?models.filter(m=>['SaDomuInterior','MariErmiRouteGate','MariErmiRoadWall','SaDomuWallLamp'].includes(m.name)):models;
 const result=await exportModels(selected,folder,evidence,'SaDomuPalette.png');
 const previous=fs.existsSync(path.join(folder,'Interior.json'))?JSON.parse(fs.readFileSync(path.join(folder,'Interior.json'))).models:[];
 const merged=[...previous.filter(m=>!result.some(n=>n.name===m.name)),...result];
 fs.writeFileSync(path.join(folder,'Interior.json'),JSON.stringify({schema:'sa-domu-interior-c1-r29',models:merged,sourcePalette:'MariErmiHousePalette.png',cutawayCeiling:false,roomFootprint:[9,8],newGameplay:false},null,2));
 console.log(JSON.stringify(result,null,2));
})().catch(e=>{console.error(e);process.exitCode=1;});
