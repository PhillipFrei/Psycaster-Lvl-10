#!/usr/bin/env python3
"""Stagewise balance contract for the active 85-Psycast catalog.

RimWorld runtime/UX must still be tested in game. Levels outside
FINALIZED_LEVELS are reported, not failed, until individually balanced.
"""
from collections import Counter
from pathlib import Path
import xml.etree.ElementTree as ET

ROOT = Path("1.7/Defs/AbilityDefs")
LEVEL_BANDS = {
    1: (5, 10, 10, 20),
    2: (7, 14, 10, 20),
    3: (10, 18, 15, 25),
    4: (12, 24, 20, 30),
    5: (15, 30, 25, 40),
    6: (20, 45, 35, 50),
    7: (25, 50, 40, 65),
    8: (30, 60, 50, 75),
    9: (40, 70, 65, 90),
    10: (60, 80, 80, 100),
}
FINALIZED_LEVELS = {1, 2, 3, 4, 5, 6, 7}
MIN_COOLDOWN_TICKS = 2500  # 1 in-game hour
LEVEL_ONE_EXPECTED = {
    "PCL10_ColdOrb": (7, 10, 6000),
    "PCL10_WarmOrb": (7, 10, 6000),
    "PCL10_Haemostasis": (7, 10, 5000),
    "PCL10_HealingBoostI": (7, 12, 5000),
    "PCL10_Brickgate": (6, 10, 5000),
    "PCL10_FateWeaving": (8, 16, 7500),
    "PCL10_Ignite": (5, 10, 2500),
    "PCL10_Despair": (7, 12, 5000),
    "PCL10_SpeedI": (5, 10, 5000),
}
LEVEL_TWO_EXPECTED = {
    "PCL10_PsychicCalm": (8, 12, 5000),
    "PCL10_InduceRain": (12, 18, 60000),
    "PCL10_Extinguish": (7, 10, 2500),
    "PCL10_FlameShot": (9, 15, 2500),
    "PCL10_Chemfuelskip": (9, 15, 5000),
    "PCL10_Distortion": (12, 18, 10000),
    "PCL10_Trapraise": (12, 20, 15000),
    "PCL10_Stun": (7, 10, 2500),
    "PCL10_Guidance": (8, 12, 60000),
}
LEVEL_THREE_EXPECTED = {
    "PCL10_SpeedII": (12, 18, 10000),
    "PCL10_EntropicMend": (12, 18, 10000),
    "PCL10_FireShield": (14, 22, 60000),
    "PCL10_KineticShieldI": (16, 24, 30000),
    "PCL10_Frostbite": (12, 19, 5000),
    "PCL10_ThermalShock": (13, 20, 5000),
    "PCL10_MassBurden": (15, 23, 15000),
    "PCL10_StunPulse": (16, 25, 10000),
    "PCL10_ComfortShield": (11, 16, 30000),
    "PCL10_WorkFocusI": (11, 17, 60000),
}
LEVEL_FOUR_EXPECTED = {
    "PCL10_FrostOrb": (14, 50, 6000),
    "PCL10_EmberOrb": (14, 50, 6000),
    "PCL10_HealingBoostII": (16, 23, 60000),
    "PCL10_Awaken": (14, 20, 60000),
    "PCL10_VanometricCharge": (13, 20, 15000),
    "PCL10_Dart": (18, 28, 15000),
    "PCL10_ArmorBreak": (16, 24, 15000),
    "PCL10_Skipscreen": (21, 30, 60000),
    "PCL10_MassStun": (20, 30, 30000),
    "PCL10_Strip": (15, 24, 15000),
}
LEVEL_FIVE_EXPECTED = {
    "PCL10_Wohnkomfort": (16, 25, 30000),
    "PCL10_PotentialUnleashed": (20, 35, 60000),
    "PCL10_Execute": (30, 40, 900000),
    "PCL10_PsychicFeedback": (19, 34, 10000),
    "PCL10_Jitterskip": (18, 30, 30000),
    "PCL10_Illusion": (20, 32, 30000),
    "PCL10_Phase": (16, 25, 5000),
    "PCL10_Skipblade": (20, 30, 60000),
    "PCL10_WorkFocusII": (16, 30, 60000),
}
LEVEL_SIX_EXPECTED = {
    "PCL10_SpeedIII": (32, 45, 180000),
    "PCL10_DeepRegeneration": (32, 45, 180000),
    "PCL10_PsychicHealing": (40, 50, 180000),
    "PCL10_BeastBond": (22, 35, 60000),
    "PCL10_Firestorm": (38, 50, 60000),
    "PCL10_MassReflect": (25, 40, 15000),
    "PCL10_Extend": (20, 35, 15000),
    "PCL10_Skiprifle": (24, 38, 60000),
    "PCL10_FertilitySkip": (22, 35, 30000),
}
LEVEL_SEVEN_EXPECTED = {
    "PCL10_HealingBloomAscended": (40, 62, 180000),
    "PCL10_Learn": (29, 42, 60000),
    "PCL10_DespairPulse": (27, 42, 15000),
    "PCL10_Meteor": (40, 60, 60000),
    "PCL10_Portal": (34, 50, 120000),
    "PCL10_Graftskip": (28, 42, 30000),
    "PCL10_SkillDrain": (25, 40, 60000),
    "PCL10_Entomb": (29, 45, 30000),
    "PCL10_Unmake": (30, 45, 420000),
}
abilities = {}
counts = Counter()
for file in sorted(ROOT.glob("*.xml")):
    for definition in ET.parse(file).getroot().findall("AbilityDef"):
        name = definition.findtext("defName")
        if not name or not name.startswith("PCL10_"):
            continue
        assert name not in abilities, ("Duplicate", name, file)
        level = int(definition.findtext("level"))
        assert level in LEVEL_BANDS, (name, level)
        focus = float(definition.findtext("./statBases/Ability_PsyfocusCost")) * 100
        heat = float(definition.findtext("./statBases/Ability_EntropyGain"))
        cooldown_raw = definition.findtext("cooldownTicksRange")
        cooldown = int(cooldown_raw) if cooldown_raw else None
        abilities[name] = (level, focus, heat, cooldown)
        counts[level] += 1

