const fs=require('node:fs'),path=require('node:path'),crypto=require('node:crypto'),{execFileSync}=require('node:child_process');
process.on('uncaughtException',error=>{console.error(error.stack);process.exit(1);});
const root=path.resolve(__dirname,'../..'),folder=path.join(root,'Docs/Design/Territorio_1a1');
const [d3Path,turfPath,baseFragment,fragment,python,demDir,evidence]=process.argv.slice(2);
if(!evidence)throw Error('Pass pinned D3/Turf, approved-base fragment, output fragment, GIS Python, DEM folder and evidence folder.');
const d3=require(path.resolve(d3Path)),turf=require(path.resolve(turfPath));
const config=JSON.parse(fs.readFileSync(path.join(folder,'Tre_Piante_09.json')));
const baseHtml=fs.readFileSync(baseFragment,'utf8');
const base=JSON.parse(baseHtml.match(/<script type="application\/json" id="sinis-one-data">([\s\S]*?)<\/script>/)[1]);
if(base.plan.schema!=='sinis-1to1-plan-r8')throw Error('The three plans must use the accepted r8 water network.');
const earth=6371008.8,metric=d3.geoMercator().center(base.plan.origin).translate([0,0]).scale(earth*Math.cos(40*Math.PI/180));
const buffer=(f,m)=>turf.buffer(f,m/1000,{units:'kilometers',steps:12});
const fc=features=>turf.featureCollection(features.filter(Boolean));
const norm=f=>{
  if(!f||!['Polygon','MultiPolygon'].includes(f.geometry.type))return f;
  const polygons=f.geometry.type==='MultiPolygon'?f.geometry.coordinates:[f.geometry.coordinates];
  for(const rings of polygons)if(d3.geoArea({type:'Polygon',coordinates:rings})>Math.PI*2)rings.forEach(r=>r.reverse());
  return f;
};
const rectangle=(geo,x0,y0,x1,y1,properties)=>turf.polygon([[geo(x0,y0),geo(x1,y0),geo(x1,y1),geo(x0,y1),geo(x0,y0)]],properties);
const reference=base.geography,geography=base.hydrology.projectGeography;
const land=reference.features.find(f=>f.properties.kind==='land'),waters=geography.features.filter(f=>f.properties.kind!=='land');
const rivaAt=base.plan.alphaNodes.find(n=>n.id==='A').at,home=base.locations.find(n=>n.id===config.village.anchorId);
const homeM=metric(home.at),rivaM=metric(rivaAt);
const homeGeo=(east,north)=>metric.invert([homeM[0]+east,homeM[1]-north]);
const shoreRing=turf.lineString(base.hydrology.lowerBasin.geometry.coordinates[0]);
const near=turf.nearestPointOnLine(shoreRing,rivaAt,{units:'meters'}),length=turf.length(shoreRing,{units:'meters'});
const before=turf.along(shoreRing,(near.properties.location-20+length)%length,{units:'meters'}),after=turf.along(shoreRing,(near.properties.location+20)%length,{units:'meters'});
const a=metric(before.geometry.coordinates),b=metric(after.geometry.coordinates),len=Math.hypot(b[0]-a[0],b[1]-a[1]);
const tangent=[(b[0]-a[0])/len,(a[1]-b[1])/len];
let waterNormal=[tangent[1],-tangent[0]];
const shoreGeo=(along,inland)=>metric.invert([rivaM[0]+tangent[0]*along-waterNormal[0]*inland,rivaM[1]-tangent[1]*along+waterNormal[1]*inland]);
if(!turf.booleanPointInPolygon(shoreGeo(0,-10),base.hydrology.lowerBasin))waterNormal=waterNormal.map(v=>-v);
const outlets=[-1,0,1].map((side,i)=>{
  const x=side*config.shore.outletSpacingMetres,y=config.shore.outletInlandMetres;
  return rectangle(shoreGeo,x-config.shore.outletWidthMetres/2,y-config.shore.outletDepthMetres/2,
    x+config.shore.outletWidthMetres/2,y+config.shore.outletDepthMetres/2,{id:'R'+(i+1),kind:'outlet',name:'Bocca delle Vene '+(i+1),at:shoreGeo(x,y)});
});
const actors=config.shore.actors.map(actor=>{
  let inland=actor.inland;
  while(!turf.booleanPointInPolygon(shoreGeo(actor.along,inland),base.hydrology.lowerBasin)&&inland>-15)inland-=1;
  return {...actor,inland,at:shoreGeo(actor.along,inland)};
});
const bearing=turf.bearing(rivaAt,base.atlantis.core);
let camera=turf.destination(actors[0].at,config.shore.cameraBehindActorMetres,bearing+180,{units:'meters'}).geometry.coordinates;
if(turf.booleanPointInPolygon(camera,base.hydrology.lowerBasin))camera=shoreGeo(-3,15);
const bodyBearings=base.atlantis.bodies.flatMap(f=>f.geometry.coordinates[0].map(p=>turf.bearing(rivaAt,p)));
const angularSpan=Math.max(...bodyBearings)-Math.min(...bodyBearings);
const cameraYaw=(Math.max(...bodyBearings)+Math.min(...bodyBearings))/2;
const nativeScale=base.metrics.atlantis.coreDiameterMetres/(base.plan.atlantis.nativeCoreRadius*2);
const spires=config.cityHeights.spireNativeSpecs.map(([x,z,h,r],i)=>({id:'T'+(i+1),at:(()=>{const p=metric(base.atlantis.core);return metric.invert([p[0]+x*nativeScale,p[1]+z*nativeScale]);})(),
  radiusMetres:r*nativeScale,topMetres:config.cityHeights.platformAboveProjectWaterMetres+h/32.8*config.cityHeights.mainSpireHeightMetres}));
