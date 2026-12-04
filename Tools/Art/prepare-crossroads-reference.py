import argparse
import json
import re
import xml.etree.ElementTree as ET
from pathlib import Path


def prepare(evidence, fragment):
    root = Path(__file__).resolve().parents[2]
    output = root / 'Docs/Design/Crocevia'
    base = json.loads((root / 'Docs/Design/Cartografia/Sinis_Base_Geografica.geojson').read_text())
    plan = json.loads((output / 'Pianta_01.json').read_text())
    nodes, ways = {}, {}
    for source in ['RealSector.osm', 'EastSector.osm']:
        document = ET.parse(evidence / source).getroot()
        nodes.update({n.get('id'): [float(n.get('lon')), float(n.get('lat'))] for n in document.findall('node')})
        ways.update({w.get('id'): w for w in document.findall('way')})

    features = []
    for feature in base['features']:
        name = feature['properties'].get('name', '')
        if feature['properties'].get('kind') == 'land' or 'Cabras' in name:
            features.append(feature)
    kinds = {}
    for identifier, way in ways.items():
        tags = {t.get('k'): t.get('v') for t in way.findall('tag')}
        references = [n.get('ref') for n in way.findall('nd')]
        if any(n not in nodes for n in references):
            continue
        coordinates = [nodes[n] for n in references]
        closed = len(coordinates) > 3 and references[0] == references[-1]
        natural = tags.get('natural')
        if natural in ['water', 'wetland', 'beach', 'scrub', 'wood'] and closed:
            kind = {'water': 'water', 'wetland': 'wetland', 'beach': 'beach', 'scrub': 'vegetation', 'wood': 'vegetation'}[natural]
        elif 'highway' in tags and tags['highway'] not in ['proposed', 'construction', 'steps']:
            kind = 'road'
        elif tags.get('landuse') in ['farmland', 'forest', 'meadow', 'orchard'] and closed:
            kind = 'fields'
        else:
            continue
        features.append({
            'type': 'Feature',
            'properties': {'kind': kind, 'name': tags.get('name', ''), 'osmWay': identifier},
            'geometry': {'type': 'Polygon' if closed and kind != 'road' else 'LineString',
                         'coordinates': [coordinates] if closed and kind != 'road' else coordinates}
        })
        kinds[kind] = kinds.get(kind, 0) + 1

    geography = {'type': 'FeatureCollection', 'features': features,
                 'source': 'OpenStreetMap contributors, ODbL; existing coast/Cabras extract plus API extracts 2026-11-27',
                 'note': 'Mari Ermi uses published OSM wetland way 72445407, not the old schematic pond outline. Roads are contemporary reference only.'}
    (output / 'Territorio_Reale_01.geojson').write_text(json.dumps(geography, ensure_ascii=False, separators=(',', ':')) + '\n')
    payload = json.dumps({'plan': plan, 'geography': geography}, ensure_ascii=False, separators=(',', ':'))
    text = fragment.read_text()
    text, count = re.subn(r'(<script type="application/json" id="crocevia-study-data">)[\s\S]*?(</script>)',
                         lambda m: m[1] + payload.replace('</', '<\\/') + m[2], text, count=1)
    if count != 1:
        raise ValueError('Missing unique study data element.')
    if len(text.encode()) >= 1_000_000:
        raise ValueError('Study exceeds inline size budget.')
    fragment.write_text(text)
    report = {'features': len(features), 'osmFeatures': kinds, 'fragmentBytes': len(text.encode()),
              'bounds': plan['bounds'], 'sourceDate': plan['date'], 'newGameSceneBuilt': False}
    (evidence / 'Sources.json').write_text(json.dumps(report, indent=2))
    print(json.dumps(report))


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('evidence', type=Path)
    parser.add_argument('fragment', type=Path)
    args = parser.parse_args()
    prepare(args.evidence, args.fragment)
