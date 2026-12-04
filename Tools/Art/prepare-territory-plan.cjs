const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto');
const root=path.resolve(__dirname,'../..');
const [d3Path,turfPath,fragment,evidence]=process.argv.slice(2);
if(!evidence)throw Error('Pass pinned d3/turf bundles, fragment path and durable evidence directory.');
const d3=require(path.resolve(d3Path)),turf=require(path.resolve(turfPath));
const folder=path.join(root,'Docs/Design/Territorio_1a1');
const read=f=>JSON.parse(fs.readFileSync(path.join(root,f)));
const plan=read('Docs/Design/Territorio_1a1/Pianta_01.json');
const catalog=read(plan.locationSource),base=read('Docs/Design/Cartografia/Sinis_Base_Geografica.geojson');
const local=read('Docs/Design/Crocevia/Territorio_Reale_01.geojson');
const land=base.features.find(f=>f.properties.kind==='land');
// Drop the explicitly schematic old pond; use the published OSM wetlands of the later local extract.
const water=base.features.filter(f=>f.properties.kind==='water'&&!/schematic/i.test(f.properties.name||''));
const wetlands=local.features.filter(f=>f.properties.kind==='wetland');
const geography={type:'FeatureCollection',features:[structuredClone(land),...structuredClone(water),...structuredClone(wetlands)]};
for(const feature of geography.features){
  const polygons=feature.geometry.type==='MultiPolygon'?feature.geometry.coordinates:[feature.geometry.coordinates];
  for(const rings of polygons)if(d3.geoArea({type:'Polygon',coordinates:rings})>Math.PI*2)rings.forEach(r=>r.reverse());
}
const earth=6371008.8;
const metric=d3.geoMercator().center(plan.origin).translate([0,0]).scale(earth*Math.cos(plan.metricLatitude*Math.PI/180));
const houseAnchor=plan.alphaNodes.find(n=>n.id==='D').at;
const houseOrigin=metric(houseAnchor);
const localGeo=(x,y)=>metric.invert([houseOrigin[0]+x,houseOrigin[1]-y]);
const polygon=(coordinates,properties)=>turf.polygon([[...coordinates,coordinates[0]]],properties);
const buffer=(feature,m)=>turf.buffer(feature,m/1000,{units:'kilometers',steps:16});
const cityAnchor=catalog.locations.find(l=>l.id==='atlantide');
const anchorMetric=metric([cityAnchor.lon,cityAnchor.lat]);
const cityMetric=[anchorMetric[0]+plan.atlantis.coreOffsetMetres[0],anchorMetric[1]-plan.atlantis.coreOffsetMetres[1]];
const cityGeo=(x,y)=>metric.invert([cityMetric[0]+x,cityMetric[1]-y]);
const maimoni=catalog.locations.find(l=>l.id===plan.atlantis.crossAxisReference);
const maimoniAt=[maimoni.lon,maimoni.lat],maimoniMetric=metric(maimoniAt);
const referenceLength=Math.hypot(cityMetric[0]-maimoniMetric[0],maimoniMetric[1]-cityMetric[1]);
const axisD=[(cityMetric[0]-maimoniMetric[0])/referenceLength,(maimoniMetric[1]-cityMetric[1])/referenceLength];
const axisCE=[-axisD[1],axisD[0]];
const satellites=plan.atlantis.satellites.map(s=>{const axis=s.axis==='DM'?axisD:axisCE;return {...s,east:axis[0]*s.side*s.nativeCentreDistance,north:axis[1]*s.side*s.nativeCentreDistance};});
const nativeMinX=Math.min(-plan.atlantis.nativeCoreRadius,...satellites.map(s=>s.east-s.radius));
const nativeMaxX=Math.max(plan.atlantis.nativeCoreRadius,...satellites.map(s=>s.east+s.radius));
const cityScale=plan.atlantis.targetWidthMetres/(nativeMaxX-nativeMinX);
const coreRadius=plan.atlantis.nativeCoreRadius*cityScale;
const circle=(x,y,r,properties)=>polygon(Array.from({length:96},(_,i)=>cityGeo(x+r*Math.cos(i*Math.PI/48),y+r*Math.sin(i*Math.PI/48))),properties);
const cityBodies=[circle(0,0,coreRadius,{id:'A',name:plan.atlantis.coreName,kind:'city_platform'})];
const cityOutlines=[circle(0,0,plan.atlantis.nativeInnerRadius*cityScale,{id:'B',name:plan.atlantis.innerName,kind:'internal_zone_boundary'})];
const roofOpenings=[];
const regions=[{id:'city-A',code:'A',name:plan.atlantis.coreName,at:cityGeo(0,-coreRadius*.87),detail:plan.atlantis.coreDetail},
  {id:'city-B',code:'B',name:plan.atlantis.innerName,at:cityGeo(0,0),detail:plan.atlantis.innerDetail}];
