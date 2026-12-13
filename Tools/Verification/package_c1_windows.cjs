const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');
const { parseArgs } = require('node:util');
const { files, hash, isDebug } = require('./package_c1_release.cjs');

function packageWindows({ build, report: reportPath, output, version, commit, epoch }) {
  assert(/^\d+\.\d+\.\d+-alpha\.\d+$/.test(version));
  assert(/^[a-f0-9]{40}$/.test(commit));
  const report = JSON.parse(fs.readFileSync(reportPath));
  assert.equal(report.result, 'Succeeded');
  assert.equal(report.errors, 0);
  assert.equal(report.platform, 'Windows x86_64');
  assert.equal(path.resolve(report.output), path.resolve(build));
  const exe = fs.readFileSync(path.join(build, 'DIVINIUM_Shardana.exe'));
  assert(exe.length >= 64 && exe.readUInt16LE(0) === 0x5a4d, 'Invalid Windows executable');
  const pe = exe.readUInt32LE(60);
  assert(pe + 6 <= exe.length && exe.readUInt32LE(pe) === 0x4550 &&
    exe.readUInt16LE(pe + 4) === 0x8664, 'Expected a Windows x64 PE executable');
  const rootName = 'DIVINIUM_Shardana-' + version + '-windows-x86_64';
  const destination = path.join(output, 'v' + version);
  const payload = path.join(destination, rootName), archive = path.join(destination, rootName + '.zip');
  const checksum = path.join(destination, 'SHA256SUMS-Windows.txt');
  assert(!fs.existsSync(payload) && !fs.existsSync(archive) && !fs.existsSync(checksum),
    'Never overwrite an existing Windows release package');
  const inventory = files(build);
  assert(!inventory.some(([name]) => name === 'BuildInfo.json'), 'Unexpected prior build manifest');
  fs.mkdirSync(payload, { recursive: true, mode: 0o755 });
  const excludedFiles = [];
  for (const [name, full] of inventory) {
    if (isDebug(name)) { excludedFiles.push(name); continue; }
    const target = path.join(payload, name);
    fs.mkdirSync(path.dirname(target), { recursive: true, mode: 0o755 });
    fs.copyFileSync(full, target);
  }
  fs.writeFileSync(path.join(payload, 'README.txt'),
    'DIVINIUM: SHARDANA - Chapter I alpha ' + version + '\nWindows x86_64\n\n' +
    'Extract the entire ZIP archive, then open DIVINIUM_Shardana.exe in the extracted folder.\n' +
    'Keep the executable, _Data folder, MonoBleedingEdge and DLLs together. Unity is not required.\n\n' +
    'This alpha includes Chapter I through Sa domu and the departure credits, not the full campaign.\n' +
    'Default controls: WASD/arrows, Left Shift to run, E to interact, Q for abilities, Tab for journal, Esc to pause.\n' +
    'Bindings and language can be changed in Settings.\n\n' +
    'Third-party notices are in Licenses and the in-game credits/settings.\n' +
    'No general license to redistribute the original game content is implied.\n\n' +
    'Source commit: ' + commit + '\n');
  const sha256 = Object.fromEntries(files(payload).map(([name, full]) => [name, hash(full)]));
  for (const required of ['DIVINIUM_Shardana.exe', 'UnityPlayer.dll', 'DIVINIUM_Shardana_Data/globalgamemanagers'])
    assert(sha256[required], 'Missing Windows runtime file: ' + required);
  const info = { schemaVersion: 1, releaseVersion: version, sourceCommit: commit, platform: report.platform,
    unity: report.unity, buildErrors: report.errors, buildWarnings: report.warnings, scenes: report.scenes,
    verification: { compilation: 'PASS', standaloneNewGame: 'not-run', standaloneFreshProcessReload: 'not-run' },
    excludedFiles, sha256 };
  fs.writeFileSync(path.join(payload, 'BuildInfo.json'), JSON.stringify(info, null, 2) + '\n');
  for (const [name, full] of files(payload)) {
    if (name !== 'BuildInfo.json') assert.equal(hash(full), info.sha256[name], 'Packaging changed file: ' + name);
    fs.utimesSync(full, Number(epoch), Number(epoch));
  }
  execFileSync('zip', ['-q', '-X', '-r', path.resolve(archive), rootName], { cwd: destination });
  execFileSync('unzip', ['-tq', archive]);
  const digest = hash(archive);
  fs.writeFileSync(checksum, digest + '  ' + path.basename(archive) + '\n');
  return { archive, checksum, bytes: fs.statSync(archive).size, sha256: digest,
    sourceCommit: commit, runtimeFiles: Object.keys(sha256).length, excludedFiles };
}
if (require.main === module) {
  const { values } = parseArgs({ options: Object.fromEntries(
    ['build', 'report', 'output', 'version', 'commit'].map(name => [name, { type: 'string' }])) });
  assert(values.build && values.report && values.output && values.version && values.commit,
    'Usage: node package_c1_windows.cjs --build BUILD --report REPORT --output OUTPUT --version VERSION --commit COMMIT');
  const root = path.resolve(__dirname, '../..');
  execFileSync('git', ['diff', '--exit-code', values.commit, '--', 'Assets', 'Packages', 'ProjectSettings'], { cwd: root });
  assert.equal(execFileSync('git', ['ls-files', '--others', '--exclude-standard', '--', 'Assets', 'Packages', 'ProjectSettings'],
    { cwd: root, encoding: 'utf8' }).trim(), '', 'Uncommitted runtime inputs');
  const epoch = execFileSync('git', ['show', '-s', '--format=%ct', values.commit], { cwd: root, encoding: 'utf8' }).trim();
  console.log(JSON.stringify(packageWindows({ ...values, epoch }), null, 2));
}
module.exports = { packageWindows };
