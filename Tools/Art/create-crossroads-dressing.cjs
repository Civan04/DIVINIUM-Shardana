const fs = require('node:fs');
const path = require('node:path');
const root = path.resolve(__dirname, '../..');
const source = JSON.parse(fs.readFileSync(path.join(root, 'Docs/Design/Crocevia/Boschi_Radure_01.json'), 'utf8'));
const point = ([x,z]) => ({x,z});
const result = {
  revision: source.revision,
  source: 'Docs/Design/Crocevia/Boschi_Radure_01.json',
  boundary: source.playableEnvelope.polygon.map(point),
  boundaryOpenings: source.playableEnvelope.gateOpeningSegments,
  forests: source.forestAreas.map(f => ({id:f.id,polygon:f.polygon.map(point)})),
  clearings: source.clearings.map(c => ({id:c.id,center:point(c.center),radius:c.radius})),
  camps: source.camps.map(c => ({id:c.id,at:point(c.at),radius:c.radius})),
  pathClearance: source.treeCentrePathClearanceMetres,
  bankClearance: source.waterBankClearanceMetres
};
const target = path.join(root, 'Assets/Art/Environment/Chapter01/Crossroads/CrossroadsDressing.json');
fs.writeFileSync(target, JSON.stringify(result,null,2)+'\n');
console.log(JSON.stringify({target,revision:result.revision,forests:result.forests.length,camps:result.camps.length}));
