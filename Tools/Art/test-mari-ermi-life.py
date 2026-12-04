"""Validate the native detail kit and authored clearances without moving the village."""
import base64
import hashlib
import importlib.util
import json
import sys
from pathlib import Path

import numpy as np
import rasterio
from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Art/Environment/Chapter01/MariErmi"
WORLD = ROOT / "Assets/Art/Environment/TerritoryStudy"
spec = importlib.util.spec_from_file_location("life", ROOT / "Tools/Art/prepare-mari-ermi-life.py")
life = importlib.util.module_from_spec(spec)
spec.loader.exec_module(life)


def main():
    data = json.loads((WORLD / "VillageLife.json").read_text())
    base = json.loads((WORLD / "VillageAssembly.json").read_text())
    plan_path = ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json"
    plan = json.loads(plan_path.read_text())
    kit_path = ART / "VillageLifeKit.json"
    kit = json.loads(kit_path.read_text())
    models = {m["name"]: m for m in kit["models"]}
    palette = (ART / "Textures/MariErmiHousePalette.png").read_bytes()
    sha = lambda value: hashlib.sha256(value).hexdigest()
    checks = {"ten_native_detail_models": len(models) == 10,
              "approved_palette_unchanged": sha(palette) == "e8d40d9b4eacac828bcad4b3615e2a8321f7d7dce99c6d9bb0ccfe327f3fab8e",
              "frozen_plan_matches": data["sourcePlanSha256"] == sha(plan_path.read_bytes()),
              "frozen_assembly_matches": data["sourceAssemblySha256"] == sha((WORLD / "VillageAssembly.json").read_bytes()),
              "kit_matches": data["sourceKitSha256"] == sha(kit_path.read_bytes()),
              "no_interactive_or_campaign_content": data["studyOnly"] and not data["interactive"]}
    native_errors = []
    for model in models.values():
        m = json.loads((ART / "Sources" / (model["name"] + ".bbmodel")).read_text())
        errors = []
        for element in m["elements"]:
            if element["type"] == "cube":
                if any(a >= b for a, b in zip(element["from"], element["to"])):
                    errors.append(element["name"] + ": empty cube")
            else:
                centre = np.mean(list(element["vertices"].values()), axis=0)
                edges = {}
                for face in element["faces"].values():
                    keys = face["vertices"]
                    p = np.array([element["vertices"][key] for key in keys])
                    if np.dot(np.cross(p[1] - p[0], p[2] - p[0]), p.mean(axis=0) - centre) <= 1e-10:
                        errors.append(element["name"] + ": inward or degenerate face")
                    for a, b in zip(keys, keys[1:] + keys[:1]):
                        edges[(a, b)] = edges.get((a, b), 0) + 1
                if any(edges.get((b, a)) != count for (a, b), count in edges.items()):
                    errors.append(element["name"] + ": unclosed solid")
            for face in element["faces"].values():
                uv = np.asarray(face["uv"] if element["type"] == "cube" else list(face["uv"].values()))
                if face["texture"] != 0 or not np.all(np.isfinite(uv)) or uv.min() < 0 or uv.max() > 384:
                    errors.append(element["name"] + ": invalid material/UV")
        checks[model["name"] + "_closed_textured_geometry"] = not errors
        checks[model["name"] + "_shared_palette"] = len(m["textures"]) == 1 and sha(base64.b64decode(m["textures"][0]["source"].split(",")[1])) == sha(palette)
        checks[model["name"] + "_native_roundtrip"] = model["nativeRoundtrip"] and (ART / "Exports" / (model["name"] + ".obj")).stat().st_size > 300
        native_errors.extend(errors)
    plots = {s["id"]: box(s["x"] - s["w"] / 2, s["z"] - s["d"] / 2, s["x"] + s["w"] / 2, s["z"] + s["d"] / 2) for s in plan["spaces"]}
    roads = [LineString(life.assembly.smooth(r["points"])).buffer(r["width"] / 2 + .75) for r in plan["roads"]]
    walk = unary_union([Point(0, 0).buffer(11.3), *roads,
                        *[LineString([(p["x"], p["z"]) for p in e["points"]]).buffer(1.25) for e in base["entrances"]]])
    buildings = unary_union([translate(rotate(box(-b["w"] / 2, -b["d"] / 2, b["w"] / 2, b["d"] / 2), 180 - b["bearing"], origin=(0, 0)), b["x"], b["z"]).buffer(.249) for b in plan["buildings"]])
    footprints, height_errors = [], []
    for item in data["objects"]:
        model = models[item["model"]]; at = item["position"]
        p = translate(rotate(box(model["min"][0], model["min"][2], model["max"][0], model["max"][2]), -item["yaw"], origin=(0, 0)), at["x"], at["z"])
        footprints.append((item, p))
        y = min(float(life.assembly.sample(base["patch"], x, z)) for x, z in p.exterior.coords)
        y += .004 - model["min"][1] if item["model"] == "MariErmiRopeCoil" else .025
        height_errors.append(abs(y - at["y"]))
    checks.update({
        "all_eight_plots_dressed": set(o["space"] for o in data["objects"]) == set(plots),
        "objects_only_in_approved_plots": all(plots[o["space"]].buffer(.011).covers(p) for o, p in footprints),
        "all_roads_plaza_and_entrances_clear": all(not p.intersects(walk) for _, p in footprints),
        "no_building_overlap": all(not p.intersects(buildings) for _, p in footprints),
        "no_overlapping_new_details": all(p.distance(q) >= .139 for i, (_, p) in enumerate(footprints) for _, q in footprints[i + 1:]),
        "details_grounded": max(height_errors) < .0002,
        "unique_instances": len({o["id"] for o in data["objects"]}) == len(data["objects"]),
        "correct_collision_policy": all(o["collision"] == models[o["model"]]["collision"] for o in data["objects"]),
        "fishing_and_farming_distinct": any(o["space"] == "L1" and o["model"] == "MariErmiNetRack" for o in data["objects"]) and any(o["space"] == "L2" and o["model"] == "MariErmiToolRest" for o in data["objects"]),
        "hidden_grass_only_under_details": all(any(p.buffer(.251).covers(Point(base["grass"][i]["position"]["x"], base["grass"][i]["position"]["z"])) for _, p in footprints) for i in data["hiddenGrassIndices"]),
    })
    with rasterio.open(WORLD / "MariErmiUseMask.png") as source:
        mask = np.flipud(source.read().transpose(1, 2, 0))
    checks["mask_local_metric_dimensions"] = mask.shape == (544, 640, 4)
    checks["central_plaza_kept_unchanged"] = np.all(mask[int(68 / .25), int(80 / .25), :3] == 0)
    for s in plan["spaces"]:
        if s["kind"] not in ("garden", "court", "work"):
            continue
        x, z = int((s["x"] + 80) / .25), int((s["z"] + 68) / .25)
        checks[s["id"] + "_old_soil_visible"] = mask[z, x, 0 if s["kind"] == "garden" else 2] > 60
    checks = {k: bool(v) for k, v in checks.items()}
    report = {"passed": sum(checks.values()), "total": len(checks), "checks": checks, "errors": native_errors,
              "objects": len(data["objects"]), "bySpace": {s: sum(o["space"] == s for o in data["objects"]) for s in plots},
              "maxGroundError": max(height_errors), "hiddenGrass": len(data["hiddenGrassIndices"])}
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    (out / "LifeGeometry.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps({k: report[k] for k in ("passed", "total", "objects", "bySpace", "hiddenGrass", "maxGroundError")}))
    if not all(checks.values()):
        print(json.dumps({"failed": [k for k, v in checks.items() if not v], "errors": native_errors}, indent=2))
        raise SystemExit(1)


if __name__ == "__main__":
    main()
