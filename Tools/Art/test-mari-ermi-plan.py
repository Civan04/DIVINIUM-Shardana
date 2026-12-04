"""Validate the frozen r12 plan; current Unity assembly is tested separately."""
import argparse
import hashlib
import json
import math
import re
from pathlib import Path

from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

ROOT = Path(__file__).resolve().parents[2]


def smooth(points):
    for _ in range(2):
        output = [points[0]]
        for a, b in zip(points, points[1:]):
            output += [[a[0] * .75 + b[0] * .25, a[1] * .75 + b[1] * .25],
                       [a[0] * .25 + b[0] * .75, a[1] * .25 + b[1] * .75]]
        points = output + [points[-1]]
    return points


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("evidence", type=Path)
    parser.add_argument("--fragment", type=Path)
    args = parser.parse_args()
    plan_path = ROOT / "Docs/Design/Territorio_1a1/Mari_Ermi_12.json"
    plan = json.loads(plan_path.read_text())
    base_path = ROOT / "Assets/Art/Environment/TerritoryStudy/ScaleStudy.json"
    base = json.loads(base_path.read_text())
    buildings = {}
    for b in plan["buildings"]:
        buildings[b["id"]] = translate(rotate(box(-b["w"] / 2, -b["d"] / 2, b["w"] / 2, b["d"] / 2), -(b["bearing"] - 180), origin=(0, 0)), b["x"], b["z"])
    water = unary_union([Polygon([(p["x"], p["z"]) for p in s["rings"][0]["points"]],
                                 [[(p["x"], p["z"]) for p in r["points"]] for r in s["rings"][1:]]) for s in base["water"]])
    roads = {r["id"]: LineString(smooth(r["points"])).buffer(r["width"] / 2 + .4) for r in plan["roads"]}
    plaza = Point(plan["plaza"]["x"], plan["plaza"]["z"]).buffer(plan["plaza"]["radius"])
    access = []
    for b in plan["buildings"]:
        angle = math.radians(b["bearing"])
        dx, dz = math.sin(angle), math.cos(angle)
        start = [b["x"] + dx * (b["d"] / 2 + .12), b["z"] + dz * (b["d"] / 2 + .12)]
        outside = [start[0] + dx * 1.8, start[1] + dz * 1.8]
        access.append({"id": b["id"], "width": 1.1, "points": [start, outside, plan["doorConnections"][b["id"]]]})
    plan["accessPaths"] = access
    spaces = {s["id"]: box(s["x"] - s["w"] / 2, s["z"] - s["d"] / 2, s["x"] + s["w"] / 2, s["z"] + s["d"] / 2) for s in plan["spaces"]}
    forest = unary_union([Polygon(v["points"]) for v in plan["vegetation"] if v["kind"] == "wood"])
    overlaps = [(a, b) for a, p in buildings.items() for b, q in buildings.items() if a < b and p.distance(q) < 1]
    blocked = [(b, r) for b, p in buildings.items() for r, q in roads.items() if p.intersects(q)]
    invaded = [(s, b) for s, p in spaces.items() for b, q in buildings.items() if p.intersection(q).area > .1]
    approach_blocked = [(a["id"], b) for a in access for b, p in buildings.items() if LineString(a["points"]).intersects(p)]
    walkable = unary_union([plaza, *roads.values()])
    checks = {
        "twelve_houses_and_three_small_public_structures": len(buildings) == 15 and sum(b["kind"] == "house" for b in plan["buildings"]) == 12,
        "no_overlapping_buildings": not overlaps,
        "paths_clear_of_buildings": not blocked,
        "courts_and_workspaces_clear_of_buildings": not invaded,
        "buildings_on_dry_geographic_land": all(p.distance(water) > 2 for p in buildings.values()),
        "plaza_kept_free": all(not p.intersects(plaza) for p in buildings.values()) and plan["plaza"]["centreDecoration"] is None,
        "woods_outside_buildings_and_routes": all(not p.intersects(forest) for p in buildings.values()) and all(not p.intersects(forest) for p in roads.values()),
        "same_metric_origin": plan["metresPerUnit"] == 1 and abs(plan["originEasting"] - base["originEasting"]) < .001 and abs(plan["originNorthing"] - base["originNorthing"]) < .001,
        "village_route_joins_existing_arrival": math.dist(plan["roads"][0]["points"][-2], [base["villageArrival"]["x"], base["villageArrival"]["z"]]) < .001,
        "historical_plan_payload_preserved": plan["status"] == "proposal_for_review_not_built_in_world",
        "rejected_scrub_not_assumed_approved": any("scartato" in v["detail"] for v in plan["vegetation"]),
        "same_house_body_dimensions": all(b["w"] == 6.1 and b["d"] == 7.1 for b in plan["buildings"] if b["kind"] == "house"),
        "every_door_has_clear_access": not approach_blocked and len(access) == len(buildings),
        "door_paths_reach_the_street_or_plaza": all(walkable.distance(Point(a["points"][-1])) < .05 for a in access),
        "no_overlapping_work_or_court_plots": all(p.intersection(q).area < .1 for a, p in spaces.items() for b, q in spaces.items() if a < b),
    }
    report = {"passed": sum(checks.values()), "total": len(checks), "checks": checks,
              "overlappingBuildings": overlaps, "blockedRoads": blocked, "spacesOverBuildings": invaded, "blockedDoorAccess": approach_blocked,
              "geographicBaseSha256": hashlib.sha256(base_path.read_bytes()).hexdigest()}
    args.evidence.mkdir(parents=True, exist_ok=True)
    (args.evidence / "PlanGeometry.json").write_text(json.dumps(report, indent=2) + "\n")
    print(json.dumps(report, indent=2))
    if not all(checks.values()):
        raise SystemExit(1)
    if args.fragment:
        content = args.fragment.read_text()
        replacement = '<script id="mari-ermi-plan-data" type="application/json">' + json.dumps(plan, ensure_ascii=False) + '</script>'
        content, count = re.subn(r'<script id="mari-ermi-plan-data" type="application/json">.*?</script>', lambda _: replacement, content, flags=re.S)
        if count != 1:
            raise ValueError("Exactly one village data block is required.")
        args.fragment.write_text(content)


if __name__ == "__main__":
    main()
