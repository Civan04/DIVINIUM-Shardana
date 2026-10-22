"""Validate and copy the author's current PNG frames; never redraw or rescale art."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
import tarfile
import tempfile
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'Assets/Art/Characters'
DATES = {'Kaelo': '2026_10_08', 'Jonah': '2026_10_09', 'Arua': '2026_10_10',
         'Silar': '2026_10_12', 'Tiria': '2026_10_17', 'Cleito': '2026_10_19'}
SUFFIX = re.compile(r'_(basso_destra|basso_sinistra|alto_destra|alto_sinistra|fronte|retro|destra|sinistra)(?:_(\d\d))?_64x64$')
BLOCKS = {'Idle_Cardinali': 'idle_cardinali', 'Idle_Diagonali': 'idle_diagonali',
          'Walk_Cardinali': 'walk_cardinale', 'Walk_Diagonali': 'walk_diagonale',
          'Azioni_Comuni': 'actions', 'Cutscene': 'narrative'}


def destination(character, category, action, direction, frame, source):
    slug = character.lower()
    if category.startswith('idle_'):
        if character == 'Kaelo':
            prefix = 'IdleDiagonal/' if category == 'idle_diagonali' else ''
            return f'{prefix}kaelo_idle_{direction}.png'
        return f'{category}/{slug}_{direction}_idle.png'
    if category.startswith('walk_'):
        if character == 'Kaelo':
            prefix = 'WalkDiagonal/kaelo_walk_diagonale' if category == 'walk_diagonale' else 'Walk/kaelo_walk'
            suffix = {1: '1_passo_sinistro', 2: '2_passaggio', 3: '3_passo_destro'}[frame]
            return f'{prefix}_{direction}_{suffix}.png'
        return f'{category}/{slug}_{direction}_{frame}.png'
    if character == 'Kaelo' and category == 'actions':
        aliases = {'interaction': ('Inspect', 'ispezione', 3), 'pickup': ('Pickup', 'pickup', 3),
                   'hurt': ('Hurt', 'hurt', 2), 'kneel': ('Kneel', 'inginocchiato', 3)}
        folder, name, selected = aliases[action]
        if frame == selected:
            return f'{folder}/kaelo_{name}_{direction}.png'
    return f'{category.title()}/{action}/{source.name}'


def plan(source_root):
    entries = []
    for character, date in DATES.items():
        current = source_root / character / 'Proposte' / f'Ripartenza_JRPG_{date}'
        if not current.is_dir():
            raise ValueError(f'Missing current character source: {current}')
        for suffix, category in BLOCKS.items():
            blocks = list(current.glob('*_' + suffix))
            if not blocks:
                raise ValueError(f'Missing source block: {character}/{suffix}')
            if len(blocks) != 1:
                raise ValueError(f'Ambiguous source block: {blocks}')
            for source in sorted((blocks[0] / 'Frame_singoli').rglob('*.png')):
                match = SUFFIX.search(source.stem)
                if not match:
                    raise ValueError(f'Unknown frame name: {source}')
                direction, frame = match.group(1), int(match.group(2) or 1)
                action = source.stem[len(character) + 1:match.start()]
                if category == 'narrative' and action == 'kneel':
                    common = next(current.glob('*_Azioni_Comuni')) / 'Frame_singoli/Kneel' / source.name
                    if source.read_bytes() != common.read_bytes():
                        raise ValueError(f'Duplicate Kneel differs: {source}')
                    continue
                with Image.open(source) as original:
                    image = original.convert('RGBA')
                    alpha = set(image.getchannel('A').getdata())
                    if image.size != (64, 64) or alpha != {0, 255} or not image.getbbox():
                        raise ValueError(f'Invalid 64x64 binary-alpha frame: {source}')
                    if image.getbbox()[3] > 60:
                        raise ValueError(f'Frame extends below the contact plane: {source}')
                asset = 'Assets/Art/Characters/' + character + '/' + destination(character, category, action, direction, frame, source)
                entries.append({'character': character, 'category': category, 'action': action,
                                'direction': direction, 'frame': frame, 'assetPath': asset,
                                'source': source.relative_to(source_root).as_posix(),
                                'sha256': hashlib.sha256(source.read_bytes()).hexdigest()})
    mannequin = source_root / 'Modello_Comune/Ripartenza_JRPG_2026_10_08/Manichino_B_Base_Completa_v02/Frame_singoli'
    for folder, category in [('01_Idle_Cardinali', 'idle_cardinali'), ('02_Walk_Cardinali', 'walk_cardinale'),
                             ('03_Idle_Diagonali', 'idle_diagonali'), ('04_Walk_Diagonali', 'walk_diagonale')]:
        sources = sorted((mannequin / folder).glob('*.png'))
        if len(sources) != (4 if category.startswith('idle_') else 12):
            raise ValueError(f'Incomplete mannequin block: {folder}')
        for source in sources:
            direction, index = source.stem.removesuffix('_64x64').rsplit('_', 1)
            frame = int(index)
            with Image.open(source) as original:
                image = original.convert('RGBA')
                if image.size != (64, 64) or set(image.getchannel('A').getdata()) != {0, 255} or image.getbbox()[3] > 60:
                    raise ValueError(f'Invalid mannequin frame: {source}')
            asset = 'Assets/Art/Characters/Mannequin/' + destination('Mannequin', category, '', direction, frame, source)
            entries.append({'character': 'Mannequin', 'category': category,
                            'action': 'idle' if category.startswith('idle_') else 'walk',
                            'direction': direction, 'frame': frame, 'assetPath': asset,
                            'source': source.relative_to(source_root).as_posix(),
                            'sha256': hashlib.sha256(source.read_bytes()).hexdigest()})
    paths = [entry['assetPath'] for entry in entries]
    if len(paths) != len(set(paths)):
        raise ValueError('Multiple frames would overwrite the same asset.')
    return entries


def apply(source_root, entries):
    # Preserve the initial dirty checkout outside Assets before the requested replacement.
    backup = Path(tempfile.mkdtemp(prefix='sprite-replacement-', dir=Path.home() / '.cache/divinium-verification'))
    with tarfile.open(backup / 'previous-character-art.tar.gz', 'w:gz') as archive:
        archive.add(ART, arcname='Assets/Art/Characters')
        prototype = ROOT / 'Assets/Art/Prototype/PlayerPrototype.png'
        if prototype.exists():
            archive.add(prototype, arcname='Assets/Art/Prototype/PlayerPrototype.png')
            archive.add(Path(str(prototype) + '.meta'), arcname='Assets/Art/Prototype/PlayerPrototype.png.meta')
    expected = {ROOT / entry['assetPath'] for entry in entries}
    for entry in entries:
        target = ROOT / entry['assetPath']
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source_root / entry['source'], target)
    removed = []
    for character in [*DATES, 'Mannequin']:
        for existing in (ART / character).rglob('*.png'):
            if existing not in expected:
                removed.append(existing.relative_to(ROOT).as_posix())
                existing.unlink()
                Path(str(existing) + '.meta').unlink(missing_ok=True)
    # Replace only the explicit obsolete sprite GUID, preserving all other serialized bytes.
    prototype = ROOT / 'Assets/Art/Prototype/PlayerPrototype.png'
    changed_scenes = []
    if prototype.exists():
        old = re.search(r'^guid: (\w+)$', Path(str(prototype) + '.meta').read_text(), re.M).group(1)
        front_meta = ART / 'Kaelo/kaelo_idle_fronte.png.meta'
        new = re.search(r'^guid: (\w+)$', front_meta.read_text(), re.M).group(1)
        for scene in (ROOT / 'Assets/Scenes').rglob('*.unity'):
            raw = scene.read_bytes()
            updated = raw.replace(('guid: ' + old).encode(), ('guid: ' + new).encode())
            if raw != updated:
                archive_path = backup / scene.relative_to(ROOT)
                archive_path.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(scene, archive_path)
                scene.write_bytes(updated)
                changed_scenes.append(scene.relative_to(ROOT).as_posix())
        prototype.unlink()
        Path(str(prototype) + '.meta').unlink()
        removed.append('Assets/Art/Prototype/PlayerPrototype.png')
    manifest = {'schemaVersion': 1, 'sourceRoot': str(source_root), 'cellSize': 64, 'pixelsPerUnit': 32,
                'pivotPixels': [32, 4], 'walkSequence': [1, 2, 3, 2], 'entries': entries}
    (ART / 'SpriteImportManifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    print(json.dumps({'importedFrames': len(entries), 'backup': str(backup),
                      'removedOldAssets': removed, 'prototypeGuidReplacedIn': changed_scenes}, indent=2))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, required=True)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    entries = plan(args.source.resolve())
    if args.apply:
        apply(args.source.resolve(), entries)
    else:
        print(json.dumps({'frames': len(entries), 'characters': {
            c: len([e for e in entries if e['character'] == c]) for c in [*DATES, 'Mannequin']}}, indent=2))