for(const s of satellites){
  const body=circle(s.east*cityScale,s.north*cityScale,s.radius*cityScale,{id:s.id,name:s.name,kind:'city_platform'});
  if(s.roofOpeningRadius)roofOpenings.push(circle(s.east*cityScale,s.north*cityScale,s.roofOpeningRadius*cityScale,{id:s.id,name:'Apertura per la luce sul tetto',kind:'roof_opening_not_ground_water'}));
  cityBodies.push(body);
  regions.push({id:'city-'+s.id,code:s.id,name:s.name,at:cityGeo(s.east*cityScale,s.north*cityScale),detail:s.detail});
}
const cityCore=cityGeo(0,0),cityGate=cityGeo(-axisD[0]*coreRadius,-axisD[1]*coreRadius);
const cabras=water.find(w=>/Cabras/.test(w.properties.name||''));
let landing;
for(let travelled=0;travelled<referenceLength-coreRadius;travelled+=20){
  const remaining=referenceLength-travelled,p=cityGeo(-axisD[0]*remaining,-axisD[1]*remaining);
  if(turf.booleanPointInPolygon(p,cabras)){const bankDistance=remaining+40;landing=cityGeo(-axisD[0]*bankDistance,-axisD[1]*bankDistance);break;}
}
if(!landing)throw Error('No lagoon entry found on the Maimoni-Arena axis.');
const causewayLines=[
  turf.lineString([landing,cityGate],{id:'southwest',name:'Ponte da Maimoni, opposto a D'})
];
for(const s of satellites){
  const length=Math.hypot(s.east,s.north),ux=s.east/length,uy=s.north/length;
  causewayLines.push(turf.lineString([cityGeo(ux*coreRadius,uy*coreRadius),cityGeo((s.east-ux*s.radius)*cityScale,(s.north-uy*s.radius)*cityScale)],{id:s.id+'_connector'}));
}
const causeways=causewayLines.map(line=>({...buffer(line,plan.atlantis.bridgeWidthMetres/2),properties:line.properties}));
const urbanFootprint=turf.union(turf.featureCollection(cityBodies));
const beyondCurrentLagoon=turf.difference(turf.featureCollection([urbanFootprint,cabras]));
if(beyondCurrentLagoon)beyondCurrentLagoon.properties={kind:'outside_current_lagoon',status:'shore_adaptation_to_review_not_implemented'};
// Adapt only the fictional city basin; retain the published shoreline as a separate reference.
const expansionParts=[...cityBodies.map(f=>buffer(f,plan.lagoon.platformClearanceMetres)),
  ...causewayLines.slice(1).map(f=>buffer(f,plan.lagoon.connectorWaterHalfWidthMetres))];
