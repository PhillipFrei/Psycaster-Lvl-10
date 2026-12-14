#!/usr/bin/env python3
"""AP5 static checks. Cannot substitute for RimWorld 1.7 loading / combat tests."""
from pathlib import Path
import xml.etree.ElementTree as ET
import re

root = Path("1.7/Defs")
things, hediffs, mental, abilities = {}, {}, {}, {}
for path in root.rglob("*.xml"):
    for element in ET.parse(path).getroot():
        name = element.findtext("defName")
        if not name or not name.startswith("PCL10_"):
            continue
        table = {
            "ThingDef": things, "HediffDef": hediffs,
            "MentalStateDef": mental, "AbilityDef": abilities
        }.get(element.tag)
        if table is not None:
            assert name not in table, f"Duplicate {element.tag}: {name}"
            table[name] = element

assert len(abilities) == 85, f"Expected 85 active psycasts, got {len(abilities)}"
boss = things["PCL10_ArchotechSplinter"]
assert boss.findtext("thingClass") == "Building"
assert boss.findtext("tickerType") == "Normal"
assert boss.findtext("statBases/MaxHitPoints") == "10000"
assert boss.findtext("building/claimable") == "false"
assert boss.findtext("building/deconstructible") == "false"
assert boss.findtext("destroyable") == "true"
boss_props = boss.find("./comps/li[@Class='PsycasterLevel10.CompProperties_AP5SplinterBoss']")
assert boss_props is not None
for field, value in {
    "shieldCapacity": "1000",
    "lifespanTicks": "12000",
    "attackEveryTicks": "360",
    "interceptRadius": "6",
    "shieldRegenerationDelay": "1800"
}.items():
    assert boss_props.findtext(field) == value, (field, boss_props.findtext(field))

for name in ("PCL10_ArchotechResonanceHD", "PCL10_ArchotechBrandHD",
             "PCL10_SplinterAvatarHD"):
    assert name in hediffs
reward = hediffs["PCL10_ArchotechResonanceHD"]
assert reward.findtext("./stages/li/statOffsets/PsychicEntropyMax") == "15"
assert reward.findtext("./stages/li/statFactors/PsychicEntropyRecoveryRate") == "1.25"
passive = reward.find(
    "./comps/li[@Class='PsycasterLevel10.HediffCompProperties_AP5PassivePsyfocus']")
assert passive is not None, "Missing passive psyfocus reward"
assert passive.findtext("intervalTicks") == "1250"
assert passive.findtext("psyfocusAmount") == "0.10"
regen_code = Path("1.7/Source/PCL10_AP5PassivePsyfocus.cs").read_text()
assert "OffsetPsyfocusDirectly" in regen_code
assert "Math.Min" in regen_code
assert "CompExposeData" in regen_code

neuroformer = ET.parse("1.7/Defs/ThingDefs/PCL10_TranscendedNeuroformer.xml").getroot().find("ThingDef")
assert neuroformer.findtext("./graphicData/texPath") == "PCL10/World/TranscendedNeuroformer"
assert neuroformer.findtext("./graphicData/color") in (None, "(1,1,1)")
glow = neuroformer.find("./comps/li[@Class='CompProperties_Glower']")
assert glow is not None and glow.findtext("glowRadius") == "2.3"

settings_code = Path("1.7/Source/PsycasterLevel10Mod.cs").read_text()
assert "Widgets.FillableBar" in settings_code
assert "ResetActivityFromSettings" in settings_code
assert "Widgets.BeginScrollView" in settings_code

brand = hediffs["PCL10_ArchotechBrandHD"]
assert brand.findtext("./stages/li/statOffsets/PsychicSensitivity") == "-1"
assert mental["PCL10_SplinterControlled"].findtext("stateClass") == (
    "PsycasterLevel10.MentalState_AP5SplinterControlled"
)

activity_code = Path("1.7/Source/PCL10_AP5Activity.cs").read_text()
boss_code = Path("1.7/Source/PCL10_AP5Splinter.cs").read_text()
control_code = Path("1.7/Source/PCL10_AP5Control.cs").read_text()
for expression in (
    "Threshold = 3000f", "WarningTicks = 6000",
    "MinimumRepeatTicks = 120000",
    "ability.level < 7", "ability.level > 10",
    "MapComponentTick", "Scribe_Values.Look", "DebugCall",
    'ModLister.HasActiveModWithName("Combat Extended")',
):
    assert expression in activity_code, expression
for expression in (
    "PostPreApplyDamage", "PostDestroy", "Resolve(true)",
    "Resolve(false)", "dominated", "PCL10_ArchotechBrandHD",
    "PCL10_ArchotechResonanceHD", "InterceptHostileProjectiles",
):
    assert expression in boss_code, expression
assert "spell.Activate" in control_code
assert "public void ResetActivityFromSettings()" in activity_code
assert "TicksUntilArrival" in activity_code


keys = set()
for language in ("English", "German"):
    xml = ET.parse(f"Languages/{language}/Keyed/PCL10_AP5.xml").getroot()
    found = {c.tag for c in xml}
    assert {
        "PCL10_SplinterWarning", "PCL10_SplinterArrived",
        "PCL10_SplinterVictory", "PCL10_SplinterEscape",
        "PCL10_SplinterCEInactive", "PCL10_ArchotechStatus",
        "PCL10_SettingsEnable", "PCL10_SettingsIntensity",
    } <= found
    keys |= found

print("AP5 checks passed: 85 active psycasts, boss core / shield / encounter "
      "cadence / control / reward / 2 languages linked.")

# AP14.19: a single native HUD row, not a per-pawn status command.
assert "nameof(GlobalControlsUtility.DoDate)" in activity_code
assert "ref float curBaseY" in activity_code and "curBaseY -= rowHeight" in activity_code
assert 'defaultLabel = "PCL10_ArchotechStatus"' not in activity_code
assert "action = activity.DebugCall" in activity_code and "action = activity.DebugReset" in activity_code
for item in ("nameof(Building.ClaimableBy)", "nameof(Building.DeconstructibleBy)",
             "nameof(Building.SetFaction)", "nameof(Thing.SetFactionDirect)",
             "nameof(Building.Destroy)", "DestroyMode.Deconstruct", "DestroyMode.Refund",
             "PCL10_AP1419_hpMigrated", "EnsureHostileOwnership"):
    assert item in boss_code, item
print("AP14.19: HUD, 10000 HP, boss claim/deconstruction guards; runtime pending")
