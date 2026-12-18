"""AP14.11: seven visual gaps, no new game effects or resources."""
from pathlib import Path
import xml.etree.ElementTree as ET
root=Path("1.7/Source")
def src(n): return (root/("PCL10_"+n+".cs")).read_text()
a={n.findtext("defName"):n for p in Path("1.7/Defs/AbilityDefs").glob("*.xml")
    for n in ET.parse(p).getroot().findall("AbilityDef")}
assert len(a)==85
# AP14.21.3 replaces the generic purple target fleck on precisely one spell.
bloom = a["PCL10_HealingBloomAscended"]
assert all(len(n.findall("./comps/li[@Class='CompProperties_AbilityFleckOnTarget'][fleckDef='PsycastPsychicEffect']"))
           == (0 if name == "PCL10_HealingBloomAscended" else 1) for name,n in a.items())
assert bloom.findtext("targetRequired") == "false"
assert bloom.findtext("./verbProperties/range") == "0"
assert bloom.findtext("./comps/li[@Class='PsycasterLevel10.CompProperties_AP2Support']/radius") == "10"
hediffs = {n.findtext("defName"):n for n in ET.parse("1.7/Defs/HediffDefs/PCL10_AP2Hediffs.xml").getroot().findall("HediffDef")}
source = hediffs["PCL10_AscendedBloomSourceHD"]
recipient = hediffs["PCL10_HealingBloomAscendedHD"]
assert source.findtext("./comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks") == "60000"
assert recipient.findtext("./comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks") == "120"
assert recipient.findtext("./comps/li[@Class='PsycasterLevel10.HediffCompProperties_AP2Regeneration']/healPerInterval") == "2"
assert recipient.findtext("./comps/li[@Class='PsycasterLevel10.HediffCompProperties_AP2Regeneration']/intervalTicks") == "600"
assert recipient.findtext("./stages/li/statFactors/InjuryHealingFactor") == "5"
assert recipient.findtext("./stages/li/statFactors/ImmunityGainSpeed") == "3"
support = src("AP2Support")
for contract in ('MapComponent_AP1421HealingBloom', 'HashSet<Pawn> covered', 'p.Position.DistanceTo(source.Position) <= Radius',
                 'if (newlyCovered && castBy != null', 'HealInjuries(p, 5f)', 'timer.ticksToDisappear = LeaseTicks',
                 'if (buff != null) p.health.RemoveHediff(buff)', 'new Color(.30f, 1f, .43f)',
                 'AP14WorldFx.Draw("EnergyRing", p.DrawPos, Radius * 2f', 'AP14WorldFx.Draw("Aura", p.DrawPos',
                 'p.Position.Fogged(map)', 'map != Find.CurrentMap'):
    assert contract in support, contract
for name,level in (("FireShield",3),("KineticShieldI",3),("KineticShieldII",8),
                   ("FertilitySkip",6),("MassReflect",6),("GammaRay",8),("Phasing",10)):
    assert int(a["PCL10_"+name].findtext("level"))==level
d=src("AP3Defense")
k=d.split('case "kinetic":',1)[1].split('case "fire":',1)[0]
assert k.index("if (capacityLeft <= 0f) return false;") < k.index("AP14WorldFx.ShieldHit")
assert 'parent.def.defName == "PCL10_KineticShieldIHD"' in k and "ShieldHit(pawn,3)" in k
assert 'parent.def.defName == "PCL10_KineticShieldIIHD"' in k and "ShieldHit(pawn,8)" in k
assert "dinfo.SetAmount(residual)" in k and "Math.Max(0f, capacityLeft - dinfo.Amount)" in k
f=d.split('case "fire":',1)[1].split('case "psychic":',1)[0]
assert f.index("if (dinfo.Def != DamageDefOf.Burn) return false;") < f.index("ShieldHit(pawn,3)")
assert 'parent.def.defName == "PCL10_FireShieldHD"' in f
fields=src("AP138Fields")
draw=fields.split("public override void MapComponentUpdate()",1)[1].split("public override void MapComponentTick()",1)[0]
for v in ("map!=Find.CurrentMap","now>=f.expiresAt","for(int x=-2;x<=2;x++)",
          "for(int z=-2;z<=2;z++)","at.Fogged(map)","AP14WorldFx.Level(6)",
          "f.owner.Destroyed","f.radius*2f",'DrawGround("MassReflectSeal"','DrawGround("EnergyRing"'):
    assert v in draw,v
