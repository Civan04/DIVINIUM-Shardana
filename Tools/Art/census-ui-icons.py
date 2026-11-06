#!/usr/bin/env python3
"""Read serialized icon references without opening Unity or changing its assets.

Requires PyYAML. Run from any directory; --output writes only the chosen report.
This checks GUID resolution, not Unity subasset import or runtime presentation.
"""

import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import re

import yaml


def load_record(path):
    text = path.read_text(encoding="utf-8-sig")
    if len(re.findall(r"^--- !u!", text, re.MULTILINE)) != 1:
        raise ValueError(f"Expected one Unity object in {path}")
    text = re.sub(r"^(?:%[^\n]*|--- !u![^\n]*)\n", "", text, flags=re.MULTILINE)
    document = yaml.load(text, Loader=yaml.CSafeLoader)
    return next(iter(document.values()))


def build_report(root):
    assets = root / "Assets"
    sources = set()
    guid_paths = {}
    problems = []

    def relative(path):
        return path.relative_to(root).as_posix()

    def record(path):
        sources.add(path)
        return load_record(path)

    for meta in sorted(assets.rglob("*.meta")):
        data = yaml.load(meta.read_text(encoding="utf-8-sig"), Loader=yaml.CSafeLoader)
        guid = data.get("guid") if isinstance(data, dict) else None
        if not guid:
            continue
        if guid in guid_paths:
            problems.append(f"Duplicate GUID {guid}: {relative(meta)}")
        guid_paths[guid] = Path(str(meta)[:-5])

    def resolve(reference, owner):
        guid = (reference or {}).get("guid")
        path = guid_paths.get(guid)
        if not path or not path.exists():
            problems.append(f"Unresolved GUID {guid}: {owner}")
            return None
        return path

    def icon(reference, owner):
        assigned = bool((reference or {}).get("fileID", 0))
        path = resolve(reference, owner) if assigned else None
        return {"assigned": assigned, "path": relative(path) if path else None}

    def name(data):
        return data.get("italianFallback") or data.get("englishFallback") or ""

    item_catalog_path = assets / "GameData/Items/ItemCatalog.asset"
    item_catalog = record(item_catalog_path)
    catalog_paths = []
    for reference in item_catalog.get("items", []):
        path = resolve(reference, relative(item_catalog_path))
        if path:
            catalog_paths.append(path)
    if len(catalog_paths) != len(set(catalog_paths)):
        problems.append("Item catalog contains duplicate references")

    items = []
    for path in sorted((assets / "GameData/Items").rglob("*.asset")):
        data = record(path)
        if "itemId" not in data:
            continue
        items.append({
            "id": data["itemId"], "name_it": name(data.get("displayName", {})),
            "category": data.get("category"), "path": relative(path),
            "in_catalog": path in catalog_paths,
            "icon": icon(data.get("icon"), relative(path)),
        })
    for item_id, count in Counter(item["id"] for item in items).items():
        if count > 1:
            problems.append(f"Duplicate item ID: {item_id}")
    if set(catalog_paths) != {root / item["path"] for item in items if item["in_catalog"]}:
        problems.append("Item catalog references definitions outside the scanned item directory")

    combat_catalog_path = assets / "GameData/Combat/CombatContentCatalog.asset"
    combat_catalog = record(combat_catalog_path)
    statuses = []
    for reference in combat_catalog.get("statuses", []):
        path = resolve(reference, relative(combat_catalog_path))
        if not path:
            continue
        data = record(path)
        statuses.append({
            "id": data["statusId"], "name_it": name(data.get("displayName", {})),
            "path": relative(path), "icon": icon(data.get("icon"), relative(path)),
        })

    maps = []
    for path in sorted((assets / "Mapping").rglob("*.asset")):
        data = record(path)
        if "areaId" not in data:
            continue
        markers = [{
            "id": marker["markerId"], "name_it": name(marker.get("displayName", {})),
            "category": marker.get("category"),
            "fast_travel": bool(marker.get("fastTravelPoint")),
            "icon": icon(marker.get("icon"), relative(path)),
        } for marker in data.get("markers", [])]
        maps.append({"id": data["areaId"], "path": relative(path), "markers": markers})

    glyph_path = assets / "Resources/UI/InputGlyphCatalog.asset"
    glyphs = record(glyph_path).get("glyphs", [])
    glyph_icons = [icon(glyph.get("sprite"), relative(glyph_path)) for glyph in glyphs]
    status_pngs = sorted((assets / "Art/UI/Combat/StatusIcons").glob("*.png"))
    status_references = {status["icon"]["path"] for status in statuses}
    markers = [marker for area in maps for marker in area["markers"]]
    summary = {
        "items": len(items), "catalog_item_references": len(catalog_paths),
        "consumables": sum(item["category"] == 0 for item in items),
        "talismans": sum(item["category"] == 1 for item in items),
        "items_without_icon": sum(not item["icon"]["assigned"] for item in items),
        "status_definitions": len(statuses), "status_pngs": len(status_pngs),
        "statuses_without_icon": sum(not status["icon"]["assigned"] for status in statuses),
        "map_areas": len(maps), "serialized_map_markers": len(markers),
        "map_markers_without_icon": sum(not marker["icon"]["assigned"] for marker in markers),
        "input_glyphs": len(glyphs),
        "input_glyphs_without_icon": sum(not glyph["assigned"] for glyph in glyph_icons),
    }
    game_icons = []
    game_catalog_path = assets / "Resources/UI/GameIconCatalog.asset"
    if game_catalog_path.exists():
        for entry in record(game_catalog_path).get("icons", []):
            game_icons.append({"id": entry["id"], "icon": icon(entry.get("sprite"), relative(game_catalog_path))})
        summary["game_icons"] = len(game_icons)
        summary["game_icons_without_sprite"] = sum(not entry["icon"]["assigned"] for entry in game_icons)
    return {
        "schema_version": 1,
        "scope": "Serialized definitions, not runtime-created markers, imported subassets or Play Mode",
        "summary": summary, "items": items, "statuses": statuses, "maps": maps, "game_icons": game_icons,
        "status_pngs": [relative(path) for path in status_pngs],
        "status_pngs_not_referenced_by_status_definitions": [
            relative(path) for path in status_pngs if relative(path) not in status_references],
        "player_marker": "Assets/Art/UI/Map/PlayerMapMarker.png",
        "source_sha256": {relative(path): hashlib.sha256(path.read_bytes()).hexdigest()
                          for path in sorted(sources)},
        "problems": problems,
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    report = build_report(args.root.resolve())
    serialized = json.dumps(report, indent=2, ensure_ascii=True) + "\n"
    if args.output:
        args.output.parent.mkdir(parents=True, exist_ok=True)
        args.output.write_text(serialized, encoding="utf-8")
        print(json.dumps({"summary": report["summary"], "problems": report["problems"]}))
    else:
        print(serialized, end="")
    return 1 if report["problems"] else 0


if __name__ == "__main__":
    raise SystemExit(main())
