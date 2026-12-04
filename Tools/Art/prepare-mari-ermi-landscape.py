"""Densify the approved landscape without changing geography or the village plan."""
import hashlib
import importlib.util
import json
import math
from pathlib import Path

import numpy as np
from rasterio.warp import transform_geom
from shapely import contains_xy, distance, points
from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, Polygon, box, shape
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Art/Environment/TerritoryStudy"
spec = importlib.util.spec_from_file_location("life", ROOT / "Tools/Art/prepare-mari-ermi-life.py")
life_module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(life_module)


def main():
    paths = {"plan": ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json", "assembly": ART / "VillageAssembly.json",
             "life": ART / "VillageLife.json", "base": ART / "ScaleStudy.json", "dressing": ART / "Dressing.json"}
    plan, village, life, base, dressing = [json.loads(paths[k].read_text()) for k in ("plan", "assembly", "life", "base", "dressing")]
    kit = {m["name"]: m for m in json.loads((ROOT / "Assets/Art/Environment/Chapter01/MariErmi/VillageLifeKit.json").read_text())["models"]}
    spatial = json.loads((ROOT / "Docs/Design/Territorio_1a1/Piante_09_Spatial.json").read_text())
    water = unary_union([Polygon([(p["x"], p["z"]) for p in s["rings"][0]["points"]],
                                 [[(p["x"], p["z"]) for p in r["points"]] for r in s["rings"][1:]]) for s in base["water"]])
    buildings = unary_union([translate(rotate(box(-b["w"] / 2, -b["d"] / 2, b["w"] / 2, b["d"] / 2), 180 - b["bearing"], origin=(0, 0)), b["x"], b["z"]) for b in plan["buildings"]])
    roads = [LineString(life_module.assembly.smooth(r["points"])) for r in plan["roads"]]
    road_clear = [p.buffer(r["width"] / 2 + .25) for p, r in zip(roads, plan["roads"])]
    approach = [LineString([(s["x"], s["y"]), (s["z"], s["w"])]) for s in village["pathSegments"] if abs(s["x"]) > 76 or abs(s["z"]) > 76]
    doors = [LineString([(p["x"], p["z"]) for p in e["points"]]) for e in village["entrances"]]
    details = []
    for o in life["objects"]:
        m = kit[o["model"]]
        details.append(translate(rotate(box(m["min"][0], m["min"][2], m["max"][0], m["max"][2]), -o["yaw"], origin=(0, 0)), o["position"]["x"], o["position"]["z"]))
    props = [Point(o["position"]["x"], o["position"]["z"]).buffer(life_module.radius(o, kind)) for kind in ("camps", "rocks", "timber") for o in village[kind]]
    shore = base["shore"]; camera = shore["camera"]; actor = shore["actors"][0]["position"]
    shore_view = LineString([(camera["x"], camera["z"]), (actor["x"], actor["z"])]).buffer(3.4)
    grass_block = unary_union([buildings.buffer(.65), *road_clear, *[p.buffer(2) for p in approach],
                              *[p.buffer(1.05) for p in doors], *[p.buffer(.3) for p in details],
                              *props, Point(0, 0).buffer(10.8), shore_view, water.buffer(1.1)])
    spaces = [box(s["x"] - s["w"] / 2, s["z"] - s["d"] / 2, s["x"] + s["w"] / 2, s["z"] + s["d"] / 2) for s in plan["spaces"]]
    tree_block = unary_union([buildings.buffer(8), *[p.buffer(8) for p in roads + approach + doors],
                             *[p.buffer(3) for p in spaces], water.buffer(4), Point(0, 0).buffer(20)])
    patches = [village["patch"], *dressing["patches"]]
    def heights(x, z):
        x, z = np.asarray(x), np.asarray(z); result = np.full(x.shape, np.nan)
        for p in patches:
            select = np.isnan(result) & (x >= p["x"]) & (z >= p["z"]) & (x < p["x"] + (p["width"] - 1) * p["step"]) & (z < p["z"] + (p["rows"] - 1) * p["step"])
            result[select] = life_module.assembly.sample(p, x[select], z[select])
        if np.any(np.isnan(result)):
            raise ValueError("Landscape point outside the existing local terrain patches.")
        return result
    rng = np.random.default_rng(301117)
    forest_areas = {}
    for w in spatial["village"]["woods"]:
        g = shape(transform_geom("EPSG:4326", "EPSG:32632", w["geometry"]))
        g = translate(g, -base["originEasting"], -base["originNorthing"])
        near = Polygon(next(v["points"] for v in plan["vegetation"] if v["id"] == w["properties"]["id"]))
        forest_areas[w["properties"]["id"]] = unary_union([g, near])
    forest_union = unary_union(list(forest_areas.values()))
    occupied = {}
    def occupy(x, z, spacing):
        key = (math.floor(x / spacing), math.floor(z / spacing))
        neighbours = [p for i in range(key[0] - 1, key[0] + 2) for j in range(key[1] - 1, key[1] + 2) for p in occupied.get((i, j), [])]
        if any((x - a) ** 2 + (z - b) ** 2 < spacing ** 2 for a, b in neighbours):
            return False
        occupied.setdefault(key, []).append((x, z)); return True
    spacing = 3.8
    for w in village["woods"]:
        for t in w["trees"]:
            p = t["position"]; occupied.setdefault((math.floor(p["x"] / spacing), math.floor(p["z"] / spacing)), []).append((p["x"], p["z"]))
    woods = []
    for name, target in [("VN", 2200), ("VS", 2800), ("VE", 1400)]:
        area = forest_areas[name]; x0, z0, x1, z1 = area.bounds; accepted = []
        for _ in range(300):
            x, z = rng.uniform(x0, x1, 3000), rng.uniform(z0, z1, 3000)
            valid = contains_xy(area, x, z) & ~contains_xy(tree_block, x, z)
            # Pockets and an irregular fringe avoid a planted grid or an opaque wall of crowns.
            valid &= np.sin(x * .029) + np.cos(z * .037) > -1.55
            for a, b in zip(x[valid], z[valid]):
                if occupy(a, b, spacing): accepted.append((a, b))
                if len(accepted) == target: break
            if len(accepted) == target: break
        if len(accepted) != target: raise ValueError("Cannot fit forest density in " + name)
        xyz = np.array(accepted); yy = heights(xyz[:, 0], xyz[:, 1])
        woods.append({"id": name, "trees": [{"position": {"x": round(float(a), 4), "y": round(float(h), 4), "z": round(float(b), 4)},
                    "height": round(float(rng.uniform(8.5, 16)), 3), "yaw": round(float(rng.uniform(0, 360)), 3)} for (a, b), h in zip(accepted, yy)]})
    occupied = {}; grass = []
    sx, sz = shore["origin"]["x"], shore["origin"]["z"]
    corridor = unary_union(roads + approach)
    for kind, bounds, target in [("village", (-90, -75, 80, 70), 22000), ("woods", (-150, -330, 795, 245), 6000),
                                  ("routes", (70, -220, 580, 180), 2500), ("shore", (sx - 90, sz - 90, sx + 90, sz + 90), 1500)]:
        accepted = []
        for _ in range(400):
            x, z = rng.uniform(bounds[0], bounds[2], 4000), rng.uniform(bounds[1], bounds[3], 4000)
            valid = ~contains_xy(grass_block, x, z)
            pp = points(x, z)
            if kind == "woods": valid &= contains_xy(forest_union.buffer(9), x, z)
            if kind == "routes": valid &= distance(pp, corridor) < 15
            if kind == "shore": valid &= distance(pp, water) > 6
            clumps = np.sin(x * .31 + np.sin(z * .18)) + np.cos(z * .28)
            valid &= clumps > (-.85 if kind == "village" else -.3)
            for a, b in zip(x[valid], z[valid]):
                if occupy(a, b, .25): accepted.append((a, b))
                if len(accepted) == target: break
            if len(accepted) == target: break
        if len(accepted) != target: raise ValueError("Cannot fit grass density in " + kind)
        xyz = np.array(accepted); yy = heights(xyz[:, 0], xyz[:, 1])
        for (a, b), h in zip(accepted, yy):
            grass.append({"position": {"x": round(float(a), 4), "y": round(float(h), 4), "z": round(float(b), 4)},
                          "height": round(float(rng.uniform(.25, .68) if kind != "shore" else rng.uniform(.22, .48)), 3),
                          "yaw": round(float(rng.uniform(0, 360)), 3)})
    sand = []
    for p in patches:
        xx, zz = np.meshgrid(p["x"] + np.arange(p["width"]) * p["step"], p["z"] + np.arange(p["rows"]) * p["step"])
        wd = distance(points(xx, zz), water)
        width = 23 + 4 * np.sin(xx * .021) * np.cos(zz * .017)
        amount = np.clip(1 - wd / width, 0, 1)
        sand.append({"id": p["id"], "values": np.round(amount.ravel(), 4).tolist()})
    result = {"schema": "mari-ermi-landscape-r17", "studyOnly": True,
              "sources": [{"path": str(p.relative_to(ROOT)), "sha256": hashlib.sha256(p.read_bytes()).hexdigest()} for p in paths.values()],
              "grass": grass, "woods": woods, "sand": sand,
              "summary": {"addedGrass": len(grass), "addedTrees": sum(len(w["trees"]) for w in woods), "treeMinimumSpacing": spacing}}
    (ART / "Landscape.json").write_text(json.dumps(result, separators=(",", ":")) + "\n")
    print(json.dumps(result["summary"]))


if __name__ == "__main__": main()
