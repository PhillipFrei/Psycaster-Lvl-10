#!/usr/bin/env python3
"""AP3 static contracts; the real RimWorld 1.7 loader and combat need runtime tests."""
from collections import Counter
from pathlib import Path
import xml.etree.ElementTree as ET

defs = {}
for path in sorted(Path("1.7/Defs").rglob("*.xml")):
    root = ET.parse(path).getroot()
    for element in root:
        kind, name = element.tag, element.findtext("defName")
        if not name or not name.startswith("PCL10_"):
            continue
        key = (kind, name)
        assert key not in defs, f"Duplicate {key} in {path}"
        defs[key] = element

abilities = {n: v for (kind, n), v in defs.items() if kind == "AbilityDef"}
hediffs = {n: v for (kind, n), v in defs.items() if kind == "HediffDef"}
things = {n: v for (kind, n), v in defs.items() if kind == "ThingDef"}
thoughts = {n: v for (kind, n), v in defs.items() if kind == "ThoughtDef"}
assert len(abilities) >= 60, f"Expected at least 60 AP1-AP3 psycasts, got {len(abilities)}"

combat_modes = {
    "ignite", "firebolt", "chemfuel", "frostbite", "thermalshock",
    "stun", "stunArea", "burden", "distortion", "armorbreak",
    "despair", "despairArea", "execute", "executeMelee", "feedback", "strip",
    "dart", "firestorm", "firebeam", "trapraise", "massreflect"
}
ap3 = list(ET.parse("1.7/Defs/AbilityDefs/PCL10_AP3Abilities.xml").getroot())
assert len(ap3) == 31, len(ap3)
levels = Counter()
found_modes = set()
for ability in ap3:
    name = ability.findtext("defName")
    assert name and name in abilities
    levels[int(ability.findtext("level", "0"))] += 1
    assert ability.findtext("label") and ability.findtext("description")
    comps = ability.findall("./comps/li")
    effect = [
        comp for comp in comps
        if comp.attrib.get("Class", "").startswith("PsycasterLevel10.CompProperties_AP3")
    ]
    assert len(effect) == 1, (name, len(effect))
    comp = effect[0]
    cls = comp.attrib["Class"]
    if cls.endswith("AP3Combat"):
        mode = comp.findtext("mode")
        assert mode in combat_modes, (name, mode)
        found_modes.add(mode)
        if mode in {"burden", "distortion", "armorbreak"}:
            assert comp.findtext("hediff") in hediffs
        if mode in {"despair", "despairArea"}:
            assert comp.findtext("thought") in thoughts
        if mode == "trapraise":
            assert "PCL10_PsychicTrap" in things
    elif cls.endswith("AP3ShieldCast"):
        assert comp.findtext("hediff") in hediffs, name
    elif cls.endswith("AP3ScreenCast"):
        assert comp.findtext("screenDef") in things, name
    else:
        raise AssertionError((name, cls))
assert found_modes == combat_modes, combat_modes-found_modes

def prop(hediff, cls, tag):
    obj = hediffs[hediff].find(f"./comps/li[@Class='{cls}']")
    assert obj is not None, (hediff, cls)
    return obj.findtext(tag)

shield = "PsycasterLevel10.HediffCompProperties_AP3Protection"
assert prop("PCL10_FateShieldHD", shield, "kind") == "fate"
assert prop("PCL10_KineticShieldIHD", shield, "capacity") == "200"
assert prop("PCL10_KineticShieldIIHD", shield, "capacity") == "800"
assert prop("PCL10_JitterskipHD", shield, "dodgePsyfocus") == "0.015"
assert prop("PCL10_PsychicBarrierHD", shield, "kind") == "psychic"
for id, ticks in [("PCL10_FateShieldHD","30000"),
                  ("PCL10_PotentialUnleashedHD","15000"),
                  ("PCL10_FireShieldHD","60000")]:
    comp = hediffs[id].find("./comps/li[@Class='HediffCompProperties_Disappears']")
    assert comp.findtext("disappearsAfterTicks") == ticks, id

for id, effect in [("PCL10_DespairThought","-20"),
                   ("PCL10_DespairPulseThought","-35")]:
    assert thoughts[id].findtext("./stages/li/baseMoodEffect") == effect
    assert thoughts[id].findtext("durationDays") == "0.25"