const expansion=turf.union(turf.featureCollection(expansionParts));
const roundedExpansion=buffer(buffer(expansion,plan.lagoon.shoreSmoothingMetres),-plan.lagoon.shoreSmoothingMetres);
let lagoonExtent=turf.union(turf.featureCollection([cabras,roundedExpansion]));
const remainingWaters=[...water.filter(f=>f!==cabras),...wetlands].flatMap(f=>turf.flatten(f).features);
const absorbedWaters=[];
let joined=true;
while(joined){
  joined=false;
  for(let i=remainingWaters.length-1;i>=0;i--){
    const f=remainingWaters[i],overlap=turf.intersect(turf.featureCollection([lagoonExtent,f]));
    if(!overlap||turf.area(overlap)<1)continue;
    lagoonExtent=turf.union(turf.featureCollection([lagoonExtent,f]));
    absorbedWaters.push(f);remainingWaters.splice(i,1);joined=true;
  }
}
lagoonExtent.properties={kind:'authored_lagoon_extent',status:plan.lagoon.status,name:'Laguna di Atlantide (proposta)'};
// Platform disks are islands; bridge decks are not dams and must not split the surface water.
const lagoonWater=turf.difference(turf.featureCollection([lagoonExtent,urbanFootprint]));
lagoonWater.properties={kind:'authored_lagoon_water',status:plan.lagoon.status,name:'Acqua continua fra le piattaforme'};
const originalBasin=turf.union(turf.featureCollection([cabras,...absorbedWaters]));
const lagoonExpansion=turf.difference(turf.featureCollection([lagoonExtent,originalBasin]));
lagoonExpansion.properties={kind:'proposed_basin_expansion',status:plan.lagoon.status};
// The current revision forks west of the C bridge, without the rejected r5 moat.
const waterStep=plan.waterRevision;
let hydrology=null;
if(waterStep?.active){
  const exposed=turf.flatten(turf.difference(turf.featureCollection([cabras,urbanFootprint]))).features;
  const lowerBasin=exposed.reduce((largest,f)=>turf.area(f)>turf.area(largest)?f:largest);
  const northernSource=exposed.find(f=>turf.bbox(f)[1]>cityCore[1]);
  if(!northernSource)throw Error('Missing exposed northern Cabras fragment.');
  const separated=turf.difference(turf.featureCollection([northernSource,buffer(cityBodies[0],waterStep.upperPondSouthernClearanceMetres)]));
  const upperPond=turf.transformTranslate(buffer(buffer(separated,25),-25),waterStep.upperPondNorthShiftMetres,0,{units:'meters'});
  upperPond.properties={id:'north_pond',name:'Stagnetto superiore (proposta)',kind:'water',status:waterStep.status};
  lowerBasin.properties={...cabras.properties,id:'south_basin',status:'unchanged_exposed_southern_basin'};
  const sourceRiver=water.find(f=>f.properties.name==='Rio Mare Foghe');
  const upstream=turf.intersect(turf.featureCollection([sourceRiver,turf.bboxPolygon([8.574,39.97,8.61,40.02])]));
  upstream.properties={...sourceRiver.properties,id:'preserved_upstream'};
  const interior=f=>turf.pointOnFeature(buffer(f,-25)||f).geometry.coordinates;
  const west=waterStep.westernPondNames.map(name=>{
    const source=[...water,...wetlands].find(f=>f.properties.name===name);
    if(!source)throw Error('Missing western pond: '+name);
    return turf.difference(turf.featureCollection([source,urbanFootprint]));
  });
  const upperAt=interior(upperPond),westPoints=west.map(interior);
  const course=(id,name,coordinates,width)=>{
    const curve=coordinates.length===2?turf.lineString(coordinates):turf.simplify(turf.bezierSpline(turf.lineString(coordinates),{resolution:10000,sharpness:.35}),{tolerance:.00002,highQuality:true});
    curve.properties={id,name,kind:'proposed_watercourse',widthMetres:width,status:waterStep.status};
    const surface=buffer(curve,width/2);surface.properties={...curve.properties,kind:'water'};
    return {line:curve,surface};
  };
  const courses=[
    course('north_river','Fiume a nord di D',[interior(upstream),...waterStep.northernRiverWaypoints,upperAt],waterStep.riverWidthMetres),
    course('upper_fork','Stagnetto superiore fino alla biforcazione dopo C',[upperAt,...waterStep.upperToForkWaypoints,waterStep.forkAt],waterStep.streamWidthMetres),
    course('left_branch','Ramo verso lo stagnetto piu a sinistra',[waterStep.forkAt,...waterStep.leftBranchWaypoints,westPoints[0]],waterStep.streamWidthMetres),
    course('lower_branch','Ramo verso i bacini inferiori e O',[waterStep.forkAt,...waterStep.lowerBranchWaypoints,...westPoints.slice(1)],waterStep.streamWidthMetres),
    course('o_south','Collegamento diretto da O allo stagno meridionale',[westPoints[3],waterStep.southBasinEndpoint],waterStep.streamWidthMetres)
  ];
  const network=turf.union(turf.featureCollection([lowerBasin,upperPond,upstream,...west,...courses.map(c=>c.surface)]));
  const replacedNames=['Rio Mare Foghe',cabras.properties.name,...waterStep.removedWesternPondNames];
  const projectGeography={type:'FeatureCollection',features:[...geography.features.filter(f=>!replacedNames.includes(f.properties.name)),lowerBasin,upperPond,upstream,...courses.map(c=>c.surface)]};
  hydrology={status:waterStep.status,projectGeography,upperPond,lowerBasin,courses:courses.map(c=>c.line),network,forkAt:waterStep.forkAt,removedPondNames:waterStep.removedWesternPondNames,
    regions:[{id:'water-north',code:'S',name:'Stagnetto superiore',at:upperAt,detail:'Spostamento verso nord proposto: 700 m. Bordo sud chiuso; collegamento allo stagno meridionale solo attraverso i piccoli bacini occidentali.'},
      {id:'water-west',code:'O',name:'Piccoli bacini occidentali',at:westPoints[3],detail:'Da O il corso raggiunge direttamente lo stagno meridionale. Eliminati i tre laghetti fra O e B; dopo il ponte di C il fiume si divide fra lo stagnetto a sinistra e i bacini inferiori.'}]};
}
const routes=catalog.routes.map(original=>{
  const override=plan.routeOverrides.find(r=>r.id===original.id);if(!override)return original;
  return {...original,coordinates:[maimoniAt,landing,cityGate],approval:override.status};
});
function dry(feature){
  let result=turf.intersect(turf.featureCollection([feature,land]));
  if(!result)return null;
  result=turf.difference(turf.featureCollection([result,...water,...wetlands]));
  return result;
}
const alphaLine=turf.lineString(plan.alphaRoute);
const node=id=>plan.alphaNodes.find(n=>n.id===id);
const branches=['E','F'].map(id=>turf.lineString([node('C').at,node(id).at],{id}));
const areas=[buffer(alphaLine,plan.playableHalfWidthMetres),...branches.map(b=>buffer(b,60)),
  ...Object.entries(plan.pocketRadiiMetres).map(([id,r])=>buffer(turf.point(node(id).at),r))];
