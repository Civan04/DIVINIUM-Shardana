// Native Blockbench authoring. Existing sources require --update-collector to replace.
const { authorModels, box, wall, vault, faces } = require('./create-veins-arrival.cjs');

// All three models share world origin (-6, -1.5, -10); coordinates below are metres.
// Stable names for import/tests: Pool bed/curb, South inlet,
// North outlet, West/East/North/South [destination], NE, Vault, Bridge.
const FLOOR = .025, BED = -2.25, FOUNDATION = -2.5;
const SPRING = 4.8, RISE = 3.8, HEADER = 3.1;
const bridgeLength = Math.hypot(20, 16);
const direction = [20 / bridgeLength, 16 / bridgeLength];
const normal = [-direction[1], direction[0]];

function prism(name, corners, bottom, top, material = 0) {
  return { name, material, vertices: [
    ...corners.map(([x, z]) => [x, bottom, z]),
    ...corners.map(([x, z]) => [x, top, z])
  ], faces };
}

function bridgePoint(distance, offset) {
  return [4 + direction[0] * distance + normal[0] * offset,
    4 + direction[1] * distance + normal[1] * offset];
}

function bridgeCorners(start, end, left, right) {
  return [bridgePoint(start, left), bridgePoint(end, left),
    bridgePoint(end, right), bridgePoint(start, right)];
}

function poolIntersection(axis, value, offset) {
  return bridgePoint((value - 4 - normal[axis] * offset) / direction[axis], offset);
}

// Curbs are clipped to the pool, not extended across the dry bridge landings.
const bridgeCurbs = [
  { name: 'Bridge northwest curb', corners: [
    poolIntersection(0, 5, 1.4), poolIntersection(1, 19, 1.4),
    poolIntersection(1, 19, 1.6), poolIntersection(0, 5, 1.6)] },
  { name: 'Bridge southeast curb', corners: [
    poolIntersection(1, 5, -1.6), poolIntersection(0, 23, -1.6),
    poolIntersection(0, 23, -1.4), poolIntersection(1, 5, -1.4)] }
];

const basin = [
  box('Pool bed', [5, FOUNDATION, 5], [23, BED, 19], 1),
  // The patrol owns x0..2,z3..6.5 and the west wall x0..0.6,z6.5..10.
  // Its existing gallery east wall also owns x0..0.6,z0..3.
  box('South bank before entrance', [.6, FOUNDATION, 0], [28, FLOOR, 3]),
  box('South bank west of inlet', [2, FOUNDATION, 3], [17, FLOOR, 5]),
  box('South bank east of inlet', [20, FOUNDATION, 3], [28, FLOOR, 5]),
  box('South inlet load bearing bank roof', [17, -.35, 3], [20, FLOOR, 5]),
  box('West bank beside entrance', [2, FOUNDATION, 5], [5, FLOOR, 6.5]),
  box('West bank beside retained patrol wall', [.6, FOUNDATION, 6.5], [5, FLOOR, 10]),
  box('West bank north of retained patrol wall', [0, FOUNDATION, 10], [5, FLOOR, 19]),
  box('East bank', [23, FOUNDATION, 5], [28, FLOOR, 19]),
  box('North bank west of outlet', [0, FOUNDATION, 19], [9, FLOOR, 24]),
  box('North bank east of outlet', [12, FOUNDATION, 19], [28, FLOOR, 24]),
  box('North bank behind outlet', [9, FOUNDATION, 21], [12, FLOOR, 24]),
  box('North outlet load bearing bank roof', [9, -.35, 19], [12, FLOOR, 21]),
  box('NE vestibule supported floor', [26, FOUNDATION, 24], [28, FLOOR, 26]),
  box('NE annex supported floor', [28, FOUNDATION, 22], [30, FLOOR, 26]),
  // Match main's barrier gaps exactly. Each curb is .20 wide and .20 high.
  box('Pool west curb', [4.8, FLOOR, 6.8], [5, FLOOR + .2, 19], 2),
  box('Pool east curb', [23, FLOOR, 5], [23.2, FLOOR + .2, 17.2], 2),
  box('Pool south curb', [7.7, FLOOR, 4.8], [23, FLOOR + .2, 5], 2),
  box('Pool north curb', [5, FLOOR, 19], [20.3, FLOOR + .2, 19.2], 2)
];

