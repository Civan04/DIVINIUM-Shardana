"""Place abandoned work/court details in the approved plots, clear of circulation."""
import importlib.util
import json
import math
from pathlib import Path

import numpy as np
import rasterio
from shapely import contains_xy, distance, points
from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Art/Environment/TerritoryStudy"
spec = importlib.util.spec_from_file_location("assembly", ROOT / "Tools/Art/prepare-mari-ermi-assembly.py")
assembly = importlib.util.module_from_spec(spec)
spec.loader.exec_module(assembly)


def main():
    plan_path = ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json"
    kit_path = ROOT / "Assets/Art/Environment/Chapter01/MariErmi/VillageLifeKit.json"
    plan = json.loads(plan_path.read_text())
    base = json.loads((ART / "VillageAssembly.json").read_text())
    models = {m["name"]: m for m in json.loads(kit_path.read_text())["models"]}
    spaces = {s["id"]: s for s in plan["spaces"]}
    plots = {s["id"]: box(s["x"] - s["w"] / 2, s["z"] - s["d"] / 2, s["x"] + s["w"] / 2, s["z"] + s["d"] / 2) for s in plan["spaces"]}
    roads = [LineString(assembly.smooth(r["points"])).buffer(r["width"] / 2 + .75) for r in plan["roads"]]
    access = [LineString([(p["x"], p["z"]) for p in e["points"]]).buffer(1.25) for e in base["entrances"]]
    walk = unary_union([Point(0, 0).buffer(11.3), *roads, *access])
    buildings = unary_union([translate(rotate(box(-b["w"] / 2, -b["d"] / 2, b["w"] / 2, b["d"] / 2), 180 - b["bearing"], origin=(0, 0)), b["x"], b["z"]).buffer(.25) for b in plan["buildings"]])
    old_props = unary_union([Point(p["position"]["x"], p["position"]["z"]).buffer(radius(p, kind))
                             for kind in ("camps", "rocks", "timber") for p in base[kind]])
    objects, occupied, omitted = [], [], []

    def place(space, model, x, z, yaw=0):
        m = models["MariErmi" + model]
        footprint = translate(rotate(box(m["min"][0], m["min"][2], m["max"][0], m["max"][2]), -yaw, origin=(0, 0)), x, z)
        if not plots[space].buffer(.01).covers(footprint) or footprint.intersects(walk) or footprint.intersects(buildings) or footprint.intersects(old_props) or any(footprint.distance(p) < .14 for p in occupied):
            omitted.append({"space": space, "model": model, "x": x, "z": z})
            return
        heights = [float(assembly.sample(base["patch"], a, b)) for a, b in footprint.exterior.coords]
        # Footings are embedded slightly; long objects do not float on sloping terrain.
        y = min(heights) + (.004 - m["min"][1] if model == "RopeCoil" else .025)
        objects.append({"id": space + "_" + str(sum(o["space"] == space for o in objects) + 1).zfill(2),
                        "space": space, "model": m["name"], "position": {"x": round(x, 4), "y": round(y, 4), "z": round(z, 4)},
                        "yaw": yaw, "collision": m["collision"]})
        occupied.append(footprint)

    # Working tools remain grouped in the two designated former activity areas.
    for s, model, x, z, yaw in [
        ("L1", "NetRack", -61.7, -12.2, 12), ("L1", "NetRack", -61.3, -18.6, -9),
        ("L1", "WorkBench", -56.2, -16.5, -8), ("L1", "FishingCrate", -51.8, -17.8, 17),
        ("L1", "WeatheredBarrel", -58.8, -19.7, 0), ("L1", "RopeCoil", -54, -12.3, 30),
        ("L2", "WorkBench", -23.2, -47.2, 7), ("L2", "ToolRest", -19.1, -48.5, -12),
        ("L2", "FishingCrate", -25.8, -49, 5), ("L2", "WeatheredBarrel", -25.4, -44.4, 0),
        ("C1", "WeatheredBarrel", 25.7, -10.8, 0), ("C1", "FishingCrate", 18.5, -12.2, -15),
        ("C2", "FishingCrate", -41.8, 29.2, 8), ("C2", "RopeCoil", -38.2, 29, 18),
        ("C3", "WeatheredBarrel", 44.4, 18.5, 0), ("C3", "FishingCrate", 38.9, 20.2, -13),
        ("O1", "ToolRest", -19.8, 51, -8), ("O2", "ToolRest", -12.5, -45.9, 8)]:
        place(s, model, x, z, yaw)
    for s in plan["spaces"]:
        fence = s["kind"] in ("fence", "garden")
        if s["kind"] == "work":
            continue
        x0, z0, x1, z1 = plots[s["id"]].bounds
        inset = .6 if fence else .55
        sides = [((x0 + inset, z0 + inset), (x1 - inset, z0 + inset)),
                 ((x1 - inset, z0 + inset), (x1 - inset, z1 - inset)),
                 ((x1 - inset, z1 - inset), (x0 + inset, z1 - inset)),
                 ((x0 + inset, z1 - inset), (x0 + inset, z0 + inset))]
        for side, (a, b) in enumerate(sides):
            if s["kind"] == "garden" and side == 0:
                continue
            length = math.dist(a, b)
            count = max(1, int(length / (2.65 if fence else 2.3)))
            yaw = -math.degrees(math.atan2(b[1] - a[1], b[0] - a[0]))
            for i in range(count):
                if (i + side) % 5 == 3:
                    continue
                t = (i + .5) / count
                name = ("Fence" if fence else "CourtWall") + ("Broken" if (i + side) % 3 == 1 else "")
                place(s["id"], name, a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, yaw)

    xx, zz = np.meshgrid(-80 + (np.arange(640) + .5) * .25, -68 + (np.arange(544) + .5) * .25)
    pp = points(xx, zz)
    mask = np.zeros((*xx.shape, 4), dtype=np.uint8); mask[:, :, 3] = 255
    for s in plan["spaces"]:
        inside = contains_xy(plots[s["id"]], xx, zz)
        soft = np.clip(distance(pp, plots[s["id"]].boundary) / 1.1, 0, 1) * inside
        grain = np.clip(.76 + .13 * np.sin(xx * .71) * np.cos(zz * .83) + .11 * np.sin(zz * .37), 0, 1)
        if s["kind"] == "garden":
            bed = soft * grain
            rows = ((np.cos((xx - s["x"] + np.sin(zz * .51) * .035) * math.tau / 1.15) + 1) / 2) ** 7
            rows *= .72 + .28 * np.sin(zz * .6) ** 2
            mask[:, :, 0] = np.maximum(mask[:, :, 0], np.uint8(bed * 255))
            mask[:, :, 1] = np.maximum(mask[:, :, 1], np.uint8(rows * bed * 255))
        elif s["kind"] in ("court", "work"):
            mask[:, :, 2] = np.maximum(mask[:, :, 2], np.uint8(soft * grain * 190))
    with rasterio.open(ART / "MariErmiUseMask.png", "w", driver="PNG", width=640, height=544, count=4, dtype="uint8") as out:
        out.write(np.flipud(mask).transpose(2, 0, 1))
    hidden = [i for i, g in enumerate(base["grass"]) if any(p.buffer(.25).covers(Point(g["position"]["x"], g["position"]["z"])) for p in occupied)]
    result = {"schema": "mari-ermi-village-life-r16", "studyOnly": True, "interactive": False,
              "sourcePlanSha256": assembly.digest(plan_path), "sourceAssemblySha256": assembly.digest(ART / "VillageAssembly.json"),
              "sourceKitSha256": assembly.digest(kit_path), "spaces": list(spaces.values()), "objects": objects,
              "hiddenGrassIndices": hidden, "omittedForClearance": omitted}
    (ART / "VillageLife.json").write_text(json.dumps(result, indent=2) + "\n")
    print(json.dumps({"objects": len(objects), "bySpace": {s: sum(o["space"] == s for o in objects) for s in spaces},
                      "hiddenGrass": len(hidden), "omittedForClearance": len(omitted)}))


def radius(prop, kind):
    return 2.5 if kind == "camps" else prop["width"] / 2 + .3 if kind == "rocks" else prop["length"] / 2 + .45


if __name__ == "__main__":
    main()
