#!/usr/bin/env python3
"""Generate 87 simple, reproducible, original RimWorld gizmo textures.

One visual vocabulary: transparent corners, dark rounded background,
a level-specific accent, a prominent semantic pictogram, and a tiny
ability abbreviation/index for disambiguation.  No copyrighted game
textures, fonts, icon packs, or external image downloads are used.

Usage: python3 scripts/generate_gizmos.py
Requires Pillow (installed by GitHub Actions before packaging).
"""
from collections import Counter
from pathlib import Path
import math
import re
import xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont

BASE = Path("1.7/Defs/AbilityDefs")
OUT = Path("Textures/PCL10/Abilities")
AA = 3
SIZE = 64
LEVEL_COLORS = {
    1:(81,197,221), 2:(70,155,238), 3:(65,203,170), 4:(142,203,106),
    5:(179,134,241), 6:(126,143,249), 7:(247,193,85),
    8:(255,152,85), 9:(241,102,121), 10:(249,225,164)
}
GROUPS = {
    "frost": "ColdOrb Frostbite",
    "fire": "WarmOrb Ignite FlameShot ThermalShock FireShield Firestorm ArchofireBeam ArchotechCataclysm",
    "heart": "Haemostasis HealingBoostI HealingBoostII DeepRegeneration HealingBloom HealingBloomAscended PsychicHealing PurgeBad Resurrect",
    "speed": "SpeedI SpeedII SpeedIII Phase Jitterskip",
    "shield": "FateWeaving FateWeavingGroup KineticShieldI KineticShieldII PsychicBarrier Skipscreen ComfortShield TranscendentCausality",
    "moon": "PsychicCalm Despair DespairPulse Wohnkomfort FullSupply Awaken",
    "books": "Guidance Learn SkillDrain",
    "work": "WorkFocusI WorkFocusII Brickgate EntropicMend",
    "lightning": "Stun StunPulse MassStun PsychicFeedback GammaRay EntropicFocus",
    "cloud": "InduceRain Extinguish",
    "eye": "Distortion Illusion MindControl",
    "trap": "Trapraise EmbedPsycast Entomb",
    "sword": "Skipblade Execute ExecutionRange ArmorBreak Strip",
    "gun": "Skiprifle Echo",
    "portal": "Timeshunt Portal PerfectSkip",
    "gravity": "MassBurden GravityPulse ReverseGravity",
    "meteor": "Dart Meteor",
    "cycle": "Graftskip OrganSkip ReverseTime Unmake",
    "battery": "VanometricCharge",
    "plant": "FertilitySkip",
    "paw": "BeastBond",
    "arrows": "Extend Multicast MassReflect",
    "star": "PotentialUnleashed",
    "drop": "Chemfuelskip",
    "skull": "Annihilate",
}
NAME_GROUP = {}
for group, names in GROUPS.items():
    for name in names.split():
        key = "PCL10_" + name
        assert key not in NAME_GROUP, f"Two glyph groups for {key}"
        NAME_GROUP[key] = group

ability_list = []
for path in sorted(BASE.glob("*.xml")):
    root = ET.parse(path).getroot()
    for element in root:
        if element.tag != "AbilityDef":
            continue
        name, level = element.findtext("defName"), int(element.findtext("level", "0"))
        if name and name.startswith("PCL10_"):
            assert 1 <= level <= 10, (name, level)
            icon_path = element.findtext("iconPath")
            assert icon_path == "PCL10/Abilities/" + name, (name, icon_path)
            ability_list.append((level, name))

assert len(ability_list) == 87, f"Expected exactly 87 original icons: {len(ability_list)}"
assert len(set(name for _, name in ability_list)) == 87, "Duplicate ability names"
missing = {name for _, name in ability_list} - set(NAME_GROUP)
extra = set(NAME_GROUP) - {name for _, name in ability_list}
assert not missing and not extra, f"Glyph mapping mismatch: missing={missing}, extra={extra}"

ability_list.sort()
by_level = Counter()
for level, _ in ability_list:
    by_level[level] += 1
assert by_level == {1:9, 2:10, 3:10, 4:10, 5:12, 6:10, 7:8, 8:8, 9:7, 10:3}

def U(v):
    return int(round(v * AA))

def font(size):
    for path in ("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
                 "/usr/share/fonts/truetype/liberation2/LiberationSans-Bold.ttf"):
        if Path(path).exists():
            return ImageFont.truetype(path, U(size))
    return ImageFont.load_default(size=U(size))

