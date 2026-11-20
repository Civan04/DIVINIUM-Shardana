// Native Blockbench authoring. Only --update-colony replaces existing sources.
const { authorModels, box, vault, faces } = require('./create-veins-arrival.cjs');

// Author in world metres, then subtract this common origin for every model.
const ORIGIN = [-31, -3, 1];
const FLOOR = -2.975, BED = -4.1, FOUNDATION = -4.35;
const SPRING = FLOOR + 3.6, HEADER = FLOOR + 3.1;

function wall(name, x0, z0, x1, z1, top = SPRING) {
  return [box(name + ' damp footing', [x0, FOUNDATION, z0], [x1, FLOOR + .55, z1], 1),
    box(name + ' mineral wall', [x0, FLOOR + .55, z0], [x1, top, z1])];
}

function roof(name, width, start, end, center, rise, axis = 'z') {
  return vault(width, end - start, SPRING, rise).map(part => ({ ...part,
    name: name + ' ' + part.name,
    vertices: part.vertices.map(([x, y, z]) => axis === 'z'
      ? [x + center, y, z + (start + end) / 2]
      : [z + (start + end) / 2, y, x + center]) }));
}

// A filled arch ABOVE the spring only; never an end wall across a doorway.
function cap(name, width, center, start, end, rise, axis = 'z') {
  const profile = [[center, SPRING], ...Array.from({ length: 13 }, (_, i) => {
    const angle = i * Math.PI / 12;
    return [center + width / 2 * Math.cos(angle), SPRING + rise * Math.sin(angle)];
  })];
  const vertices = [start, end].flatMap(depth => profile.map(([x, y]) =>
    axis === 'z' ? [x, y, depth] : [depth, y, x]));
  const surface = [[1, 13, 27, 15]];
  for (let i = 1; i <= 12; i++) surface.push([0, i + 1, i], [14, i + 14, i + 15],
    [i, i + 1, i + 15, i + 14]);
  return { name: name + ' vault end cap', material: 0, vertices, faces: surface };
}

function grate(name, x0, x1, y0, y1, z, bars = 6) {
  const frame = .09;
  const parts = [
    box(name + ' lower frame', [x0, y0, z], [x1, y0 + frame, z + .1], 3),
    box(name + ' upper frame', [x0, y1 - frame, z], [x1, y1, z + .1], 3),
    box(name + ' west frame', [x0, y0 + frame, z], [x0 + frame, y1 - frame, z + .1], 3),
    box(name + ' east frame', [x1 - frame, y0 + frame, z], [x1, y1 - frame, z + .1], 3),
    box(name + ' patinated tie', [x0 + frame, (y0 + y1) / 2 - .04, z - .01],
      [x1 - frame, (y0 + y1) / 2 + .04, z + .11], 7)
  ];
  for (let i = 0; i < bars; i++) {
    const x = x0 + frame + (x1 - x0 - frame * 2) * (i + .5) / bars;
    parts.push(box(name + ' bar ' + i, [x - .03, y0 + frame, z + .02],
      [x + .03, y1 - frame, z + .08], 3));
  }
  return parts;
}

