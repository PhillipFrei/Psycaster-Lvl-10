#!/usr/bin/env python3
"""Check active 85-Psycast icon planning metadata WITHOUT drawing/altering images.

Run from repository root: python3 scripts/check_gizmo_metadata.py
"""
import ast
import csv
from collections import Counter
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
CSV = ROOT / "docs" / "Gizmo-Anordnung-82.csv"
EXPECTED_COUNTS = {1:9, 2:9, 3:10, 4:10, 5:9, 6:9, 7:9, 8:8, 9:7, 10:5}
PALETTE = {
    1:(81,197,221), 2:(70,155,238), 3:(93,105,215),
    4:(142,128,232), 5:(179,134,241), 6:(166,99,217),
    7:(206,88,193), 8:(232,124,150), 9:(236,82,96),
    10:(249,225,164),
}
REMOVED = {"PCL10_FateWeavingGroup", "PCL10_Echo", "PCL10_EmbedPsycast",
           "PCL10_OrganSkip", "PCL10_HealingBloom"}
MOVE_FROM = {
    "PCL10_BeastBond": (2,6),
    "PCL10_Timeshunt": (4,9),
    "PCL10_PerfectSkip": (6,10),
    "PCL10_Extend": (5,6),
    "PCL10_Unmake": (10,7),
    "PCL10_ExecutionRange": (9,10),
}
REWORK = {"Brickgate", "EntropicMend", "ComfortShield", "Dart",
          "FertilitySkip", "Graftskip", "SkillDrain", "Entomb",
          "ReverseGravity", "Multicast", "FullSupply",
          "Annihilate", "ArchofireBeam"}

with CSV.open("r", encoding="utf-8-sig", newline="") as stream:
    items = list(csv.DictReader(stream))
assert len(items) == 85, len(items)
assert len({r["defName"] for r in items}) == 85
assert set(REWORK).issubset({r["defName"].removeprefix("PCL10_") for r in items})
assert not {r["defName"] for r in items} & REMOVED
by_level = Counter(int(r["level"]) for r in items)
assert by_level == EXPECTED_COUNTS, by_level
positions = Counter((int(r["level"]), int(r["position"])) for r in items)
assert len(positions) == 85 and max(positions.values()) == 1
NEW = {"PCL10_FrostOrb", "PCL10_EmberOrb", "PCL10_Phasing"}
sources = Counter((int(r["alte_Stufe"]), int(r["alter_Bildplatz"])) for r in items if r["defName"] not in NEW)
assert len(sources) == 82 and max(sources.values()) == 1

ability_defs = {}
for path in (ROOT / "1.7" / "Defs" / "AbilityDefs").glob("*.xml"):
    for element in ET.parse(path).getroot().findall("AbilityDef"):
        name = element.findtext("defName")
        if not name or not name.startswith("PCL10_"):
            continue
        assert name not in ability_defs, ("Duplicate AbilityDef", name)
        ability_defs[name] = (int(element.findtext("level", "0")),
                              element.findtext("iconPath"))
assert len(ability_defs) == 85
assert set(ability_defs) == {r["defName"] for r in items}

de_names = {}
for path in (ROOT / "Languages" / "German" / "DefInjected" / "AbilityDef").glob("*.xml"):
    for node in ET.parse(path).getroot():
        if not node.tag.endswith(".label"):
            continue
        name = node.tag.removesuffix(".label")
        assert name not in de_names, ("Duplicate German label", name)
        de_names[name] = node.text.strip() if node.text else ""
assert set(ability_defs).issubset(de_names)

tree = ast.parse((ROOT / "scripts" / "generate_gizmos.py").read_text(encoding="utf-8"))
color_assign = [
    node for node in tree.body if isinstance(node, ast.Assign)
    and any(isinstance(t, ast.Name) and t.id == "LEVEL_COLORS" for t in node.targets)
]
assert len(color_assign) == 1
actual_colors = ast.literal_eval(color_assign[0].value)
assert actual_colors == PALETTE, (actual_colors, PALETTE)

for r in items:
    name = r["defName"]
    level = int(r["level"])
    source_level = int(r["alte_Stufe"])
    level_def, icon_path = ability_defs[name]
    assert level == level_def, (name, level, level_def)
    assert icon_path == "PCL10/Abilities/" + name, (name, icon_path)
    assert r["deutscher_Name"] == de_names[name], (name, r["deutscher_Name"], de_names[name])
    assert r["neue_Rahmenfarbe_Hex"].upper() == "#" + "".join(f"{c:02X}" for c in PALETTE[level])
    assert (r["Freigabestatus"] == "MOTIV_NEUZEICHNEN") == (
        name.removeprefix("PCL10_") in REWORK)
    if name in NEW:
        assert source_level == 0 and int(r["alter_Bildplatz"]) == 0
        assert r["Freigabestatus"] == "NEUES_MOTIV_OFFEN"
        continue
    assert 1 <= int(r["alter_Bildplatz"]) <= 12
    if name not in MOVE_FROM:
        assert source_level == level, (name, source_level, level)
    else:
        assert (source_level, level) == MOVE_FROM[name]

print("PASS: 85 IDs, ten level colours, 6 historical moves, 5 exclusions, "
      "13 pending motif redraws, German labels, source archive slots, "
      "AbilityDef/iconPath links. No images read or generated.")