const houses=config.village.houses.map(h=>{
  const f=rectangle(homeGeo,h.east-3.55,h.north-3.05,h.east+3.55,h.north+3.05,{...h,kind:'house',name:'Casa '+h.id});
  // The footprint rotates with the facade; the building is not resized to fill the drawing.
  return turf.transformRotate(f,h.doorBearing-90,{pivot:homeGeo(h.east,h.north)});
});
const paths=config.village.pathsMetres.map((p,i)=>turf.lineString(p.map(p=>homeGeo(...p)),{id:'P'+i,widthMetres:config.village.pathWidthMetres}));
const approach=turf.lineString([base.plan.alphaNodes.find(n=>n.id==='C').at,homeGeo(145,0),homeGeo(66,4)]);
const branchPaths=base.alpha.branches;
const passageClearance=turf.union(fc([...paths.map(f=>buffer(f,8)),...branchPaths.map(f=>buffer(f,8)),buffer(approach,8),...houses.map(f=>buffer(f,8))]));
const woods=config.village.woodsLocalMetres.map(w=>{
  let f=turf.polygon([[...w.ring.map(p=>homeGeo(...p)),homeGeo(...w.ring[0])]],{id:w.id,name:w.name,kind:'authored_woodland_not_surveyed'});
  f=turf.intersect(fc([f,land]));if(!f)return null;
  f=turf.difference(fc([f,...waters,passageClearance]));
  if(f)f.properties={id:w.id,name:w.name,kind:'authored_woodland_not_surveyed',heightMetres:config.village.forestHeightMetres};
  return f;
}).filter(Boolean);
const village={origin:home.at,detailBounds:config.village.detailExtentMetres,contextBounds:config.village.contextExtentMetres,
  houses,paths,woods,approach,branchPaths,narrativePath:turf.lineString(config.village.narrativePathMetres.map(p=>homeGeo(...p))),
  arrival:{id:'V',name:'Arrivo dopo ellissi',at:homeGeo(...config.village.arrival)},gathering:{id:'S',name:'Sosta e scelta della casa',at:homeGeo(...config.village.gathering)},
  coldCamps:config.village.coldCamps.map(p=>({id:p.id,name:'Focolare spento, scenografico',at:homeGeo(...p.at)})),
  blocks:base.plan.alphaNodes.filter(n=>['C','E','F'].includes(n.id)),playable:base.alpha.playable};
