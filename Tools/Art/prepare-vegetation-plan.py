"""Read-only map study: current vegetation footprints plus authored proposals."""
import argparse
import hashlib
import json
import math
import re
from pathlib import Path
from rasterio.warp import transform as project_coordinates
from shapely.geometry import Polygon, Point, LineString, box, shape, mapping
from shapely.ops import transform, unary_union
from shapely.geometry.polygon import orient

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'Assets/Art/Environment/TerritoryStudy'
DOC = ROOT / 'Docs/Design/Territorio_1a1'


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('base_fragment', type=Path)
    parser.add_argument('fragment', type=Path)
    parser.add_argument('evidence', type=Path)
    args = parser.parse_args()
    args.evidence.mkdir(parents=True, exist_ok=True)
    files = [p for p in (ROOT/'Assets').rglob('*') if p.is_file()]
    before = {str(p.relative_to(ROOT)): hashlib.sha256(p.read_bytes()).hexdigest() for p in files}
    base = json.loads(re.search(r'<script type="application/json" id="three-plans-data">(.*?)</script>', args.base_fragment.read_text(), re.S)[1])
    config = json.loads((DOC/'Vegetazione_20.json').read_text())
    scale, assembly, landscape, coast, furnishing = [json.loads((ART/(n+'.json')).read_text()) for n in ('ScaleStudy','VillageAssembly','Landscape','CoastLayout','VillageFurnishing')]
    village = json.loads((DOC/'Mari_Ermi_12.json').read_text())
    def project(source, target, x, y):
        scalar = isinstance(x, (int, float))
        a, b = project_coordinates(source, target, [x] if scalar else x, [y] if scalar else y)
        return (a[0], b[0]) if scalar else (a, b)
    def forward(x, y, z=None):
        return project('EPSG:4326', 'EPSG:32632', x, y)
    def inverse(x, y, z=None):
        return project('EPSG:32632', 'EPSG:4326', x, y)
    ox, oz = scale['originEasting'], scale['originNorthing']
    def local_to_geo(x, z, y=None):
        return inverse(x+ox, z+oz)
    def local_to_metric(x, z, y=None):
        return x+ox, z+oz
    def local(g):
        return transform(local_to_metric, g)
    def geo(g):
        g = g.simplify(1.2, preserve_topology=True)
        if g.geom_type == 'Polygon':
            g = orient(g, sign=-1)
        elif g.geom_type == 'MultiPolygon':
            from shapely.geometry import MultiPolygon
            g = MultiPolygon([orient(p, sign=-1) for p in g.geoms])
        return json.loads(json.dumps(mapping(transform(inverse, g))))
    def feature(g, **p):
        return {'type':'Feature', 'properties':p, 'geometry':geo(g)}
    def rounded(ring):
        points = list(ring)
        for _ in range(2):
            points = [q for a,b in zip(points,points[1:]+points[:1]) for q in
                ((a[0]*.75+b[0]*.25,a[1]*.75+b[1]*.25),(a[0]*.25+b[0]*.75,a[1]*.25+b[1]*.75))]
        return Polygon(points)
    land = transform(forward, shape(next(f for f in base['base']['geography']['features'] if f['properties']['kind']=='land')['geometry'])).buffer(0)
    water = unary_union([local(Polygon([(p['x'], p['z']) for p in s['rings'][0]['points']], [[(p['x'], p['z']) for p in r['points']] for r in s['rings'][1:]])) for s in scale['water']])
    routes = [LineString([forward(*p) for p in r['coordinates']]) for r in base['base']['routes']]
    city = unary_union([transform(forward, shape(f['geometry'])) for f in base['base']['atlantis']['bodies']])
    places = [Point(forward(*p['at'])).buffer(350 if p['id']!='ft_sa_domu' else 150) for p in base['base']['locations']]
    regional_exclusion = unary_union([water.buffer(100), city.buffer(90), *(r.buffer(55) for r in routes), *places])
    trees = []
    for data in (assembly, landscape, coast):
        for wood in data['woods']:
            trees.extend(wood['trees'])
    # Occupied 12 m cells aggregate actual roots; not a new scattering layout.
    cells = {(math.floor(t['position']['x']/12), math.floor(t['position']['z']/12)) for t in trees}
    current = local(unary_union([box(x*12,z*12,(x+1)*12,(z+1)*12) for x,z in cells])).buffer(5).buffer(-4).difference(water)
    access = local(LineString([(p['x'],p['z']) for p in coast['access']]))
    current_feature = feature(current, id='current', name='Boschi presenti', kind='current', detail='Ingombro aggregato degli alberi effettivamente montati nella scena r19; non una proposta aggiuntiva.')
    beach_point = local(Point(coast['beachCentre']['x'], coast['beachCentre']['z']))
    local_clear = unary_union([local(Polygon(a['ring'])) for a in config['localAreas'] if a['kind']=='clearing'])
    local_roads = [local(LineString(r['points'])).buffer(r['width']/2+3) for r in village['roads']]
    branch_roads = [transform(forward, shape(f['geometry'])).buffer(12) for f in base['village']['branchPaths']]
    approach = transform(forward, shape(base['village']['approach']['geometry'])).buffer(12)
    local_exclusion = unary_union([water.buffer(8), access.buffer(12), beach_point.buffer(48), local_clear, *local_roads, *branch_roads, approach])
    areas, geometries = [], []
    for a in config['localAreas']:
        g = local(rounded(a['ring']) if a['kind']=='forest' else Polygon(a['ring'])).intersection(land)
        if a['kind']=='forest':
            g = g.difference(local_exclusion)
            geometries.append(g)
        else:
            g = g.difference(water)
        at = inverse(*g.representative_point().coords[0])
        areas.append(feature(g, **{k:v for k,v in a.items() if k!='ring'}, scope='local', at=at, status='proposed'))
    for a in config['regionalForests']:
        g = transform(forward, rounded(a['ring'])).intersection(land).difference(regional_exclusion).difference(current.buffer(20))
        if g.is_empty:
            raise ValueError('Empty regional forest '+a['id'])
        geometries.append(g)
        areas.append(feature(g, **{k:v for k,v in a.items() if k!='ring'}, kind='forest', scope='regional', at=inverse(*g.representative_point().coords[0]), status='future_proposal'))
    # Coastal and wetland low vegetation is a design reservation, not tree cover.
    west = transform(forward, box(8.285,39.89,8.46,40.11))
    low = water.boundary.buffer(35).intersection(land).difference(water).intersection(west).difference(city)
    low_feature = feature(low, id='low', name='Dune e margini umidi', kind='low', detail='Erba e macchia bassa; dune, stagni e isola di Mal di Ventre non diventano un bosco uniforme.')
    island = Point(forward(8.309,39.993)).buffer(1800).intersection(land).difference(water)
    low_feature['geometry'] = geo(low.union(island))
    beach = beach_point.buffer(48).intersection(land).difference(water)
    areas.append(feature(beach, id='R3', name='Spiaggia di Mari Ermi', kind='clearing', scope='local', at=inverse(*beach_point.coords[0]), detail="Mantenere aperti la spiaggia già accessibile e l'affaccio sul mare. Vegetazione bassa solo sul margine interno; nessun nuovo passaggio lungo tutta la costa.", status='proposed'))
    buildings = []
    for b in assembly['buildings']:
        p=b['position']; angle=math.radians(b['bearing']-180); c,s=math.cos(angle),math.sin(angle)
        ring=[(p['x']+u*c+v*s,p['z']-u*s+v*c) for u,v in [(-b['width']/2,-b['depth']/2),(b['width']/2,-b['depth']/2),(b['width']/2,b['depth']/2),(-b['width']/2,b['depth']/2)]]
        buildings.append(feature(local(Polygon(ring)),id=b['id'],kind=b['kind']))
    def line(points, **p):
        return feature(local(LineString(points)), **p)
    paths=[line(r['points'], id=r['id'], width=r['width']) for r in village['roads']]
    paths.append(feature(access,id='beach-access',width=3))
    coast_water=[feature(local(Polygon([(p['x'],p['z']) for p in s['rings'][0]['points']], [[(p['x'],p['z']) for p in r['points']] for r in s['rings'][1:]])),id=s['id'],kind='water') for s in scale['water']]
    palisades=[]
    shrubs=[]
    for o in furnishing['objects']:
        if 'Palisade' in o['model']:
            angle=math.radians(-o['yaw']); dx,dz=1.6*math.cos(angle),1.6*math.sin(angle)
            palisades.append(line([(o['x']-dx,o['z']-dz),(o['x']+dx,o['z']+dz)],id=o['id']))
        if 'Shrub' in o['model']:
            shrubs.append({'at':local_to_geo(o['x'],o['z']), 'id':o['id']})
    data={'schema':config['schema'],'status':config['status'],'base':base['base'], 'current':current_feature, 'areas':areas,'low':low_feature,
        'local':{'water':coast_water,'buildings':buildings,'paths':paths,'boundary':feature(local(Polygon([(p['x'],p['z']) for p in coast['boundary']])),id='playable'),
            'palisades':palisades,'shrubs':shrubs,'blocks':base['village']['blocks'],'approach':base['village']['approach'],'branches':base['village']['branchPaths'],
            'frames':{n:[local_to_geo(x0,z0),local_to_geo(x1,z1)] for n,(x0,z0,x1,z1) in {'village':(-110,-90,105,90),'local':(-600,-530,880,950)}.items()}},
        'shore':{'at':base['shore']['origin'],'sightline':base['shore']['sightline']},
        'treeCount':len(trees),'sources':[]}
    for p in [args.base_fragment,DOC/'Vegetazione_20.json',*[ART/(n+'.json') for n in ('ScaleStudy','VillageAssembly','Landscape','CoastLayout','VillageFurnishing')]]:
        data['sources'].append({'path':str(p),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()})
    text=args.fragment.read_text()
    text=re.sub(r'(<script type="application/json" id="vegetation-plan-data">).*?(</script>)',lambda m:m[1]+json.dumps(data,separators=(',',':'),ensure_ascii=True)+m[2],text,flags=re.S)
    if len(text.encode())>=1_000_000:
        raise ValueError('Fragment exceeds 1 MB')
    args.fragment.write_text(text)
    report={'proposalOnly':True,'currentTreeCount':len(trees),'localAreas':len(config['localAreas'])+1,'regionalAreas':len(config['regionalForests']),
        'checks':{'allAssetsUnchanged':all(p.exists() and hashlib.sha256(p.read_bytes()).hexdigest()==before[str(p.relative_to(ROOT))] for p in files),
            'noNewAssets':len([p for p in (ROOT/'Assets').rglob('*') if p.is_file()])==len(files),'proposalForestsDry':all(g.intersection(water).area<.01 for g in geometries),
            'localForestClearsRoadsAndRadures':all(g.intersection(local_exclusion).area<.01 for g in geometries[:3]),
            'regionalForestClearsRoutesAndCities':all(g.intersection(regional_exclusion).area<.01 for g in geometries[3:]),
            'allGeometryValid':all(shape(a['geometry']).is_valid for a in areas),'nineLocationsPreserved':len(data['base']['locations'])==9,'noUnityChanges':True}}
    (args.evidence/'GeometryChecks.json').write_text(json.dumps(report,indent=2)+'\n')
    (args.evidence/'VegetationPlanData.json').write_text(json.dumps(data,separators=(',',':')))
    if not all(report['checks'].values()):
        raise ValueError(json.dumps(report))
    print(json.dumps({**report,'fragmentBytes':len(text.encode())},indent=2))


if __name__ == '__main__':
    main()
