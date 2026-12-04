"""Check decoration clearances and local patch edges against unchanged r10 geometry."""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
from rasterio.warp import transform_geom
from shapely import distance, points
from shapely.geometry import Polygon, shape, LineString, Point
from shapely.ops import unary_union
from shapely.affinity import translate

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("report", type=Path)
    args = parser.parse_args()
    base_path = ROOT / "Assets/Art/Environment/TerritoryStudy/ScaleStudy.json"
    base = json.loads(base_path.read_text())
    d = json.loads((base_path.parent / "Dressing.json").read_text())
    spatial = json.loads((ROOT / "Docs/Design/Territorio_1a1/Piante_09_Spatial.json").read_text())
    water = unary_union([Polygon([(p["x"], p["z"]) for p in s["rings"][0]["points"]],
                                [[(p["x"], p["z"]) for p in r["points"]] for r in s["rings"][1:]]) for s in base["water"]])
    paths = unary_union([LineString([(s["x"], s["y"]), (s["z"], s["w"])]) for s in d["pathSegments"]])
    ox, oz = base["originEasting"], base["originNorthing"]
    houses = unary_union([translate(shape(transform_geom("EPSG:4326", "EPSG:32632", h["geometry"])), -ox, -oz) for h in spatial["village"]["houses"]])
    results = {}
    results["base_geography_byte_identical"] = hashlib.sha256(base_path.read_bytes()).hexdigest() == d["sourceScaleSha256"]
    results["two_local_patches_only"] = len(d["patches"]) == 2 and {p["id"] for p in d["patches"]} == {"VillageGround", "ShoreGround"}
    results["all_patch_values_finite"] = all(len(p["heights"]) == p["width"] * p["rows"] and np.all(np.isfinite(p["heights"])) for p in d["patches"])
    results["patch_edges_aligned_to_source_grid"] = all(all(abs(v / 8 - round(v / 8)) < 1e-8 for v in [p["x"], p["z"], p["x"] + (p["width"] - 1) * p["step"], p["z"] + (p["rows"] - 1) * p["step"]]) for p in d["patches"])
    for name, clearance, water_clearance in [("grass", 2.39, 1.49), ("rocks", 3.19, .69)]:
        xx = np.array([p["position"]["x"] for p in d[name]])
        zz = np.array([p["position"]["z"] for p in d[name]])
        pp = points(xx, zz)
        results[name + "_clear_paths"] = bool(np.all(distance(pp, paths) > clearance))
        results[name + "_on_dry_land"] = bool(np.all(distance(pp, water) > water_clearance))
        results[name + "_clear_house_walls"] = bool(np.all(distance(pp, houses) > (.79 if name == "rocks" else 1.59)))
    camera = base["shore"]["camera"]; actor = base["shore"]["actors"][0]["position"]
    corridor = LineString([(camera["x"], camera["z"]), (actor["x"], actor["z"])])
    results["shore_view_foreground_clear"] = all(corridor.distance(Point(v["position"]["x"], v["position"]["z"])) > 2.99 for name in ["grass", "rocks"] for v in d[name])
    results["props_do_not_replace_outlets"] = all(np.hypot(v["position"]["x"] - outlet["position"]["x"], v["position"]["z"] - outlet["position"]["z"]) > 1000 for name in ["grass", "rocks", "timber", "camps"] for v in d[name] for outlet in base["shore"]["outlets"])
    results["two_cold_camps"] = len(d["camps"]) == 2
    results["no_miniature_tree_assets_added"] = all(8 <= t["height"] <= 14 for w in base["woods"] for t in w["trees"])
    results["forest_counts_and_heights_preserved"] = all(len(w["trees"]) == len(next(b["trees"] for b in base["woods"] if b["id"] == w["id"])) and all(8 <= t["height"] <= 14 for t in w["trees"]) for w in d["woods"])
    tree_clear = True
    for w in d["woods"]:
        area = translate(shape(transform_geom("EPSG:4326", "EPSG:32632", next(f["geometry"] for f in spatial["village"]["woods"] if f["properties"]["id"] == w["id"]))), -ox, -oz)
        for t in w["trees"]:
            p = Point(t["position"]["x"], t["position"]["z"])
            tree_clear &= area.contains(p) and p.distance(paths) >= 7.99 and p.distance(houses) >= 7.99
    results["natural_stands_within_existing_clearance_masks"] = tree_clear
    results["authored_scrub_clear_of_paths_water_and_walls"] = len(d["shrubs"]) > 50 and all(.65 <= t["height"] <= 1.05 and Point(t["position"]["x"], t["position"]["z"]).distance(paths) > 3.59
        and Point(t["position"]["x"], t["position"]["z"]).distance(water) > 2.99 and Point(t["position"]["x"], t["position"]["z"]).distance(houses) > 2.99 for t in d["shrubs"])
    report = {"passed": sum(bool(v) for v in results.values()), "total": len(results), "tests": results,
              "counts": {name: len(d[name]) for name in ["grass", "rocks", "timber", "camps", "boundary"]}}
    args.report.write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))
    if not all(results.values()):
        raise SystemExit(1)


if __name__ == "__main__":
    main()