const shore={origin:rivaAt,tangent,waterNormal,outlets,actors,camera,bearing,cameraYaw,angularSpanDegrees:angularSpan,
  referenceWater:base.hydrology.lowerBasin,
  sightline:base.alpha.sightline,apron:rectangle(shoreGeo,...config.shore.apronMetresProposed,{id:'argine',kind:'proposed_bank'}),
  spires,skylineBodies:base.atlantis.bodies.map(f=>({...f,properties:{...f.properties,topMetres:f.properties.id==='A'?config.cityHeights.outerWallTopMetres:config.cityHeights.satelliteTopsMetres[f.properties.id]}}))};
const sampleLine=(id,line,step)=>{
  const metres=turf.length(line,{units:'meters'}),count=Math.ceil(metres/step);
  return {id,lengthMetres:metres,samples:Array.from({length:count+1},(_,i)=>({distanceMetres:Math.min(metres,i*step),at:turf.along(line,Math.min(metres,i*step),{units:'meters'}).geometry.coordinates}))};
};
const sectionEnd=turf.destination(rivaAt,11000,bearing,{units:'meters'}).geometry.coordinates;
const request={bounds:config.terrain.sceneryBounds,gridStepDegrees:config.terrain.gridStepDegrees,
  anchors:[...base.locations.map(p=>({id:p.id,name:p.name,at:p.at})),{id:'R',name:'Riva',at:rivaAt},{id:'water-datum',name:'Acqua meridionale, riferimento DSM',at:turf.pointOnFeature(base.hydrology.lowerBasin).geometry.coordinates},
    ...houses.map(h=>({id:h.properties.id,name:h.properties.name,at:turf.centroid(h).geometry.coordinates}))],
  profiles:[sampleLine('riva_city',turf.lineString([rivaAt,sectionEnd]),100),...base.hydrology.courses.map(f=>sampleLine(f.properties.id,f,100)),sampleLine('village_approach',approach,20)]};
