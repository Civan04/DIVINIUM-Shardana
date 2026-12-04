"""Author local dressing without changing the geographic r8/r10 references."""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
from rasterio.warp import transform_geom
from shapely import contains_xy, distance, points
from shapely.geometry import shape, Polygon, LineString, Point, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    base_path = ROOT / "Assets/Art/Environment/TerritoryStudy/ScaleStudy.json"
    spatial_path = ROOT / "Docs/Design/Territorio_1a1/Piante_09_Spatial.json"
    base = json.loads(base_path.read_text())
    spatial = json.loads(spatial_path.read_text())
    origin = np.array([base["originEasting"], base["originNorthing"]])

    def local_geometry(feature):
        from shapely.affinity import translate
        return translate(shape(transform_geom("EPSG:4326", "EPSG:32632", feature["geometry"])), -origin[0], -origin[1])

    water = unary_union([Polygon([(p["x"], p["z"]) for p in s["rings"][0]["points"]],
                                [[(p["x"], p["z"]) for p in r["points"]] for r in s["rings"][1:]]) for s in base["water"]])
    paths = [local_geometry(f) for f in [*spatial["village"]["paths"], spatial["village"]["approach"], *spatial["village"]["branchPaths"]]]
    path_union = unary_union(paths)
    houses = [local_geometry(f) for f in spatial["village"]["houses"]]
    house_union = unary_union(houses)
    woods = unary_union([local_geometry(f) for f in spatial["village"]["woods"]])
    playable = local_geometry(spatial["village"]["playable"]).difference(water.buffer(.8)).simplify(.8, preserve_topology=True)
    if playable.geom_type != "Polygon":
        playable = max(playable.geoms, key=lambda p: p.area)
    tiles = {(t["x"], t["z"]): t for t in base["tiles"]}

    def original_height(x, z):
        x, z = np.broadcast_arrays(np.asarray(x, dtype=float), np.asarray(z, dtype=float))
        result = np.empty(x.shape)
        tx, tz = np.floor(x / 2048).astype(int) * 2048, np.floor(z / 2048).astype(int) * 2048
        for a, b in set(zip(tx.ravel(), tz.ravel())):
            t = tiles[(int(a), int(b))]
            mask = (tx == a) & (tz == b)
            fx = np.clip((x[mask] - a) / t["step"], 0, t["side"] - 1.000001)
            fz = np.clip((z[mask] - b) / t["step"], 0, t["side"] - 1.000001)
            ix, iz = fx.astype(int), fz.astype(int)
            u, v = fx - ix, fz - iz
            grid = np.asarray(t["heights"]).reshape((t["side"], t["side"]))
            h00, h10, h01, h11 = grid[iz, ix], grid[iz, ix + 1], grid[iz + 1, ix], grid[iz + 1, ix + 1]
            result[mask] = np.where(u + v <= 1, h00 + (h10 - h00) * u + (h01 - h00) * v,
                                    h11 + (h01 - h11) * (1 - u) + (h10 - h11) * (1 - v))
        return result

    r = base["shore"]["origin"]
    sx, sz = r["x"], r["z"]
    patches = []
    for name, bounds, step in [("VillageGround", [-256, -384, 896, 384], 4),
                               ("ShoreGround", [np.floor((sx - 104) / 8) * 8, np.floor((sz - 104) / 8) * 8,
                                                np.ceil((sx + 104) / 8) * 8, np.ceil((sz + 104) / 8) * 8], 2)]:
        x0, z0, x1, z1 = bounds
        xx, zz = np.meshgrid(np.arange(x0, x1 + step, step), np.arange(z0, z1 + step, step))
        pp = points(xx, zz)
        original = original_height(xx, zz)
        wet = contains_xy(water, xx, zz)
        wd = distance(pp, water)
        pd = distance(pp, path_union)
        hd = distance(pp, house_union)
        edge = np.minimum.reduce([xx - x0, x1 - xx, zz - z0, z1 - zz])
        blend = np.clip(edge / 24, 0, 1)
        blend = blend * blend * (3 - 2 * blend)
        ripple = .16 * np.sin(xx * .055 + np.sin(zz * .038)) * np.cos(zz * .046)
        protect = np.clip(hd / 9, 0, 1) * np.clip((pd - 1.2) / 3, 0, 1)
        target = original + ripple * protect
        if name == "ShoreGround":
            target = np.where(wet, -.45, .035 + np.minimum(wd / 9, 1) * .32 + ripple * .15)
        for h in base["houses"]:
            rr = np.hypot(xx - h["position"]["x"], zz - h["position"]["z"])
            fit = np.clip((7.5 - rr) / 2, 0, 1)
            target = target * (1 - fit) + h["position"]["y"] * fit
        yy = original * (1 - blend) + target * blend
        sand = np.clip(1 - wd / (12 if name == "VillageGround" else 8), 0, 1)
        patches.append({"id": name, "x": x0, "z": z0, "width": xx.shape[1], "rows": xx.shape[0], "step": step,
                        "heights": np.round(yy.ravel(), 4).tolist(), "sand": np.round(sand.ravel(), 3).tolist()})

    def ground(x, z):
        for p in patches:
            fx, fz = (x - p["x"]) / p["step"], (z - p["z"]) / p["step"]
            if 0 <= fx < p["width"] - 1 and 0 <= fz < p["rows"] - 1:
                c, row = int(fx), int(fz)
                u, v = fx - c, fz - row
                g = p["heights"]
                i = row * p["width"] + c
                return (g[i] + (g[i + 1] - g[i]) * u + (g[i + p["width"]] - g[i]) * v) if u + v <= 1 else (
                    g[i + p["width"] + 1] + (g[i + p["width"]] - g[i + p["width"] + 1]) * (1 - u)
                    + (g[i + 1] - g[i + p["width"] + 1]) * (1 - v))
        return float(original_height(x, z))

    def vector(x, z):
        return {"x": round(float(x), 4), "y": round(float(ground(x, z)), 4), "z": round(float(z), 4)}

    doors = []
    for h in base["houses"]:
        a = np.deg2rad(h["doorBearing"])
        centre = np.array([h["position"]["x"], h["position"]["z"]])
        direction = np.array([np.sin(a), np.cos(a)])
        doors.append(LineString([centre + direction * 2.6, centre + direction * 8]).buffer(2))
    camera = base["shore"]["camera"]
    shore_view = LineString([(camera["x"], camera["z"]),
                             (base["shore"]["actors"][0]["position"]["x"], base["shore"]["actors"][0]["position"]["z"])]).buffer(3)
    reserved = unary_union([*doors, path_union.buffer(2.4), shore_view])
    camps = [{"id": f["id"], "position": vector(-38 if i == 0 else 38, 4 if i == 0 else -42)}
             for i, f in enumerate(spatial["village"]["coldCamps"])]
    rng = np.random.default_rng(291111)
    grass, rocks, timber, shrubs = [], [], [], []
    for _ in range(18000):
        if len(grass) >= 6200:
            break
        if rng.random() < .17:
            x, z = sx + rng.uniform(-95, 95), sz + rng.uniform(-95, 95)
            near_shore = True
        else:
            x, z = rng.uniform(-175, 675), rng.uniform(-290, 230)
            near_shore = False
        p = Point(x, z)
        if water.distance(p) < 1.5 or reserved.contains(p) or house_union.distance(p) < 1.6:
            continue
        path_d = p.distance(path_union)
        if not near_shore and not woods.contains(p) and path_d > 15 and abs(x) + abs(z) > 160:
            continue
        if any(p.distance(Point(c["position"]["x"], c["position"]["z"])) < 3 for c in camps):
            continue
        height = rng.uniform(.22, .63) if not near_shore else rng.uniform(.24, .78)
        grass.append({"position": vector(x, z), "height": round(float(height), 3), "yaw": float(rng.uniform(0, 360))})
    for _ in range(5000):
        if len(rocks) >= 155:
            break
        shore_rock = rng.random() < .28
        x, z = (sx + rng.uniform(-85, 85), sz + rng.uniform(-80, 80)) if shore_rock else (rng.uniform(-90, 650), rng.uniform(-170, 160))
        p = Point(x, z)
        if water.distance(p) < .7 or reserved.buffer(.8).contains(p) or house_union.distance(p) < .8:
            continue
        if not shore_rock and not woods.contains(p) and house_union.distance(p) > 14 and path_union.distance(p) > 7:
            continue
        if any(p.distance(Point(c["position"]["x"], c["position"]["z"])) < 3 for c in camps):
            continue
        rocks.append({"position": vector(x, z), "height": float(rng.uniform(.18, .65)), "yaw": float(rng.uniform(0, 360)), "width": float(rng.uniform(.6, 1.7))})
    for h in base["houses"]:
        bearing = np.deg2rad(h["doorBearing"])
        back = np.array([-np.sin(bearing), -np.cos(bearing)])
        side = np.array([back[1], -back[0]])
        centre = np.array([h["position"]["x"], h["position"]["z"]])
        for i in range(3):
            x, z = centre + back * rng.uniform(3.8, 5.4) + side * rng.uniform(-2, 2)
            if not reserved.contains(Point(x, z)):
                timber.append({"position": vector(x, z), "yaw": h["doorBearing"] + i * 12, "length": float(rng.uniform(1.3, 2.6))})
    for _ in range(4000):
        if len(shrubs) == 95:
            break
        x, z = rng.uniform(-140, 670), rng.uniform(-270, 220)
        p = Point(x, z)
        if water.distance(p) < 3 or reserved.buffer(1.2).contains(p) or house_union.distance(p) < 3:
            continue
        if not woods.contains(p) and house_union.distance(p) > 13 and path_union.distance(p) > 9:
            continue
        if any(p.distance(Point(c["position"]["x"], c["position"]["z"])) < 4 for c in camps):
            continue
        if any(np.hypot(x - q["position"]["x"], z - q["position"]["z"]) < 3 for q in shrubs):
            continue
        shrubs.append({"position": vector(x, z), "height": float(rng.uniform(.65, 1.05)), "yaw": float(rng.uniform(0, 360))})
    tree_bodies, dressed_woods = [], []
    for w in base["woods"]:
        area = local_geometry(next(f for f in spatial["village"]["woods"] if f["properties"]["id"] == w["id"]))
        minx, minz, maxx, maxz = area.bounds
        occupied, trees = {}, []
        # Random stands with a minimum trunk spacing avoid rows without changing forest areas.
        for _ in range(len(w["trees"]) * 70):
            if len(trees) == len(w["trees"]):
                break
            x, z = rng.uniform(minx, maxx), rng.uniform(minz, maxz)
            if not area.contains(Point(x, z)) or np.sin(x * .023) + np.cos(z * .031) < -1.45:
                continue
            key = (int(np.floor(x / 6)), int(np.floor(z / 6)))
            neighbours = [v for i in range(key[0] - 1, key[0] + 2) for j in range(key[1] - 1, key[1] + 2) for v in occupied.get((i, j), [])]
            if any(np.hypot(x - a, z - b) < 6 for a, b in neighbours):
                continue
            occupied.setdefault(key, []).append((x, z))
            trees.append({"position": vector(x, z), "height": float(rng.uniform(8, 14)), "yaw": float(rng.uniform(0, 360))})
        if len(trees) != len(w["trees"]):
            raise ValueError("Forest distribution failed to preserve the existing tree count.")
        dressed_woods.append({"id": w["id"], "trees": trees})
        for tree in trees:
            p = tree["position"]
            if playable.contains(Point(p["x"], p["z"])):
                tree_bodies.append(vector(p["x"], p["z"]))
    segments = []
    for line in paths:
        coords = list(line.coords)
        for a, b in zip(coords, coords[1:]):
            segments.append({"x": a[0], "y": a[1], "z": b[0], "w": b[1]})
    check = {"sourceUnchanged": hashlib.sha256(base_path.read_bytes()).hexdigest(), "patches": len(patches), "grass": len(grass),
             "rocks": len(rocks), "timber": len(timber), "shrubs": len(shrubs), "camps": len(camps), "treeCollisions": len(tree_bodies)}
    result = {"schema": "sinis-territory-dressing-r11", "studyOnly": True, "sourceScaleSha256": check["sourceUnchanged"],
              "patches": patches, "pathSegments": segments, "grass": grass, "rocks": rocks, "timber": timber, "shrubs": shrubs, "camps": camps,
              "boundary": [{"x": x, "z": z} for x, z in list(playable.exterior.coords)[:-1]],
              "treeBodies": tree_bodies, "woods": dressed_woods, "summary": check}
    args.output.write_text(json.dumps(result, separators=(",", ":")) + "\n")
    print(json.dumps(check))


if __name__ == "__main__":
    main()
