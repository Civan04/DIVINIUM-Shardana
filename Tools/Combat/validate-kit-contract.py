#!/usr/bin/env python3
"""Validate the kit contract and imported records, without running Unity.

Requires PyYAML, as the existing icon census does. --output writes a report only.
This checks data/API consistency and resource arithmetic, not battle balance or AI.
"""

import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path
import re

import yaml


CONTRACT = "Docs/Design/Kit_Mancanti_Rebirth_Contratto_IT_2026_11_04.json"
DOCUMENT = "Docs/Design/Kit_Mancanti_Rebirth_Proposta_IT_2026_11_04.md"


def require(condition, message):
    if not condition:
        raise ValueError(message)


def unique_fields(pairs):
    result = {}
    for key, value in pairs:
        require(key not in result, f"Duplicate JSON field: {key}")
        result[key] = value
    return result


def reject_constant(value):
    raise ValueError(f"Non-finite JSON constant: {value}")


def load_record(path):
    text = path.read_text(encoding="utf-8-sig")
    require(len(re.findall(r"^--- !u!", text, re.MULTILINE)) == 1, f"Expected one object: {path}")
    text = re.sub(r"^(?:%[^\n]*|--- !u![^\n]*)\n", "", text, flags=re.MULTILINE)
    return next(iter(yaml.load(text, Loader=yaml.CSafeLoader).values()))


