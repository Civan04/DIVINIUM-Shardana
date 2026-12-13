const fs = require('node:fs');
const path = require('node:path');
const crypto = require('node:crypto');
const assert = require('node:assert/strict');
const yaml = require('js-yaml');
const root = path.resolve(__dirname, '../..');
const source = process.argv[2];
const evidence = process.argv[3];
assert(source && evidence, 'Usage: node integrate-chapter-one-sprites.cjs VERIFIED_PROJECT EVIDENCE [--transfer]');
const hash = p => crypto.createHash('sha256').update(fs.readFileSync(p)).digest('hex');
function files(base, relative = 'Assets') {
  return fs.readdirSync(path.join(base, relative)).flatMap(name => {
    const p = relative + '/' + name;
    return fs.statSync(path.join(base, p)).isDirectory() ? files(base, p) : [p];
  });
}
function documents(p, monoOnly = false) {
  const raw = fs.readFileSync(p, 'utf8');
  const heads = [...raw.matchAll(/^--- !u!(\d+) &(-?\d+).*$/gm)];
  return new Map(heads.flatMap((h, i) => monoOnly && h[1] !== '114' ? [] :
    [[h[2], yaml.load(raw.slice(raw.indexOf('\n', h.index) + 1, heads[i + 1]?.index ?? raw.length))]]));
}
const manifestPath = 'Assets/Art/Characters/ChapterOneSpriteManifest.json';
const manifest = JSON.parse(fs.readFileSync(path.join(source, manifestPath)));
const profiles = new Set(manifest.entries.map(e => e.character + 'ExplorationAnimations.asset'));
assert.equal(manifest.entries.length, 192);
for (const e of manifest.entries) assert.equal(hash(path.join(source, e.assetPath)), e.sha256);
const scripts = new Set(['CurrentCharacterSpriteBuilder', 'CurrentCharacterSpriteTests', 'ChapterOneSpriteIntegration',
  'ChapterOneSpriteIntegrationTests', 'ChapterOneArenaArtTests', 'CharacterPlaceholderTests', 'ChapterOneAlphaBuild',
  'ChapterOneEnglishCompletion', 'ChapterOneEnglishCompletionTests', 'VeinsClosurePresentationPlayModeChecks',
  'VeinsFinalPolishPlayModeChecks'].flatMap(n =>
  ['Assets/Editor/' + n + '.cs', 'Assets/Editor/' + n + '.cs.meta']));
