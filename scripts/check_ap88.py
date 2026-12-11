from pathlib import Path
import xml.etree.ElementTree as ET
from collections import Counter
defs = {x.findtext("defName"): x for p in Path("1.7/Defs").rglob("*.xml") for x in ET.parse(p).getroot() if x.findtext("defName")}
a = {k:v for k,v in defs.items() if v.tag == "AbilityDef" and k.startswith("PCL10_")}
assert Counter(int(v.findtext("level")) for v in a.values()) == {1:9,2:9,3:10,4:10,5:9,6:9,7:9,8:8,9:7,10:5}
for name, temp in [("FrostOrb", "-20"), ("EmberOrb", "100")]:
    d=a["PCL10_"+name]
    for k,v in {"level":"4","statBases/Ability_PsyfocusCost":"0.14","statBases/Ability_EntropyGain":"50","verbProperties/range":"20","verbProperties/warmupTime":"0.5","cooldownTicksRange":"6000"}.items():
        assert d.findtext(k)==v, (name,k)
    t=defs[d.findtext("comps/li/spawnDef")]
    assert t.findtext("comps/li/targetTemperature")==temp
    assert t.findtext("comps/li/durationTicks")=="180000"
for name,lv,focus,heat,cd in [("Timeshunt","9","0.28","40","120000"),("PerfectSkip","10","0.38","48","60000"),("Phase","5","0.16","25","5000"),("Phasing","10","0.75","90","60000")]:
    d=a["PCL10_"+name]
    assert [d.findtext(k) for k in ["level","statBases/Ability_PsyfocusCost","statBases/Ability_EntropyGain","cooldownTicksRange"]]==[lv,focus,heat,cd],name
p=a["PCL10_Phasing"]
assert p.findtext("statBases/Ability_Duration")=="1000"
assert p.findtext("verbProperties/range")=="0" and p.findtext("targetRequired")=="false"
assert p.find("comps/li/durationMultiplier") is None
h=defs[p.findtext("comps/li/hediffDef")]
assert h.findtext("comps/li[@Class='HediffCompProperties_Disappears']/disappearsAfterTicks")=="60000"
assert any(x.findtext("compClass")=="VEF.Hediffs.HediffComp_Phasing" for x in h.findall("comps/li"))
about=ET.parse("About/About.xml").getroot()
assert "OskarPotocki.VanillaFactionsExpanded.Core" in [n.text for n in about.findall("modDependencies/li/packageId")]
print("AP8.8: 85 abilities, new temperature/Phasing values and VEF dependency verified.")
