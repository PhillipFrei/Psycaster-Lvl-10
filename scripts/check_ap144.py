"""Static AP14.4 contracts; in-game acceptance remains separate."""
from pathlib import Path
import xml.etree.ElementTree as ET

def defs(kind):
    return {n.findtext("defName"):n for p in Path("1.7/Defs", kind).glob("*.xml")
            for n in ET.parse(p).getroot() if n.findtext("defName")}
a=defs("AbilityDefs")
h=defs("HediffDefs")
t=defs("ThingDefs")
for name,flag,temp in [("ColdOrbThing","coolingOnly","16"),("WarmOrbThing","heatingOnly","24")]:
    c=t["PCL10_"+name].find("./comps/li[@Class='PsycasterLevel10.CompProperties_ThermalOrb']")
    assert c.findtext(flag)=="true" and c.findtext("targetTemperature")==temp
    assert c.findtext("durationTicks")=="180000"
assert h["PCL10_HaemostasisHD"].findtext("./stages/li/totalBleedFactor")=="0"
for name in ("HaemostasisHD","FateShieldHD"):
    assert h["PCL10_"+name].findtext("./comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks")=="30000"
i=a["PCL10_Ignite"]
assert i.findtext("./verbProperties/targetParams/canTargetLocations")=="true"
assert i.findtext("./verbProperties/targetParams/canTargetPawns")=="true"
assert i.findtext("./comps/li[@Class='PsycasterLevel10.CompProperties_AP3Combat']/fireSize")=="1.5"
s=Path("1.7/Source/PCL10_AP2Support.cs").read_text()
assert "(Props.coolingOnly && delta > 0f)" in s and "(Props.heatingOnly && delta < 0f)" in s
assert 'StopExistingBleeding(targetPawn)' in s and 'wound.Tended(1f, 1f, 0)' in s
assert s.count("return ValidSupportTarget(target);")==2
assert "BlocksForChunk(target.Thing) != null" in s and "ThingDef blocks = BlocksForChunk(chunk);" in s
assert "Math.Min(remaining, blocks.stackLimit)" in s
assert "BlockYield(caster.GetStatValue(StatDefOf.PsychicSensitivity))" in s
assert "sensitivity >= 5f) return 100" in s and "Mathf.RoundToInt(20f * sensitivity)" in s
assert "chunk.SplitOff(1)" in s and "if (!consumed)" in s
import xml.etree.ElementTree as ET
meteor=ET.parse("1.7/Defs/AbilityDefs/PCL10_AP4Abilities.xml").find("./AbilityDef[defName='PCL10_Meteor']")
assert meteor.findtext("hostile")=="true" and meteor.findtext("verbProperties/targetParams/canTargetLocations")=="true"
assert meteor.findtext("verbProperties/range")=="35"
d=Path("1.7/Source/PCL10_AP3Defense.cs").read_text()
assert 'private int fateChargesLeft = 3;' in d
assert 'Scribe_Values.Look(ref fateChargesLeft, "PCL10_fateChargesLeft", 3)' in d
assert 'fateChargesLeft--;' in d and 'if (fateChargesLeft == 0) BreakShield();' in d
c=Path("1.7/Source/PCL10_AP3Combat.cs").read_text()
assert "bool valid = native && ValidCombatTarget(target);" in c and "return ValidCombatTarget(target);" in c
assert "pawn.needs?.mood != null" in c and "direct.needs?.mood != null" in c
assert "direct.TryAttachFire(" in c and "else FireUtility.TryStartFireIn(" in c
for lang in ("English","German"):
    assert ET.parse(f"Languages/{lang}/Keyed/PCL10_AP14.xml").getroot().findtext("PCL10_FateChargesLeft")
print("AP14.4: level-one static contracts OK; runtime tests pending")