scripts.add('Assets/Scripts/World/InfestedChestSpritePresentation.cs');
scripts.add('Assets/Scripts/World/InfestedChestSpritePresentation.cs.meta');
function allowed(p) {
  return scripts.has(p) || p === manifestPath || p === manifestPath + '.meta' ||
    p === 'Assets/Art/Characters/ChapterOne.meta' || p.startsWith('Assets/Art/Characters/ChapterOne/') ||
    p.startsWith('Assets/GameData/Characters/') && profiles.has(path.basename(p).replace(/\.meta$/, '')) ||
    p.startsWith('Assets/GameData/Combat/') && p.endsWith('.asset') ||
    p.startsWith('Assets/Dialogue/Chapter01/') && p.endsWith('.asset') ||
    /^Assets\/Localization\/Tables\/(Dialogue|UI_Story)\/\1_en\.asset$/.test(p) ||
    /^Assets\/Scenes\/Story\/Chapter01\/Chapter01_(Cells|Arena|Veins|Territory|SaDomu)\.unity$/.test(p);
}
const changes = [];
const formattingOnly = [];
for (const p of files(source)) {
  const from = path.join(source, p), to = path.join(root, p);
  if (fs.existsSync(to) && hash(from) === hash(to)) continue;
  if (!allowed(p) && p.startsWith('Assets/Localization/Tables/') && p.endsWith('.asset') && fs.existsSync(to)) {
    assert.deepEqual([...documents(from).values()], [...documents(to).values()], 'Unexpected localization value change: ' + p);
    formattingOnly.push(p); continue;
  }
  assert(allowed(p), 'Unexpected verified-project change: ' + p);
  if (p.startsWith('Assets/GameData/Combat/') && fs.existsSync(to)) {
    const a = [...documents(to).values()][0], b = [...documents(from).values()][0];
    b.MonoBehaviour.portrait = a.MonoBehaviour.portrait;
    assert.deepEqual(b, a, 'Enemy gameplay changed: ' + p);
  }
  if (p.startsWith('Assets/Dialogue/Chapter01/')) {
    const a = [...documents(to).values()][0], b = [...documents(from).values()][0];
    function restoreEnglish(old, next) {
      if (!old || typeof old !== 'object') return;
      if (Object.hasOwn(old, 'englishFallback')) next.englishFallback = old.englishFallback;
      const defaults = { blackBackdrop: 0, blackFadeDuration: .8, blackRevealNodeId: null,
        blackOpeningHoldDuration: 0, innerThought: 0, minimumAdvanceDelay: 0 };
      for (const [field, value] of Object.entries(defaults))
        if (!Object.hasOwn(old, field) && Object.hasOwn(next, field)) {
          assert.deepEqual(next[field], value, 'Non-default narrative serialization added: ' + field);
          delete next[field];
        }
      for (const key of Object.keys(old)) restoreEnglish(old[key], next[key]);
    }
    restoreEnglish(a, b);
    assert.deepEqual(b, a, 'Dialogue changed outside English fallbacks: ' + p);
  }
  if (p.startsWith('Assets/Localization/Tables/')) {
    const a = [...documents(to).values()][0], b = [...documents(from).values()][0];
    assert.equal(b.MonoBehaviour.m_TableData.length, a.MonoBehaviour.m_TableData.length);
    for (let i = 0; i < a.MonoBehaviour.m_TableData.length; i++)
      b.MonoBehaviour.m_TableData[i].m_Localized = a.MonoBehaviour.m_TableData[i].m_Localized;
    assert.deepEqual(b, a, 'Localization IDs/metadata changed: ' + p);
  }
  if (p.endsWith('.unity')) {
    const a = documents(to, true), b = documents(from, true);
    for (const [id, old] of a) {
      assert(b.has(id), 'Original scene object removed: ' + p + ' ' + id);
      if (!old.MonoBehaviour) continue;
      const name = old.MonoBehaviour.m_EditorClassIdentifier || '';
      if (name.endsWith('.PlayerSpritePresenter') || name.endsWith('.CombatView')) {
        const next = structuredClone(b.get(id));
        const field = name.endsWith('.CombatView') ? 'fighterVisuals' : 'animationProfile';
        if (Object.hasOwn(old.MonoBehaviour, field)) next.MonoBehaviour[field] = old.MonoBehaviour[field];
        else delete next.MonoBehaviour[field];
        assert.deepEqual(next, old, 'Presentation changed outside sprite references: ' + p + ' ' + id);
        continue;
      }
      if (name.endsWith('.CombatWorldStage')) {
        const next = structuredClone(b.get(id));
        for (const renderer of old.MonoBehaviour.explorationVisuals)
          assert(next.MonoBehaviour.explorationVisuals.some(r => r.fileID === renderer.fileID), 'Existing combat-hide reference lost');
        next.MonoBehaviour.explorationVisuals = old.MonoBehaviour.explorationVisuals;
        assert.deepEqual(next, old, 'Combat stage changed outside renderer visibility: ' + p);
        continue;
      }
      assert.deepEqual(b.get(id), old, 'Unrelated gameplay record changed: ' + p + ' ' + id);
    }
  }
  changes.push({ path: p, added: !fs.existsSync(to), sha256: hash(from) });
}
const removed = files(root).filter(p => !fs.existsSync(path.join(source, p)));
assert.deepEqual(removed, [], 'Existing project assets missing from verified copy');
const guids = new Map();
for (const p of files(source).filter(p => p.endsWith('.meta'))) {
  const guid = fs.readFileSync(path.join(source, p), 'utf8').match(/^guid: (\w+)/m)?.[1];
  if (!guid) continue;
  assert(!guids.has(guid), 'Duplicate GUID: ' + p + ' and ' + guids.get(guid));
  guids.set(guid, p);
}
if (process.argv.includes('--transfer')) for (const entry of changes) {
  const to = path.join(root, entry.path);
  fs.mkdirSync(path.dirname(to), { recursive: true });
  fs.copyFileSync(path.join(source, entry.path), to);
  assert.equal(hash(to), entry.sha256);
}
fs.mkdirSync(evidence, { recursive: true });
fs.writeFileSync(path.join(evidence, 'IntegrationIntegrity.json'), JSON.stringify({
  passed: true, transferred: process.argv.includes('--transfer'), frames: 192, profiles: profiles.size,
  changes, removed, formattingOnly, gameplayRecords: 'unchanged', duplicateGuids: 0
}, null, 2) + '\n');
console.log(JSON.stringify({ passed: true, files: changes.length, added: changes.filter(e => e.added).length,
  transferred: process.argv.includes('--transfer') }));