const room = [
  box('E pool bed', [-28, FOUNDATION, 3.5], [-23, BED, 7.5], 1),
  box('E south bank', [-31, FOUNDATION, 1], [-17, FLOOR, 3.5]),
  box('E west bank', [-31, FOUNDATION, 3.5], [-28, FLOOR, 7.5]),
  box('E east transit bank', [-23, FOUNDATION, 3.5], [-17, FLOOR, 7.5]),
  box('E north bank west of duct', [-31, FOUNDATION, 7.5], [-27.5, FLOOR, 11]),
  box('E north bank east of duct', [-25.75, FOUNDATION, 7.5], [-17, FLOOR, 11]),
  box('E culvert bed', [-27.5, FOUNDATION, 7.5], [-25.75, BED, 11], 1),
  box('E load bearing north bank over culvert', [-27.5, FLOOR - .22, 7.5], [-25.75, FLOOR, 11], 2),
  box('E pool west curb', [-28.2, FLOOR, 3.5], [-28, FLOOR + .2, 7.5], 2),
  box('E pool east curb', [-23, FLOOR, 3.5], [-22.8, FLOOR + .2, 7.5], 2),
  box('E pool south curb', [-28.2, FLOOR, 3.3], [-22.8, FLOOR + .2, 3.5], 2),
  box('E pool north curb above culvert', [-28.2, FLOOR, 7.5], [-22.8, FLOOR + .2, 7.7], 2),
  ...grate('E anchored culvert grate', -27.5, -25.75, BED, FLOOR - .22, 7.52),
  ...wall('E west', -31.5, .5, -31, 11.5),
  ...wall('E south', -31, .5, -17, 1),
  ...wall('E east south pier', -17, .5, -16.5, 2),
  ...wall('E east north pier', -17, 6, -16.5, 11.5),
  box('E east ramp doorway header', [-17, HEADER, 2], [-16.5, SPRING, 6], 2),
  ...wall('E north west pier', -31, 11, -27.5, 11.5),
  ...wall('E north east pier', -22, 11, -17, 11.5),
  box('E north EF portal header', [-27.5, HEADER, 11], [-22, SPRING, 11.5], 2),
  ...roof('E', 14, .5, 11.5, -24, 1.8),
  cap('E south', 14, -24, .5, 1, 1.8),
  cap('E north', 14, -24, 11, 11.5, 1.8),
  box('E west localized moss', [-31, FLOOR, 4], [-30.97, FLOOR + .8, 7.8], 4),
  box('E east mineral seam', [-17.03, FLOOR + .35, 8.2], [-17, FLOOR + 1.1, 9.3], 2)
];
for (const [i, z] of [4.2, 6.2].entries()) {
  room.push(box('E wet niche ' + i + ' supported sill', [-31, FLOOR, z], [-30.65, FLOOR + .2, z + 1.1], 2),
    box('E wet niche ' + i + ' south reveal', [-31, FLOOR + .2, z], [-30.65, FLOOR + 1.2, z + .12], 1),
    box('E wet niche ' + i + ' north reveal', [-31, FLOOR + .2, z + .98], [-30.65, FLOOR + 1.2, z + 1.1], 1),
    box('E wet niche ' + i + ' lintel', [-31, FLOOR + 1.2, z], [-30.65, FLOOR + 1.36, z + 1.1], 2));
}

const channel = [
  box('EF continuous channel bed', [-27.5, FOUNDATION, 11], [-25.75, BED, 19], 1),
  box('EF east separator foundation', [-25.75, FOUNDATION, 11], [-25.5, FLOOR, 19], 1),
  box('EF east separator curb', [-25.75, FLOOR, 11], [-25.5, FLOOR + .2, 19], 2),
  box('EF clear east walking bank', [-25.5, FOUNDATION, 11], [-22, FLOOR, 19]),
  // E/F portal piers already own the first/last .5 m of the side walls.
  ...wall('EF west', -28, 11.5, -27.5, 18.5),
  ...wall('EF east before transverse recess', -22, 11.5, -21.5, 14),
  ...wall('EF east after transverse recess', -22, 15.4, -21.5, 18.5),
  box('EF transverse recess supported sill', [-22, FOUNDATION, 14], [-21, FLOOR + .45, 15.4], 2),
  box('EF transverse recess back', [-21.2, FLOOR + .45, 14], [-21, FLOOR + 1.95, 15.4], 1),
  box('EF transverse recess south reveal', [-22, FLOOR + .45, 14], [-21.2, FLOOR + 1.95, 14.12], 2),
  box('EF transverse recess north reveal', [-22, FLOOR + .45, 15.28], [-21.2, FLOOR + 1.95, 15.4], 2),
  box('EF transverse recess roof', [-22, FLOOR + 1.95, 14], [-21, FLOOR + 2.15, 15.4], 2),
  box('EF wall over transverse recess', [-22, FLOOR + 2.15, 14], [-21.5, SPRING, 15.4]),
  ...grate('EF fixed transverse grate', 14.12, 15.28, FLOOR + .45, FLOOR + 1.95, 21.94, 4)
    .map(part => ({ ...part, from: [-part.to[2], part.from[1], part.from[0]],
      to: [-part.from[2], part.to[1], part.to[0]] })),
  ...roof('EF', 5.5, 11, 19, -24.75, .95),
  cap('EF south', 5.5, -24.75, 11, 11.2, .95),
  cap('EF north', 5.5, -24.75, 18.8, 19, .95),
  box('EF west damp moss', [-27.5, FLOOR, 13.5], [-27.48, FLOOR + .45, 15.5], 4, 'east')
];

