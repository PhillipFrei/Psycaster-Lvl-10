#!/usr/bin/env python3
"""Static AP4 contracts. These are not RimWorld loader or gameplay tests."""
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
        assert key not in defs, (key, path)
        defs[key] = element
abilities = {n: v for (kind, n), v in defs.items() if kind == "AbilityDef"}
hediffs = {n: v for (kind, n), v in defs.items() if kind == "HediffDef"}
things = {n: v for (kind, n), v in defs.items() if kind == "ThingDef"}
assert len(abilities) == 85, f"Expected 85 active abilities, got {len(abilities)}"
expected_levels = {1:9,2:9,3:10,4:10,5:9,6:9,7:9,8:8,9:7,10:5}
actual_levels = Counter(int(a.findtext("level", "0")) for a in abilities.values())
assert actual_levels == expected_levels, (actual_levels, expected_levels)

# The agreed catalog cleanup must survive all future refactors.
retired = {
    "PCL10_Echo", "PCL10_EmbedPsycast", "PCL10_OrganSkip",
    "PCL10_HealingBloom", "PCL10_FateWeavingGroup",
}
assert retired.isdisjoint(abilities), "A retired psycast has returned"
moved = {
    "PCL10_BeastBond": 6,
    "PCL10_Extend": 6,
    "PCL10_Timeshunt": 9,
    "PCL10_PerfectSkip": 10,
    "PCL10_Unmake": 7,
    "PCL10_ExecutionRange": 10,
}
for name, level in moved.items():
    assert int(abilities[name].findtext("level", "0")) == level, (name, level)


ap4 = ET.parse("1.7/Defs/AbilityDefs/PCL10_AP4Abilities.xml").getroot()
assert len(ap4) == 24
expected_modes = set("""timeshunt illusion phase summonblade extend perfectskip
summonrifle fertility meteor portal graftskip skilldrain entomb
gammaray gravitypulse reversegravity multicast mindcontrol reversetime
annihilate resurrect unmake cataclysm causality""".split())
modes = set()
for element in ap4:
    defname = element.findtext("defName")
    assert defname in abilities, defname
    assert element.findtext("description") and element.findtext("label")
    level = int(element.findtext("level", "0"))
    assert 4 <= level <= 10
    comp = element.find("./comps/li[@Class='PsycasterLevel10.CompProperties_AP4Effect']")
    assert comp is not None, defname
    mode = comp.findtext("mode")
    assert mode in expected_modes, (defname, mode)
    modes.add(mode)
assert modes == expected_modes, (expected_modes - modes, modes - expected_modes)

for id in (
    "PCL10_TimeshuntRift", "PCL10_PortalThing",
    "PCL10_GravityAnchor", "PCL10_ReverseGravityAnchor",
    "PCL10_EmbedTrap", "PCL10_AP4MeteorSkyfaller",
    "PCL10_CataclysmSkyfaller", "PCL10_FlameBoltProjectile",
    "PCL10_DartSkyfaller", "PCL10_ChemfuelPool"
):
    assert id in things, id

for id in (
    "PCL10_MindControlHD", "PCL10_SkillDrainHD",
    "PCL10_CausalityHD", "PCL10_FertilityHD",
    "PCL10_EchoHD", "PCL10_ExtendHD", "PCL10_IllusionHD"
):
    assert id in hediffs, id
assert abilities["PCL10_MindControl"].findtext("cooldownTicksRange") == "960000"
assert abilities["PCL10_MindControl"].findtext("./statBases/Ability_PsyfocusCost") == "0.6"
assert abilities["PCL10_MindControl"].findtext("./statBases/Ability_EntropyGain") == "80"
assert abilities["PCL10_ReverseTime"].findtext("cooldownTicksRange") == "420000"
assert abilities["PCL10_Unmake"].findtext("cooldownTicksRange") == "420000"
assert abilities["PCL10_PerfectSkip"].findtext("./statBases/Ability_PsyfocusCost") == "0.38"
assert abilities["PCL10_PerfectSkip"].findtext("cooldownTicksRange") == "60000"
assert abilities["PCL10_GammaRay"].findtext("./comps/li/damage") == "90"

translations = ET.parse("Languages/German/DefInjected/AbilityDef/PCL10_AP4Abilities.xml").getroot()
for element in ap4:
    name = element.findtext("defName")
    assert translations.findtext(name + ".label"), name
    assert translations.findtext(name + ".description"), name

# Different related definitions may have their own active durations.
assert hediffs["PCL10_MindControlHD"].findtext(
    "./comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks") == "30000"
assert hediffs["PCL10_CausalityHD"].findtext(
    "./comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks") == "60000"
