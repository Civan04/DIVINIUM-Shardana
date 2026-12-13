const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const { test } = require('node:test');
const { execFileSync } = require('node:child_process');
const { packageRelease, isDebug, verifyPayload } = require('./package_c1_release.cjs');

function fixture(t) {
  const root = fs.mkdtempSync(path.join(os.tmpdir(), 'divinium-release-test-'));
  t.after(() => fs.rmSync(root, { recursive: true, force: true }));
  const build = path.join(root, 'Build'); fs.mkdirSync(build);
  const sha256 = {};
  for (const name of ['DIVINIUM_Shardana.x86_64', 'UnityPlayer.so', 'DIVINIUM_Shardana_Data/globalgamemanagers',
    'Licenses/notice.txt', 'Game_BurstDebugInformation_DoNotShip/private.txt', 'Managed/Game.pdb']) {
    const full = path.join(build, name); fs.mkdirSync(path.dirname(full), { recursive: true }); fs.writeFileSync(full, name);
    sha256[name] = crypto.createHash('sha256').update(fs.readFileSync(full)).digest('hex');
  }
  fs.chmodSync(path.join(build, 'DIVINIUM_Shardana.x86_64'), 0o755);
  fs.writeFileSync(path.join(build, 'BuildInfo.json'), JSON.stringify({ platform: 'Linux x86_64', buildErrors: 0,
    sourceCommit: 'a'.repeat(40), unity: '6000.3.8f1', buildWarnings: 4, scenes: ['MainMenu'], sha256,
    verification: { standaloneNewGame: 'PASS', standaloneFreshProcessReload: 'PASS', evidence: '/private/QA' } }));
  return { build, output: path.join(root, 'Packages'), version: '0.1.0-alpha.1', epoch: '0' };
}
test('package preserves runtime bytes, licenses and mode while removing debug and machine paths', t => {
  const options = fixture(t), result = packageRelease(options);
  const destination = path.dirname(result.archive);
  assert.equal(fs.readFileSync(path.join(destination, 'SHA256SUMS-Linux.txt'), 'utf8'),
    result.sha256 + '  ' + path.basename(result.archive) + '\n');
  assert(!fs.existsSync(path.join(destination, 'SHA256SUMS.txt')));
  const manifest = JSON.parse(fs.readFileSync(path.join(result.payload, 'BuildInfo.json')));
  assert(!JSON.stringify(manifest).includes('/private/QA'));
  assert.equal(manifest.verification.manualApproval, 'pending');
  assert.equal(fs.readFileSync(path.join(result.payload, 'UnityPlayer.so'), 'utf8'), 'UnityPlayer.so');
  assert(fs.existsSync(path.join(result.payload, 'Licenses/notice.txt')));
  assert(!fs.existsSync(path.join(result.payload, 'Managed/Game.pdb')));
  assert(fs.statSync(path.join(result.payload, 'DIVINIUM_Shardana.x86_64')).mode & 0o111);
  const entries = execFileSync('tar', ['-tzf', result.archive], { encoding: 'utf8' });
  assert(!entries.includes('DoNotShip')); assert(!entries.includes('.pdb'));
  assert.equal(verifyPayload(result.payload).verified, true);
  fs.appendFileSync(path.join(result.payload, 'UnityPlayer.so'), 'corrupt');
  assert.throws(() => verifyPayload(result.payload), /integrity mismatch/);
  assert.throws(() => packageRelease(options), /overwrite/);
});
test('modified or unrecorded build files are refused before packaging', t => {
  const options = fixture(t); fs.appendFileSync(path.join(options.build, 'UnityPlayer.so'), 'changed');
  assert.throws(() => packageRelease(options), /Changed build file/);
});
test('debug matcher keeps runtime libraries and configuration', () => {
  assert(isDebug('Project_DoNotShip/file.txt')); assert(isDebug('Data/Managed/Code.pdb'));
  assert(!isDebug('Data/Plugins/lib_burst_generated.so')); assert(!isDebug('Data/StreamingAssets/aa/settings.json'));
});
test('unrecorded files and failed native checks cannot be released', t => {
  const options = fixture(t), extra = path.join(options.build, 'personal.save.json');
  fs.writeFileSync(extra, '{}'); assert.throws(() => packageRelease(options), /Unrecorded build files/);
  fs.unlinkSync(extra);
  const file = path.join(options.build, 'BuildInfo.json'), info = JSON.parse(fs.readFileSync(file));
  info.verification.standaloneNewGame = 'FAIL'; fs.writeFileSync(file, JSON.stringify(info));
  assert.throws(() => packageRelease(options));
});
