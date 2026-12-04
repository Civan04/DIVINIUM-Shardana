"""Fit the approved village to the existing study, leaving geographic inputs frozen."""
import hashlib
import importlib.util
import json
import math
from pathlib import Path

import numpy as np
import rasterio
from rasterio.warp import transform_geom
from shapely import distance, points
from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, box, shape
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Art/Environment/TerritoryStudy"
spec = importlib.util.spec_from_file_location("village_plan", ROOT / "Tools/Art/test-mari-ermi-plan.py")
plan_module = importlib.util.module_from_spec(spec)
spec.loader.exec_module(plan_module)
smooth = plan_module.smooth


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def sample(p, x, z):
    fx, fz = (x - p["x"]) / p["step"], (z - p["z"]) / p["step"]
    c, r = np.floor(fx).astype(int), np.floor(fz).astype(int)
    c, r = np.clip(c, 0, p["width"] - 2), np.clip(r, 0, p["rows"] - 2)
    u, v = fx - c, fz - r
    h = np.asarray(p["heights"]).reshape(p["rows"], p["width"])
    a, b, cc, d = h[r, c], h[r, c + 1], h[r + 1, c], h[r + 1, c + 1]
    return np.where(u + v <= 1, a + (b - a) * u + (cc - a) * v,
                    d + (cc - d) * (1 - u) + (b - d) * (1 - v))


