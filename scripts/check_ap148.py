"""AP14.8 source and overlay verification. No runtime claims.
Run without args in GitHub CI; --overlay accepts the exact B292 source/install
ZIP or a standalone graphics ZIP and verifies each of the 26 actual PNGs.
"""
import argparse, hashlib, json, re, struct, zipfile, zlib
from pathlib import Path, PurePosixPath
import xml.etree.ElementTree as ET

def sha(b): return hashlib.sha256(b).hexdigest()
def fail(message): raise AssertionError(message)
def read(p): return Path(p).read_text(encoding="utf-8-sig")
def xml(p): return ET.parse(p).getroot()
def png(b, name):
    assert b[:8]==b"\x89PNG\r\n\x1a\n",name
    pos=8; chunks=[]
    while pos<len(b):
        size=struct.unpack_from(">I",b,pos)[0]
        end=pos+12+size
        assert end<=len(b),name
        typ=b[pos+4:pos+8]; data=b[pos+8:pos+8+size]
        assert zlib.crc32(typ+data)==struct.unpack_from(">I",b,pos+8+size)[0],name
        chunks.append((typ,data));pos=end
        if typ==b"IEND": break
    assert pos==len(b) and chunks[0][0]==b"IHDR" and chunks[-1][0]==b"IEND",name
    w,h,depth,color,_,_,interlace=struct.unpack(">IIBBBBB",chunks[0][1])
    assert w==h and w in (64,128,256,512) and depth==8 and color==6 and interlace==0,name
    raw=zlib.decompress(b"".join(d for t,d in chunks if t==b"IDAT"))
    assert len(raw)==h*(w*4+1),name

parser=argparse.ArgumentParser()
parser.add_argument("--overlay",type=Path)
args=parser.parse_args()
abilities={}
for p in Path("1.7/Defs/AbilityDefs").glob("*.xml"):
    for n in xml(p).findall("AbilityDef"):
        name=n.findtext("defName")
        if name and name.startswith("PCL10_"):
            assert name not in abilities,name
            assert n.findtext("label") and n.findtext("description"),name
            abilities[name]=n
assert len(abilities)==85
de={}
for p in Path("Languages/German/DefInjected/AbilityDef").glob("*.xml"):
    for n in xml(p):
        assert n.tag not in de,n.tag
        de[n.tag]=n.text
for name in abilities:
    assert de.get(name+".label") and de.get(name+".description"),name
icons=json.loads(read("docs/AP9-Gizmo-SHA256.json"))
assert len(icons)==85
for n in abilities.values():
    path="Textures/"+n.findtext("iconPath")+".png"
    assert path in icons and sha(Path(path).read_bytes())==icons[path],path
manifest={}
for line in read("docs/AP14-WorldTexture-SHA256.txt").splitlines():
    if not line.strip():continue
    digest,name=line.split(None,1)
    assert re.fullmatch("[0-9a-f]{64}",digest) and name not in manifest
    assert not PurePosixPath(name).is_absolute() and ".." not in PurePosixPath(name).parts
    manifest[name]=digest
assert len(manifest)==26
main={n for n in manifest if not n.startswith("Effects/")}
effects={n for n in manifest if n.startswith("Effects/")}
assert len(main)==15 and len(effects)==11
references=[]
for p in Path("1.7/Defs/ThingDefs").glob("*.xml"):
    for node in xml(p).iter("texPath"):
        if (node.text or "").startswith("PCL10/World/"):
            references.append(node.text.removeprefix("PCL10/World/")+".png")
assert len(references)==15 and set(references)==(main-{"SkipScreen.png"})|{"Effects/SkipSeal.png"}
allvisual=read("1.7/Source/PCL10_AP14WorldVisual.cs")+read("1.7/Source/PCL10_AP147PawnVisual.cs")
for effect in effects:
    # Spark/Trail and conditional masks are also checked.
    assert '"'+Path(effect).stem+'"' in allvisual,effect
assert "MaxOverlayDrawsPerFrame = 384" in allvisual
assert "CurrentViewRect.ExpandedBy" in allvisual
assert "rendererFailed = true" in allvisual
assert "sampleCell.Fogged(thing.Map)" in allvisual
assert "parent is Thing_AP14FloatingOrb" in allvisual
for field,file in [
    ("PCL10_thermalOrbAge","AP2Support"),("PCL10_fateChargesLeft","AP3Defense"),
    ("PCL10_screenAge","AP3Defense"),("PCL10_dartCaster","AP3Rework"),
    ("PCL10_stasisPawn","AP4TimeAndPawns"),("PCL10_portalLinked","AP4TimeAndPawns"),
    ("PCL10_gravityAge","AP4AdvancedCombat"),("PCL10_gravityDone","AP4AdvancedCombat"),
    ("PCL10_beastControllingFaction","AP2BeastBond"),("PCL10_controlOriginal","AP4TimeAndPawns")]:
    assert field in read("1.7/Source/PCL10_"+file+".cs"),field
assert "ref float __result" in read("1.7/Source/PCL10_AP2Support.cs")
assert "canHaveFaction" not in read("1.7/Defs/ThingDefs/PCL10_AP5Splinter.xml")
assert xml("About/About.xml").findtext("packageId")=="phillipfrei.psycasterlvl10"
print("AP14.8: 85 DE/EN labels/descriptions and exact approved icon hashes; 15 texture paths, 11 mask names; save keys and render guards OK")
if args.overlay:
    with zipfile.ZipFile(args.overlay) as z:
        assert z.testzip() is None
        found={}
        for n in z.namelist():
            if "/World/" not in n or not n.endswith(".png"): continue
            short=n.split("/World/",1)[1]
            assert short not in found,short
            found[short]=n
        assert set(found)==set(manifest),(set(manifest)-set(found),set(found)-set(manifest))
        for name,digest in manifest.items():
            b=z.read(found[name])
            assert sha(b)==digest,"Incorrect texture version: "+name
            png(b,name)
    print("AP14.8: overlay ZIP CRCs, 26 PNG SHA256 hashes, RGBA headers and IDAT streams OK")
else:
    print("AP14.8: external overlay not present in Git; final package MUST pass --overlay")