# AP13.6: previously approved Firestorm base damage, keep Burn and existing armor pipeline.
assert abilities["PCL10_Firestorm"].findtext("./comps/li/damage") == "100"
assert abilities["PCL10_Firestorm"].findtext("./comps/li/radius") == "8"
combat_source = Path("1.7/Source/PCL10_AP3Combat.cs").read_text()
assert 'AreaBlast(map, cell, caster, Props.radius, Props.damage, "Burn", ignite: true)' in combat_source

translations = ET.parse("Languages/German/DefInjected/AbilityDef/PCL10_AP3Abilities.xml").getroot()
for ability in ap3:
    name = ability.findtext("defName")
    assert translations.findtext(name + ".label"), name
    assert translations.findtext(name + ".description"), name

assert levels[1] == 3 and levels[2] == 5 and levels[8] == 2, levels
print(f"AP3 XML contract checks passed: {len(abilities)} total psycasts; "
      f"{len(ap3)} AP3 psycasts; {len(found_modes)} combat effect modes")

# AP13.6: hostile-hit filter and caster-relative orbital debris, saved in flight.
protection = Path("1.7/Source/PCL10_AP3Defense.cs").read_text().split('case "jitter":', 1)[1]
assert "!dinfo.Instigator.HostileTo(pawn)" in protection
assert "dart.caster = caster;" in Path("1.7/Source/PCL10_AP3Combat.cs").read_text()
rework = Path("1.7/Source/PCL10_AP3Rework.cs").read_text()
assert 'Scribe_References.Look(ref caster, "PCL10_dartCaster")' in rework
assert "pawn.HostileTo(caster)" not in rework.split("class Skyfaller_PCL10Dart", 1)[1].split("class CompProperties_AP4ChemfuelPool", 1)[0]

# AP13.6: current AP4 fuel field contract, not obsolete resource stacks.
assert "bis zu zwölf" in ET.parse("Languages/German/DefInjected/AbilityDef/PCL10_AP3Abilities.xml").getroot().findtext("PCL10_Chemfuelskip.description")

# AP13.6: one impact per target, independent of building footprint.
assert "!hit.Add(target)" in Path("1.7/Source/PCL10_AP3Rework.cs").read_text()


# AP14.21.7: only Psychic Feedback's same-faction damage omits the instigator.
# Preserve formula, regular armor/shields, target types and cross-faction attribution.
feedback = abilities["PCL10_PsychicFeedback"]
for key,value in (("level","5"),("cooldownTicksRange","10000"),
                  ("./statBases/Ability_PsyfocusCost","0.19"),("./statBases/Ability_EntropyGain","34"),
                  ("./verbProperties/range","25"),("./verbProperties/warmupTime","0.65"),
                  ("./verbProperties/targetParams/canTargetSelf","false"),
                  ("./verbProperties/targetParams/canTargetPawns","true"),
                  ("./verbProperties/targetParams/canTargetAnimals","true"),
                  ("./verbProperties/targetParams/canTargetMechs","true"),
                  ("./verbProperties/targetParams/canTargetBuildings","false"),
                  ("./comps/li/mode","feedback"),("./comps/li/damage","27")):
    assert feedback.findtext(key) == value, key
c = combat_source
scope = c.split("internal static class AP1421FeedbackDamage",1)[1].split("public sealed class CompProperties_AP3Combat",1)[0]
for contract in ("[ThreadStatic] private static Pawn sameFactionVictim",
                 "caster.Faction != null", "caster.Faction == victim.Faction",
                 "sameFactionVictim == victim", "info.Instigator == null",
                 "info.Def == DamageDefOf.Crush", "Pawn previous = sameFactionVictim",
                 "sameFactionVictim = victim", "finally", "sameFactionVictim = previous",
                 "victim.TakeDamage(new DamageInfo(DamageDefOf.Crush, amount, 0.3f, instigator: null))"):
    assert contract in scope, contract