assert 'Draw("ShieldField"' not in draw and "AltitudeLayer.FloorEmplacement" in src("AP14WorldVisual")
assert "Scribe_" not in draw and "ReflectProjectiles(" not in draw
# AP14.23.2: keep direct burns and barrier; distribute the full attainable budget.
advanced = src("AP4AdvancedCombat")
g=advanced.split("public static void GammaRay",1)[1].split("public static void Meteor",1)[0]
organ=advanced.split("private const float GammaMaxDamagePerOrgan",1)[1].split("public static void Meteor",1)[0]
assert g.index("AP14WorldFx.Beam(")<g.index("pawn.health.AddHediff(injury, part)")
assert "pawn.Position,8" in g
# Check executable lines; a comment may refer to the normal (unused) damage path.
code="\n".join(line.split("//",1)[0] for line in g.splitlines())
assert "TakeDamage(" not in code and "Kill(" not in code and "ArmorUtility" not in code
assert "GammaMaxOrgans" not in organ and ".Take(" not in code and "* .5f" not in code
for contract in ('GammaMaxDamagePerOrgan = 30f', 'BodyPartDepth.Inside', 'part.def.alive',
                 'GammaOrganTags.Contains(tag.defName)', '!set.PartIsMissing(part)',
                 '!set.PartOrAnyAncestorHasDirectlyAddedParts(part)', 'set.GetPartHealth(part) > 0f',
                 'pawn.RaceProps.IsMechanoid', 'pawn.Map != caster.Map',
                 'PCL10_PsychicBarrierHD', 'pawn.health.hediffSet.HasHediff(barrier)',
                 'GetNotMissingParts()', 'Capacity: Mathf.Min(GammaMaxDamagePerOrgan, pawn.health.hediffSet.GetPartHealth(part))',
                 'parts.Sum(entry => entry.Capacity)', 'Mathf.Min(damageBudget, remainingCapacity)',
                 'remainingBudget * entry.Capacity / remainingCapacity',
                 'Mathf.Max(0f, remainingCapacity - entry.Capacity)',
                 'Mathf.Min(share, Mathf.Min(GammaMaxDamagePerOrgan, pawn.health.hediffSet.GetPartHealth(part)))',
                 'HediffMaker.MakeHediff(burn, pawn, part) is not Hediff_Injury injury',
                 'injury.Severity = severity', 'pawn.health.AddHediff(injury, part)',
                 'Mathf.Max(0f, remainingBudget - severity)'):
    assert contract in advanced, contract
# Independent numerical oracle for the same allocation rule, not a C# execution.
import math
def gamma_oracle(health, budget=90):
    capped=sorted((min(30,h) for h in health if h>0), reverse=True)
    capacity=sum(capped)
    remaining=min(budget,capacity)
    allocated=[]
    for c in capped:
        if remaining<=0 or capacity<=0:break
        share=min(remaining,remaining*c/capacity,c)
        allocated.append(share)
        remaining-=share
        capacity-=c
    return allocated
for health,budget,expected in (([20,20,15,15,15,15,15,10],90,90),
                               ([1,15,8,2],90,26),
                               ([100,100,100,2],90,90),
                               ([0,0],90,0),
                               ([80,80],90,60),
                               ([20,20,15],20,20)):
    result=gamma_oracle(health,budget)
    assert math.isclose(sum(result),expected,abs_tol=1e-5), (health,result)
    assert all(0<=share<=min(30,h) for share,h in zip(result,sorted((h for h in health if h>0),reverse=True)))
