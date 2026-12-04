"""Local coast correction and C1 access; geographic inputs and village stay frozen."""
import argparse
import hashlib
import importlib.util
import json
import math
from pathlib import Path
import numpy as np
from shapely import contains_xy, distance, points
from shapely.geometry import Polygon, Point, LineString, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'Assets/Art/Environment/TerritoryStudy'
spec = importlib.util.spec_from_file_location('assembly', ROOT/'Tools/Art/prepare-mari-ermi-assembly.py')
assembly = importlib.util.module_from_spec(spec); spec.loader.exec_module(assembly)


def main():
    parser = argparse.ArgumentParser(); parser.add_argument('evidence', type=Path); args = parser.parse_args()
    paths = [ART/n for n in ('ScaleStudy.json','Dressing.json','VillageAssembly.json','Landscape.json','VillageFurnishing.json')]
    base, dressing, village, landscape, furnishing = [json.loads(p.read_text()) for p in paths]
    water = unary_union([Polygon([(p['x'],p['z']) for p in s['rings'][0]['points']],
        [[(p['x'],p['z']) for p in r['points']] for r in s['rings'][1:]]) for s in base['water']])
    sea = max((Polygon([(p['x'],p['z']) for p in s['rings'][0]['points']],
        [[(p['x'],p['z']) for p in r['points']] for r in s['rings'][1:]]) for s in base['water']), key=lambda p:p.area)
    old_boundary = Polygon([(p['x'],p['z']) for p in dressing['boundary']])
    patches = [village['patch'],*dressing['patches']]
    tiles = {(t['x'],t['z']):t for t in base['tiles']}

    def heights(x,z):
        x,z = np.broadcast_arrays(np.asarray(x,dtype=float),np.asarray(z,dtype=float)); out = np.full(x.shape,np.nan)
        for p in patches:
            take = np.isnan(out)&(x>=p['x'])&(z>=p['z'])&(x<p['x']+(p['width']-1)*p['step'])&(z<p['z']+(p['rows']-1)*p['step'])
            out[take] = assembly.sample(p,x[take],z[take])
        for tx,tz in set(zip((np.floor(x[np.isnan(out)]/2048)*2048).astype(int),(np.floor(z[np.isnan(out)]/2048)*2048).astype(int))):
            take=np.isnan(out)&(x>=tx)&(x<tx+2048)&(z>=tz)&(z<tz+2048)
            tile=tiles[(tx,tz)]; p={**tile,'width':tile['side'],'rows':tile['side']}
            out[take]=assembly.sample(p,x[take],z[take])
        if np.any(np.isnan(out)): raise ValueError('Uncovered terrain sample')
        return out

    path_points=assembly.smooth([[-70,-4],[-109,-8],[-156,-32],[-205,-54],[-248,-68],[-274,-73]])
    access=LineString(path_points)
    # Follow the existing sea contour, not a fictional straight shoreline.
    coast_line=sea.exterior
    anchor=coast_line.project(Point(-280,-75)); coast_points=[coast_line.interpolate(anchor+t).coords[0] for t in np.arange(-46,47,2)]
    beach=LineString(coast_points).buffer(24,cap_style='flat').difference(water.buffer(1.8))
    playable=unary_union([old_boundary,access.buffer(12),beach]).difference(water.buffer(1.8))
    if playable.geom_type!='Polygon': raise ValueError('Beach must connect to village without crossing a pond')
    # Short segments follow slopes; tall walls no longer bridge long uneven terrain spans.
    ring=LineString(playable.exterior.coords); length=ring.length; count=math.ceil(length/3)
    boundary=[{'x':round(ring.interpolate(i*length/count).x,4),'z':round(ring.interpolate(i*length/count).y,4)} for i in range(count)]
    x0,z0,x1,z1,step=-768,-512,-80,1024,2
    xx,zz=np.meshgrid(np.arange(x0,x1+step,step),np.arange(z0,z1+step,step)); pp=points(xx,zz)
    original=heights(xx,zz); wd=distance(pp,water); wet=contains_xy(water,xx,zz)
    sea_distance=distance(pp,sea); bank=np.clip(sea_distance/26,0,1)
    target=np.where(bank<1,np.maximum(original,.5)*bank+.075*(1-bank),original)
    target=np.where(wet,-1.2,target)
    edge=np.minimum.reduce([xx-x0,x1-xx,zz-z0,z1-zz]); blend=np.clip(edge/24,0,1); blend=blend*blend*(3-2*blend)
    yy=original*(1-blend)+target*blend
    width=18+4*np.sin(xx*.027)*np.cos(zz*.023)
    sand=np.clip(1-wd/width,0,1)
    wear=np.clip(1-distance(pp,access)/2.6,0,1)*(0.65+.35*np.sin(xx*.11+zz*.04)**2)
    patch={'id':'CoastGround','x':x0,'z':z0,'step':step,'width':xx.shape[1],'rows':xx.shape[0],
        'heights':np.round(yy.ravel(),4).tolist(),'sand':np.round(sand.ravel(),4).tolist(),'trampled':np.round(wear.ravel(),4).tolist()}
    def ground(x,z): return assembly.sample(patch,np.asarray(x),np.asarray(z))
    core=box(-79,-76,79,76)
    forest_area=unary_union([box(-550,-85,-80,820),box(-490,-470,60,-105),box(-230,-155,-80,160)])
    forest_area=forest_area.difference(water.buffer(8)).difference(core).difference(access.buffer(10)).difference(beach.buffer(8))
    rng=np.random.default_rng(2026120219); spacing=4.8; occupied={}
    def occupy(x,z):
        key=(math.floor(x/spacing),math.floor(z/spacing))
        if any((x-a)**2+(z-b)**2<spacing**2 for i in range(key[0]-1,key[0]+2) for j in range(key[1]-1,key[1]+2) for a,b in occupied.get((i,j),[])): return False
        occupied.setdefault(key,[]).append((x,z)); return True
    for data in (village,landscape):
        for wood in data['woods']:
            for tree in wood['trees']:
                x,z=tree['position']['x'],tree['position']['z']
                occupied.setdefault((math.floor(x/spacing),math.floor(z/spacing)),[]).append((x,z))
    trees=[]
    for z in np.arange(-465,820,5.5):
        for x in np.arange(-545,60,5.5):
            a,b=x+rng.uniform(-1.5,1.5),z+rng.uniform(-1.5,1.5)
            if not forest_area.contains(Point(a,b)) or not occupy(a,b): continue
            if a>=x1 or a<=x0 or b>=z1 or b<=z0: continue
            trees.append({'position':{'x':round(a,4),'y':round(float(ground(a,b)),4),'z':round(b,4)},
                'height':round(float(rng.uniform(9,16)),3),'yaw':round(float(rng.uniform(0,360)),3)})
    grass=[]
    # Sparse beach fringe and the access edges; the walking line remains legible.
    for _ in range(12000):
        a,b=rng.uniform(-440,-80),rng.uniform(-220,230); p=Point(a,b); d=water.distance(p)
        if d<5 or access.distance(p)<1.9 or not playable.buffer(24).contains(p): continue
        if np.sin(a*.17)+np.cos(b*.2)<-.15: continue
        grass.append({'position':{'x':round(a,4),'y':round(float(ground(a,b)),4),'z':round(b,4)},
            'height':round(float(rng.uniform(.22,.48)),3),'yaw':round(float(rng.uniform(0,360)),3)})
    result={'schema':'mari-ermi-coast-r19','studyOnly':True,'sources':[{'path':str(p.relative_to(ROOT)),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()} for p in paths],
        'patch':patch,'boundary':boundary,'woods':[{'id':'Costa - bosco di schermatura','trees':trees}],'grass':grass,
        'access':[{'x':round(x,4),'z':round(z,4)} for x,z in path_points],
        'beachCentre':{'x':-274,'z':-73},'beachLength':92,'swimmingEnabled':False}
    args.evidence.mkdir(parents=True,exist_ok=True)
    checks={'village_preserved':old_boundary.difference(playable).area<.001,'no_water_inside':playable.intersection(water).area<.001,
        'access_dry':water.distance(access)>.9,'beach_connected':playable.geom_type=='Polygon','barriers_short':all(math.hypot(a['x']-b['x'],a['z']-b['z'])<=3.01 for a,b in zip(boundary,boundary[1:]+boundary[:1])),
        'shore_vertices_submerged':np.all(yy[wet&(edge>24)]<-.1),'forest_away_from_access':all(access.distance(Point(t['position']['x'],t['position']['z']))>=10 for t in trees),
        'native_village_not_modified':all(core.distance(Point(t['position']['x'],t['position']['z']))>0 for t in trees)}
    report={'checks':{k:bool(v) for k,v in checks.items()},'trees':len(trees),'grass':len(grass),'barriers':len(boundary),'accessLength':access.length,'patchVertices':len(patch['heights'])}
    (args.evidence/'CoastGeometry.json').write_text(json.dumps(report,indent=2)+'\n')
    print(json.dumps(report,indent=2))
    if not all(checks.values()): raise ValueError('Coastal design validation failed')
    (ART/'CoastLayout.json').write_text(json.dumps(result,separators=(',',':'))+'\n')


if __name__=='__main__': main()