const pantry = [
  box('F channel bed', [-27.5, FOUNDATION, 19], [-25.75, BED, 29], 1),
  box('F west bank south of bridge', [-30, FOUNDATION, 19], [-27.5, FLOOR, 20.35]),
  box('F west bank north of bridge', [-30, FOUNDATION, 23.15], [-27.5, FLOOR, 29]),
  box('F west dead end walking bank', [-30, FOUNDATION, 20.35], [-28.1, FLOOR, 23.15]),
  box('F west bridge load bearing landing', [-28.1, FOUNDATION, 20.35], [-27.5, FLOOR - .18, 23.15], 1),
  box('F east bank south of bridge', [-25.5, FOUNDATION, 19], [-18, FLOOR, 20.35]),
  box('F east bank north of bridge', [-25.5, FOUNDATION, 23.15], [-18, FLOOR, 29]),
  box('F east bridge approach bank', [-25.3, FOUNDATION, 20.35], [-18, FLOOR, 23.15]),
  box('F east bridge load bearing landing', [-25.75, FOUNDATION, 20.35], [-25.3, FLOOR - .18, 23.15], 1),
  ...wall('F west dead end closure', -30.5, 18.5, -30, 29.5),
  ...wall('F south west pier', -30, 18.5, -27.5, 19),
  ...wall('F south east pier', -22, 18.5, -18, 19),
  box('F south EF portal header', [-27.5, HEADER, 18.5], [-22, SPRING, 19], 2),
  ...wall('F east south pier', -18, 18.5, -17.5, 20),
  ...wall('F east north pier', -18, 24, -17.5, 29.5),
  box('F east return portal header', [-18, HEADER, 20], [-17.5, SPRING, 24], 2),
  ...wall('F north west of inlet', -30, 29, -27.5, 29.5),
  ...wall('F north east of inlet', -25.75, 29, -18, 29.5),
  box('F north inlet header', [-27.5, FLOOR + .65, 29], [-25.75, SPRING, 29.5]),
  box('F north inlet bed', [-27.5, FOUNDATION, 29], [-25.75, BED, 29.5], 1),
  box('F north inlet mineral back', [-27.5, BED, 29.4], [-25.75, FLOOR + .65, 29.5], 5),
  ...grate('F north inlet anchored grate', -27.5, -25.75, BED, FLOOR + .65, 29),
  ...roof('F', 12, 18.5, 29.5, -24, 1.6),
  cap('F south', 12, -24, 18.5, 19, 1.6),
  cap('F north', 12, -24, 29, 29.5, 1.6),
  box('F back wall ochre deposit', [-29.9, FLOOR, 28.97], [-28.3, FLOOR + .8, 29], 5),
  box('F back west storage ledge', [-30, FLOOR, 20.65], [-29.5, FLOOR + .35, 22.85], 6)
];
for (const [label, z0, z1] of [['south', 19, 20.35], ['north', 23.15, 29]]) {
  pantry.push(box('F ' + label + ' east separator foundation', [-25.75, FOUNDATION, z0], [-25.5, FLOOR, z1], 1),
    box('F ' + label + ' east curb', [-25.75, FLOOR, z0], [-25.5, FLOOR + .2, z1], 2),
    box('F ' + label + ' west curb', [-27.7, FLOOR, z0], [-27.5, FLOOR + .2, z1], 2));
}

// Flush plank tops replace the landing bank tops, not coplanar overlays.
for (let i = 0; i < 10; i++) pantry.push(box('F wooden bridge plank ' + i,
  [-28.1, FLOOR - .18, 20.35 + i * .28], [-25.3, FLOOR, 20.35 + (i + 1) * .28], i % 3 ? 6 : 5));
for (const [label, z0, z1] of [['south', 20.35, 20.48], ['north', 23.02, 23.15]]) {
  pantry.push(box('F bridge ' + label + ' bearing joist', [-28.1, FLOOR - .38, z0], [-25.3, FLOOR - .18, z1], 6),
    box('F bridge ' + label + ' long edge rail', [-28.1, FLOOR + .78, z0], [-25.3, FLOOR + .9, z1], 6));
  for (const [i, x] of [-28.04, -26.76, -25.43].entries()) pantry.push(box('F bridge ' + label + ' anchored post ' + i,
    [x, FLOOR - .18, z0], [x + .1, FLOOR + .78, z1], 6));
}