const fullEnvelope=turf.union(turf.featureCollection(areas));
const playable=turf.difference(turf.featureCollection([dry(fullEnvelope),urbanFootprint]));playable.properties={kind:'alpha_envelope',status:'proposal_not_final_collision_boundary'};
const outer=buffer(fullEnvelope,plan.screenBandDepthMetres);
const screen=turf.difference(turf.featureCollection([dry(turf.difference(turf.featureCollection([outer,fullEnvelope]))),urbanFootprint]));
screen.properties={kind:'visual_and_physical_screen',status:'authored_forest_proposal_not_existing_vegetation',depthMetres:plan.screenBandDepthMetres};
const houses=plan.micro.houses.map(h=>polygon([
  localGeo(h.east-h.width/2,h.north-h.depth/2),localGeo(h.east+h.width/2,h.north-h.depth/2),
  localGeo(h.east+h.width/2,h.north+h.depth/2),localGeo(h.east-h.width/2,h.north+h.depth/2)
],{...h,kind:'house_footprint'}));
const innerScreen=plan.micro.screenInnerMetres;
const outerScreen=plan.micro.screenOuterMetres;
const microBelt=dry(turf.difference(turf.featureCollection([
  polygon(outerScreen.map(p=>localGeo(...p))),polygon(innerScreen.map(p=>localGeo(...p)))
])));
// Leave the east approach and the western sea view open; the side screens have real depth.
const openings=turf.union(turf.featureCollection([
  polygon([localGeo(0,-10),localGeo(145,-20),localGeo(145,20),localGeo(0,10)]),
  polygon([localGeo(0,-10),localGeo(-110,-45),localGeo(-110,45),localGeo(0,10)])
]));
const microScreen=turf.difference(turf.featureCollection([microBelt,openings]));
microScreen.properties={kind:'micro_screen',status:'proposal'};
for(const feature of [playable,screen,microScreen,...houses,...cityBodies,...cityOutlines,...roofOpenings,...causeways,beyondCurrentLagoon,lagoonExtent,lagoonWater,lagoonExpansion,...(hydrology?[...hydrology.projectGeography.features.filter(f=>f.properties.id),hydrology.network]:[])].filter(Boolean)){
  const polygons=feature.geometry.type==='MultiPolygon'?feature.geometry.coordinates:[feature.geometry.coordinates];
  for(const rings of polygons)if(d3.geoArea({type:'Polygon',coordinates:rings})>Math.PI*2)rings.forEach(r=>r.reverse());
}
const routeLength=coordinates=>coordinates.slice(1).reduce((s,p,i)=>s+d3.geoDistance(coordinates[i],p)*earth,0);
const locations=plan.preserveLocations.map((id,i)=>{
  const p=catalog.locations.find(l=>l.id===id);if(!p)throw Error('Missing approved anchor '+id);
  return {id:p.id,number:i+1,name:p.name,at:[p.lon,p.lat],kind:p.kind,status:p.status,
    note:id==='agartha'?'Accesso presso Santa Cristina; la citt\u00e0 sotterranea \u00e8 un interno separato.':
      id==='malu_entu'?'Isola di Mal di Ventre; posizione narrativa gi\u00e0 concordata.':
      id==='atlantide'?'Larghezza concordata: 8 km. D e ponte da Maimoni sullo stesso asse; C-E sull\u2019asse perpendicolare. Primo ritocco proposto: fiume a nord di D, stagnetto superiore e collegamenti attraverso i piccoli bacini occidentali.':
      id==='ft_sa_domu'?'Arrivo diretto dopo l\u2019ellissi dalla riva. Villaggio abbandonato; scelta della casa durante una scena narrativa.':'Ancoraggio del gioco conservato, non ingresso di un edificio reale.'};
});
const [xmin,ymax]=metric([plan.bounds[0],plan.bounds[1]]),[xmax,ymin]=metric([plan.bounds[2],plan.bounds[3]]);
const metricInfo={projection:'Local Mercator, latitude 40 N, metres; not a cadastral UTM/DEM survey',
  metresPerRealMetre:1,oldTraversalCompressionRemoved:true,widthMetres:xmax-xmin,heightMetres:ymax-ymin,
  narrativeSeparationMetres:routeLength([node('A').at,node('D').at]),localVillagePathMetres:routeLength(plan.alphaRoute),
  crossroadsToHousesMetres:routeLength([node('C').at,node('D').at]),
  shoreSightlineMetres:routeLength([node('A').at,cityCore]),
  alphaAreaSquareKilometres:turf.area(playable)/1e6,
  routes:routes.map(r=>({id:r.id,metres:routeLength(r.coordinates)}))};
