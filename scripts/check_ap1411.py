"""AP14.11: seven visual gaps, no new game effects or resources."""
from pathlib import Path
import xml.etree.ElementTree as ET
root=Path("1.7/Source")
def src(n): return (root/("PCL10_"+n+".cs")).read_text()
a={n.findtext("defName"):n for p in Path("1.7/Defs/AbilityDefs").glob("*.xml")
    for n in ET.parse(p).getroot().findall("AbilityDef")}
assert len(a)==85
assert all(len(n.findall("./comps/li[@Class='CompProperties_AbilityFleckOnTarget'][fleckDef='PsycastPsychicEffect']"))==1
           for n in a.values())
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
          "f.owner.Destroyed","f.radius*2f","ShieldField","EnergyRing"):
    assert v in draw,v
assert "Scribe_" not in draw and "ReflectProjectiles(" not in draw
g=src("AP4AdvancedCombat").split("public static void GammaRay",1)[1].split("public static void Meteor",1)[0]
assert g.index("AP14WorldFx.Beam(")<g.index("pawn.TakeDamage(")
assert "pawn.Position,8" in g and "DamageDefOf.Burn, 90f, armorPenetration: 10f" in g
w=src("AP14WorldVisual")
assert "AddBurst(pawn.Position,\"shield\",level)" in w
assert "if(e.kind==\"shield\")" in w and "AP14WorldFx.Level(e.level)" in w
assert "if(e.kind==\"beam\")" in w and "Mathf.CeilToInt(length),1,64" in w
assert "cell.Fogged(map)" in w and "DrawShape(\"Aura\"" in w
assert "MaxOverlayDrawsPerFrame = 384" in w and "rendererFailed = true" in w
assert w.count("events.Count>=48")==3 and "Rand." not in w+draw
print("AP14.11: 85 explicit target flecks; seven visual gaps covered; runtime verification pending")