def main():
    plan_path = ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json"
    manifest_path = ROOT / "Assets/Art/Environment/Chapter01/MariErmi/AbandonedBuildings.json"
    plan, manifest = json.loads(plan_path.read_text()), json.loads(manifest_path.read_text())
    dressing = json.loads((ART / "Dressing.json").read_text())
    base = json.loads((ART / "ScaleStudy.json").read_text())
    original = dressing["patches"][0]
    xx, zz = np.meshgrid(np.arange(-80, 80.5, .5), np.arange(-68, 68.5, .5))
    pp = points(xx, zz)
    yy = sample(original, xx, zz)
    footprints, buildings = [], []
    bindings = {b["id"]: b["model"] for b in manifest["bindings"]}
    for b in plan["buildings"]:
        footprint = translate(rotate(box(-b["w"] / 2, -b["d"] / 2, b["w"] / 2, b["d"] / 2),
                                     180 - b["bearing"], origin=(0, 0)), b["x"], b["z"])
        footprints.append(footprint)
        height = round(float(sample(original, b["x"], b["z"])), 4)
        # The flat pad includes a full interpolation cell outside the foundation.
        blend = np.clip((3.5 - distance(pp, footprint)) / 2, 0, 1)
        blend = blend * blend * (3 - 2 * blend)
        yy = yy * (1 - blend) + height * blend
        buildings.append({"id": b["id"], "model": bindings[b["id"]], "kind": b["kind"],
                          "position": {"x": b["x"], "y": height, "z": b["z"]},
                          "bearing": b["bearing"], "width": b["w"], "depth": b["d"]})
    patch = {"id": "MariErmiGround", "x": -80, "z": -68, "width": xx.shape[1], "rows": xx.shape[0],
             "step": .5, "heights": np.round(yy.ravel(), 4).tolist(), "sand": [0] * yy.size}

    paths = [(r["id"], LineString(smooth(r["points"])), r["width"]) for r in plan["roads"]]
    entrances = []
    for b in plan["buildings"]:
        a = math.radians(b["bearing"])
        direction = np.array([math.sin(a), math.cos(a)])
        front = np.array([b["x"], b["z"]]) + direction * (b["d"] / 2 + .12)
        line = LineString([front, front + direction * 1.8, plan["doorConnections"][b["id"]]])
        paths.append((b["id"], line, 1.1))
        entrances.append({"id": b["id"], "points": [{"x": x, "z": z} for x, z in line.coords]})
    spatial = json.loads((ROOT / "Docs/Design/Territorio_1a1/Piante_09_Spatial.json").read_text())["village"]
    def local(feature):
        g = shape(transform_geom("EPSG:4326", "EPSG:32632", feature["geometry"]))
        return translate(g, -base["originEasting"], -base["originNorthing"])
    # Retain the approach and both chapter-one route closures at their metric anchors.
    approach = local(spatial["approach"]).intersection(box(76, -384, 896, 384))
    paths.append(("Approach", approach, 3.6))
    paths.extend(("Branch" + f["properties"]["id"], local(f), 3.6) for f in spatial["branchPaths"])
    plaza = Point(0, 0).buffer(plan["plaza"]["radius"])
    reserved = unary_union([plaza, *[p.buffer(w / 2 + .9) for _, p, w in paths],
                            *[p.buffer(1.4) for p in footprints]])
    path_segments = [{"x": a[0], "y": a[1], "z": b[0], "w": b[1]}
                     for _, line, _ in paths for a, b in zip(list(line.coords), list(line.coords)[1:])]

    def ground(x, z):
        if -80 <= x < 80 and -68 <= z < 68:
            return float(sample(patch, x, z))
        for p in dressing["patches"]:
            if p["x"] <= x < p["x"] + (p["width"] - 1) * p["step"] and p["z"] <= z < p["z"] + (p["rows"] - 1) * p["step"]:
                return float(sample(p, x, z))
        return None

    removed = {}
    def clear(items, label):
        result = []
        for item in items:
            p = item["position"]
            if -85 < p["x"] < 85 and -73 < p["z"] < 73 and reserved.distance(Point(p["x"], p["z"])) < (2 if label == "camps" else .5):
                continue
            h = ground(p["x"], p["z"])
            if h is not None:
                p["y"] = round(h, 4)
            result.append(item)
        removed[label] = removed.get(label, 0) + len(items) - len(result)
        return result
    details = {key: clear(dressing[key], key) for key in ("grass", "rocks", "timber", "camps")}
    details["woods"] = [{"id": w["id"], "trees": clear(w["trees"], "trees")} for w in dressing["woods"]]

    # A baked metric mask supports all curved streets without a large per-pixel segment loop.
    width, height, pixel = 2304, 1536, .5
    mx, mz = np.meshgrid(-256 + (np.arange(width) + .5) * pixel, -384 + (np.arange(height) + .5) * pixel)
    mask = np.zeros(mx.shape)
    for _, line, w in paths:
        x0, z0, x1, z1 = line.buffer(w).bounds
        region = (mx >= x0) & (mx <= x1) & (mz >= z0) & (mz <= z1)
        proximity = np.clip((w / 2 + .35 - distance(points(mx[region], mz[region]), line)) / .6, 0, 1)
        mask[region] = np.maximum(mask[region], proximity)
    mask = np.maximum(mask, np.clip((11.2 - np.hypot(mx, mz)) / .7, 0, 1))
    with rasterio.open(ART / "MariErmiPaths.png", "w", driver="PNG", width=width, height=height, count=1, dtype="uint8") as output:
        output.write(np.flipud(np.uint8(np.round(mask * 255))), 1)
    result = {"schema": "mari-ermi-assembly-r15", "studyOnly": True,
              "sourceScaleSha256": digest(ART / "ScaleStudy.json"), "sourceDressingSha256": digest(ART / "Dressing.json"),
              "sourcePlanSha256": digest(plan_path), "sourceModelsSha256": digest(manifest_path),
              "patch": patch, "buildings": buildings, "entrances": entrances, "pathSegments": path_segments,
              "removedObstructions": removed, **details}
    (ART / "VillageAssembly.json").write_text(json.dumps(result, separators=(",", ":")) + "\n")
    print(json.dumps({"buildings": len(buildings), "pathSegments": len(path_segments), "removedObstructions": removed,
                      "mask": [width, height], "terrainVertices": yy.size}))


if __name__ == "__main__":
    main()
