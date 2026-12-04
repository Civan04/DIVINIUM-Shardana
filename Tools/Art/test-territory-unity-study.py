"""Independent acceptance checks for the generated 1:1 study, without launching Unity."""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
from rasterio.warp import transform, transform_geom
from shapely import contains_xy, distance, points
from shapely.geometry import shape, Point, Polygon
from shapely.ops import unary_union


ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("report", type=Path, nargs="?")
    args = parser.parse_args()
    folder = ROOT / "Docs/Design/Territorio_1a1"
    data = json.loads((ROOT / "Assets/Art/Environment/TerritoryStudy/ScaleStudy.json").read_text())
    spatial = json.loads((folder / "Piante_09_Spatial.json").read_text())
    city = json.loads((folder / "Atlantide_8km_Croce.geojson").read_text())["features"]
    config = json.loads((folder / "Tre_Piante_09.json").read_text())
    results = {}

    def check(name, condition):
        results[name] = bool(condition)

    def project(feature):
        return shape(transform_geom("EPSG:4326", "EPSG:32632", feature["geometry"]))

    def local(at):
        x, z = transform("EPSG:4326", "EPSG:32632", [at[0]], [at[1]])
        return np.array([x[0] - data["originEasting"], z[0] - data["originNorthing"]])

    def xz(p):
        return np.array([p["x"], p["z"]])

    def global_point(p):
        return Point(p["x"] + data["originEasting"], p["z"] + data["originNorthing"])

    check("isolated_metric_utm32n", data["studyOnly"] and data["projection"] == "EPSG:32632" and data["horizontalMetresPerUnit"] == 1)
    check("source_plan_hashes_unchanged", all(hashlib.sha256((folder / name).read_bytes()).hexdigest() == digest for name, digest in data["sourcePlanHashes"].items()))
    check("r8_horizontal_base", json.loads((folder / "Pianta_01.json").read_text())["schema"] == "sinis-1to1-plan-r8")
    platforms = [s for s in data["city"] if s["kind"] == "city_platform"]
    check("four_platforms_not_five", sorted(s["id"] for s in platforms) == ["A", "C", "D", "E"])
    check("B_internal_and_D_roof_only", any(s["id"] == "B" and s["kind"] == "internal_zone_boundary" for s in data["city"])
          and any(s["id"] == "D" and s["kind"] == "roof_opening_not_ground_water" for s in data["city"]))
    check("one_access_three_connectors", sorted(s["id"] for s in data["city"] if s["kind"] == "proposed_bridge") == ["C_connector", "D_connector", "E_connector", "southwest"])
    footprint_errors = []
    for s in platforms:
        source = project(next(f for f in city if f["properties"].get("kind") == "city_platform" and f["properties"]["id"] == s["id"]))
        actual = Polygon([(p["x"] + data["originEasting"], p["z"] + data["originNorthing"]) for p in s["rings"][0]["points"]])
        footprint_errors.append(actual.hausdorff_distance(source))
    check("city_footprints_not_rescaled", max(footprint_errors) < .001)
    check("city_platforms_separate", all(project(a).intersection(project(b)).area < .001
          for i, a in enumerate([f for f in city if f["properties"].get("kind") == "city_platform"])
          for b in [f for f in city if f["properties"].get("kind") == "city_platform"][i + 1:]))

    check("five_candidate_houses", [h["id"] for h in data["houses"]] == ["H1", "H2", "H3", "H4", "H5"])
    check("house_positions_door_bearings", all(np.linalg.norm(xz(h["position"]) - np.array([h["east"], h["north"]])) < .001
          and h["doorBearing"] == next(c["doorBearing"] for c in config["village"]["houses"] if c["id"] == h["id"]) for h in data["houses"]))
    houses = [project(f) for f in spatial["village"]["houses"]]
    paths = unary_union([project(f) for f in [*spatial["village"]["paths"], spatial["village"]["approach"], *spatial["village"]["branchPaths"]]])
    all_trees = [t for wood in data["woods"] for t in wood["trees"]]
    check("tree_heights_eight_to_fourteen_metres", all(8 <= t["height"] <= 14 for t in all_trees))
    woodland_pass, clear_pass = True, True
    clearance_min = float("inf")
    for wood in data["woods"]:
        source = project(next(f for f in spatial["village"]["woods"] if f["properties"]["id"] == wood["id"]))
        xx = np.array([t["position"]["x"] + data["originEasting"] for t in wood["trees"]])
        zz = np.array([t["position"]["z"] + data["originNorthing"] for t in wood["trees"]])
        pp = points(xx, zz)
        woodland_pass &= bool(np.all(contains_xy(source, xx, zz)))
        distances = distance(pp, paths)
        for h in houses:
            distances = np.minimum(distances, distance(pp, h))
        clearance_min = min(clearance_min, float(np.min(distances)))
        clear_pass &= bool(np.all(distances > 7.9))
    check("existing_clipped_woodlands_reused", woodland_pass)
    check("tree_clearances_to_houses_and_all_routes", clear_pass)
    check("arrival_outdoors_not_H1", np.linalg.norm(xz(data["villageArrival"]) - local(spatial["village"]["arrival"]["at"])) < .2
          and all(global_point(data["villageArrival"]).distance(h) > 3 for h in houses))

    outer = project(next(f for f in city if f["properties"].get("kind") == "city_platform" and f["properties"]["id"] == "A"))
    outlets = data["shore"]["outlets"]
    check("outlets_on_outer_A_perimeter_not_shore", data["shore"]["outletPlacement"] == "atlantis_outer_ring_not_shore" and len(outlets) == 3
          and all(global_point(o["position"]).distance(outer.exterior) < .001 for o in outlets)
          and all(np.linalg.norm(xz(o["position"]) - xz(data["shore"]["origin"])) > 1000 for o in outlets))
    check("outlet_centres_eight_metres_apart", all(abs(np.linalg.norm(xz(outlets[i]["position"]) - xz(outlets[i + 1]["position"])) - 8) < .02 for i in range(2)))
    check("shore_R_actors_camera_unchanged", np.linalg.norm(xz(data["shore"]["origin"]) - local(spatial["shore"]["origin"])) < .001
          and np.linalg.norm(xz(data["shore"]["camera"]) - local(spatial["shore"]["camera"])) < .001
          and all(np.linalg.norm(xz(a["position"]) - local(next(s["at"] for s in spatial["shore"]["actors"] if s["id"] == a["id"]))) < .001 for a in data["shore"]["actors"]))

    tiles = {(t["x"], t["z"]): t for t in data["tiles"]}
    finite = all(len(t["heights"]) == t["side"] ** 2 and np.all(np.isfinite(t["heights"])) for t in tiles.values())
    seam_error = 0
    for (x, z), t in tiles.items():
        array = np.array(t["heights"]).reshape((t["side"], t["side"]))
        for dx, dz in [(2048, 0), (0, 2048)]:
            other = tiles.get((x + dx, z + dz))
            if not other:
                continue
            b = np.array(other["heights"]).reshape((other["side"], other["side"]))
            aa, bb = (array[:, -1], b[:, 0]) if dx else (array[-1], b[0])
            dense = np.arange(0, 2048.1, min(t["step"], other["step"]))
            a_interp = np.interp(dense, np.arange(len(aa)) * t["step"], aa)
            b_interp = np.interp(dense, np.arange(len(bb)) * other["step"], bb)
            seam_error = max(seam_error, float(np.max(np.abs(a_interp - b_interp))))
    check("terrain_arrays_finite_and_complete", finite)
    check("mixed_resolution_seams_closed", seam_error < .0011)
    report = {"passed": sum(results.values()), "total": len(results), "tests": results,
              "maximumTerrainSeamErrorMetres": seam_error, "maximumCityFootprintErrorMetres": max(footprint_errors),
              "minimumTreeClearanceMetres": clearance_min, "trees": len(all_trees), "tiles": len(tiles)}
    text = json.dumps(report, indent=2)
    if args.report:
        args.report.write_text(text + "\n")
    print(text)
    if not all(results.values()):
        raise SystemExit(1)


if __name__ == "__main__":
    main()