# AP13.6: group Fate Weaving, no lethal-hit threshold.
causality_source = Path("1.7/Source/PCL10_AP4AdvancedCombat.cs").read_text().split("public sealed class HediffComp_AP4Causality", 1)[1]
assert "ExternalViolenceFor(pawn)" in causality_source
assert "!info.Instigator.HostileTo(pawn)" in causality_source
assert "RemoveHediff(parent)" in causality_source
assert "SummaryHealthPercent" not in causality_source
print("AP4 static checks passed: 85 total spells, 24 AP4 spells, 10 world objects, "
      "localized names, key balance targets and all effect modes.")

# AP13.6: transfer feedback must use the destination map, not the origin map.
portal_source = Path("1.7/Source/PCL10_AP4TimeAndPawns.cs").read_text()
assert "FleckMaker.Static(landing, destinationMap, FleckDefOf.PsycastAreaEffect, 1f);" in portal_source
assert "FleckMaker.Static(landing, parent.Map, FleckDefOf.PsycastAreaEffect, 1f);" not in portal_source

# AP13.6: safe phase/portal/stasis destination and native storage outcome.
transport_source = Path("1.7/Source/PCL10_AP4TimeAndPawns.cs").read_text()
assert "if (!CanPhase(caster, destination)) return;" in transport_source
assert '"phase" => AP4TimeAndPawns.CanPhase(caster, target.Cell)' in Path("1.7/Source/PCL10_AP4Effects.cs").read_text()
assert "if (!holder.Store(victim))" in transport_source
assert "if(!where.IsValid) return false;" in transport_source and "TryRelease(false)" in transport_source
assert "c.AvailableForLink" in transport_source
assert "linked == null || linked.Destroyed" in transport_source
assert "AP4TimeAndPawns.FreeLandingNear(linked.Position, destinationMap)" in transport_source

# AP13.6: Phase has no line-of-sight requirement but still needs a free landing.
phase = next(a for a in ET.parse("1.7/Defs/AbilityDefs/PCL10_AP4Abilities.xml").getroot().findall("AbilityDef") if a.findtext("defName") == "PCL10_Phase")
assert phase.findtext("./verbProperties/requireLineOfSight") == "false"
assert Path("1.7/Source/PCL10_AP4Effects.cs").read_text().count("return ValidEffectTarget(target);")==2
assert "recipient.health.hediffSet.GetNotMissingParts()" in Path("1.7/Source/PCL10_AP4TimeAndPawns.cs").read_text()

# AP13.6: preserve protected footprints and avoid duplicate hits on multi-cell things.
advanced = Path("1.7/Source/PCL10_AP4AdvancedCombat.cs").read_text()
assert ".Any(occupied => AnnihilateProtectedCell(map, occupied))" in advanced
assert "(thing is Pawn or Building) && hit.Add(thing)" in advanced
meta = Path("1.7/Source/PCL10_AP4WeaponsMeta.cs").read_text()
assert "MulticastSingleTargets.Contains(ability.def.defName)" in meta
assert "victim.Map == castMap" in meta and "victim.Position.DistanceTo(target) <= 6f" in meta

# AP13.7: Extend cannot affect or be consumed by native non-psycast abilities.
meta = Path("1.7/Source/PCL10_AP4MetamagicPatches.cs").read_text()
assert "verb?.Ability is Psycast" in meta
assert "distance <= range || distance > range * 2f" in meta
assert meta.count("AP137ExtendTarget.Compatible(") == 2
assert "targ.Thing.Map != caster.Map" in meta

# AP14.26: selected and fallback menus share the real spell path.
dispatch = Path("1.7/Source/PCL10_AP4WeaponsMeta.cs").read_text()
assert 'ability.EffectComps' in dispatch and 'AccessTools.Field(typeof(Ability), "comps")' not in dispatch
assert dispatch.count("Dispatch(selected);")==2 and '"PCL10_FlameShot"' in dispatch
assert 'comp.Apply(target, LocalTargetInfo.Invalid)' in dispatch
assert 'LaunchFireBolt(caster, target)' in Path("1.7/Source/PCL10_AP3Combat.cs").read_text()

choices=Path("1.7/Source/PCL10_AP1413Selections.cs").read_text()
assert 'MulticastChoices(a.pawn,target.Cell)' in choices and 'MulticastChoices(a.pawn,c.primary.Cell)' in choices
assert 'TriggerAbilityComps(ability,p,preview:true)' in dispatch
assert dispatch.index('if(preview) return true;') < dispatch.index('comp.Apply(target, LocalTargetInfo.Invalid)')
