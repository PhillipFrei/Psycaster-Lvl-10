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
execute = ability("PCL10_AP3Abilities.xml", "PCL10_Execute")
assert execute.findtext("level") == "5"
assert execute.findtext("./statBases/Ability_PsyfocusCost") == "0.3"
assert execute.findtext("./statBases/Ability_EntropyGain") == "40"
assert execute.findtext("cooldownTicksRange") == "900000"
assert execute.findtext("./verbProperties/range") == "1.5"
assert execute.findtext("./verbProperties/targetParams/canTargetMechs") == "false"
assert execute.findtext("./comps/li/damage") is None
combat = Path("1.7/Source/PCL10_AP3Combat.cs").read_text()
assert "victim.HostileTo(caster)" not in combat and "!victim.RaceProps.IsMechanoid" in combat
assert "caster.Position.DistanceTo(victim.Position) <= 1.5f" in combat
valid = combat.split('public override bool Valid(',1)[1].split('public override bool CanApplyOn',1)[0]
assert 'base.Valid(target, throwMessages)' in valid and 'bool valid = native && ValidCombatTarget(target);' in valid and 'return valid;' in valid
assert 'return ValidCombatTarget(target);' in combat.split('public override bool CanApplyOn',1)[1].split('private void TraceExecution',1)[0]
assert 'if (Props.mode == "executeMelee") return CanExecute(parent.pawn, target.Thing as Pawn);' in combat
assert 'case "executeMelee":\n                if (CanExecute(caster, direct))\n                {\n                    direct.Kill(null);\n                    AP1428.Record(' in combat
print("AP13.8: four agreed effect contracts checked; runtime tests pending")

# AP13.9 / AP14.21.5: separate melee and ranged native executions.
assert execute.findtext("./comps/li/mode") == "executeMelee"
ranged = ability("PCL10_AP3Abilities.xml", "PCL10_ExecutionRange")
assert ranged.findtext("./comps/li/mode") == "execute"
assert ranged.findtext("./comps/li/damage") is None
assert ranged.findtext("./verbProperties/range") == "45"
assert ranged.findtext("./verbProperties/targetParams/canTargetMechs") == "true"
# Keep range, costs, level, target categories and the original psychic barrier.
for key, value in (("level","10"), ("cooldownTicksRange","60000"),
                   ("./statBases/Ability_PsyfocusCost","0.75"), ("./statBases/Ability_EntropyGain","90"),
                   ("./verbProperties/warmupTime","0.65"), ("./verbProperties/targetParams/canTargetSelf","false"),
                   ("./verbProperties/targetParams/canTargetPawns","true"), ("./verbProperties/targetParams/canTargetAnimals","true"),
                   ("./verbProperties/targetParams/canTargetBuildings","false")):
    assert ranged.findtext(key) == value, key
guard = combat.split("private static bool CanExecuteRanged",1)[1].split("public override bool Valid",1)[0]
for contract in ("caster.Spawned", "!caster.Dead", "victim != caster", "victim.Spawned", "!victim.Dead",
                 "victim.Map == caster.Map",
                 "!PsychicBarrierBlocks(victim, caster)"):
    assert contract in guard, contract
assert "IsMechanoid" not in guard
# AP14.21.8: preserve native cast range, Extend and the Multicast area route.
assert "DistanceTo(" not in guard
meta = Path("1.7/Source/PCL10_AP4MetamagicPatches.cs").read_text()
assert "distance <= range || distance > range * 2f" in meta
multicast = Path("1.7/Source/PCL10_AP4WeaponsMeta.cs").read_text()
assert '"PCL10_ExecutionRange"' in multicast
assert "victim.Position.DistanceTo(target)<=6f" in multicast.replace(" ", "")
assert "comp.CanApplyOn(target, LocalTargetInfo.Invalid)" in multicast
assert 'if (Props.mode == "execute") return CanExecuteRanged(parent.pawn, target.Thing as Pawn);' in combat
effect = combat.split('case "execute":',1)[1].split('case "feedback":',1)[0]
assert "if (CanExecuteRanged(caster, direct))" in effect
assert "direct.Kill(null);" in effect and "if (!direct.Dead)" in effect
assert "Damage(" not in effect and "TakeDamage(" not in effect
print("AP14.21.5: ranged native execution, original target rules, costs and psychic barrier contract OK; runtime tests pending")

# AP14.24 Target selection and repeat checks at effect time
bond = ability("PCL10_AP2BeastBond.xml", "PCL10_BeastBond")
beam = ability("PCL10_AP3Abilities.xml", "PCL10_ArchofireBeam")
for spell, distance, humans, mechs, ground in [
    (bond,"36","false","false","false"),(execute,"1.5","true","false","false"),
    (ranged,"45","true","true","false"),(beam,"42","true","true","true")]:
    verb = spell.find("verbProperties")
    assert verb.findtext("range") == distance
    tp = verb.find("targetParams")
    assert tp.get("Inherit") == "False"
    assert tp.findtext("canTargetPawns") == tp.findtext("canTargetAnimals") == "true"
    assert tp.findtext("canTargetHumans") == humans and tp.findtext("canTargetMechs") == mechs
    assert tp.findtext("canTargetBuildings") == tp.findtext("canTargetLocations") == ground
    assert tp.findtext("canTargetSelf") == "false"
assert Path("1.7/Source/PCL10_AP2BeastBond.cs").read_text().count("CanBond(target)") == 3
print("AP14.24 targeting contracts OK")