def validate(root):
    contract = json.loads((root / CONTRACT).read_text(encoding="utf-8"),
                          object_pairs_hook=unique_fields, parse_constant=reject_constant)
    document = (root / DOCUMENT).read_text(encoding="utf-8")
    code = (root / "Assets/Scripts/Combat/CombatTypes.cs").read_text(encoding="utf-8")

    def enum_values(name):
        match = re.search(r"public enum " + name + r"\s*\{(.*?)\}", code, re.DOTALL)
        require(match is not None, f"Missing enum: {name}")
        body = re.sub(r"//[^\n]*", "", match.group(1))
        return {value.split("=")[0].strip() for value in body.split(",") if value.strip()}

    statuses = [load_record(path) for path in (root / "Assets/GameData/Combat/Statuses").glob("*.asset")]
    status_by_id = {status["statusId"]: status for status in statuses}
    require(len(status_by_id) == len(statuses), "Duplicate existing status IDs")
    existing = set()
    imported_records = {}
    for path in (root / "Assets/GameData/Combat").rglob("*.asset"):
        if "techniqueId:" in path.read_text(encoding="utf-8-sig"):
            record = load_record(path)
            require(record["techniqueId"] not in imported_records, "Duplicate imported technique ID")
            imported_records[record["techniqueId"]] = record
            existing.add(record["techniqueId"])
    owners = {owner["id"]: owner for owner in contract["owners"]}
    techniques = {technique["id"]: technique for technique in contract["techniques"]}
    approved = {
        "soria": ("Healer", "Human", "Air"),
        "coren": ("Tank", "HumanDemonic", "Fire"),
        "meris": ("Attacker", "HumanDemonic", "Water"),
        "marbas": ("Support", "Demonic", "Philotes"),
        "vepar": ("Attacker", "Demonic", "Neikos"),
    }
    require(len(owners) == len(contract["owners"]) == 5 and set(owners) == set(approved), "Expected five unique owners")
    require(len(techniques) == len(contract["techniques"]) == 20, "Expected twenty unique techniques")
    require(type(contract["runtimeImport"]) is bool, "Invalid import status")
    if contract["runtimeImport"]:
        require(set(techniques) <= existing, "Implemented contract is missing imported techniques")
        for technique_id, technique in techniques.items():
            record = imported_records[technique_id]
            require(record["energyCost"] == technique["energyCost"] and
                    record.get("selectionRule") == technique["selectionRule"], "Imported technique differs from contract: " + technique_id)
    else:
        require(not existing.intersection(techniques), "Draft ID collides with an imported technique")
    require(set(contract["techniqueDefaults"]) == {"initiativePriority", "allowSelfTarget", "oncePerBattle", "requiresPreparation", "allowCritical"}, "Unknown technique default")
    require(set(contract["hitDefaults"]) == {"damageType", "baseAccuracy", "infallible", "defenseIgnorePercent", "conditionalStatusId", "conditionalDamagePercent", "conditionalDefenseIgnorePercent", "consumeConditionalStatus", "criticalWhenConditionalStatus"}, "Unknown hit default")
    require(set(contract["effectDefaults"]) == {"recipient", "primaryValue", "secondaryValue", "durationRounds", "requiresSuccessfulHit", "requiresConditionalHit", "excludeActor"}, "Unknown effect default")
    counts = Counter(technique["ownerId"] for technique in techniques.values())
    for owner_id, owner in owners.items():
        require(set(owner) == {"id", "nameIt", "side", "role", "nature", "bodyKind", "element", "basicAttackElement", "basicAttackCoefficient", "baseCriticalChance", "universalHeal"}, f"Unknown owner field: {owner_id}")
        require((owner["role"], owner["nature"], owner["element"]) == approved[owner_id], f"Unapproved identity: {owner_id}")
        for field, enum in (("role", "CharacterRole"), ("nature", "CombatantNature"),
                            ("bodyKind", "CombatBodyKind"), ("element", "CombatElement")):
            require(owner[field] in enum_values(enum), f"Invalid {field}: {owner_id}")
        require(owner["bodyKind"] == "Organic" and owner["basicAttackElement"] == "None", f"Invalid body/basic attack: {owner_id}")
        require(counts[owner_id] == 4, f"Expected four techniques: {owner_id}")
        require(0 <= owner["baseCriticalChance"] <= 1, f"Invalid critical chance: {owner_id}")

    required = {"id", "ownerId", "nameIt", "element", "energyCost", "target", "selectionRule", "hits", "effects"}
    for technique_id, technique in techniques.items():
        full = contract["techniqueDefaults"] | technique
        require(required <= technique.keys() <= required | contract["techniqueDefaults"].keys(), f"Unexpected/missing fields: {technique_id}")
        require(technique["ownerId"] in owners and technique_id.startswith(technique["ownerId"] + "."), f"Invalid owner: {technique_id}")
        require(technique["element"] in enum_values("CombatElement") and technique["target"] in enum_values("TechniqueTarget"), f"Invalid element/target: {technique_id}")
        require(type(technique["energyCost"]) is int and 0 <= technique["energyCost"] <= 100, f"Invalid cost: {technique_id}")
        require(full["initiativePriority"] == 0 and technique["selectionRule"], f"Invalid priority/selection: {technique_id}")
        for field in ("allowSelfTarget", "oncePerBattle", "requiresPreparation", "allowCritical"):
            require(type(full[field]) is bool, f"Invalid flag {field}: {technique_id}")
        require(not full["requiresPreparation"] or owners[technique["ownerId"]]["side"] == "Enemy", f"Party preparation unsupported: {technique_id}")
        require(technique["hits"] or technique["effects"], f"Empty technique: {technique_id}")
        for raw in technique["hits"]:
            require(raw.keys() <= contract["hitDefaults"].keys() | {"scalingStat", "element", "coefficient"}, f"Unknown hit field: {technique_id}")
            hit = contract["hitDefaults"] | raw
            require(hit["scalingStat"] in enum_values("CombatScalingStat") and hit["damageType"] in enum_values("DamageType"), f"Invalid hit scaling/channel: {technique_id}")
            require(hit["element"] == technique["element"] and math.isfinite(hit["coefficient"]) and hit["coefficient"] > 0, f"Invalid hit: {technique_id}")
            require(hit["baseAccuracy"] == 100 and hit["infallible"] is False, f"Unexpected accuracy: {technique_id}")
            require(not hit["conditionalStatusId"] or hit["conditionalStatusId"] in status_by_id, f"Unknown hit condition: {technique_id}")
        for raw in technique["effects"]:
            require(raw.keys() <= contract["effectDefaults"].keys() | {"kind", "modifierKind", "statusId"}, f"Unknown effect field: {technique_id}")
            effect = contract["effectDefaults"] | raw
            require(effect["kind"] in enum_values("TechniqueEffectKind") and effect["recipient"] in enum_values("TechniqueEffectRecipient"), f"Invalid effect: {technique_id}")
            require(type(effect["durationRounds"]) is int and effect["durationRounds"] >= 0, f"Invalid duration: {technique_id}")
            require(all(math.isfinite(effect[field]) for field in ("primaryValue", "secondaryValue")), f"Invalid effect value: {technique_id}")
            if effect["kind"] == "ApplyModifier":
                require(effect["modifierKind"] in enum_values("CombatModifierKind"), f"Invalid modifier: {technique_id}")
            if effect["kind"] == "ApplyStatus":
                require(effect["statusId"] in status_by_id and effect["primaryValue"] == 1, f"Invalid status/strength: {technique_id}")
                require(not status_by_id[effect["statusId"]].get("countApplicationRound", False), f"Changed status timing: {technique_id}")
            require(not effect["requiresSuccessfulHit"] or technique["hits"], f"Hit required without hit: {technique_id}")
            if effect["kind"] in ("Heal", "Revive", "ApplyBarrier"):
                require(effect["primaryValue"] > 0, f"Nonpositive recovery/protection: {technique_id}")

    once = {key for key, value in techniques.items() if (contract["techniqueDefaults"] | value)["oncePerBattle"]}
    require(once == {"soria.rescue_grip", "coren.last_bastion", "marbas.forced_mending", "vepar.shipwreck_surge"}, "Unexpected per-battle limits")
    require([effect["kind"] for effect in techniques["soria.safe_landing"]["effects"]] == ["RemoveOneCommonStatus", "Heal"], "Purification must precede healing")
    charge = contract["techniqueDefaults"] | techniques["vepar.shipwreck_surge"]
    require(charge["requiresPreparation"] and not charge["allowCritical"], "Invalid charge flags")
    rows = re.findall(r"^\|[^|]*`([a-z_]+\.[a-z_]+)`[^|]*\| ([^|]+) \| (\d+) \|", document, re.MULTILINE)
    require(len(rows) == 20 and {row[0] for row in rows} == techniques.keys(), "Incomplete Markdown coverage")
    for technique_id, name, cost in rows:
        require(techniques[technique_id]["nameIt"] == name.strip() and techniques[technique_id]["energyCost"] == int(cost), f"Markdown/JSON mismatch: {technique_id}")

    element_code = (root / "Assets/Scripts/Combat/CombatElements.cs").read_text(encoding="utf-8")
    matrix_source = re.search(r"Matchups = \{(.*?)\n        \};", element_code, re.DOTALL).group(1)
    matrix = [[float(value.strip().removesuffix("f")) for value in row.split(",")]
              for row in re.findall(r"\{([^{}]+)\}", matrix_source)]
    order = ["Fire", "Water", "Earth", "Air", "Philotes", "Neikos"]
    labels = ["Fuoco", "Acqua", "Terra", "Aria", "Philotes", "Neikos"]
    checked_affinities = 0
    for header, identities in (("| Elemento in arrivo |", ("soria", "coren")),
                               ("| Danno in arrivo |", ("meris", "marbas", "vepar"))):
        table = document.split(header, 1)[1].split("\n\n", 1)[0]
        data_rows = [line.strip().strip("|").split("|") for line in table.splitlines() if line.startswith("| ") and "---" not in line]
        require(len(data_rows) == 7, "Expected seven incoming affinity rows")
        for cells in data_rows:
            label, *numbers = [cell.strip() for cell in cells]
            require(len(numbers) == len(identities), "Invalid affinity column count")
            for owner_id, number in zip(identities, numbers):
                expected = 1 if label == "Fisico/non elementale" else matrix[labels.index(label)][order.index(owners[owner_id]["element"])]
                require(float(number.removeprefix("x").replace(",", ".")) == expected, f"Affinity mismatch: {owner_id}/{label}")
                checked_affinities += 1

    balance = load_record(root / "Assets/GameData/Combat/CombatBalance_Normal.asset")
    budgets = []
    require({policy["ownerId"] for policy in contract["aiPolicies"]} == {"marbas", "vepar"}, "Expected two leader policies")
    for policy in contract["aiPolicies"]:
        expected_status = "implemented_session_local_adapter" if contract["runtimeImport"] else "needs_narrow_adapter_point_6"
        require(policy["implementationStatus"] == expected_status and policy["readPlayerPendingCommands"] is False, "Invalid AI implementation state or access to player plan")
        require(policy["startingEnergy"] == balance["battleStartEnergy"] and policy["maximumEnergy"] == balance["maximumEnergy"] == 100, "Unexpected AI energy budget")
        require(policy["basicAttackEnergyGain"] == 10 and len(policy["cycle"]) == len(set(policy["cycle"])), "Invalid energy gain or duplicate cycle entries")
        energy, turn, basic_count = policy["startingEnergy"], 0, 0
        paid = []
        for technique_id in policy["cycle"]:
            require(techniques[technique_id]["ownerId"] == policy["ownerId"], "Foreign technique in AI cycle")
            cost = techniques[technique_id]["energyCost"]
            while energy < cost:
                energy = min(100, energy + policy["basicAttackEnergyGain"])
                turn, basic_count = turn + 1, basic_count + 1
                require(turn < 100, "Unreachable technique budget")
            energy, turn = energy - cost, turn + 1
            paid.append({"id": technique_id, "selection_turn": turn, "energy_after": energy})
            if (contract["techniqueDefaults"] | techniques[technique_id])["requiresPreparation"]:
                turn += 2
                energy, basic_count = min(100, energy + policy["basicAttackEnergyGain"]), basic_count + 1
        require(paid[0]["selection_turn"] == 4, "Signature move must be fundable by turn four without interruptions")
        budgets.append({"owner": policy["ownerId"], "paid_cycle": paid, "basic_attacks": basic_count, "resource_only": True})

    return {"owners": 5, "techniques": 20, "party_techniques": 12, "enemy_techniques": 8,
            "new_statuses": 0, "doc_json_consistent": True, "incoming_affinities_checked": checked_affinities, "policy_budget": budgets,
            "contract_sha256": hashlib.sha256((root / CONTRACT).read_bytes()).hexdigest(),
            "unity_runtime_test": False}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[2])
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    try:
        report = validate(args.root.resolve())
    except (ValueError, KeyError, TypeError, OSError) as error:
        parser.exit(1, f"Kit contract validation failed: {error}\n")
    if args.output:
        args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print("PASS: 5 identities, 20 technique contracts, existing status/enum references, document parity and resource-only AI budgets. No Unity execution.")


if __name__ == "__main__":
    main()