FONT_BIG = font(11)
FONT_SMALL = font(7)

def draw_glyph(d, glyph, a, white):
    # All geometry uses fixed 64px coordinates scaled for antialiasing.
    def line(points, fill=white, w=3):
        d.line([(U(x), U(y)) for x,y in points], fill=fill, width=U(w), joint="curve")
    def circle(x,y,r, outline=white, fill=None, w=3):
        d.ellipse((U(x-r),U(y-r),U(x+r),U(y+r)),
                  outline=outline, fill=fill, width=U(w))
    def box(x0,y0,x1,y1, fill=None, outline=white, radius=4, w=3):
        d.rounded_rectangle((U(x0),U(y0),U(x1),U(y1)),
                            radius=U(radius), fill=fill, outline=outline, width=U(w))
    def poly(pts, fill):
        d.polygon([(U(x),U(y)) for x,y in pts], fill=fill)
    if glyph == "fire":
        poly([(31,9),(38,19),(38,26),(44,22),(45,32),(39,40),(31,44),
              (23,39),(19,32),(25,23),(26,16)], white)
        poly([(32,27),(36,33),(34,40),(29,40),(27,36)], a)
    elif glyph == "frost":
        for ang in range(0,360,60):
            t=math.radians(ang); x=32+16*math.cos(t); y=28+16*math.sin(t)
            line([(32,28),(x,y)])
            for delta in (-5,5):
                xx=32+11*math.cos(t); yy=28+11*math.sin(t)
                q=t+math.pi/2
                line([(xx,yy),(xx+4*math.cos(q+delta/10), yy+4*math.sin(q+delta/10))],w=2)
        circle(32,28,3,a,a)
    elif glyph == "heart":
        circle(26,22,8,white,white,2); circle(38,22,8,white,white,2)
        poly([(19,23),(45,23),(44,31),(32,44),(20,31)],white)
        line([(32,20),(32,29),(26,29),(38,29)],a,w=2)
    elif glyph == "speed":
        for i in range(3):
            y=18+i*9
            line([(18,y),(38,y),(33,y-5)],w=3)
            line([(38,y),(33,y+5)],w=3)
    elif glyph == "shield":
        poly([(32,10),(47,16),(45,33),(32,45),(19,33),(17,16)],white)
        poly([(32,17),(40,21),(39,31),(32,39),(25,31),(24,21)],a)
    elif glyph == "moon":
        circle(32,28,16,white,white,2)
        circle(39,20,14,(15,22,35,255),(15,22,35,255),2)
        circle(19,18,3,a,a)
    elif glyph == "books":
        poly([(14,15),(30,17),(30,43),(14,39)],white)
        poly([(50,15),(34,17),(34,43),(50,39)],white)
        line([(32,18),(32,43)],a,2)
    elif glyph == "work":
        box(21,17,43,41,fill=white,radius=4)
        line([(26,17),(26,12),(38,12),(38,17)],w=3)
        line([(25,28),(39,28)],a,w=4)
    elif glyph == "lightning":
        poly([(33,8),(20,30),(31,30),(26,47),(45,22),(33,22)],white)
    elif glyph == "cloud":
        for x,y,r in [(24,29,9),(33,25,12),(41,30,8)]:
            circle(x,y,r,white,white,2)
        poly([(19,28),(45,28),(45,37),(19,37)],white)
        for x in (24,33,42):line([(x,40),(x-3,46)],a,w=2)
    elif glyph == "eye":
        poly([(12,28),(21,19),(32,16),(43,19),(52,28),(43,37),(32,40),(21,37)],white)
        circle(32,28,9,a,a)
        circle(32,28,4,white,white)
    elif glyph == "trap":
        box(17,17,47,42,fill=None,radius=3)
        line([(22,39),(42,20),(43,31)],w=3)
        line([(42,20),(30,20)],w=3)
        circle(24,33,4,a,a)
    elif glyph == "sword":
        poly([(38,10),(44,15),(30,32),(25,28)],white)
        line([(21,27),(32,38)],w=4)
        line([(20,37),(30,27)],a,w=3)
        circle(20,40,4,white,None,2)
    elif glyph == "gun":
        poly([(15,21),(42,21),(50,26),(50,30),(37,30),
              (33,42),(25,42),(28,30),(15,30)],white)
        line([(41,26),(48,26)],a,w=2)
    elif glyph == "portal":
        d.ellipse((U(16),U(11),U(48),U(45)),outline=white,width=U(4))
        d.ellipse((U(23),U(17),U(41),U(39)),outline=a,width=U(3))
        line([(27,28),(37,28)],a,2)
    elif glyph == "gravity":
        for r in (8,15,21):circle(32,28,r,white,None,2)
        circle(32,28,4,a,a)
        line([(18,28),(46,28)],a,2)
    elif glyph == "meteor":
        poly([(36,16),(44,19),(49,28),(46,35),(37,40),(28,36),(25,28)],white)
        line([(14,12),(26,22)],a,4)
        line([(13,20),(24,25)],a,3)
        line([(18,9),(29,21)],a,2)
    elif glyph == "cycle":
        circle(32,28,16,white,None,3)
        poly([(43,9),(48,22),(35,18)],white)
        poly([(21,47),(16,34),(29,38)],a)
    elif glyph == "battery":
        box(19,15,45,43,fill=None,radius=3)
        box(26,12,38,15,fill=white,radius=1)
        poly([(34,19),(26,32),(33,32),(30,40),(41,27),(34,27)],white)
    elif glyph == "paw":
        for x,y in [(19,19),(28,15),(38,15),(46,20)]:
            circle(x,y,4,white,white,2)
        d.ellipse((U(21),U(26),U(43),U(43)),fill=white)
        circle(32,34,4,a,a)
    elif glyph == "plant":
        line([(32,42),(32,22)],w=3)
        d.ellipse((U(15),U(16),U(33),U(29)),outline=white,fill=a,width=U(2))
        d.ellipse((U(31),U(14),U(49),U(27)),outline=white,fill=a,width=U(2))
        line([(22,43),(42,43)],w=3)
    elif glyph == "arrows":
        line([(16,20),(47,20),(39,13)],w=4)
        line([(47,20),(39,27)],w=4)
        line([(48,37),(17,37),(25,30)],fill=a,w=4)
        line([(17,37),(25,44)],fill=a,w=4)
    elif glyph == "star":
        pts=[]
        for i in range(10):
            ang=math.pi*1.5+i*math.pi/5
            r=21 if i%2==0 else 9
            pts.append((32+r*math.cos(ang),28+r*math.sin(ang)))
        poly(pts,white)
        circle(32,28,5,a,a)
    elif glyph == "drop":
        poly([(32,8),(20,27),(19,33),(23,41),(32,45),(41,41),(45,33),(44,27)],white)
        circle(32,32,8,a,a)
    elif glyph == "skull":
        circle(32,24,17,white,white)
        box(24,32,40,45,fill=white,radius=3)
        for x in (26,38):circle(x,26,4,a,a)
        line([(29,38),(29,44)],a,2);line([(35,38),(35,44)],a,2)
    else:
        circle(32,28,15,a,white)