print("AP14.23.2: proportional damage budget, 30 HP organ cap, no armor pipeline, native direct injury and barrier contracts verified")
assert 'case "gammaray": AP4AdvancedCombat.GammaRay(caster, target, Props.damage); break;' in src("AP4Effects")
assert '"gammaray" => AP4AdvancedCombat.CanGammaRay(caster, pawn)' in src("AP4Effects")
gamma=a["PCL10_GammaRay"]
for key,value in (("level","8"),("cooldownTicksRange","12000"),
                  ("./statBases/Ability_EntropyGain","70"),("./statBases/Ability_PsyfocusCost","0.55"),
                  ("./verbProperties/range","30"),("./verbProperties/warmupTime","0.75"),
                  ("./verbProperties/targetParams/canTargetSelf","true"),
                  ("./verbProperties/targetParams/canTargetAnimals","true"),
                  ("./verbProperties/targetParams/canTargetMechs","false"),("./comps/li/damage","90")):
    assert gamma.findtext(key)==value, key
w=src("AP14WorldVisual")
assert "AddBurst(pawn.Position,\"shield\",level)" in w
assert "if(e.kind==\"shield\")" in w and "AP14WorldFx.Level(e.level)" in w
assert "if(e.kind==\"beam\")" in w and "Mathf.CeilToInt(length),1,64" in w
assert "cell.Fogged(map)" in w and "DrawShape(\"Aura\"" in w
assert "MaxOverlayDrawsPerFrame = 384" in w and "rendererFailed = true" in w
assert w.count("events.Count>=48")==3 and "Rand." not in w+draw
print("AP14.11: 84 explicit target flecks; moving green healing bloom contract; seven visual gaps covered; runtime verification pending")


# AP14.21.8 integration: preserve the entire roster and approved direct-cast
# scope, without silently resolving the two conjured weapon recipient decisions.
from collections import Counter
assert Counter(int(n.findtext("level")) for n in a.values()) == {
    1:9, 2:9, 3:10, 4:10, 5:9, 6:9, 7:9, 8:8, 9:7, 10:5}
direct = {"PCL10_InduceRain", "PCL10_HealingBloomAscended", "PCL10_EntropicFocus",
          "PCL10_Extend", "PCL10_Phasing"}
assert {name for name,n in a.items() if n.findtext("targetRequired") == "false"} == direct
for name in direct:
    node=a[name]
    assert node.findtext("./verbProperties/range") == "0", name
    assert node.findtext("./verbProperties/targetParams/canTargetSelf") == "true", name
# AP14.22.2: both conjured weapons target a pawn inventory.
assert a["PCL10_Skipblade"].findtext("./verbProperties/range") == "20"
assert a["PCL10_Skipblade"].findtext("targetRequired") == "true"
assert a["PCL10_Skiprifle"].findtext("./verbProperties/range") == "20"
assert a["PCL10_Skiprifle"].findtext("targetRequired") == "true"
assert 'case "rain":' in support and "map.weatherManager.TransitionTo(rain)" in support
assert 'target = new LocalTargetInfo(caster);' in support
ai = src("AP11OptionalAI")
assert 'if (k == "HealingBloomAscended" && p != caster) return false;' in ai
assert 'else if (k == "Phasing" || k == "HealingBloomAscended") targets.Add(caster);' in ai
choice = src("PsylinkChoice")
reset = choice.split("internal static void ResetOwnCooldowns(Pawn p)",1)[1].split("private static void Resources(Pawn p)",1)[0]
for contract in ("if (!Idle(p)) return;", "p.abilities.AllAbilitiesForReading",
                 "AP13PsycastCatalog.Rejection(a.def, genes) == null",
                 "AP13PsycastCatalog.Source(a.def) == AP13PsycastSource.Own",
                 "a.CooldownTicksRemaining > 0", "a.ResetCooldown();"):
    assert contract in reset,contract
for forbidden in ("RemoveAllEntropy", "OffsetPsyfocus", "RemoveAbility", "GainAbility"):
    assert forbidden not in reset,forbidden
assert 'defaultLabel = "DEV: Abklingzeiten auf 0"' in choice
assert "action = () => AP13Debug.ResetOwnCooldowns(__instance)" in choice
assert "PCL10_AscendedBloomSourceHD" in support and "SourceDefName" in support
assert 'PCL10_CausalityHD' in src("AP147PawnVisual")
print("AP14.21.8: integrated 85 spell roster, five direct casts, targeted inventory weapons, cooldown-only reset and support AI contracts OK")