fs.writeFileSync(path.join(evidence,'DEMRequest.json'),JSON.stringify(request));
execFileSync(python,[path.join(__dirname,'sample-territory-dem.py'),path.join(evidence,'DEMRequest.json'),demDir,path.join(folder,'Quote_09.json')],{stdio:'inherit'});
const terrain=JSON.parse(fs.readFileSync(path.join(folder,'Quote_09.json'))),waterDatum=terrain.anchors.find(p=>p.id==='water-datum').dsmMetres;
const coastSource=path.join(evidence,'NaturalEarth10mLand.geojson');
const globalLand=JSON.parse(fs.readFileSync(coastSource));
const sceneryBox=turf.bboxPolygon(config.terrain.sceneryBounds),studyBox=turf.bboxPolygon(base.plan.bounds),bb=config.terrain.sceneryBounds;
const oldLandBounds=turf.bbox(land),coverageBox=turf.bboxPolygon([base.plan.bounds[0],oldLandBounds[1],oldLandBounds[2],oldLandBounds[3]]);
const coastPieces=turf.flatten(globalLand).features.filter(f=>{const b=turf.bbox(f);return b[0]<bb[2]&&b[2]>bb[0]&&b[1]<bb[3]&&b[3]>bb[1];}).map(f=>turf.intersect(fc([f,sceneryBox]))).filter(Boolean);
if(!coastPieces.length)throw Error('No published coastal geometry covers the scenery bounds.');
const publishedOuterLand=coastPieces.length===1?coastPieces[0]:turf.union(fc(coastPieces));
const macroLand=norm(turf.union(fc([land,turf.difference(fc([publishedOuterLand,coverageBox]))])));
macroLand.properties={kind:'land',note:'Previous regional land extract retained; sourced Natural Earth 1:10M continuation only beyond its coverage, not a detailed survey.'};
const [sx,,ox,,sy,oy]=terrain.grid.affine;
const contourSource=d3.contours().size([terrain.grid.width,terrain.grid.height]).thresholds(config.terrain.contourLevelsMetres)(terrain.grid.values);
const contours=contourSource.map(c=>{
  const rings=c.coordinates.map(p=>p.map(r=>r.map(([x,y])=>[ox+sx*x,oy+sy*y])));
  // Exact threshold plateaus can yield zero-area marching-square rings.
  const polygons=rings.filter(p=>turf.area(turf.polygon([p[0]]))>100).map(p=>[p[0],...p.slice(1).filter(r=>turf.area(turf.polygon([r]))>100)]);
  const simplified=turf.simplify(turf.multiPolygon(polygons,{kind:'dsm_contour',elevationMetres:c.value}),{tolerance:.0003,highQuality:true});
  const clipped=turf.intersect(fc([simplified,macroLand]));clipped.properties=simplified.properties;return norm(clipped);
});
const proposedWaterLevels=config.terrain.waterLevelsRelativeToSouthMetres;
const riverProfiles=terrain.profiles.filter(p=>proposedWaterLevels[p.id]).map(p=>{
  const [from,to]=proposedWaterLevels[p.id];
  const samples=p.samples.map(s=>({...s,referenceAboveLakeMetres:s.dsmMetres-waterDatum,designWaterMetres:from+(to-from)*s.distanceMetres/p.lengthMetres,designBedMetres:from+(to-from)*s.distanceMetres/p.lengthMetres-.6}));
  return {...p,samples,maximumCutMetres:Math.max(...samples.map(s=>s.referenceAboveLakeMetres-s.designBedMetres)),maximumFillMetres:Math.max(0,...samples.map(s=>s.designBedMetres-s.referenceAboveLakeMetres))};
});
const earthworkCorridors=riverProfiles.map(p=>{
  const line=base.hydrology.courses.find(f=>f.properties.id===p.id),halfWidth=line.properties.widthMetres/2+Math.max(0,p.maximumCutMetres)*3+10;
  const f=turf.difference(fc([buffer(line,halfWidth),...base.atlantis.bodies]));
  f.properties={id:p.id,kind:'proposed_earthwork_corridor',bankSlopeHorizontalToVertical:3,widthMetres:halfWidth*2,maximumReferenceCutMetres:p.maximumCutMetres};
  return norm(f);
});
for(const f of [...houses,...woods,...outlets,shore.apron])norm(f);
const baseFeatures=geography.features.map(f=>['Polygon','MultiPolygon'].includes(f.geometry.type)?norm(turf.simplify(structuredClone(f),{tolerance:.00004,highQuality:true})):f);
const payload={schema:config.schema,config,base:{geography:fc(baseFeatures),locations:base.locations,routes:base.routes,atlantis:base.atlantis,hydrologyCourses:base.hydrology.courses,bounds:base.plan.bounds},
  terrain:{macroLand,contours,earthworkCorridors,anchors:terrain.anchors,waterDatumDSMMetres:waterDatum,riverProfiles,section:terrain.profiles.find(p=>p.id==='riva_city'),range:[terrain.grid.minimum,terrain.grid.maximum]},shore,village};
