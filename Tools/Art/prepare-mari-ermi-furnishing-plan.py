"""Propose furnishing on the frozen village plan; never build or edit a Unity scene."""
import argparse
import hashlib
import importlib.util
import json
import math
import re
from pathlib import Path

import numpy as np
from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import nearest_points, unary_union

ROOT = Path(__file__).resolve().parents[2]
DOC = ROOT / "Docs/Design/Territorio_1a1"
ART = ROOT / "Assets/Art/Environment/TerritoryStudy"
spec = importlib.util.spec_from_file_location("assembly", ROOT / "Tools/Art/prepare-mari-ermi-assembly.py")
assembly = importlib.util.module_from_spec(spec)
spec.loader.exec_module(assembly)


def footprint(x, z, width, depth, yaw=0):
    return translate(rotate(box(-width/2, -depth/2, width/2, depth/2), -yaw, origin=(0, 0)), x, z)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--fragment", type=Path)
    args = parser.parse_args()
    paths = [DOC / "Mari_Ermi_12.json", ART / "VillageAssembly.json", ART / "VillageLife.json", ART / "Landscape.json",
             ROOT / "Assets/Art/Environment/Chapter01/MariErmi/VillageBoundaryProps.json",
             ROOT / "Assets/Art/Environment/Chapter01/MariErmi/FoliageShrubPrototype.json"]
    plan, village, life, landscape, props, shrub = [json.loads(p.read_text()) for p in paths]
    buildings = unary_union([footprint(b["x"], b["z"], b["w"], b["d"], b["bearing"]-180) for b in plan["buildings"]])
    roads = [LineString(assembly.smooth(r["points"])) for r in plan["roads"]]
    road_area = unary_union([r.buffer(p["width"]/2+.4) for r, p in zip(roads, plan["roads"])])
    entrances = unary_union([LineString(assembly.smooth([(p["x"], p["z"]) for p in e["points"]])).buffer(.9) for e in village["entrances"]])
    spaces = unary_union([box(s["x"]-s["w"]/2, s["z"]-s["d"]/2, s["x"]+s["w"]/2, s["z"]+s["d"]/2) for s in plan["spaces"]])
    plaza = Point(0, 0).buffer(11.5)
    blocked = unary_union([buildings.buffer(.6), road_area, entrances, spaces.buffer(.35), plaza])
    trees = np.array([[t["position"]["x"], t["position"]["z"]] for data in (village, landscape) for w in data["woods"] for t in w["trees"]])
    tree_geoms = [Point(*p) for p in trees]

    def tree_collision(poly, centre, radius=4):
        near = np.flatnonzero(np.sum((trees-np.asarray(centre))**2, axis=1) < radius*radius)
        return any(poly.distance(tree_geoms[i]) < .45 for i in near)

    chains = [
        ("T1", "Margine nord-est", [[65,7],[64,20],[57,39],[48,48]], [70,26]),
        ("T2", "Margine nord-est alto", [[48,48],[27,56],[1,58]], [41,61]),
        ("T3", "Margine nord", [[1,58],[-25,58],[-47,47]], [-23,65]),
        ("T4", "Margine nord-ovest", [[-47,47],[-61,40],[-68,21],[-70,-1]], [-76,26]),
        ("T5", "Margine sud-ovest", [[-70,-7],[-69,-31],[-62,-49],[-51,-57]], [-76,-31]),
        ("T6", "Margine degli orti", [[-51,-57],[-27,-58],[-2,-59]], [-28,-65]),
        ("T7", "Margine meridionale", [[-2,-59],[22,-56],[45,-50],[60,-38]], [27,-65]),
        ("T8", "Margine sud-est", [[60,-38],[65,-18],[65,-1]], [72,-22]),
    ]
    variants = {
        "P0": {"label":"Integra, consumata", "detail":"Modello madre approvato. Pali e traverse ancora in posizione, con il legno gi\u00e0 coerente con il villaggio."},
        "P1": {"label":"Pali spezzati", "detail":"Tre o quattro pali centrali spezzati a quote diverse; traverse ancora sostenute. Nessun pezzo sospeso e nessun taglio uniforme."},
        "P2": {"label":"Campata ceduta", "detail":"Montanti bassi e parte della campata poggiata sul terreno verso l'esterno. Il materiale caduto resta fuori da strade e passaggi."},
        "PX": {"label":"Tratto scomparso", "detail":"Assenza della campata, non un nuovo modello. Lascia leggere il deterioramento del perimetro e rispetta gli alberi gi\u00e0 presenti."},
        "L0": {"label":"Integro, spento", "detail":"Modello madre approvato. Resta spento nella scena abbandonata; l'eventuale accensione della base non \u00e8 implementata da questa pianta."},
        "L1": {"label":"Lanterna mancante", "detail":"Palo e braccio restano; gancio deformato e lanterna perduta. Eventuali resti sono raccolti alla base, sul lato fuori dal passaggio."},
        "L2": {"label":"Palo spezzato", "detail":"Moncone di circa 40 cm e parte superiore poggiata a terra verso l'esterno. Nessun elemento galleggiante e nessun crollo su una via."},
    }
    fences, fence_shapes = [], []
    cycle = ["P0"]*4+["P1"]*2+["P2"]*2+["P1","P0"]
    for group_index, (identifier, label, points, label_at) in enumerate(chains):
        line = LineString(points)
        count = max(1, round(line.length/3.5))
        cells = []
        for i in range(count):
            d = (i+.5)*line.length/count
            p = line.interpolate(d)
            before, after = line.interpolate(max(0,d-.5)), line.interpolate(min(line.length,d+.5))
            v = np.array([after.x-before.x, after.y-before.y]); v /= np.linalg.norm(v)
            outward = [float(v[1]),float(-v[0])]
            yaw = math.degrees(math.atan2(-v[1],v[0]))
            state = cycle[(i+group_index*2)%len(cycle)]
            centre = [p.x,p.y]
            poly = footprint(*centre,3.51,.5,yaw)
            if state == "P2":
                centre = [p.x+outward[0]*.85,p.y+outward[1]*.85]
                poly = footprint(*centre,3.51,2.1,yaw)
            if poly.intersects(blocked) or tree_collision(poly,centre):
                state = "PX"
            else:
                fence_shapes.append(poly)
            cells.append({"x":round(p.x,3),"z":round(p.y,3),"yaw":round(yaw,3),"variant":state,"outward":[round(n,5) for n in outward]})
        fences.append({"id":identifier,"kind":"palisade","label":label,"points":points,"labelAt":label_at,"modules":cells})
    fences_union = unary_union(fence_shapes)

    lamps = []
    lamp_specs = [
        ("L01",60,-1.7,"L0","Ingresso orientale"), ("L02",12.4,-2,"L0","Bordo orientale della piazza"),
        ("L03",-11,8.5,"L0","Accesso alla casa comune"), ("L04",14.2,22,"L0","Lato del mercato"),
        ("L05",15.5,-13.7,"L0","Vicinanza della corte C1, senza scegliere il rifugio narrativo"),
        ("L06",-50,9.5,"L0","Davanti al deposito della pesca"), ("L07",-2,-27,"L1","Via degli orti"),
        ("L08",-26.5,31.5,"L1","Vicolo nord-ovest"), ("L09",48,30,"L2","Margine delle case nord-est"),
        ("L10",-46,-29.3,"L2","Vicolo sud-ovest"),
    ]
    lamp_shapes = []
    aims = {"L03":(-12,12),"L04":(9,17),"L05":(20,-15),"L06":(-52,4)}
    for identifier,x,z,state,label in lamp_specs:
        target = Point(*aims[identifier]) if identifier in aims else nearest_points(Point(x,z),unary_union(roads))[1]
        yaw = math.degrees(math.atan2(-(target.y-z),target.x-x))
        fall = [1,0] if x>0 else [-1,0]
        if state == "L2":
            poly = footprint(x+fall[0]*1.35,z+fall[1]*1.35,2.95,.65,0)
        else:
            poly = translate(rotate(box(-.125,-.24,.87,.24),-yaw,origin=(0,0)),x,z)
        if poly.buffer(.15).intersects(blocked) or poly.intersects(fences_union) or tree_collision(poly,[x,z]):
            raise ValueError("Lamp clearance requires a design change: "+identifier)
        lamp_shapes.append(poly)
        lamps.append({"id":identifier,"kind":"lamp","label":label,"x":x,"z":z,"yaw":round(yaw,3),"variant":state,"fall":fall,"lit":False})

    shrubs, shrub_shapes = [], []
    occupied = unary_union([blocked.buffer(.25),fences_union.buffer(.35),unary_union(lamp_shapes).buffer(.4)])
    rng = np.random.default_rng(20261201)
    groups = [
        ("B01","Macchia A1, fra casa comune e abitazioni",8,Polygon(next(v["points"] for v in plan["vegetation"] if v["id"]=="A1"))),
        ("B02","Macchia A2, margine sud-est",8,Polygon(next(v["points"] for v in plan["vegetation"] if v["id"]=="A2"))),
        ("B03","Macchia A3, lato del deposito",10,Polygon(next(v["points"] for v in plan["vegetation"] if v["id"]=="A3"))),
        ("B04","Esterno del rudere H3",4,Point(24,-44).buffer(4.5)),
        ("B05","Esterno del rudere H7",4,Point(-42,15).buffer(4)),
        ("B06","Esterno del rudere H10",4,Point(18,43).buffer(4.5)),
        ("B07","Transizione verso il bosco nord-ovest",5,Point(-49,39).buffer(4.5)),
        ("B08","Margine esterno dell'orto O1",4,Point(-24,54).buffer(3.2)),
        ("B09","Margine meridionale degli orti",3,Point(-13,-53.5).buffer(3)),
        ("B10","Esterno della corte C3",5,Point(51,23).buffer(3)),
        ("B11","Retro dello spazio di lavoro L1",4,Point(-63,-24).buffer(3.5)),
        ("B12","Transizione verso il bosco sud-est",5,Point(42,-43).buffer(4.5)),
    ]
    centres = []
    for identifier,label,count,area in groups:
        plants = []
        for attempt in range(50000):
            x,z = rng.uniform(*area.bounds[::2]),rng.uniform(*area.bounds[1::2])
            p = Point(x,z); shape = p.buffer(1.15)
            if not area.contains(p) or shape.intersects(occupied) or tree_collision(shape,[x,z],2.0): continue
            if any(math.hypot(x-a,z-b)<2.05 for a,b in centres): continue
            x,z = round(float(x),3),round(float(z),3)
            centres.append((x,z)); shrub_shapes.append(Point(x,z).buffer(1.15))
            plants.append({"x":x,"z":z,"yaw":round(float(rng.uniform(0,360)),2)})
            if len(plants)==count: break
        if len(plants)!=count: raise ValueError(f"Insufficient clear shrub space for {identifier}: {len(plants)}/{count}")
        shrubs.append({"id":identifier,"kind":"shrub","label":label,"x":round(float(np.mean([p["x"] for p in plants])),2),
                       "z":round(float(np.mean([p["z"] for p in plants])),2),"plants":plants})

    before = json.loads((args.evidence/"Before.json").read_text())
    def unchanged(prefix):
        return all(hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==digest for p,digest in before.items() if p.startswith(prefix))
    checks = {
        "approved_base_not_replaced":hashlib.sha256(paths[0].read_bytes()).hexdigest()==before[str(paths[0].relative_to(ROOT))], "same_metric_origin":plan["metresPerUnit"]==1,
        "base_models_artist_approved":props["approved"] and shrub["approved"],
        "no_unity_scene_edit":unchanged("Assets/Scenes/"),
        "only_two_new_damage_concepts_per_model":len([k for k in variants if k.startswith("P") and k not in ("P0","PX")])==2 and len([k for k in variants if k.startswith("L") and k!="L0"])==2,
        "all_placed_fence_footprints_clear":all(not p.intersects(blocked) for p in fence_shapes),
        "lamps_keep_roads_doors_spaces_and_plaza_clear":all(not p.intersects(blocked) for p in lamp_shapes),
        "all_lamps_unlit":all(not p["lit"] for p in lamps),
        "six_intact_two_missing_two_fallen_lamps":[sum(p["variant"]==s for p in lamps) for s in ("L0","L1","L2")]==[6,2,2],
        "sixty_four_shrubs_in_twelve_groups":len(centres)==64 and len(shrubs)==12,
        "shrub_crowns_clear_of_occupied_areas":all(not p.intersects(occupied) for p in shrub_shapes),
        "root_spacing_at_least_two_metres":all(math.hypot(x-a,z-b)>=2.04 for i,(x,z) in enumerate(centres) for a,b in centres[:i]),
        "native_geometry_not_modified":unchanged("Assets/Art/Environment/Chapter01/MariErmi/Sources/") and unchanged("Assets/Art/Environment/Chapter01/MariErmi/Exports/"),
        "no_new_campaign_data":unchanged("Assets/GameData/"),
    }
    data={"schema":"mari-ermi-furnishing-layout-r18","status":"proposal_for_review_not_built","approved":False,"damageModelsCreated":False,
          "metresPerUnit":1,"originEasting":plan["originEasting"],"originNorthing":plan["originNorthing"]}
    data.update({"sources":[{"path":str(p.relative_to(ROOT)),"sha256":hashlib.sha256(p.read_bytes()).hexdigest()} for p in paths],
                 "variants":variants,"palisades":fences,"lamps":lamps,"shrubGroups":shrubs,
                 "gates":[{"id":"E","x":65,"z":3,"width":8,"label":"Varco sulla strada esistente verso il bivio"},
                          {"id":"O","x":-70,"z":-4,"width":6,"label":"Varco di servizio; nessun nuovo collegamento di campagna"}],
                 "basePlan":plan,"accessPaths":[{"id":e["id"],"points":[[p["x"],p["z"]] for p in e["points"]]} for e in village["entrances"]]})
    out=DOC/"Mari_Ermi_Allestimento_18.json"
    out.write_text(json.dumps(data,ensure_ascii=True,indent=2)+"\n")
    if args.fragment:
        payload=json.dumps(data,ensure_ascii=True,separators=(",",":")).replace("<","\\u003c")
        content,count=re.subn(r'(<script id="me18-data" type="application/json">).*?(</script>)',lambda m:m[1]+payload+m[2],args.fragment.read_text(),flags=re.S)
        if count!=1: raise ValueError("Exactly one furnishing data block is required.")
        args.fragment.write_text(content)
    args.evidence.mkdir(parents=True,exist_ok=True)
    report={"passed":sum(bool(v) for v in checks.values()),"total":len(checks),"checks":checks,
            "fenceModules":sum(len(f["modules"]) for f in fences),"fenceStates":{s:sum(p["variant"]==s for f in fences for p in f["modules"]) for s in ("P0","P1","P2","PX")},
            "lamps":len(lamps),"shrubs":len(centres)}
    (args.evidence/"LayoutGeometry.json").write_text(json.dumps(report,indent=2)+"\n")
    print(json.dumps(report,indent=2))
    if not all(checks.values()): raise SystemExit(1)


if __name__=="__main__": main()