const cityExtent=turf.bbox(turf.featureCollection(cityBodies)),citySW=metric(cityExtent.slice(0,2)),cityNE=metric(cityExtent.slice(2));
metricInfo.atlantis={coreDiameterMetres:coreRadius*2,innerDiameterMetres:plan.atlantis.nativeInnerRadius*cityScale*2,widthMetres:cityNE[0]-citySW[0],depthMetres:citySW[1]-cityNE[1],
  urbanAreaSquareKilometres:turf.area(urbanFootprint)/1e6,beyondCurrentLagoonSquareKilometres:beyondCurrentLagoon?turf.area(beyondCurrentLagoon)/1e6:0,
  shoreClearanceMetres:Math.min(Math.hypot(...metric(node('A').at).map((v,i)=>v-cityMetric[i]))-coreRadius,...satellites.map(s=>{const a=metric(node('A').at),b=metric(cityGeo(s.east*cityScale,s.north*cityScale));return Math.hypot(a[0]-b[0],a[1]-b[1])-s.radius*cityScale;})),
  satelliteGapsMetres:satellites.map(s=>({id:s.id,metres:(Math.hypot(s.east,s.north)-plan.atlantis.nativeCoreRadius-s.radius)*cityScale})),
  status:plan.atlantis.status,core:cityCore,catalogAnchor:[cityAnchor.lon,cityAnchor.lat],southwestGate:cityGate,southwestBridgeMetres:routeLength(causewayLines[0].geometry.coordinates)};
metricInfo.lagoon={status:plan.lagoon.status,active:plan.lagoon.active===true,currentShape:plan.lagoon.active?'adapted_proposal':'original_published_shore',originalCabrasSquareKilometres:turf.area(cabras)/1e6,
  adaptedBasinSquareKilometres:turf.area(lagoonExtent)/1e6,visibleWaterSquareKilometres:turf.area(lagoonWater)/1e6,
  addedBasinSquareKilometres:turf.area(lagoonExpansion)/1e6,
  connectedWaterComponents:turf.flatten(lagoonWater).features.length,
  absorbedWaterNames:[...new Set(absorbedWaters.map(f=>f.properties.name||'Zona umida senza nome'))]};
if(hydrology)metricInfo.waterRevision={status:waterStep.status,upperPondNorthShiftMetres:waterStep.upperPondNorthShiftMetres,
  upperPondAreaSquareMetres:turf.area(hydrology.upperPond),southernBasinAreaSquareMetres:turf.area(hydrology.lowerBasin),
  connectedNetworkComponents:turf.flatten(hydrology.network).features.length,
  courses:hydrology.courses.map(line=>({id:line.properties.id,metres:routeLength(line.geometry.coordinates),widthMetres:line.properties.widthMetres}))};
const micro={bounds:[...localGeo(plan.micro.extentMetres[0],plan.micro.extentMetres[1]),...localGeo(plan.micro.extentMetres[2],plan.micro.extentMetres[3])],
  houses,screen:microScreen,approach:turf.lineString([localGeo(145,0),localGeo(22,0),localGeo(4,0)]),
  actor:{at:localGeo(20,5),bodyRadiusMetres:.3},origin:houseAnchor};
const satelliteAt=id=>{const s=satellites.find(s=>s.id===id);return cityGeo(s.east*cityScale,s.north*cityScale);};
const axes=[turf.lineString([maimoniAt,satelliteAt('D')],{id:'DM'}),turf.lineString([satelliteAt('C'),satelliteAt('E')],{id:'CE'})];
const payload={plan,geography,hydrology,locations,routes,atlantis:{bodies:cityBodies,outlines:cityOutlines,roofOpenings,regions,beyondCurrentLagoon,causeways,axes,gate:cityGate,core:cityCore,
  lagoon:plan.lagoon.active?{extent:lagoonExtent,water:lagoonWater,expansion:lagoonExpansion}:null},alpha:{playable,screen,route:alphaLine,branches,
  sightline:turf.lineString([node('A').at,cityCore])},micro,metrics:metricInfo};
const geometry={type:'FeatureCollection',features:geography.features,
  attribution:'OpenStreetMap contributors, ODbL; Natural Earth public domain. Derived from the documented project extracts.',
  note:'Planning basemap, mixed detail and generalized southern coastline; no measured elevation. Exact local terrain and cadastral boundaries are not certified.'};
