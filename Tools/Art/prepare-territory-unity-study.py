"""Export the approved horizontal plan and DSM to an isolated, metric Unity study."""
import argparse
import hashlib
import json
import math
from pathlib import Path

import mapbox_earcut
import numpy as np
import rasterio
from rasterio.enums import Resampling
from rasterio.merge import merge
from rasterio.warp import reproject, transform, transform_bounds, transform_geom
from rasterio.transform import from_origin
from shapely import contains_xy, distance, points
from shapely.geometry import shape, box, Point, LineString, Polygon
from shapely.ops import unary_union


ROOT = Path(__file__).resolve().parents[2]
DESIGN = ROOT / "Docs/Design/Territorio_1a1"


def read(path):
    return json.loads(path.read_text())


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("dem_dir", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    plan = read(DESIGN / "Pianta_01.json")
    config = read(DESIGN / "Tre_Piante_09.json")
    spatial = read(DESIGN / "Piante_09_Spatial.json")
    overrides = read(DESIGN / "Prova_Unity_10.json")
    outlet_spec = overrides["outlets"]
    if outlet_spec["placement"] != "atlantis_outer_ring_not_shore" or outlet_spec["shoreStructuresAllowed"]:
        raise ValueError("The author's outlet correction must be preserved.")
    if plan["schema"] != "sinis-1to1-plan-r8":
        raise ValueError("Only the accepted r8 horizontal base may be used.")
    crs = "EPSG:32632"
    origin = spatial["village"]["origin"]
    ox, oz = transform("EPSG:4326", crs, [origin[0]], [origin[1]])
    ox, oz = ox[0], oz[0]

    def xy(at):
        x, z = transform("EPSG:4326", crs, [at[0]], [at[1]])
        return [x[0] - ox, z[0] - oz]

    def project(feature):
        return shape(transform_geom("EPSG:4326", crs, feature["geometry"]))

    def vector(at, y=0):
        x, z = xy(at)
        return {"x": round(x, 4), "y": round(float(y), 4), "z": round(z, 4)}

    def rings(poly):
        return [[{"x": round(x - ox, 4), "z": round(z - oz, 4)}
                 for x, z in list(r.coords)[:-1]]
                for r in [poly.exterior, *poly.interiors]]

    def mesh_polygons(geometry, height, name):
        polygons = [geometry] if geometry.geom_type == "Polygon" else list(geometry.geoms)
        result = []
        for index, poly in enumerate(polygons):
            rr = rings(poly)
            coords = np.array([[p["x"], p["z"]] for r in rr for p in r], dtype=np.float64)
            ends = np.cumsum([len(r) for r in rr], dtype=np.uint32)
            indices = mapbox_earcut.triangulate_float64(coords, ends).reshape((-1, 3))
            for tri in indices:
                a, b, c = coords[tri]
                ab, ac = b - a, c - a
                if ab[0] * ac[1] - ab[1] * ac[0] > 0:
                    tri[1], tri[2] = tri[2], tri[1]
            result.append({"id": f"{name}_{index}", "vertices": [
                {"x": round(x, 4), "y": height, "z": round(z, 4)} for x, z in coords],
                "triangles": indices.ravel().tolist(), "rings": [{"points": r} for r in rr]})
        return result

    city_features = read(DESIGN / "Atlantide_8km_Croce.geojson")["features"]
    water_features = read(DESIGN / "Acque_08_Biforcazione_O.geojson")["features"]
    land = project(read(DESIGN / "Continuazione_Costa_09.geojson")["features"][0])
    geography = read(DESIGN / "Geografia_01.geojson")["features"]
    # Keep regional lakes but replace the original Cabras network with the accepted fiction.
    replaced_names = ["Rio Mare Foghe", "Stagno di Cabras/Mar'e Pontis",
                      *plan["waterRevision"]["removedWesternPondNames"]]
    original = [project(f) for f in geography if f["properties"].get("kind") != "land"
                and f["properties"].get("name") not in replaced_names
                and f["geometry"]["type"] in ["Polygon", "MultiPolygon"]]
    replacement = [project(f) for f in water_features if f["geometry"]["type"] in ["Polygon", "MultiPolygon"]]
    water = unary_union([*original, *replacement])
    bodies = [f for f in city_features if f["properties"].get("kind") == "city_platform"]
    city_geometry = unary_union([project(f) for f in bodies])
    water = water.difference(city_geometry)
    shore = spatial["shore"]
    village = spatial["village"]
    shore_xz = xy(shore["origin"])
    outer_city = project(next(f for f in bodies if f["properties"]["id"] == "A"))
    centre_xz = np.array(xy([8.501, 39.967]))
    to_shore = np.array(shore_xz) - centre_xz
    to_shore /= np.linalg.norm(to_shore)
    centre_global = centre_xz + np.array([ox, oz])
    perimeter = outer_city.exterior
    mouth_centre = perimeter.intersection(LineString([centre_global, centre_global + to_shore * 10000]))
    along_perimeter = perimeter.project(mouth_centre)
    city_outlets, cutters = [], []
    spacing = outlet_spec["spacingMetres"]
    for i, offset in enumerate([-spacing, 0, spacing]):
        at = np.array(perimeter.interpolate((along_perimeter + offset) % perimeter.length).coords[0])
        normal = at - centre_global
        normal /= np.linalg.norm(normal)
        tangent = np.array([normal[1], -normal[0]])
        half_width, depth = outlet_spec["widthMetres"] / 2, outlet_spec["depthMetres"]
        cutter = Polygon([at + tangent * x + normal * z for x, z in [(-half_width, -depth), (half_width, -depth), (half_width, 2), (-half_width, 2)]])
        cutters.append(cutter)
        city_outlets.append({"id": "R" + str(i + 1), "position": {"x": round(float(at[0] - ox), 4), "y": .15, "z": round(float(at[1] - oz), 4)},
                             "yaw": math.degrees(math.atan2(normal[0], normal[1]))})
    outlet_band = outer_city.difference(unary_union(cutters))
    sources = [args.dem_dir / f"N{lat}_E008.tif" for lat in [39, 40]]
    datasets = [rasterio.open(p) for p in sources]
    bounds = transform_bounds("EPSG:4326", crs, *config["terrain"]["sceneryBounds"], densify_pts=21)
    water = unary_union([water, box(*bounds).difference(land)]).intersection(box(*bounds))
    tile_size = 2048
    x0 = math.floor((bounds[0] - ox) / tile_size) * tile_size
    z0 = math.floor((bounds[1] - oz) / tile_size) * tile_size
    x1 = math.ceil((bounds[2] - ox) / tile_size) * tile_size
    z1 = math.ceil((bounds[3] - oz) / tile_size) * tile_size
    step = 32
    width, height = int((x1 - x0) / step) + 1, int((z1 - z0) / step) + 1
    affine = from_origin(ox + x0 - step / 2, oz + z1 + step / 2, step, step)
    data, src_affine = merge(datasets, bounds=config["terrain"]["sceneryBounds"])
    raw = np.full((height, width), -9999, np.float32)
    reproject(data[0], raw, src_transform=src_affine, src_crs="EPSG:4326",
              dst_transform=affine, dst_crs=crs, dst_nodata=-9999, resampling=Resampling.bilinear)
    # The rectangular tile margin uses the same published rasters, not invented heights.
    for ds in datasets:
        temp = np.full_like(raw, -9999)
        reproject(rasterio.band(ds, 1), temp, dst_transform=affine, dst_crs=crs,
                  dst_nodata=-9999, resampling=Resampling.bilinear)
        valid = temp != -9999
        raw[valid] = temp[valid]
    if np.any(raw == -9999):
        raise ValueError("DSM does not cover the requested scene rectangle.")
    datum = spatial["waterDatumDSMMetres"]

    def sample(x, z):
        fx = np.clip((x - x0) / step, 0, width - 1.001)
        fz = np.clip((z1 - z) / step, 0, height - 1.001)
        ix, iz = fx.astype(int), fz.astype(int)
        tx, tz = fx - ix, fz - iz
        return ((raw[iz, ix] * (1 - tx) + raw[iz, ix + 1] * tx) * (1 - tz)
                + (raw[iz + 1, ix] * (1 - tx) + raw[iz + 1, ix + 1] * tx) * tz) - datum

    ground_heights = {}
    for h in village["houses"]:
        # Explicit local centres are stable for metre-sized footprints.
        hp = next(v for v in config["village"]["houses"] if v["id"] == h["properties"]["id"])
        ground_heights[hp["id"]] = float(sample(np.array(hp["east"]), np.array(hp["north"])))

    shore_water = project(shore["referenceWater"])
    model_water = water

    def ground(x, z):
        y = sample(x, z)
        wx, wz = x + ox, z + oz
        wet = contains_xy(model_water, wx, wz)
        ocean = ~contains_xy(land, wx, wz)
        shore_distance = distance(points(wx, wz), model_water)
        bank_weight = np.clip(shore_distance / 28, 0, 1)
        y = np.where(wet | ocean, -1.2, np.maximum(y, 0.5) * bank_weight + .08 * (1 - bank_weight))
        y = np.where(contains_xy(city_geometry, wx, wz), -1.2, y)
        # Local foundation fitting is authored; the source DSM stays unmodified.
        for h in config["village"]["houses"]:
            r = np.hypot(x - h["east"], z - h["north"])
            weight = np.clip((13 - r) / 5, 0, 1)
            y = y * (1 - weight) + ground_heights[h["id"]] * weight
        shore_dist = np.hypot(x - shore_xz[0], z - shore_xz[1])
        local = shore_dist < 70
        shore_wet = contains_xy(shore_water, wx, wz)
        y = np.where(local & shore_wet, -0.45, y)
        bank_weight = np.clip((85 - shore_dist) / 30, 0, 1)
        y = np.where(local & ~shore_wet, y * (1 - bank_weight) + 0.35 * bank_weight, y)
        return y

    tiles = []
    for tz in range(z0, z1, tile_size):
        for tx in range(x0, x1, tile_size):
            near_village = tx <= 0 <= tx + tile_size and tz <= 0 <= tz + tile_size
            near_shore = tx <= shore_xz[0] <= tx + tile_size and tz <= shore_xz[1] <= tz + tile_size
            near_water = water.boundary.intersects(box(ox + tx, oz + tz, ox + tx + tile_size, oz + tz + tile_size))
            stride = 8 if near_village or near_shore else 16 if near_water else 128
            axis = np.arange(0, tile_size + stride, stride)
            x, z = np.meshgrid(tx + axis, tz + axis)
            y = ground(x, z)
            if stride < 128:
                # Match coarse neighbours along every edge, eliminating T-junction cracks.
                coarse = np.arange(0, tile_size + 128, 128)
                for row in [0, -1]:
                    y[row] = np.interp(axis, coarse, ground(tx + coarse, np.full_like(coarse, z[row, 0])))
                for col in [0, -1]:
                    y[:, col] = np.interp(axis, coarse, ground(np.full_like(coarse, x[0, col]), tz + coarse))
            tiles.append({"id": f"T_{tx}_{tz}", "x": tx, "z": tz, "step": stride,
                          "side": len(axis), "heights": np.round(y.ravel(), 3).tolist(),
                          "collision": near_village or near_shore})
    city = []
    for f in city_features:
        kind = f["properties"].get("kind")
        if kind not in ["city_platform", "internal_zone_boundary", "roof_opening_not_ground_water", "proposed_bridge"]:
            continue
        city.extend([{**m, "id": f["properties"]["id"], "kind": kind}
                     for m in mesh_polygons(project(f), 0, f["properties"]["id"])])
    # An actual projected water polygon is used, rather than a rectangular lake on land.
    water_meshes = mesh_polygons(water, 0, "Water")
    paths = []
    for i, f in enumerate([*village["paths"], village["approach"], *village["branchPaths"]]):
        g = project(f).buffer(1.5, cap_style="flat", join_style="round")
        for m in mesh_polygons(g, 0, f"Path{i}"):
            for v in m["vertices"]:
                v["y"] = round(float(ground(np.array(v["x"]), np.array(v["z"]))) + .035, 4)
            paths.append(m)
    woods = []
    rng = np.random.default_rng(29112026)
    for f in village["woods"]:
        g = project(f)
        minx, minz, maxx, maxz = g.bounds
        accepted = []
        for x in np.arange(minx, maxx, 11):
            for z in np.arange(minz, maxz, 11):
                xx, zz = x + rng.uniform(0, 7), z + rng.uniform(0, 7)
                if not contains_xy(g, xx, zz):
                    continue
                lx, lz = xx - ox, zz - oz
                accepted.append({"position": {"x": round(lx, 3), "y": round(float(ground(np.array(lx), np.array(lz))), 3), "z": round(lz, 3)},
                                 "height": round(float(rng.uniform(8, 14)), 3), "yaw": round(float(rng.uniform(0, 360)), 2)})
        woods.append({"id": f["properties"]["id"], "trees": accepted})
    cfg = config["cityHeights"]
    houses = []
    for h in config["village"]["houses"]:
        houses.append({**h, "position": {"x": h["east"], "y": ground_heights[h["id"]], "z": h["north"]}})
    shore_result = {"origin": vector(shore["origin"]),
                    "planningCamera": vector(shore["camera"], config["shore"]["cameraHeightMetres"]),
                    "camera": vector(shore["camera"], config["shore"]["cameraHeightMetres"]),
                    "cameraReviewNote": "Original r9 shore camera restored: the author requires all outlets on the city perimeter, never on the shore. R and actors unchanged.",
                    "outletPlacement": "atlantis_outer_ring_not_shore",
                    "cameraYaw": shore["cameraYaw"], "horizontalFov": config["shore"]["horizontalFieldOfViewDegrees"],
                    "actors": [{"id": p["id"], "position": vector(p["at"], -.45)} for p in shore["actors"]],
                    "outlets": city_outlets}
    centre = vector([8.501, 39.967])
    arrival_x, arrival_z = xy(village["arrival"]["at"])
    output = {"schema": "sinis-unity-scale-study-r10", "studyOnly": True,
              "projection": crs, "originLonLat": origin, "originEasting": ox, "originNorthing": oz,
              "horizontalMetresPerUnit": 1, "dsmDatumMetres": datum,
              "bounds": [x0, z0, x1, z1], "tiles": tiles, "water": water_meshes, "city": city,
              "outletBand": mesh_polygons(outlet_band, 0, "OutletBandA"),
              "cityCentre": centre, "platformHeight": cfg["platformAboveProjectWaterMetres"],
              "mainSpireHeight": cfg["mainSpireHeightMetres"],
              "spires": [{"id": p["id"], "position": vector(p["at"], cfg["platformAboveProjectWaterMetres"]),
                          "radius": p["radiusMetres"], "height": p["topMetres"] - cfg["platformAboveProjectWaterMetres"]} for p in shore["spires"]],
              "shore": shore_result, "houses": houses, "woods": woods, "paths": paths,
              "villageArrival": {"x": arrival_x, "y": float(ground(np.array(arrival_x), np.array(arrival_z))) + .1, "z": arrival_z},
              "blocks": [{"id": p["id"], "position": vector(p["at"], float(ground(*[np.array(v) for v in xy(p["at"])])))} for p in village["blocks"]],
              "sources": [{"name": p.name, "sha256": hashlib.sha256(p.read_bytes()).hexdigest()} for p in sources],
              "sourcePlanHashes": {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in [DESIGN / n for n in ["Pianta_01.json", "Tre_Piante_09.json", "Piante_09_Spatial.json", "Acque_08_Biforcazione_O.geojson", "Prova_Unity_10.json"]]},
              "note": "Volumetric review only. DSM is not DTM; water beds and foundations authored. Heights, five houses and H1 remain review candidates, not final canonical assets."}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(output, separators=(",", ":"), ensure_ascii=True) + "\n")
    print(json.dumps({"tiles": len(tiles), "houses": len(houses), "trees": sum(len(w["trees"]) for w in woods),
                      "cityBodies": len(bodies), "projection": crs, "bounds": output["bounds"], "bytes": args.output.stat().st_size}))
    for ds in datasets:
        ds.close()


if __name__ == "__main__":
    main()
