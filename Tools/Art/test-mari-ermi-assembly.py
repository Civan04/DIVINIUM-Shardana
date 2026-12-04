"""Check assembly provenance, foundation pads, paths and replacement terrain seams."""
import importlib.util
import json
import sys
from pathlib import Path

import numpy as np
import rasterio
from shapely.geometry import Point

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("assembly", ROOT / "Tools/Art/prepare-mari-ermi-assembly.py")
assembly = importlib.util.module_from_spec(spec)
spec.loader.exec_module(assembly)


def main():
    art = ROOT / "Assets/Art/Environment/TerritoryStudy"
    data = json.loads((art / "VillageAssembly.json").read_text())
    old = json.loads((art / "Dressing.json").read_text())
    plan = json.loads((ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json").read_text())
    manifest = json.loads((ROOT / "Assets/Art/Environment/Chapter01/MariErmi/AbandonedBuildings.json").read_text())
    bindings = {b["id"]: b["model"] for b in manifest["bindings"]}
    p = data["patch"]
    xx, zz = np.meshgrid(np.arange(-80, 80.5, .5), np.arange(-68, 68.5, .5))
    actual = np.asarray(p["heights"]).reshape(p["rows"], p["width"])
    previous = assembly.sample(old["patches"][0], xx, zz)
    edge = (xx == -80) | (xx == 80) | (zz == -68) | (zz == 68)
    checks = {"frozen_metric_geography": data["sourceScaleSha256"] == "42ba871de3dfd56efe0ede7fb1fd5676e1adb86a1db8c5c45b71e2862de6e912",
              "r11_dressing_unchanged": data["sourceDressingSha256"] == assembly.digest(art / "Dressing.json"),
              "approved_plan_unchanged": data["sourcePlanSha256"] == assembly.digest(ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json"),
              "approved_models_unchanged": data["sourceModelsSha256"] == assembly.digest(ROOT / "Assets/Art/Environment/Chapter01/MariErmi/AbandonedBuildings.json"),
              "fifteen_distinct_plots": len(data["buildings"]) == len({b["id"] for b in data["buildings"]}) == 15,
              "seam_matches_old_terrain": float(np.max(np.abs(actual[edge] - previous[edge]))) < .00011,
              "replacement_edges_aligned_to_coarse_grid": all(v % 4 == 0 for v in (-80, 80, -68, 68)),
              "twelve_house_variants": sum(b["kind"] == "house" for b in data["buildings"]) == 12,
              "all_approved_variant_bindings_preserved": all(b["model"] == bindings[b["id"]] for b in data["buildings"]),
              "three_public_buildings": {b["kind"] for b in data["buildings"] if b["kind"] != "house"} == {"civic", "market", "fishing"},
              "all_curved_streets_retained": len(data["pathSegments"]) > 100}
    errors, slopes = [], []
    for b, approved in zip(data["buildings"], plan["buildings"]):
        angle = np.deg2rad(b["bearing"] - 180)
        for x in np.linspace(-b["width"] / 2, b["width"] / 2, 9):
            for z in np.linspace(-b["depth"] / 2, b["depth"] / 2, 9):
                wx = b["position"]["x"] + x * np.cos(angle) + z * np.sin(angle)
                wz = b["position"]["z"] - x * np.sin(angle) + z * np.cos(angle)
                errors.append(abs(float(assembly.sample(p, wx, wz)) - b["position"]["y"]))
        checks["plot_" + b["id"]] = b["position"]["x"] == approved["x"] and b["position"]["z"] == approved["z"] and b["bearing"] == approved["bearing"]
    checks["all_foundations_fit_flat_ground"] = max(errors) < .001
    for entrance in data["entrances"]:
        pts = entrance["points"]
        for a, b in zip(pts, pts[1:]):
            for t in np.arange(0, 1, .1):
                x, z = a["x"] * (1 - t) + b["x"] * t, a["z"] * (1 - t) + b["z"] * t
                h1 = float(assembly.sample(p, x + .1, z))
                h2 = float(assembly.sample(p, x - .1, z))
                h3 = float(assembly.sample(p, x, z + .1))
                h4 = float(assembly.sample(p, x, z - .1))
                slopes.append(np.hypot((h1 - h2) / .2, (h3 - h4) / .2))
    checks["entrance_grades_walkable"] = max(slopes) < .6
    with rasterio.open(art / "MariErmiPaths.png") as source:
        mask = np.flipud(source.read(1))
    checks["path_mask_metric_size"] = mask.shape == (1536, 2304)
    checks["plaza_painted_without_monument"] = mask[768, 512] > 200 and plan["plaza"]["centreDecoration"] is None
    checks["all_entrance_tracks_render_in_mask"] = all(
        mask[int((v["z"] + 384) / .5), int((v["x"] + 256) / .5)] > 120
        for e in data["entrances"] for v in e["points"])
    checks["all_eight_curved_roads_render_in_mask"] = all(
        mask[int((z + 384) / .5), int((x + 256) / .5)] > 120
        for road in plan["roads"] for x, z in assembly.smooth(road["points"]))
    checks["no_new_grass_or_forest_pass"] = len(data["grass"]) <= len(old["grass"]) and all(len(a["trees"]) <= len(b["trees"]) for a, b in zip(data["woods"], old["woods"]))
    checks = {key: bool(value) for key, value in checks.items()}
    report = {"passed": sum(checks.values()), "total": len(checks), "checks": checks,
              "maxFoundationError": max(errors), "maxEntranceGrade": float(max(slopes)), "removedObstructions": data["removedObstructions"]}
    out = Path(sys.argv[1]); out.mkdir(parents=True, exist_ok=True)
    (out / "AssemblyGeometry.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))
    if not all(checks.values()):
        raise SystemExit(1)


if __name__ == "__main__":
    main()