function alcove(name, x, front, back) {
  const sign = Math.sign(back - front);
  const z = distance => front + sign * distance;
  const depth = Math.abs(back - front);
  const block = (label, x0, x1, y0, y1, a, b, material = 0) =>
    box(name + ' ' + label, [x0, y0, Math.min(a, b)], [x1, y1, Math.max(a, b)], material);
  const parts = [
    block('anchored bed', x, x + 3, FOUNDATION, BED, front, back, 1),
    block('mineral back wall', x, x + 3, BED, -.35, z(depth - .3), back, 1),
    block('left stone reveal', x, x + .2, BED, -.35, front, z(depth - .3), 2),
    block('right stone reveal', x + 2.8, x + 3, BED, -.35, front, z(depth - .3), 2),
    block('stone lintel', x + .2, x + 2.8, -.55, -.35, front, z(.25), 2),
    block('grate bottom frame', x + .2, x + 2.8, BED, BED + .15, z(.08), z(.18), 3),
    block('grate top frame', x + .2, x + 2.8, -.67, -.55, z(.08), z(.18), 3),
    block('grate left frame', x + .2, x + .32, BED + .15, -.67, z(.08), z(.18), 3),
    block('grate right frame', x + 2.68, x + 2.8, BED + .15, -.67, z(.08), z(.18), 3),
    block('grate patinated tie', x + .32, x + 2.68, -1.42, -1.32, z(.07), z(.19), 7)
  ];
  for (let i = 0; i < 8; i++) {
    const bar = x + .44 + i * .3;
    parts.push(block('grate bar ' + i, bar, bar + .08, BED + .15, -.67, z(.1), z(.16), 3));
  }
  // A pale sloping throat remains readable behind the grate, not a black void.
  const corners = [[x + .2, front], [x + 2.8, front],
    [x + 2.8, z(depth - .3)], [x + .2, z(depth - .3)]];
  parts.push({ name: name + ' sloped mineral throat', material: 5, faces,
    vertices: [...corners.map(([a, b]) => [a, BED, b]),
      ...corners.map(([a, b], i) => [a, i < 2 ? BED : BED + .28, b])] });
  return parts;
}
basin.push(...alcove('South inlet', 17, 5, 3), ...alcove('North outlet', 9, 19, 21));

function shellWall(name, from, to) {
  return [box(name + ' footing', [from[0], FOUNDATION, from[2]], [to[0], 0, to[2]], 1),
    ...wall(name, from, to)];
}

const shell = [
  // Below 3.6 the patrol already supplies the southern west wall and retained join.
  box('West retained patrol south upper completion', [0, 3.6, 0], [.6, SPRING, 3]),
  box('West retained patrol north upper completion', [0, 3.6, 6.5], [.6, SPRING, 10]),
  box('West entry header', [-.6, HEADER, 3], [0, SPRING, 6.5], 2),
  ...shellWall('West entry to E pier', [-.6, 0, 10], [0, SPRING, 12]),
  box('West E header', [-.6, HEADER, 12], [0, SPRING, 16], 2),
  ...shellWall('West E north wall', [-.6, 0, 16], [0, SPRING, 24]),
  ...shellWall('South G west wall', [0, 0, -.6], [12, SPRING, 0]),
  box('South G header', [12, HEADER, -.6], [16, SPRING, 0], 2),
  ...shellWall('South G east wall', [16, 0, -.6], [28, SPRING, 0]),
  ...shellWall('East H south pier', [28, 0, 0], [28.6, SPRING, 2]),
  box('East H header', [28, HEADER, 2], [28.6, SPRING, 6], 2),
  ...shellWall('East H to I wall', [28, 0, 6], [28.6, SPRING, 16]),
  box('East I header', [28, HEADER, 16], [28.6, SPRING, 20], 2),
  ...shellWall('East I to K pier', [28, 0, 20], [28.6, SPRING, 22]),
  box('East K header', [28, HEADER, 22], [28.6, SPRING, 24], 2),
  ...shellWall('North F west wall', [0, 0, 24], [4, SPRING, 24.6]),
  box('North F header', [4, HEADER, 24], [8, SPRING, 24.6], 2),
  ...shellWall('North F to S wall', [8, 0, 24], [20, 2.525, 24.6]),
  box('S observation upper lintel', [8, 4.6, 24], [20, SPRING, 24.6]),
  box('S observation west pier', [8, 2.525, 24], [10, 4.6, 24.6]),
  box('S observation east pier', [14, 2.525, 24], [20, 4.6, 24.6]),
  box('North S header', [20, HEADER, 24], [24, SPRING, 24.6], 2),
  ...shellWall('North S to K pier', [24, 0, 24], [26, SPRING, 24.6]),
  box('North K header', [26, HEADER, 24], [28, SPRING, 24.6], 2),
  // Supported L-shaped vestibule only: no wall across x30,z22..26 toward KD2.
  ...shellWall('NE west return', [25.4, 0, 24.6], [26, SPRING, 26]),
  ...shellWall('NE north closure', [25.4, 0, 26], [30, SPRING, 26.6]),
  ...shellWall('NE south return', [28.6, 0, 21.4], [30, SPRING, 22]),
  box('NE east K connection header', [29.7, HEADER, 22], [30, SPRING, 26], 2),
  box('NE vestibule roof', [26, SPRING, 24], [28, SPRING + .24, 26]),
  box('NE annex roof', [28, SPRING, 22], [30, SPRING + .24, 26]),
  ...vault(28, 24, SPRING, RISE).map(part => ({ ...part,
    vertices: part.vertices.map(([x, y, z]) => [x + 14, y, z + 12]) }))
];

