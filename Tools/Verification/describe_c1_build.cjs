const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const { execFileSync } = require('node:child_process');

const [buildPath, reportPath, commit, nativePath] = process.argv.slice(2);
assert(buildPath && reportPath && nativePath && /^[a-f0-9]{40}$/.test(commit || ''),
  'Usage: node describe_c1_build.cjs BUILD BUILD_REPORT SOURCE_COMMIT NATIVE_EVIDENCE');
const root = path.resolve(__dirname, '../..');
const build = path.resolve(buildPath);
const report = JSON.parse(fs.readFileSync(reportPath));
assert.equal(report.result, 'Succeeded');
assert.equal(path.resolve(report.output), build);
assert.equal(report.errors, 0);
const runtime = ['Assets', 'Packages', 'ProjectSettings'];
execFileSync('git', ['diff', '--exit-code', commit, '--', ...runtime], { cwd: root });
assert.equal(execFileSync('git', ['ls-files', '--others', '--exclude-standard', '--', ...runtime],
  { cwd: root, encoding: 'utf8' }).trim(), '', 'Uncommitted runtime inputs');
for (const name of ['StandaloneIntegral.txt', 'StandaloneReload.txt'])
  assert.equal(fs.readFileSync(path.join(nativePath, name), 'utf8').trim(), 'PASS', name);
function files(directory, relative = '') {
  return fs.readdirSync(directory).sort().flatMap(name => {
    const full = path.join(directory, name), key = path.posix.join(relative, name);
    return fs.statSync(full).isDirectory() ? files(full, key) : name === 'BuildInfo.json' ? [] : [[key, full]];
  });
}
const sha256 = Object.fromEntries(files(build).map(([name, full]) =>
  [name, crypto.createHash('sha256').update(fs.readFileSync(full)).digest('hex')]));
assert(sha256['DIVINIUM_Shardana.x86_64']);
const manifest = { sourceCommit: commit, platform: 'Linux x86_64', unity: report.unity,
  buildErrors: report.errors, buildWarnings: report.warnings, scenes: report.scenes,
  sourceRuntimeUnchanged: true, verification: { standaloneNewGame: 'PASS',
    standaloneFreshProcessReload: 'PASS', evidence: path.resolve(nativePath) }, sha256 };
fs.writeFileSync(path.join(build, 'BuildInfo.json'), JSON.stringify(manifest, null, 2) + '\n');
console.log(JSON.stringify({ sourceCommit: commit, files: Object.keys(sha256).length, native: 'PASS' }));