assert len(abilities) == 85, ("Expected 85 active psycasts", len(abilities))
assert counts == Counter({1: 9, 2: 9, 3: 10, 4:10, 5: 9, 6:9,
                          7: 9, 8: 8, 9:7, 10:5}), counts
assert {n for n, (level, _, _, _) in abilities.items() if level == 1} == set(LEVEL_ONE_EXPECTED)
assert {n for n, (level, _, _, _) in abilities.items() if level == 2} == set(LEVEL_TWO_EXPECTED)
assert {n for n, (level, _, _, _) in abilities.items() if level == 3} == set(LEVEL_THREE_EXPECTED)
assert {n for n, (level, _, _, _) in abilities.items() if level == 4} == set(LEVEL_FOUR_EXPECTED)
assert {n for n, (level, _, _, _) in abilities.items() if level == 5} == set(LEVEL_FIVE_EXPECTED)
assert {n for n, (level, _, _, _) in abilities.items() if level == 6} == set(LEVEL_SIX_EXPECTED)
assert {n for n, (level, _, _, _) in abilities.items() if level == 7} == set(LEVEL_SEVEN_EXPECTED)

warnings = []
for name, (level, focus, heat, cooldown) in abilities.items():
    min_focus, max_focus, min_heat, max_heat = LEVEL_BANDS[level]
    issues = []
    if not min_focus - 1e-7 <= focus <= max_focus + 1e-7:
        issues.append(f"focus {focus:g}% outside {min_focus}–{max_focus}%")
    if not min_heat <= heat <= max_heat:
        issues.append(f"heat {heat:g} outside {min_heat}–{max_heat}")
    if cooldown is None or cooldown < MIN_COOLDOWN_TICKS:
        issues.append(f"cooldown {cooldown} < {MIN_COOLDOWN_TICKS}")
    if name in {"PCL10_FrostOrb", "PCL10_EmberOrb"}:
        issues = [i for i in issues if not i.startswith("heat ")]  # approved L4 exception: 50 heat
    if level in FINALIZED_LEVELS:
        assert not issues, f"Finalized L{level} psycast {name}: {'; '.join(issues)}"
    elif issues:
        warnings.append((level, name, issues))
for checked_level, expected in ((1, LEVEL_ONE_EXPECTED), (2, LEVEL_TWO_EXPECTED), (3, LEVEL_THREE_EXPECTED), (4, LEVEL_FOUR_EXPECTED), (5, LEVEL_FIVE_EXPECTED), (6, LEVEL_SIX_EXPECTED), (7, LEVEL_SEVEN_EXPECTED)):
    for name, (pf, heat, cooldown) in expected.items():
        level, actual_pf, actual_heat, actual_cd = abilities[name]
        assert level == checked_level
        assert abs(actual_pf - pf) < 1e-7 and actual_heat == heat and actual_cd == cooldown, (
            name, (actual_pf, actual_heat, actual_cd), (pf, heat, cooldown)
        )

print(f"Balanced levels {sorted(FINALIZED_LEVELS)}: "
      f"{sum(counts[l] for l in FINALIZED_LEVELS)} psycasts validated.")
print(f"{len(warnings)} abilities in not-yet-finalized levels still need price/heat/cooldown review.")
for level, name, issues in sorted(warnings):
    print(f"  L{level} {name}: {', '.join(issues)}")