fs.writeFileSync(path.join(folder,'Geografia_01.geojson'),JSON.stringify(geometry)+'\n');
fs.writeFileSync(path.join(folder,'Atlantide_8km_Croce.geojson'),JSON.stringify({type:'FeatureCollection',status:plan.atlantis.status,
  note:'Horizontal planning only. Roof opening D is not ground-level water. Hatching identifies current lagoon conflicts, not a new shoreline.',
  features:[...cityBodies,...cityOutlines,...roofOpenings,...causeways.map(f=>({...f,properties:{...f.properties,kind:'proposed_bridge'}})),...axes,beyondCurrentLagoon].filter(Boolean)})+'\n');
fs.writeFileSync(path.join(folder,'Laguna_Atlantide_Proposta.geojson'),JSON.stringify({type:'FeatureCollection',status:plan.lagoon.status,active:plan.lagoon.active===true,
  attribution:geometry.attribution,note:'Historical r5 adaptation rejected by the author, not the current plan. Original published shore restored. Do not use this geometry for Unity.',
  features:[lagoonExtent,lagoonWater,lagoonExpansion]})+'\n');
if(hydrology)fs.writeFileSync(path.join(folder,waterStep.exportFile),JSON.stringify({type:'FeatureCollection',status:waterStep.status,
  attribution:geometry.attribution,note:'Authored proposal: fork downstream of C, three ponds between O and B removed, direct O-south connection. Original source geography, city and R unchanged; no automatic lagoon expansion or Unity changes.',
  features:hydrology.projectGeography.features.filter(f=>f.properties.id).concat(hydrology.courses)})+'\n');
