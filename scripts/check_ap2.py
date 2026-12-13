#!/usr/bin/env python3
"""Static sanity checks for AP2 RimWorld XML and planned effect links.
Does not replace RimWorld's runtime XML loader or an in-game test.
"""
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path("1.7/Defs")
abilities = {}
hediffs = {}
things = {}
thoughts = {}
for path in sorted(ROOT.rglob("*.xml")):
    root = ET.parse(path).getroot()
    for element in root:
        kind = element.tag
        name = element.findtext("defName")
        if not name or not name.startswith("PCL10_"):
            continue
        table = {"AbilityDef": abilities, "HediffDef": hediffs,
                 "ThingDef": things, "ThoughtDef": thoughts}.get(kind)
        if table is None:
            continue
        assert name not in table, f"Duplicate {kind} {name} in {path}"
        table[name] = element

assert len(abilities) >= 28, f"At least 28 AP1+AP2 abilities expected, found {len(abilities)}"
assert {"PCL10_SpeedIII", "PCL10_Learn", "PCL10_PsychicHealing", "PCL10_ColdOrb", "PCL10_WarmOrb"} <= abilities.keys()
assert len(hediffs) >= 13
assert {"PCL10_ColdOrbThing", "PCL10_WarmOrbThing"} <= things.keys()

required_modes = {
    "buff", "bloom", "orb", "calm", "supply", "awaken", "worstHeal",
    "purgeBad", "repair", "power", "stone", "rain", "extinguish"
}
modes_seen = set()
for def_name, ability in abilities.items():
    level = int(ability.findtext("level", "0"))
    assert 1 <= level <= 10, (def_name, level)
    assert ability.findtext("label"), def_name
    assert ability.findtext("description"), def_name
    for comp in ability.findall("./comps/li"):
        cls = comp.attrib.get("Class")
        if cls != "PsycasterLevel10.CompProperties_AP2Support":
            continue
        mode = comp.findtext("mode")
        assert mode in required_modes, (def_name, mode)
        modes_seen.add(mode)
        if mode in {"buff", "bloom"}:
            hdef = comp.findtext("effectHediff")
            assert hdef in hediffs, (def_name, hdef)
        if mode == "orb":
            thing = comp.findtext("spawnDef")
            assert thing in things, (def_name, thing)
        if mode in {"calm", "supply"}:
            thought = comp.findtext("thoughtDef")
            assert thought in thoughts, (def_name, thought)
assert modes_seen == required_modes, (modes_seen, required_modes)

# Verify the user's specifically agreed speed III figures and duration.
speed = hediffs["PCL10_SpeedIIIHD"]
factor = speed.find("./stages/li/statFactors")
expected = {
    "MoveSpeed": "2.5",
    "MeleeCooldownFactor": "0.5714286",
    "RangedCooldownFactor": "0.5714286",
    "AimingDelayFactor": "0.5714286",
}
for stat, value in expected.items():
    assert factor.findtext(stat) == value, (stat, factor.findtext(stat))
assert speed.findtext("./comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks") == "60000"
assert hediffs["PCL10_HaemostasisHD"].findtext("./stages/li/totalBleedFactor") == "0"

for id, temp in [("PCL10_ColdOrbThing", "16"), ("PCL10_WarmOrbThing", "24"), ("PCL10_FrostOrbThing", "-20"), ("PCL10_EmberOrbThing", "100")]:
    t = things[id]
    comp = t.find("./comps/li[@Class='PsycasterLevel10.CompProperties_ThermalOrb']")
    assert comp.findtext("targetTemperature") == temp
    assert comp.findtext("durationTicks") == "180000"

for id, expected in [("PCL10_Learn", "10000"), ("PCL10_EntropicFocus", None)]:
    assert id in abilities
assert abilities["PCL10_Learn"].findtext(
    "./comps/li[@Class='PsycasterLevel10.CompProperties_AP2Learn']/baseExperience"
) == "10000"

# AP13.5: no focus grant when native heat is rejected; no overflow override.
focus_source = Path("1.7/Source/PCL10_AP2LearningFocus.cs").read_text()
assert "Props.heatPerTick > 0f && !pawn.psychicEntropy.TryAddEntropy(Props.heatPerTick)" in focus_source
assert focus_source.index("!pawn.psychicEntropy.TryAddEntropy") < focus_source.index("OffsetPsyfocusDirectly(toAdd)")
for filename in [
    "Languages/German/DefInjected/AbilityDef/PCL10_AP2Abilities.xml",
    "Languages/German/DefInjected/AbilityDef/PCL10_AP2LearningFocus.xml",
    "Languages/German/DefInjected/AbilityDef/PCL10_AP2BeastBond.xml",
]:
    tree = ET.parse(filename).getroot()
    assert tree.tag == "LanguageData"

print(f"AP2 sanity checks OK: {len(abilities)} ability defs; {len(hediffs)} hediff defs; "
      f"{len(things)} custom things; {len(thoughts)} thoughts; {len(modes_seen)} effect modes")

# AP13.6: thermal orbs require enclosed cells at selection and application.
orb_source = Path("1.7/Source/PCL10_AP2Support.cs").read_text()
assert "room != null && !room.UsesOutdoorTemperature" in orb_source
assert orb_source.count('return ValidSupportTarget(target);') == 2
assert 'if (Props.mode == "orb") return IsValidOrbCell' in orb_source
assert 'if (Props.mode == "stone") return BlocksForChunk' in orb_source
assert "def == null || !IsValidOrbCell(map, cell)" in orb_source

# AP13.7: Harmony result type verified against the supplied 1.7.5028 Assembly-CSharp metadata.
terrain_patch = Path("1.7/Source/PCL10_AP2Support.cs").read_text().split("class Patch_AP2SpeedTerrain", 1)[1]
assert "new[] { typeof(Pawn), typeof(IntVec3) }" in terrain_patch
assert "ref float __result" in terrain_patch and "ref int __result" not in terrain_patch
assert "if (__result > 1f)" in terrain_patch

assert "method.ReturnType == typeof(float)" in terrain_patch
assert "[HarmonyPrepare]" in terrain_patch