function roofCap(name, z) {
  return Array.from({ length: 12 }, (_, i) => {
    const a = i * Math.PI / 12, b = (i + 1) * Math.PI / 12;
    const edge = [[14 + 14 * Math.cos(a), SPRING, z],
      [14 + 14 * Math.cos(a), SPRING + RISE * Math.sin(a), z],
      [14 + 14 * Math.cos(b), SPRING + RISE * Math.sin(b), z],
      [14 + 14 * Math.cos(b), SPRING, z]];
    return { name: name + ' vault end cap ' + i, material: 0, faces,
      vertices: [...edge, ...edge.map(([x, y, depth]) => [x, y, depth + .3])] };
  });
}
shell.push(...roofCap('South', -.3), ...roofCap('North', 24));

// Two widely spaced ribs bear on shallow wall buttresses, clear of every portal.
for (const [label, z] of [['south', 10.75], ['north', 21]]) {
  for (const [side, x0, x1] of [['west', 0, .45], ['east', 27.55, 28]]) {
    shell.push(box('Vault ' + label + ' ' + side + ' buttress plinth', [x0, FLOOR, z - .4], [x1, .3, z + .4], 2),
      box('Vault ' + label + ' ' + side + ' buttress shaft', [x0, .3, z - .28], [x1, 4.55, z + .28]),
      box('Vault ' + label + ' ' + side + ' buttress capital', [x0, 4.55, z - .4], [x1, SPRING, z + .4], 2));
  }
  for (let i = 0; i < 12; i++) {
    const a = i * Math.PI / 12, b = (i + 1) * Math.PI / 12;
    const edge = [[14 + 13.65 * Math.cos(a), SPRING + 3.55 * Math.sin(a), z - .25],
      [14 + 14 * Math.cos(a), SPRING + RISE * Math.sin(a), z - .25],
      [14 + 14 * Math.cos(b), SPRING + RISE * Math.sin(b), z - .25],
      [14 + 13.65 * Math.cos(b), SPRING + 3.55 * Math.sin(b), z - .25]];
    shell.push({ name: 'Vault ' + label + ' support rib ' + i, material: 2, faces,
      vertices: [...edge, ...edge.map(([x, y, depth]) => [x, y, depth + .5])] });
  }
}
shell.push(box('North wall bronze fastening', [11, 1.1, 23.97], [11.18, 1.4, 24.01], 3, 'north'),
  box('North wall occasional moss', [16.5, FLOOR, 23.98], [18, .48, 24.01], 4, 'north'),
  box('West wall mineral deposit', [-.01, .1, 18], [.02, .7, 19.2], 2, 'east'),
  box('East wall occasional moss', [27.98, FLOOR, 11.3], [28.01, .4, 12.7], 4, 'west'));

const bridge = [prism('Bridge diagonal deck', bridgeCorners(0, bridgeLength, -1.6, 1.6), FLOOR - .35, FLOOR),
  ...bridgeCurbs.map(({ name, corners }) => prism(name, corners, FLOOR, FLOOR + .55, 2))];
for (const fraction of [1 / 3, 2 / 3]) {
  const name = 'Bridge support ' + (fraction === 1 / 3 ? 'one third' : 'two thirds');
  const s = bridgeLength * fraction;
  const lower = bridgeCorners(s - .42, s + .42, -.72, .72);
  const upper = bridgeCorners(s - .65, s + .65, -1.45, 1.45);
  bridge.push(prism(name + ' bed anchored footing', bridgeCorners(s - .7, s + .7, -1.15, 1.15), BED, -2, 1),
    prism(name + ' mineral pillar', lower, -2, -.9),
    { name: name + ' sloping haunch', material: 2, faces,
      vertices: [...lower.map(([x, z]) => [x, -.9, z]), ...upper.map(([x, z]) => [x, -.55, z])] },
    prism(name + ' bearing capital', upper, -.55, FLOOR - .35, 2));
}

const models = { VeinsCollectorBasin: basin, VeinsCollectorShell: shell, VeinsCollectorBridge: bridge };

// These footprints can be extruded upward by main for anti-fall colliders. Using
// the actual clipped curb polygons closes the diagonal joins without narrowing
// the 2.8 m clear strip. Do not use their axis-aligned bounds as bridge colliders.
const antiFall = [
  { name: 'Pool west curb', corners: [[4.8, 6.8], [5, 6.8], [5, 19], [4.8, 19]] },
  { name: 'Pool east curb', corners: [[23, 5], [23.2, 5], [23.2, 17.2], [23, 17.2]] },
  { name: 'Pool south curb', corners: [[7.7, 4.8], [23, 4.8], [23, 5], [7.7, 5]] },
  { name: 'Pool north curb', corners: [[5, 19], [20.3, 19], [20.3, 19.2], [5, 19.2]] },
  ...bridgeCurbs
];

module.exports = { models, antiFall };
if (require.main === module) {
  authorModels(models, 'CollectorKit.json', process.argv.includes('--update-collector'))
    .catch(error => { console.error(error); process.exitCode = 1; });
}
