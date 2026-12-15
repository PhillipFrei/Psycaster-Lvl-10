"""AP14.5: faction-neutral active effects; protection triggers remain distinct.
Static regression only; manual UI, actual casts and save/load still need testing.
"""
from pathlib import Path
import xml.etree.ElementTree as ET

root=Path("1.7/Source")
def src(n):
    return (root/("PCL10_"+n+".cs")).read_text()
def section(s,start,end):
    return s.split(start,1)[1].split(end,1)[0]
abilities={}
for p in Path("1.7/Defs/AbilityDefs").glob("*.xml"):
    for n in ET.parse(p).getroot().findall("AbilityDef"):
        name=n.findtext("defName")
        if name and name.startswith("PCL10_"):
            assert name not in abilities
            abilities[name]=n
assert len(abilities)==85
# Keep hostile classifications, target-type settings and AI logic; no explicit
# faction restrictions in the targeting XML.
for name,n in abilities.items():
    tp=n.find("./verbProperties/targetParams")
    if tp is not None:
        assert not any("faction" in c.tag.lower() or c.tag.lower() in (
            "cantargetallies","cantargetenemies","cantargetfriendlies",
            "onlytargethostile","onlytargetfriendly") for c in tp),name
s=src("AP2Support")
assert "if (Props.targetAlliesOnly && pawn.Faction != caster.Faction)" not in s
assert 'case "bloom":' in s and "pawn.RaceProps.IsMechanoid" in s
c=src("AP3Combat")
assert "victim.HostileTo(caster)" not in c
assert "!victim.RaceProps.IsMechanoid" in c
assert "caster.Position.DistanceTo(victim.Position) <= 1.5f" in c
assert "(Props.affectAllies ||" not in c
assert "if (pawn.Dead || !pawn.HostileTo(owner))" not in c
assert "if (pawn.Dead) continue;" in c.split("class Comp_AP3PsychicTrap",1)[1]
# Preserve the protective distinction and automatic reflection behaviour.
assert "pawn.HostileTo(caster) && pawn.health.hediffSet.HasHediff" in c
assert "!launcher.HostileTo(caster)" in c
d=src("AP3Defense")
assert "pawn.Faction == caster.Faction" not in d
assert "!projectile.Launcher.HostileTo(owner)" in d
assert "!dinfo.Instigator.HostileTo(pawn)" in d
r=section(src("AP3Rework"),"class Skyfaller_PCL10Dart","class CompProperties_AP4ChemfuelPool")
assert "HostileTo" not in r and "Faction" not in r
assert "55f" in r and "3f, true" in r and "!hit.Add(target)" in r
a=src("AP4AdvancedCombat")
assert "!pawn.HostileTo(caster)" not in a
assert "!victim.HostileTo(caster)" not in a
assert "!pawn.HostileTo(owner)" not in a
# AP14.21.6: direct organ injuries bypass DamageInfo. Preserve the explicit
# hostile psychic barrier, including a same-faction relation lookup guard.
# Allow the comparison only in that exact protective condition.
gamma_barrier = '''if (barrier != null && pawn != caster &&
            (pawn.Faction == null || caster.Faction == null || pawn.Faction != caster.Faction) &&
            pawn.health.hediffSet.HasHediff(barrier) && pawn.HostileTo(caster)) return false;'''
gamma_target = section(a, "internal static bool CanGammaRay", "public static void GammaRay")
assert gamma_target.count(gamma_barrier) == 1
assert "pawn.Faction != caster.Faction" not in a.replace(gamma_barrier, "")
assert "PCL10_PsychicBarrierHD" in gamma_target
assert "GetNotMissingParts().Any(part => IsGammaOrgan(pawn, part))" in gamma_target
assert "pawn == owner" in a
assert "!info.Instigator.HostileTo(pawn)" in a
assert "map.areaManager.Home[cell]" in a
t=src("AP4TimeAndPawns")
assert "!recipient.HostileTo(caster)" not in t
assert "source == recipient" in t
assert "p.HostileTo(caster)" in section(t,"public static void Graftskip","private static void TransferWound")
assert "victim.Faction == caster.Faction" not in t
assert "if (victim.Faction != caster.Faction) victim.SetFaction(caster.Faction);" in t
assert "Scribe_References.Look(ref original" in t
assert '"mindcontrol" => pawn != null && !pawn.Dead && caster.Faction != null' in src("AP4Effects")
w=section(src("AP4WeaponsMeta"),"public static void Multicast","private static IEnumerable<Ability> CompatiblePsycasts")
assert "HostileTo" not in w and "p != caster" in w
b=src("AP2BeastBond")
assert "pawn.Faction != Faction.OfPlayer" not in b
assert "comp.controllingFaction = parent.pawn.Faction;" in b
assert 'Scribe_References.Look(ref controllingFaction, "PCL10_beastControllingFaction")' in b
assert "(controllingFaction ?? Faction.OfPlayer)" in b
assert "pawn.health.hediffSet.HasHediff(def)" in b
for name in sorted(abilities):
    print(name+": XML reviewed; runtime test open")
print("AP14.5: 85 ability definitions and faction-gate source contracts OK")
