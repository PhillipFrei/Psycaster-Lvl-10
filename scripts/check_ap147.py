from pathlib import Path
import xml.etree.ElementTree as ET
root=Path("1.7/Source")
def src(n): return (root/("PCL10_"+n+".cs")).read_text()
w=src("AP14WorldVisual")
p=src("AP147PawnVisual")
assert "new Color32(81,197,221,255)" in w
assert "OrbOffset(this)" in w and "OrbOffset(parent)" in w
assert "new Vector3[5]" in w and "new Vector3[4]" in p
assert "events.Count>=48" in w and "now-lastScan>=30" in p
assert "p.pather?.Moving==true" in p and "now-state.lastMove>=24" in p
for name in ("PCL10_SpeedIHD","PCL10_HealingBoostIHD","PCL10_FateShieldHD","PCL10_DespairThought"):
    assert name in p
assert "state.fate.FateChargesLeft" in p and "memories.Memories" in p
# AP14.21.4: cosmetic-only stars, using the existing renderer and mask.
for contract in ('case "PCL10_CausalityHD":', 'h.TryGetComp<HediffComp_AP4Causality>()!=null',
                 'state.causality=causality', 'causality==null) continue;',
                 'p.health.hediffSet.hediffs.Contains(state.causality)', 'const int starCount=5',
                 'AP14WorldFx.Draw("Spark",q,.26f+.17f*twinkle,Color.white,.40f+.60f*twinkle)',
                 'Vector3 q=at+new Vector3(Mathf.Cos(angle)', 'cell.Fogged(map)'):
    assert contract in p, contract
assert "RemoveHediff(" not in p and "AddHediff(" not in p and "Scribe_" not in p
causality = src("AP4AdvancedCombat").split("public sealed class HediffComp_AP4Causality",1)[1]
assert "pawn.health.RemoveHediff(parent);" in causality
defs = {n.findtext("defName"):n for n in ET.parse("1.7/Defs/HediffDefs/PCL10_AP4Hediffs.xml").getroot().findall("HediffDef")}
assert defs["PCL10_CausalityHD"].findtext("./comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks") == "60000"
assert "Rand." not in w+p
assert "Fogged(" in w and "Fogged(" in p
for name in ("AP2Orbs","AP88Orbs"):
    defs=ET.parse("1.7/Defs/ThingDefs/PCL10_"+name+".xml").getroot()
    assert len(defs)==2
    assert all(n.findtext("thingClass")=="PsycasterLevel10.Thing_AP14FloatingOrb" for n in defs)
for file,kind in [("AP2Support","stone"),("AP2Support","haemostasis"),("AP3Defense","fate"),("AP3Combat","ignite"),("AP3Combat","despair")]:
    assert '"'+kind+'");' in src(file) and "AP14WorldFx.Burst(" in src(file)
assert src("AP3Rework").count("visualTrail.Draw(")==2
assert "visualTrail.Draw(this,DrawPos,7,1.6f)" in src("AP4AdvancedCombat")
assert "SpawnCataclysmBeam(Map, Position)" in src("AP4AdvancedCombat")
print("AP14.7 visual contracts OK; rendering and save/load still require game test")

# AP14.27
assert 'case "PCL10_FireShieldHD": fireShield=h;' in p
assert 'hediffs.Contains(state.fireShield)' in p
assert 'DrawGround("Aura",at,1.85f,blue' in p
awaken=src("AP2Support").split("private static void Awaken(Pawn pawn)",1)[1].split("private static void",1)[0]
assert 'stunner?.Stunned == true' in awaken and 'stunner.StopStun()' in awaken
assert 'pawn.needs.rest.MaxLevel' in awaken and '"Anesthetic"' in awaken