def abbr(name):
    raw=name.replace("PCL10_","")
    words=re.findall(r"[A-Z][a-z]+|[A-Z]+(?![a-z])|[0-9]+",raw)
    if len(words)>=2:
        code=words[0][0]+words[1][0]
    else:
        code=(raw[:2] if len(raw)>1 else raw)
    return code.upper()

OUT.mkdir(parents=True,exist_ok=True)
counts=Counter()
for level,name in ability_list:
    counts[level] += 1
    accent=LEVEL_COLORS[level]
    tint=(*accent,255)
    white=(242,246,255,255)
    canvas=Image.new("RGBA",(SIZE*AA,SIZE*AA),(0,0,0,0))
    d=ImageDraw.Draw(canvas)
    d.rounded_rectangle((U(2),U(2),U(62),U(62)), radius=U(10),
                        fill=(12,18,31,255),outline=tint,width=U(2))
    d.ellipse((U(10),U(7),U(54),U(48)),fill=(21,32,48,255))
    draw_glyph(d,NAME_GROUP[name],tint,white)
    d.line([(U(10),U(49)),(U(54),U(49))],fill=(*accent,190),width=U(1))
    d.text((U(12),U(51)),abbr(name),font=FONT_BIG,fill=white)
    label=f"{counts[level]:02}"
    d.text((U(44),U(53)),label,font=FONT_SMALL,fill=tint)
    canvas=canvas.resize((SIZE,SIZE),Image.Resampling.LANCZOS)
    canvas.save(OUT/(name+".png"),optimize=True)

files=sorted(OUT.glob("PCL10_*.png"))
assert len(files)==87, f"Wrong icon count: {len(files)}"
for png in files:
    assert png.stat().st_size>100, png
print(f"Generated and validated {len(files)} unique 64×64 RGBA PNG gizmo icons.")
