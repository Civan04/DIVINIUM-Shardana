"""Import approved C1 NPC/creature cells byte-for-byte, without editing their art."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import shutil
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
PATTERN = re.compile(r'_(basso_destra|basso_sinistra|alto_destra|alto_sinistra|fronte|retro|destra|sinistra)(?:_(\d\d))?_(64|96)x\3$')
DIRECTIONS = {'fronte', 'retro', 'destra', 'sinistra', 'basso_destra', 'basso_sinistra', 'alto_destra', 'alto_sinistra'}


def plan(source):
    groups = {
        'Caliel': 'Caliel/Proposte/Base_Adulta_B_2026_12_10',
        'Chamuel': 'Chamuel/Proposte/Base_Infantile_B_2026_12_10',
        'Pastore': 'NPC/Pastore/Proposte/Base_B_2026_12_11',
        'Pecora': 'Animali/Pecora/Proposte/Idle_2026_12_11',
        'Limarra': 'Creature/Limarra/Proposte/Idle_2026_12_11',
        'Frazigu': 'Creature/Frazigu/Proposte/Idle_2026_12_11',
        'Cascia': 'Creature/Cascia_Macedda/Proposte/Idle_2026_12_11',
        'Regolatore': 'Creature/Regolatore/Proposte/Idle_2026_12_12',
        'Pulsatore': 'Creature/Pulsatore/Proposte/Idle_2026_12_12',
        'Guardia': 'NPC/Guardie_Atlantide/Proposte/Base_B_2026_10_24',
        'Cittadino': 'NPC/Cittadini_Atlantide/Proposte/Base_B_2026_12_11',
    }
    entries = []
    for group, folder in groups.items():
        for path in sorted((source / folder).rglob('*.png')):
            if 'Frame_singoli' not in path.parts or 'v01_Frontali' in path.parts:
                continue
            match = PATTERN.search(path.stem)
            if not match:
                raise ValueError(f'Unrecognized cell: {path}')
            direction, index, dimension = match.groups()
            size = int(dimension)
            character = group
            if group == 'Guardia':
                character += 'Femminile' if 'Femminile' in path.parts else 'Maschile'
            elif group == 'Cittadino':
                character += next(v for v in ('Uomo', 'Donna') if v in path.parts)
                character += next(v for v in ('Ardesia', 'Salvia', 'Terracotta') if v in path.parts)
            elif group == 'Cascia':
                character += 'Aperta' if '_Aperto_' in path.name else 'Chiusa'
            action = 'walk' if index else 'idle'
            category = action + ('_diagonali' if '_' in direction else '_cardinali')
            with Image.open(path) as original:
                image = original.convert('RGBA')
                bounds = image.getbbox()
                if image.size != (size, size) or set(image.getchannel('A').getdata()) != {0, 255} or not bounds or bounds[3] != size - 4:
                    raise ValueError(f'Invalid dimensions/alpha/contact plane: {path}: {bounds}')
            entries.append(dict(character=character, category=category, action=action,
                                direction=direction, frame=int(index or 1), cellSize=size,
                                assetPath=f'Assets/Art/Characters/ChapterOne/{character}/{action}_{direction}_{index or "01"}.png',
                                source=path.relative_to(source).as_posix(),
                                sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
    for character in sorted({e['character'] for e in entries}):
        cells = [e for e in entries if e['character'] == character]
        if {e['direction'] for e in cells if e['action'] == 'idle'} != DIRECTIONS:
            raise ValueError(f'Missing idle directions: {character}')
        expected = 32 if character.startswith('Guardia') else 8
        if len(cells) != expected or len({(e['action'], e['direction'], e['frame']) for e in cells}) != expected:
            raise ValueError(f'Incomplete/duplicate character: {character}: {len(cells)}')
    if len(entries) != 192:
        raise ValueError(f'Expected 192 approved cells, found {len(entries)}')
    return entries


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source', type=Path, required=True)
    parser.add_argument('--project', type=Path, default=ROOT)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    entries = plan(args.source)
    if args.apply:
        for entry in entries:
            target = args.project / entry['assetPath']
            target.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(args.source / entry['source'], target)
            if hashlib.sha256(target.read_bytes()).hexdigest() != entry['sha256']:
                raise IOError(f'Copy verification failed: {target}')
        manifest = dict(schemaVersion=1, sourceRoot=str(args.source), pixelsPerUnit=32,
                        groundInsetPixels=4, approval='Author authorized integration on 2026-12-13; Regolatore accepted for delivery.', entries=entries)
        (args.project / 'Assets/Art/Characters/ChapterOneSpriteManifest.json').write_text(json.dumps(manifest, indent=2) + '\n')
    print(json.dumps({c: len([e for e in entries if e['character'] == c]) for c in sorted({e['character'] for e in entries})}, indent=2))


if __name__ == '__main__':
    main()
