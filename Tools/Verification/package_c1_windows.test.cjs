const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const assert = require('node:assert/strict');
const { test } = require('node:test');
const { execFileSync } = require('node:child_process');
const { packageWindows } = require('./package_c1_windows.cjs');

function fixture(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'divinium-windows-package-'));
  t.after(() => fs.rmSync(root, { recursive: true, force: true }));
  const build = path.join(root, 'Build'); fs.mkdirSync(build);
  for (const name of ['UnityPlayer.dll', 'DIVINIUM_Shardana_Data/globalgamemanagers',
    'Licenses/notice.txt', 'Game_BurstDebugInformation_DoNotShip/private.txt']) {
    const full = path.join(build, name); fs.mkdirSync(path.dirname(full), { recursive: true }); fs.writeFileSync(full, name);
  }
  const pe = Buffer.alloc(256); pe.writeUInt16LE(0x5a4d); pe.writeUInt32LE(128, 60);
  pe.writeUInt32LE(0x4550, 128); pe.writeUInt16LE(0x8664, 132);
  fs.writeFileSync(path.join(build, 'DIVINIUM_Shardana.exe'), pe);
  const report = path.join(root, 'Report.json');
  fs.writeFileSync(report, JSON.stringify({ result: 'Succeeded', errors: 0, warnings: 4,
    output: build, platform: 'Windows x86_64', unity: '6000.3.8f1', scenes: ['MainMenu'] }));
  return { build, report, output: path.join(root, 'Releases'), version: '0.1.0-alpha.1', commit: 'a'.repeat(40), epoch: '1700000000' };
}
test('Windows ZIP preserves runtime and licenses without inventing gameplay results', t => {
  const options = fixture(t), linux = path.join(options.output, 'v0.1.0-alpha.1');
  fs.mkdirSync(linux, { recursive: true }); fs.writeFileSync(path.join(linux, 'SHA256SUMS-Linux.txt'), 'existing Linux checksum\n');
  const result = packageWindows(options);
  assert.equal(fs.readFileSync(path.join(linux, 'SHA256SUMS-Linux.txt'), 'utf8'), 'existing Linux checksum\n');
  const entries = execFileSync('unzip', ['-Z1', result.archive], { encoding: 'utf8' });
  assert(entries.includes('UnityPlayer.dll')); assert(entries.includes('Licenses/notice.txt')); assert(!entries.includes('DoNotShip'));
  const manifest = JSON.parse(execFileSync('unzip', ['-p', result.archive,
    'DIVINIUM_Shardana-0.1.0-alpha.1-windows-x86_64/BuildInfo.json'], { encoding: 'utf8' }));
  assert.equal(manifest.verification.compilation, 'PASS'); assert.equal(manifest.verification.standaloneNewGame, 'not-run');
  assert(!JSON.stringify(manifest).includes(options.build));
  assert.throws(() => packageWindows(options), /overwrite/);
});
test('Windows package rejects failed compilation and invalid executables', t => {
  const options = fixture(t), report = JSON.parse(fs.readFileSync(options.report));
  report.errors = 1; fs.writeFileSync(options.report, JSON.stringify(report));
  assert.throws(() => packageWindows(options));
  report.errors = 0; fs.writeFileSync(options.report, JSON.stringify(report));
  fs.writeFileSync(path.join(options.build, 'DIVINIUM_Shardana.exe'), 'invalid');
  assert.throws(() => packageWindows(options), /Windows executable/);
});