delete payload.base.atlantis.beyondCurrentLagoon;
fs.writeFileSync(path.join(folder,'Piante_09_Spatial.json'),JSON.stringify({schema:config.schema,shore,village,riverProfiles,earthworkCorridors,waterDatumDSMMetres:waterDatum}));
fs.writeFileSync(path.join(folder,'Rilievo_09.geojson'),JSON.stringify(fc(contours)));
fs.writeFileSync(path.join(folder,'Continuazione_Costa_09.geojson'),JSON.stringify({type:'FeatureCollection',attribution:'OpenStreetMap contributors, ODbL; Natural Earth, public domain',note:macroLand.properties.note,features:[macroLand]}));
let html=fs.readFileSync(fragment,'utf8');
html=html.replace(/(<script type="application\/json" id="three-plans-data">)[\s\S]*?(<\/script>)/,(_,a,b)=>a+JSON.stringify(payload).replace(/<\//g,'<\\/')+b);
if(Buffer.byteLength(html)>1000000)throw Error('Three-plan visualization exceeds 1 MB.');
fs.writeFileSync(fragment,html);
const oldVeins=JSON.parse(fs.readFileSync(path.join(root,'Assets/Art/Environment/Chapter01/Veins/ApprovedLayout.json'))).plan;
const exitPassages=oldVeins.passages.filter(p=>p[1]===14);
const tests={planningOnly:true,sourceR8WidthPreserved:base.metrics.atlantis.widthMetres===8000,
  sourceRPreserved:JSON.stringify(rivaAt)==='[8.4663331,39.9368378]',fiveAbandonedHousesProposed:houses.length===5,
  housesDry:houses.every(h=>turf.booleanWithin(h,land)&&!waters.some(w=>turf.booleanIntersects(h,w))),
  housesDoNotOverlap:houses.every((h,i)=>houses.slice(i+1).every(other=>!turf.booleanIntersects(h,other))),
  woodsClearHouses:woods.every(w=>houses.every(h=>!turf.booleanIntersects(w,buffer(h,7.5)))),
  woodsClearPaths:woods.every(w=>paths.every(p=>!turf.booleanIntersects(w,buffer(p,7.5)))),
  woodsClearExistingBranchPaths:woods.every(w=>branchPaths.every(p=>!turf.booleanIntersects(w,buffer(p,7.5)))),
  sceneryLandCoversNorthernContinuation:turf.booleanPointInPolygon([8.65,40.14],macroLand),
  approvedLandPreservedInStudyBounds:(()=>{const a=turf.intersect(fc([land,studyBox])),b=turf.intersect(fc([macroLand,studyBox]));return [turf.difference(fc([a,b])),turf.difference(fc([b,a]))].reduce((sum,f)=>sum+(f?turf.area(f):0),0)<1;})(),
  threeOutletsMatchExistingWidthAndSpacing:exitPassages.length===3&&exitPassages.every(p=>p[2]===3&&p[3]===6)&&exitPassages[1][0]-exitPassages[0][0]===8,
  actorsInMappedWater:actors.every(p=>turf.booleanPointInPolygon(p.at,base.hydrology.lowerBasin)),
  cameraOnMappedLand:!turf.booleanPointInPolygon(camera,base.hydrology.lowerBasin)&&turf.booleanPointInPolygon(camera,land),
  wholeCityFitsProposedLens:angularSpan<config.shore.horizontalFieldOfViewDegrees,
  riverLevelsContinuousAtFork:proposedWaterLevels.upper_fork[1]===proposedWaterLevels.left_branch[0]&&proposedWaterLevels.upper_fork[1]===proposedWaterLevels.lower_branch[0],
  riverLevelsMonotonic:riverProfiles.every(p=>p.samples.every((s,i)=>!i||s.designWaterMetres<=p.samples[i-1].designWaterMetres+.00001)),
  noShoreVillagePath:!base.plan.narrativeTransition.shoreReturnAllowed&&base.plan.narrativeTransition.arrivalNode==='D',
  receivedNineRealLocationSamples:terrain.anchors.filter(p=>base.locations.some(l=>l.id===p.id)).length===9};
const report={tests,fragmentBytes:Buffer.byteLength(html),angularSpanDegrees:angularSpan,proposedLensDegrees:config.shore.horizontalFieldOfViewDegrees,
  shoreDSMMetres:terrain.anchors.find(p=>p.id==='R').dsmMetres,waterDatumDSMMetres:waterDatum,
  cityMainSpireMetres:config.cityHeights.mainSpireHeightMetres,siteDSM:terrain.anchors.find(p=>p.id==='ft_sa_domu'),
  riverEarthworks:riverProfiles.map(p=>({id:p.id,maximumCutMetres:p.maximumCutMetres,maximumFillMetres:p.maximumFillMetres})),
  sources:[...terrain.sources,{file:coastSource,sha256:crypto.createHash('sha256').update(fs.readFileSync(coastSource)).digest('hex'),url:'https://github.com/nvkelso/natural-earth-vector/blob/master/geojson/ne_10m_land.geojson'}],baseSha256:crypto.createHash('sha256').update(baseHtml).digest('hex')};
fs.writeFileSync(path.join(evidence,'PlanChecks.json'),JSON.stringify(report,null,2));
console.log(JSON.stringify(report));
if(Object.values(tests).some(v=>!v))process.exitCode=1;
