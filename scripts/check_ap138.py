#!/usr/bin/env python3
"""AP13.8 explicit effect contracts; static source checks, not game tests."""
from pathlib import Path
import xml.etree.ElementTree as ET
def ability(file, name):
    return next(d for d in ET.parse("1.7/Defs/AbilityDefs/" + file).getroot() if d.findtext("defName") == name)
mend = ability("PCL10_AP2Abilities.xml", "PCL10_EntropicMend")
mass = ability("PCL10_AP3Abilities.xml", "PCL10_MassReflect")
fert = ability("PCL10_AP4Abilities.xml", "PCL10_FertilitySkip")
assert mend.findtext("./comps/li/amount") == "0.25"
assert mass.findtext("./comps/li/radius") == "9"
assert fert.findtext("./verbProperties/targetParams/canTargetLocations") == "true"
assert fert.findtext("./verbProperties/targetParams/canTargetPawns") == "false"
for d, level, focus, heat, cooldown in [(mend,"3","0.12","18","10000"),(mass,"6","0.25","40","15000"),(fert,"6","0.22","35","30000")]:
    assert d.findtext("level") == level
    assert d.findtext("./statBases/Ability_PsyfocusCost") == focus
    assert d.findtext("./statBases/Ability_EntropyGain") == heat
    assert d.findtext("cooldownTicksRange") == cooldown
fields = Path("1.7/Source/PCL10_AP138Fields.cs").read_text()
assert "ReflectionTicks = 15000" in fields and "GrowthTicks = 30000" in fields
assert "GrowthMultiplier = 10f" in fields
assert "Math.Abs(cell.x - f.center.x) <= 2" in fields and "Math.Abs(cell.z - f.center.z) <= 2" in fields
assert "now < f.expiresAt" in fields and "now >= f.expiresAt" in fields
assert "Scribe_Collections.Look(ref reflections" in fields and "Scribe_Collections.Look(ref growth" in fields
assert "nameof(Plant.GrowthRate), MethodType.Getter" in fields
assert "__result <= 0f" in fields
assert "ReflectProjectiles(map, f.owner, f.center, f.radius)" in fields
assert "MaxHitPoints * Props.amount" in Path("1.7/Source/PCL10_AP2Support.cs").read_text()
assert "AddGrowth(target.Cell)" in Path("1.7/Source/PCL10_AP4WeaponsMeta.cs").read_text()
print("AP13.8: three agreed effect contracts checked; runtime and Execute target decision pending")