fs.writeFileSync(path.join(folder,'Misure_01.json'),JSON.stringify(metricInfo,null,2)+'\n');
let html=fs.readFileSync(fragment,'utf8');
html=html.replace(/(<script type="application\/json" id="sinis-one-data">)[\s\S]*?(<\/script>)/,(_,a,b)=>a+JSON.stringify(payload).replace(/<\//g,'<\\/')+b);
if(Buffer.byteLength(html)>1000000)throw Error('Inline visualization exceeds size budget.');
fs.writeFileSync(fragment,html);
const waterNames=water.map(f=>f.properties.name).filter(Boolean);
const alphaSamples=Array.from({length:Math.floor(turf.length(alphaLine,{units:'meters'})/20)+1},(_,i)=>turf.along(alphaLine,i*20,{units:'meters'}));
const approach=turf.lineString([maimoniAt,landing]),approachSamples=Array.from({length:Math.floor(turf.length(approach,{units:'meters'})/20)+1},(_,i)=>turf.along(approach,i*20,{units:'meters'}));
const maimoniLine=turf.lineString(routes.find(r=>r.id==='maimoni_atlantide').coordinates);
const routeIntersections=turf.lineIntersect(maimoniLine,alphaLine).features.length;
const cityRouteSamples=Array.from({length:Math.floor(turf.length(maimoniLine,{units:'meters'})/20)+1},(_,i)=>turf.along(maimoniLine,i*20,{units:'meters'}));
const metricCentre=feature=>{const points=feature.geometry.coordinates[0].map(metric);return [0,1].map(i=>(Math.min(...points.map(p=>p[i]))+Math.max(...points.map(p=>p[i])))/2);};
const coreCentre=metricCentre(cityBodies[0]),innerCentre=metricCentre(cityOutlines[0]);
const axisError=(at,axis)=>{const p=metric(at),x=p[0]-cityMetric[0],y=cityMetric[1]-p[1];return Math.abs(x*axis[1]-y*axis[0]);};
const bridgeWaterChecks=causewayLines.slice(1).map(line=>({id:line.properties.id,
  allInteriorSamplesWet:Array.from({length:9},(_,i)=>turf.along(line,turf.length(line)*(i+1)/10)).every(p=>turf.booleanPointInPolygon(p,lagoonWater,{ignoreBoundary:true}))}));
const lagoonChecks={oneConnectedWaterBody:metricInfo.lagoon.connectedWaterComponents===1,
  shorePositionPreserved:JSON.stringify(node('A').at)==='[8.4663331,39.9368378]',
  shoreNotFlooded:!turf.booleanPointInPolygon(node('A').at,lagoonWater,{ignoreBoundary:true}),
  housesNotFlooded:houses.every(h=>!turf.booleanIntersects(h,lagoonWater)),
  otherLandAnchorsNotFlooded:locations.filter(p=>p.id!=='atlantide').every(p=>!turf.booleanPointInPolygon(p.at,lagoonWater)),
  maimoniApproachNotFlooded:approachSamples.every(p=>!turf.booleanPointInPolygon(p,lagoonWater,{ignoreBoundary:true})),
  villageEnvelopeNotFlooded:!turf.booleanIntersects(playable,lagoonWater),
  platformWaterOverlapSquareMetres:turf.area(turf.intersect(turf.featureCollection([urbanFootprint,lagoonWater]))||turf.featureCollection([])),
  waterBelowInternalBridges:bridgeWaterChecks,
  unrelatedRegionalPondsPreserved:['Sale','Mistras','Benas'].every(name=>water.filter(f=>(f.properties.name||'').includes(name)).every(f=>!turf.booleanIntersects(f,lagoonExtent)))};
let waterRevisionChecks=null;
if(hydrology){
  const arenaBounds=turf.bbox(cityBodies.find(f=>f.properties.id==='D'));
  const courseSurfaces=hydrology.projectGeography.features.filter(f=>f.properties.kind==='water'&&f.properties.widthMetres);
  const newWater=turf.union(turf.featureCollection(courseSurfaces));
  const overlap=turf.intersect(turf.featureCollection([newWater,urbanFootprint]));
  const main=turf.flatten(turf.difference(turf.featureCollection([cabras,urbanFootprint]))).features.reduce((a,b)=>turf.area(a)>turf.area(b)?a:b);
  const byId=id=>hydrology.courses.find(f=>f.properties.id===id);
  const cBridge=causeways.find(f=>f.properties.id==='C_connector');
  const sourceReplacements=['Rio Mare Foghe',cabras.properties.name,...waterStep.removedWesternPondNames];
  waterRevisionChecks={fiveCourseSegments:hydrology.courses.length===5,
    oneConnectedNetwork:turf.flatten(hydrology.network).features.length===1,
    newWaterOnPlatformsSquareMetres:overlap?turf.area(overlap):0,
    riverNorthOfArena:hydrology.courses[0].geometry.coordinates.filter(p=>p[0]>=arenaBounds[0]&&p[0]<=arenaBounds[2]).every(p=>p[1]>arenaBounds[3]),
    upperPondSeparatedFromLowerBasin:turf.booleanDisjoint(hydrology.upperPond,hydrology.lowerBasin),
    lowerBasinUnchanged:turf.booleanEqual(turf.feature(main.geometry),turf.feature(hydrology.lowerBasin.geometry)),
    shoreNotFlooded:!turf.booleanPointInPolygon(node('A').at,newWater),
    dryMaimoniApproach:approachSamples.every(p=>!turf.booleanPointInPolygon(p,newWater)),
    otherLandAnchorsDry:locations.filter(p=>p.id!=='atlantide').every(p=>!turf.booleanPointInPolygon(p.at,newWater)),
    villageNotFlooded:!turf.booleanIntersects(playable,newWater),
    removedPondsAbsent:waterStep.removedWesternPondNames.every(name=>!hydrology.projectGeography.features.some(f=>f.properties.name===name)),
    removedPondsStillInOriginal:waterStep.removedWesternPondNames.every(name=>geography.features.some(f=>f.properties.name===name)),
    directOSouthSegment:byId('o_south').geometry.coordinates.length===2,
    forkOutsideBridge:!turf.booleanPointInPolygon(waterStep.forkAt,cBridge),
    incomingCoursePassesUnderC:turf.lineIntersect(byId('upper_fork'),turf.polygonToLine(cBridge)).features.length===2,
    twoBranchesStartAtFork:['left_branch','lower_branch'].every(id=>JSON.stringify(byId(id).geometry.coordinates[0])===JSON.stringify(waterStep.forkAt)),
    branchesDoNotRecrossC:['left_branch','lower_branch'].every(id=>turf.lineIntersect(byId(id),turf.polygonToLine(cBridge)).features.length===0),
    untouchedOtherSourceWaters:geography.features.filter(f=>!sourceReplacements.includes(f.properties.name)).every(f=>hydrology.projectGeography.features.includes(f))};
}
const report={locations:locations.length,routes:catalog.routes.length,geographicFeatures:geography.features.length,
  fragmentBytes:Buffer.byteLength(html),metricInfo,waterNames,
  preservedAnchors:locations.every(p=>{const original=catalog.locations.find(l=>l.id===p.id);return p.at[0]===original.lon&&p.at[1]===original.lat;}),
  housesOnDryLand:houses.every(h=>turf.booleanWithin(h,land)&&![...water,...wetlands].some(w=>turf.booleanIntersects(h,w))),
  alphaNodesInMappedWater:plan.alphaNodes.filter(n=>[...water,...wetlands].some(w=>turf.booleanPointInPolygon(n.at,w,{ignoreBoundary:true}))).map(n=>n.id),
  alphaRouteSamples:{stepMetres:20,count:alphaSamples.length,
    outsideMappedLand:alphaSamples.filter(p=>!turf.booleanPointInPolygon(p,land)).length,
    insideMappedWater:alphaSamples.filter(p=>[...water,...wetlands].some(w=>turf.booleanPointInPolygon(p,w,{ignoreBoundary:true}))).length},
  artwork:{file:plan.atlantis.artwork,sha256:crypto.createHash('sha256').update(fs.readFileSync(plan.atlantis.artwork)).digest('hex'),dimensionsStatus:plan.atlantis.status},
  unchangedOtherRoutes:routes.filter(r=>r.id!=='maimoni_atlantide').every(r=>JSON.stringify(r)===JSON.stringify(catalog.routes.find(c=>c.id===r.id))),
  cityBodies:cityBodies.length,architecturalCauseways:causewayLines.length-3,internalConnectors:3,
  crossAxes:{maimoniArenaErrorMetres:Math.max(axisError(maimoniAt,axisD),axisError(landing,axisD),axisError(cityGate,axisD),axisError(satelliteAt('D'),axisD)),
    cellsWarehouseErrorMetres:Math.max(axisError(satelliteAt('C'),axisCE),axisError(satelliteAt('E'),axisCE)),perpendicularDot:Math.abs(axisD[0]*axisCE[0]+axisD[1]*axisCE[1])},
  narrative:{...plan.narrativeTransition,shoreNotInPlayableEnvelope:!turf.booleanPointInPolygon(node('A').at,playable),longWalkRetired:plan.alphaRoute.length===2&&plan.pocketRadiiMetres.A===undefined},
  exactWidthWithinOneCentimetre:Math.abs(metricInfo.atlantis.widthMetres-plan.atlantis.targetWidthMetres)<.01,
  concentricCore:Math.hypot(coreCentre[0]-innerCentre[0],coreCentre[1]-innerCentre[1])<1e-6,
  satellitesSeparated:metricInfo.atlantis.satelliteGapsMetres.every(s=>s.metres>0),
  singleRoofOpening:roofOpenings.length===1&&roofOpenings[0].properties.id==='D',
  shoreOutsideCity:!turf.booleanPointInPolygon(node('A').at,urbanFootprint),
  shoreBelowAccessBridge:node('A').at[1]<Math.min(...causewayLines[0].geometry.coordinates.map(p=>p[1])),
  maimoniApproachSamples:{stepMetres:20,count:approachSamples.length,insideMappedWater:approachSamples.filter(p=>[...water,...wetlands].some(w=>turf.booleanPointInPolygon(p,w,{ignoreBoundary:true}))).length},
  newRouteIntersectionsWithAlpha:routeIntersections,
  sampledRouteSeparationMetres:Math.min(...cityRouteSamples.map(p=>turf.pointToLineDistance(p,alphaLine,{units:'meters'}))),
  lagoonChecks,waterRevisionChecks,noUnityChanges:true,sources:[
    'Docs/Design/Cartografia/Sinis_Base_Geografica.geojson','Docs/Design/Crocevia/Territorio_Reale_01.geojson',plan.locationSource
  ].map(f=>({file:f,sha256:crypto.createHash('sha256').update(fs.readFileSync(path.join(root,f))).digest('hex')}))};
fs.writeFileSync(path.join(evidence,'GeometryChecks.json'),JSON.stringify(report,null,2));
console.log(JSON.stringify(report));
if(!report.preservedAnchors||!report.housesOnDryLand||report.alphaNodesInMappedWater.length||report.alphaRouteSamples.outsideMappedLand||report.alphaRouteSamples.insideMappedWater||!report.unchangedOtherRoutes||routeIntersections||report.maimoniApproachSamples.insideMappedWater||!report.exactWidthWithinOneCentimetre||!report.concentricCore||!report.satellitesSeparated||!report.singleRoofOpening||!report.shoreOutsideCity||!report.shoreBelowAccessBridge||report.crossAxes.maimoniArenaErrorMetres>.01||report.crossAxes.cellsWarehouseErrorMetres>.01||report.crossAxes.perpendicularDot>1e-10||!report.narrative.shoreNotInPlayableEnvelope||!report.narrative.longWalkRetired)process.exitCode=1;
if(!lagoonChecks.oneConnectedWaterBody||!lagoonChecks.shorePositionPreserved||!lagoonChecks.shoreNotFlooded||!lagoonChecks.housesNotFlooded||!lagoonChecks.otherLandAnchorsNotFlooded||!lagoonChecks.maimoniApproachNotFlooded||!lagoonChecks.villageEnvelopeNotFlooded||lagoonChecks.platformWaterOverlapSquareMetres>1||!bridgeWaterChecks.every(c=>c.allInteriorSamplesWet)||!lagoonChecks.unrelatedRegionalPondsPreserved)process.exitCode=1;
if(waterRevisionChecks&&(waterRevisionChecks.newWaterOnPlatformsSquareMetres>1||Object.entries(waterRevisionChecks).some(([key,value])=>key!=='newWaterOnPlatformsSquareMetres'&&!value)))process.exitCode=1;
