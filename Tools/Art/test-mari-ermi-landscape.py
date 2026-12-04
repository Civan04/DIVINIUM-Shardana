import importlib.util
import hashlib
import json
import math
import sys
from pathlib import Path

import numpy as np
from shapely import contains_xy, distance, points
from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Art/Environment/TerritoryStudy"
spec = importlib.util.spec_from_file_location("life", ROOT / "Tools/Art/prepare-mari-ermi-life.py")
life_module = importlib.util.module_from_spec(spec); spec.loader.exec_module(life_module)


def main():
    data = json.loads((ART / "Landscape.json").read_text())
    village = json.loads((ART / "VillageAssembly.json").read_text())
    plan = json.loads((ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json").read_text())
    base = json.loads((ART / "ScaleStudy.json").read_text())
    dressing = json.loads((ART / "Dressing.json").read_text())
    life = json.loads((ART / "VillageLife.json").read_text())
    checks = {"isolated_landscape": data["schema"] == "mari-ermi-landscape-r17" and data["studyOnly"],
              "all_frozen_sources_match": all(hashlib.sha256((ROOT / s["path"]).read_bytes()).hexdigest() == s["sha256"] for s in data["sources"]),
              "grass_density_increased": len(data["grass"]) == 32000,
              "forest_density_increased": sum(len(w["trees"]) for w in data["woods"]) == 6400,
              "adult_tree_heights": all(8.5 <= t["height"] <= 16 for w in data["woods"] for t in w["trees"]),
              "grass_not_over_avatar_height": all(.22 <= g["height"] <= .68 for g in data["grass"])}
    buildings = unary_union([translate(rotate(box(-b["w"] / 2, -b["d"] / 2, b["w"] / 2, b["d"] / 2), 180 - b["bearing"], origin=(0, 0)), b["x"], b["z"]) for b in plan["buildings"]])
    roads = [(LineString(life_module.assembly.smooth(r["points"])), r["width"]) for r in plan["roads"]]
    doors = [LineString([(p["x"], p["z"]) for p in e["points"]]) for e in village["entrances"]]
    water = unary_union([Polygon([(p["x"], p["z"]) for p in s["rings"][0]["points"]], [[(p["x"], p["z"]) for p in r["points"]] for r in s["rings"][1:]]) for s in base["water"]])
    grass = data["grass"]
    x, z = np.array([g["position"]["x"] for g in grass]), np.array([g["position"]["z"] for g in grass]); pp = points(x, z)
    checks["grass_clear_of_buildings"] = np.all(distance(pp, buildings) >= .649)
    checks["grass_clear_of_roads"] = all(np.all(distance(pp, p) >= w / 2 + .249) for p, w in roads)
    checks["grass_clear_of_doors"] = all(np.all(distance(pp, p) >= 1.049) for p in doors)
    checks["grass_clear_of_water"] = np.all(distance(pp, water) >= 1.099)
    checks["plaza_kept_empty"] = np.all(np.hypot(x, z) >= 10.799)
    model_kit = {m["name"]: m for m in json.loads((ROOT / "Assets/Art/Environment/Chapter01/MariErmi/VillageLifeKit.json").read_text())["models"]}
    detail_shapes = []
    for o in life["objects"]:
        m = model_kit[o["model"]]
        detail_shapes.append(translate(rotate(box(m["min"][0], m["min"][2], m["max"][0], m["max"][2]), -o["yaw"], origin=(0, 0)), o["position"]["x"], o["position"]["z"]))
    checks["new_grass_clear_of_details"] = np.all(distance(pp, unary_union(detail_shapes)) >= .299)
    patches = [village["patch"], *dressing["patches"]]
    expected = np.full(x.shape, np.nan)
    for patch in patches:
        mask = np.isnan(expected) & (x >= patch["x"]) & (z >= patch["z"]) & (x < patch["x"] + (patch["width"] - 1) * patch["step"]) & (z < patch["z"] + (patch["rows"] - 1) * patch["step"])
        expected[mask] = life_module.assembly.sample(patch, x[mask], z[mask])
    checks["grass_grounded_on_existing_surface"] = np.all(np.abs(expected - [g["position"]["y"] for g in grass]) < .001)
    cells = {}; spacing = 3.8; minimum = 1000
    old = [t for w in village["woods"] for t in w["trees"]]
    for t in old:
        p = t["position"]; cells.setdefault((math.floor(p["x"] / spacing), math.floor(p["z"] / spacing)), []).append((p["x"], p["z"]))
    trees = [t for w in data["woods"] for t in w["trees"]]
    for t in trees:
        p = t["position"]; key = (math.floor(p["x"] / spacing), math.floor(p["z"] / spacing))
        for i in range(key[0] - 1, key[0] + 2):
            for j in range(key[1] - 1, key[1] + 2):
                for a, b in cells.get((i, j), []): minimum = min(minimum, math.hypot(p["x"] - a, p["z"] - b))
        cells.setdefault(key, []).append((p["x"], p["z"]))
    tp = points([t["position"]["x"] for t in trees], [t["position"]["z"] for t in trees])
    checks["no_overlapping_trunks"] = minimum > 3.799
    checks["tree_crowns_clear_of_paths_and_doors"] = all(np.all(distance(tp, p) >= 7.999) for p in [*[p for p, _ in roads], *doors])
    checks["trees_clear_of_buildings"] = np.all(distance(tp, buildings) >= 7.999)
    checks["only_existing_sand_vertex_channels_changed"] = all(len(s["values"]) == len(p["heights"]) and all(0 <= v <= 1 for v in s["values"]) for s, p in zip(data["sand"], patches))
    checks["coastal_sand_band_present"] = any(sum(v > .1 for v in s["values"]) > 300 for s in data["sand"])
    proposals = json.loads((ROOT / "Assets/Art/Environment/Chapter01/MariErmi/ShrubProposals.json").read_text())
    checks["shrubs_not_assumed_approved"] = not proposals["approved"] and not proposals["placedInVillage"] and len(proposals["models"]) == 2
    checks["native_proposals_roundtrip"] = all(m["nativeRoundtrip"] for m in proposals["models"])
    checks = {k: bool(v) for k, v in checks.items()}
    report = {"passed": sum(checks.values()), "total": len(checks), "checks": checks,
              "addedGrass": len(grass), "addedTrees": len(trees), "minimumTreeSpacing": minimum}
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    (out / "LandscapeGeometry.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))
    if not all(checks.values()): raise SystemExit(1)


if __name__ == "__main__": main()