// Three inert container remnants, at the back wall only, leave the landing clear.
function jar(name, x, z, radius, height) {
  const rings = [[FLOOR + .35, radius * .65], [FLOOR + .35 + height * .3, radius],
    [FLOOR + .35 + height * .82, radius * .85], [FLOOR + .35 + height, radius * .55]];
  const vertices = rings.flatMap(([y, r]) => Array.from({ length: 8 }, (_, i) =>
    [x + Math.cos(i * Math.PI / 4) * r, y, z + Math.sin(i * Math.PI / 4) * r]));
  const surface = [Array.from({ length: 8 }, (_, i) => 7 - i), Array.from({ length: 8 }, (_, i) => 24 + i)];
  for (let ring = 0; ring < 3; ring++) for (let i = 0; i < 8; i++) surface.push(
    [ring * 8 + i, ring * 8 + (i + 1) % 8, (ring + 1) * 8 + (i + 1) % 8, (ring + 1) * 8 + i]);
  return { name, material: 5, vertices, faces: surface };
}
for (const [i, z] of [21, 21.75, 22.5].entries()) pantry.push(jar('F back ledge old jar ' + i, -29.75, z, .19, .42 + i * .08));

function slope(parts, heightAt) {
  return parts.map(part => {
    const vertices = part.vertices || [
      [part.from[0], part.from[1], part.from[2]], [part.to[0], part.from[1], part.from[2]],
      [part.to[0], part.to[1], part.from[2]], [part.from[0], part.to[1], part.from[2]],
      [part.from[0], part.from[1], part.to[2]], [part.to[0], part.from[1], part.to[2]],
      [part.to[0], part.to[1], part.to[2]], [part.from[0], part.to[1], part.to[2]]
    ];
    return { name: part.name, material: part.material, faces: part.faces || faces,
      vertices: vertices.map(([x, y, z]) => [x, y + heightAt(x, z), z]) };
  });
}

// D retains its .6 m portal walls/header. Only the ramp floor/roof reach its face.
const westRamp = slope([
  box('West ramp supported sloped floor', [-17, FOUNDATION, 2], [-6, FLOOR, 6]),
  ...wall('West ramp south', -16.5, 1.5, -6.6, 2),
  ...wall('West ramp north', -16.5, 6, -6.6, 6.5),
  ...roof('West ramp sloped', 4, -17, -6, 4, .9, 'x'),
  cap('West ramp E upper closure', 4, 4, -17, -16.8, .9, 'x')
], x => (x + 17) / 11 * 1.5);

const northRamp = slope([
  box('North ramp supported sloped floor', [-2, FOUNDATION, 14], [2, FLOOR, 20]),
  ...wall('North ramp west', -2.5, 14.6, -2, 20),
  ...wall('North ramp east', 2, 14.6, 2.5, 20),
  ...roof('North ramp sloped', 4, 14, 20, 0, .9)
], (x, z) => (20 - z) / 6 * 1.5);

// Flat floor owns the entire elbow z20..24; ramp stops at z20 exactly.
const colonyReturn = [
  box('Return flat supported floor including elbow', [-18, FOUNDATION, 20], [2, FLOOR, 24]),
  ...wall('Return south before ramp elbow', -17.5, 19.5, -2.5, 20),
  ...wall('Return north', -17.5, 24, 2.5, 24.5),
  ...wall('Return elbow east closure', 2, 20, 2.5, 24),
  ...roof('Return flat west gallery', 4, -18, -2, 22, .9, 'x'),
  cap('Return F upper closure', 4, 22, -18, -17.8, .9, 'x'),
  box('Return elbow transverse bearing lintel', [-2.2, HEADER, 20], [-2, SPRING, 24], 2),
  cap('Return elbow west upper closure', 4, 22, -2.2, -2, .9, 'x'),
  ...roof('Return flat elbow', 4, 20, 24, 0, .9),
  cap('Return elbow north', 4, 0, 23.8, 24, .9),
  ...northRamp
];

function local(parts) {
  const point = p => p.map((v, i) => Math.round((v - ORIGIN[i]) * 16 * 1e5) / (16 * 1e5));
  return parts.map(part => part.vertices ? { ...part, vertices: part.vertices.map(point) }
    : { ...part, from: point(part.from), to: point(part.to) });
}

const models = {
  VeinsColonyRoom: local(room), VeinsColonyChannel: local(channel),
  VeinsBlobPantry: local(pantry), VeinsColonyWestRamp: local(westRamp),
  VeinsColonyReturn: local(colonyReturn)
};

module.exports = { models };
if (require.main === module) {
  authorModels(models, 'ColonyKit.json', process.argv.includes('--update-colony'))
    .catch(error => { console.error(error); process.exitCode = 1; });
}
