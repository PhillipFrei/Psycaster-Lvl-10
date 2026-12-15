"""Static checks for AP14.6. Does not replace in-game tests."""
from pathlib import Path
import xml.etree.ElementTree as ET
import re
s=Path("1.7/Source/PCL10_AP3Rework.cs").read_text()
d=s.split("class Skyfaller_PCL10Dart",1)[1].split("class CompProperties_AP4ChemfuelPool",1)[0]
assert "Rand.RangeInclusive(5, 6)" in d
assert 'GetNamedSilentFail("ShipChunk")' in d
assert "chunk.size" in d and "GetThingList(map).Count == 0" in d
assert "base.Impact();" in d and d.index("base.Impact();") < d.index("LeaveShipChunks(landingMap")
assert d.index("base.Impact();") < d.index("LeaveBonusDebris(landingMap")
assert d.count("Rand.Value")==1
assert 'roll < .01f ? "ComponentSpacer"' in d
assert 'roll < .05f ? "ChunkMechanoidSlag" : null' in d
assert "bonus.stackCount = 1" in d and "GenPlace.TryPlaceThing(bonus" in d
assert "ThingSetMaker" not in d and "55f" in d and "3f, true" in d
m=Path("1.7/Source/PCL10_AP4AdvancedCombat.cs").read_text().split("class Skyfaller_AP4Meteor",1)[1].split("class HediffCompProperties_AP4Causality",1)[0]
assert 'GetNamedSilentFail("Meteorite")' in m
assert "maker.root.Generate()" in m and "innerContainer.TryAdd(rock)" in m
assert "if (innerContainer.Count > 0) return;" in m
assert "else PopulateNativeMeteorite();" in m
assert m.index("thing.TakeDamage") < m.index("else PopulateNativeMeteorite();") < m.index("base.Impact();")
assert m.count("base.Impact();")==1 and "SpawnSkyfaller" not in m
assert "cataclysm ? 13f : 7f" in m and "cataclysm ? 190f : 110f" in m
for file, names in [
    ("PCL10_AP4WorldObjects.xml",["PCL10_AP4MeteorSkyfaller","PCL10_CataclysmSkyfaller"]),
    ("PCL10_AP3ReworkThings.xml",["PCL10_DartSkyfaller"])]:
    defs=ET.parse(Path("1.7/Defs/ThingDefs",file)).getroot()
    for name in names:
        node=next(x for x in defs if x.findtext("defName")==name)
        assert node.get("ParentName")=="SkyfallerBase"
        assert node.find("./skyfaller/explosionDamage") is None
        assert node.find("./skyfaller/explosionRadius") is None
print("AP14.6: native meteor payload and whitelist debris contracts OK; runtime tests pending")

# AP14.19: use a native cosmetic orbital beam, with the original impact and delay.
world = ET.parse("1.7/Defs/ThingDefs/PCL10_AP4WorldObjects.xml").getroot()
beam = next(d for d in world.findall("ThingDef") if d.findtext("defName") == "PCL10_CataclysmBeamVisual")
assert beam.attrib["ParentName"] == "OrbitalStrikeBase"
assert beam.findtext("thingClass") == "OrbitalStrike"
assert [n.attrib.get("Class") for n in beam.findall("comps/li")] == ["CompProperties_OrbitalBeam"]
assert "beam.StartStrike();" in m and "beam.duration = 180;" in m
assert "float radius = cataclysm ? 13f : 7f;" in m
assert "float dmg = cataclysm ? 190f : 110f;" in m
assert m.count("thing.TakeDamage(") == 1
assert "SpawnCataclysmBeam(Map, Position);" in m
assert "base.DrawDropSpotShadow()" in m
# AP14.21.8: double only the Cataclysm impact; retain the native meteor and cosmetic beam.
abilities = ET.parse("1.7/Defs/AbilityDefs/PCL10_AP4Abilities.xml").getroot()
cat = next(n for n in abilities if n.findtext("defName") == "PCL10_ArchotechCataclysm")
for key, value in (("level","10"), ("./comps/li/damage","190"),
                   ("./verbProperties/range","40"), ("./verbProperties/warmupTime","0.75"),
                   ("./statBases/Ability_PsyfocusCost","0.96"), ("./statBases/Ability_EntropyGain","120"),
                   ("cooldownTicksRange","420000")):
    assert cat.findtext(key) == value, key
assert "hit.Add(thing)" in m
assert m.count("thing.TakeDamage(") == 1
assert "DamageDefOf.Bomb, dmg" in m
print("AP14.21.8: Cataclysm 190 Bomb / radius 13, Meteor 110 / radius 7, single impact and cosmetic beam verified")