effect = c.split('case "feedback":',1)[1].split('case "strip":',1)[0]
assert 'if (CanFeedback(caster, direct))' in effect
assert 'Mathf.Clamp(direct.GetStatValue(StatDefOf.PsychicSensitivity), 0f, 4f)' in effect
assert 'Props.damage * sensitivity' in effect
assert 'if (AP1421FeedbackDamage.SameFaction(caster, direct))' in effect
assert 'AP1421FeedbackDamage.ApplySameFaction(caster, direct, amount)' in effect
assert 'else\n                        Damage(direct, caster, "Crush", amount);' in effect
assert c.count("AP1421FeedbackDamage.ApplySameFaction(")==1
assert 'if (Props.mode == "feedback") return CanFeedback(parent.pawn, target.Thing as Pawn);' in c
assert 'thing.TakeDamage(new DamageInfo(def, amount, 0.3f, instigator: caster));' in c
assert "!AP1421FeedbackDamage.SameFaction(caster, pawn)" in c
defense = Path("1.7/Source/PCL10_AP3Defense.cs").read_text()
for kind,end in (("fate","kinetic"),("jitter",None)):
    part = defense.split('case "'+kind+'":',1)[1]
    if end: part = part.split('case "'+end+'":',1)[0]
    assert 'if (AP1421FeedbackDamage.IsSameFactionFeedback(pawn, dinfo)) return false;' in part
kinetic = defense.split('case "kinetic":',1)[1].split('case "fire":',1)[0]
assert "AP1421FeedbackDamage" not in kinetic
advanced = Path("1.7/Source/PCL10_AP4AdvancedCombat.cs").read_text()
assert 'if (AP1421FeedbackDamage.IsSameFactionFeedback(pawn, info)) return false;' in advanced.split("public sealed class HediffComp_AP4Causality",1)[1]
print("AP14.21.7: scoped same-faction feedback workaround; native armor and existing hostile-only shield contracts preserved; runtime tests pending")

# AP14.25. Verify the structural wave cannot leak into reverse gravity
# or cataclysm, and align previews with the distributed configuration.
import xml.etree.ElementTree as ET
gravity = ET.parse("1.7/Defs/ThingDefs/PCL10_AP4WorldObjects.xml").getroot()
preview = Path("1.7/Source/PCL10_AP4Effects.cs").read_text()
for key,mode in [("GravityAnchor","gravitypulse"),("ReverseGravityAnchor","reversegravity")]:
    anchor = next(t for t in gravity if t.findtext("defName")=="PCL10_"+key)
    settings = anchor.find("./comps/li[@Class='PsycasterLevel10.CompProperties_AP4GravityAnchor']")
    assert '"'+mode+'" => '+settings.findtext("radius")+'f' in preview
assert advanced.count('damageBuildings: true') == 1
assert 'seen.Add(b)' in advanced and 'building.TakeDamage' in advanced
assert 'damageBuildings: true' not in advanced.split('public static void Cataclysm(',1)[1]
assert 'GravityPulse(caster, cell);' not in advanced.split('public static void Cataclysm(',1)[1]
assert 'Where(broken.Covers)' in c
assert 'GenDraw.DrawRadiusRing(target.Cell, radius)' in c and '"meteor" => 7f' in preview
assert 'GenDraw.DrawFieldEdges(cells)' in preview
armor = Path("1.7/Source/PCL10_AP1425OuterArmor.cs").read_text()
assert 'above.LastLayer.drawOrder <= props.LastLayer.drawOrder' in armor
assert 'above.bodyPartGroups.Contains(group)' in armor and 'val *= 0.5f' in armor
assert 'ArmorIntegrity.' not in armor

audit = Path("1.7/Source/PCL10_AP1428Log.cs").read_text()
assert 'Find.BattleLog.Add(entry)' in audit and 'result.AssociateWithLog(entry)' in audit
assert 'victim.Corpse!=null' in audit and '!pawn.Dead' in audit
assert c.count('AP1428.Record(caster,direct,parent.def.defName,fatal:true)')==2
assert 'burns.AddHediff(linked)' in advanced and 'PCL10_TerrainLog' in advanced
assert 'PCL10_meteorSource' in advanced and 'AP1428.Record(source,thing' in advanced

assert 'pair.Key.Severity>pair.Value' in advanced and 'active.Contains(pair.Key)' in advanced
assert 'structures.Report(owner,"PCL10_GravityPulse")' in advanced
assert 'PCL10_ExecutionSurvived' in audit and 'MarkDeath(shooter,victim' in rework

assert 'StatPart_AP1425OuterArmor.IsOuter(a)' in armor and 'a.def.IsWithinCategory(armor)' in armor
assert 'pcl10BrokenArmorIds' in armor and 'ids?.Contains(piece.thingIDNumber)' in armor
assert 'LoadSaveMode.PostLoadInit' in armor and 'Math.Max(1, piece.HitPoints - damage)' in c
assert hediffs['PCL10_ArmorBreakHD'].find("./comps/li[@Class='PsycasterLevel10.HediffCompProperties_BrokenArmor']") is not None
