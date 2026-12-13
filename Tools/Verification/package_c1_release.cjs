const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');
const { parseArgs } = require('node:util');

const hash = file => crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
function files(directory, relative = '') {
  return fs.readdirSync(directory).sort().flatMap(name => {
    const full = path.join(directory, name), key = path.posix.join(relative, name);
    const stat = fs.lstatSync(full);
    assert(!stat.isSymbolicLink(), 'Unexpected symbolic link: ' + key);
    return stat.isDirectory() ? files(full, key) : [[key, full]];
  });
}
const isDebug = name => name.split('/').some(part => part.includes('DoNotShip') || part.endsWith('.dSYM')) ||
  /\.(pdb|mdb|debug)$/i.test(name);

function verifyPayload(payload) {
  const info = JSON.parse(fs.readFileSync(path.join(payload, 'BuildInfo.json')));
  const inventory = files(payload).filter(([name]) => name !== 'BuildInfo.json');
  assert.deepEqual(inventory.map(([name]) => name).sort(), Object.keys(info.sha256).sort());
  assert.equal(info.verification.evidence, undefined, 'Machine-specific evidence path');
  for (const [name, full] of inventory) {
    assert(!isDebug(name), 'Debug file in release: ' + name);
    assert.equal(hash(full), info.sha256[name], 'Release integrity mismatch: ' + name);
  }
  assert(fs.statSync(path.join(payload, 'DIVINIUM_Shardana.x86_64')).mode & 0o111);
  return { sourceCommit: info.sourceCommit, runtimeFiles: inventory.length, verified: true };
}

function packageRelease({ build, output, version, epoch }) {
  assert(/^\d+\.\d+\.\d+-alpha\.\d+$/.test(version), 'Use an explicit alpha version');
  const info = JSON.parse(fs.readFileSync(path.join(build, 'BuildInfo.json')));
  assert.equal(info.platform, 'Linux x86_64');
  assert.equal(info.buildErrors, 0);
  assert.equal(info.verification.standaloneNewGame, 'PASS');
  assert.equal(info.verification.standaloneFreshProcessReload, 'PASS');
  assert(/^[a-f0-9]{40}$/.test(info.sourceCommit));
  const inventory = files(build).filter(([name]) => name !== 'BuildInfo.json');
  assert.deepEqual(inventory.map(([name]) => name).sort(), Object.keys(info.sha256).sort(), 'Unrecorded build files');
  for (const [name, full] of inventory) assert.equal(hash(full), info.sha256[name], 'Changed build file: ' + name);
  const rootName = 'DIVINIUM_Shardana-' + version + '-linux-x86_64';
  const destination = path.join(output, 'v' + version);
  assert(!fs.existsSync(destination), 'Never overwrite an existing release package');
  const payload = path.join(destination, rootName);
  fs.mkdirSync(payload, { recursive: true, mode: 0o755 });
  const excludedFiles = [];
  for (const [name, full] of inventory) {
    if (isDebug(name)) { excludedFiles.push(name); continue; }
    const target = path.join(payload, name);
    fs.mkdirSync(path.dirname(target), { recursive: true, mode: 0o755 });
    fs.copyFileSync(full, target);
    fs.chmodSync(target, fs.statSync(full).mode & 0o777);
  }
  const readme = `DIVINIUM: SHARDANA - Chapter I alpha ${version}\nLinux x86_64\n\n` +
    'Extract the whole archive, open its folder and run ./DIVINIUM_Shardana.x86_64.\n' +
    'Keep the executable, _Data folder and shared libraries together. Unity is not required.\n' +
    'If executable permissions were lost: chmod +x DIVINIUM_Shardana.x86_64\n\n' +
    'This alpha includes Chapter I through Sa domu and the departure credits, not the full campaign.\n' +
    'Windows and macOS binaries are not included. Other computers and physical gamepads are not certified.\n' +
    'Default controls: WASD/arrows, Left Shift to run, E to interact, Q for abilities, Tab for journal, Esc to pause.\n\n' +
    'Known limitation: one clean shutdown during automated testing was not reproduced in the final\n' +
    'successful playthrough or reload; its cause has not been identified or declared fixed.\n' +
    'Regolatore artwork is accepted for this alpha, with possible future refinements.\n\n' +
    'Third-party notices are in Licenses and the in-game credits/settings.\n' +
    'No general license to redistribute the original game content is implied.\n' +
    'Repository and release access depend on GitHub repository permissions.\n\n' +
    'Source commit: ' + info.sourceCommit + '\n';
  fs.writeFileSync(path.join(payload, 'README.txt'), readme);
  const publicInfo = { schemaVersion: 1, releaseVersion: version, sourceCommit: info.sourceCommit,
    platform: info.platform, unity: info.unity, buildErrors: info.buildErrors, buildWarnings: info.buildWarnings,
    scenes: info.scenes, verification: { standaloneNewGame: 'PASS', standaloneFreshProcessReload: 'PASS',
      report: 'Docs/Design/Territorio_1a1/Integrazione_Sprite_35.md', manualApproval: 'pending' },
    excludedFiles, sha256: Object.fromEntries(files(payload).map(([name, full]) => [name, hash(full)])) };
  for (const required of ['DIVINIUM_Shardana.x86_64', 'UnityPlayer.so', 'DIVINIUM_Shardana_Data/globalgamemanagers'])
    assert(publicInfo.sha256[required], 'Missing runtime file: ' + required);
  assert(fs.statSync(path.join(payload, 'DIVINIUM_Shardana.x86_64')).mode & 0o111, 'Lost executable permission');
  fs.writeFileSync(path.join(payload, 'BuildInfo.json'), JSON.stringify(publicInfo, null, 2) + '\n');
  verifyPayload(payload);
  const archive = path.join(destination, rootName + '.tar.gz');
  execFileSync('tar', ['--sort=name', '--mtime=@' + epoch, '--owner=0', '--group=0', '--numeric-owner',
    '-czf', archive, '-C', destination, rootName]);
  const archiveHash = hash(archive);
  fs.writeFileSync(path.join(destination, 'SHA256SUMS-Linux.txt'), archiveHash + '  ' + path.basename(archive) + '\n');
  return { version, archive, bytes: fs.statSync(archive).size, sha256: archiveHash, payload,
    runtimeFiles: Object.keys(publicInfo.sha256).length, excludedFiles };
}

if (require.main === module) {
  const { values } = parseArgs({ options: { build: { type: 'string' }, output: { type: 'string' }, version: { type: 'string' }, verify: { type: 'string' } } });
  if (values.verify) { console.log(JSON.stringify(verifyPayload(values.verify))); process.exit(0); }
  assert(values.build && values.output && values.version, 'Usage: node package_c1_release.cjs --build BUILD --output OUTPUT --version 0.1.0-alpha.1');
  const root = path.resolve(__dirname, '../..');
  const info = JSON.parse(fs.readFileSync(path.join(values.build, 'BuildInfo.json')));
  execFileSync('git', ['diff', '--exit-code', info.sourceCommit, '--', 'Assets', 'Packages', 'ProjectSettings'], { cwd: root });
  const epoch = execFileSync('git', ['show', '-s', '--format=%ct', info.sourceCommit], { cwd: root, encoding: 'utf8' }).trim();
  console.log(JSON.stringify(packageRelease({ ...values, epoch }), null, 2));
}
module.exports = { packageRelease, isDebug, verifyPayload, files, hash };
