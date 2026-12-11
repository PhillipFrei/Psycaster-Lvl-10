#!/usr/bin/env python3
"""Generate 85 active, original, reproducible, original RimWorld gizmo textures.

One visual vocabulary: transparent corners, dark rounded background,
a level-specific accent, a prominent semantic pictogram, and a tiny
ability abbreviation/index for disambiguation.  No copyrighted game
textures, fonts, icon packs, or external image downloads are used.

Usage: python3 scripts/generate_gizmos.py
Requires Pillow (installed by GitHub Actions before packaging).
"""
raise SystemExit("Disabled: approved AP9 images are immutable. Run scripts/check_ap10.py instead.")

from collections import Counter
from pathlib import Path
import math
import re
import xml.etree.ElementTree as ET
from PIL import Image, ImageDraw, ImageFont

BASE = Path("1.7/Defs/AbilityDefs")
OUT = Path("Textures/PCL10/Abilities")
AA = 4
SIZE = 64
# Level progression: turquoise -> blue -> indigo -> lavender ->
# lilac -> violet -> magenta -> rose -> red -> light gold. No green.
# All frames, including future approved hand-painted art, use this palette.
LEVEL_COLORS = {
    1:(81,197,221),    # #51C5DD Türkis
    2:(70,155,238),    # #469BEE Blau
    3:(93,105,215),    # #5D69D7 Indigo
    4:(142,128,232),   # #8E80E8 Lavendel
    5:(179,134,241),   # #B386F1 Flieder
    6:(166,99,217),    # #A663D9 Violett
    7:(206,88,193),    # #CE58C1 Magenta
    8:(232,124,150),   # #E87C96 Rosé
    9:(236,82,96),     # #EC5260 Rot
    10:(249,225,164),  # #F9E1A4 Hellgold
}
# Every ability has a distinct, hand-composed central silhouette.
# Frame, level colors, glyph dimensions and lower caption remain unchanged.
from gizmo_symbols import draw_glyph, MOTIF_NAMES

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

assert len(ability_list) == 85, f"Expected exactly 85 active icons: {len(ability_list)}"
assert len(set(name for _, name in ability_list)) == 85, "Duplicate ability names"
names_from_defs = {name.removeprefix("PCL10_") for _, name in ability_list}
missing = names_from_defs - MOTIF_NAMES
extra = MOTIF_NAMES - names_from_defs
assert not missing and not extra, f"85 unique glyph designs required: missing={missing}, extra={extra}"

ability_list.sort()
by_level = Counter()
for level, _ in ability_list:
    by_level[level] += 1
assert by_level == {1:9, 2:9, 3:10, 4:10, 5:9, 6:9, 7:9, 8:8, 9:7, 10:5}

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
silhouette_hashes = set()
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

    # Each bespoke pictogram has different native proportions. Render it on
    # a separate transparent layer, then fit its actual drawn bounds into
    # exactly the same visual safe area. No stretching, redesign or clipping.
    glyph=Image.new("RGBA", (SIZE*AA,SIZE*AA), (0,0,0,0))
    draw_glyph(ImageDraw.Draw(glyph),name.removeprefix("PCL10_"),tint,white)
    bbox=glyph.getbbox()
    assert bbox is not None, f"Empty gizmo: {name}"
    region=glyph.crop(bbox)
    w,h=region.size
    target_w,target_h=U(38),U(34)
    # Do not enlarge fine details excessively: limit upscale to 22%.
    factor=min(target_w/w,target_h/h,1.22)
    newsize=(max(1,round(w*factor)),max(1,round(h*factor)))
    if region.size != newsize:
        region=region.resize(newsize, Image.Resampling.LANCZOS)
    x=round(U(32)-newsize[0]/2)
    y=round(U(27)-newsize[1]/2)
    assert x>=U(11) and x+newsize[0]<=U(53), (name,x,newsize)
    assert y>=U(9) and y+newsize[1]<=U(46), (name,y,newsize)
    glyph=Image.new("RGBA",(SIZE*AA,SIZE*AA),(0,0,0,0))
    glyph.paste(region,(x,y))
    canvas=Image.alpha_composite(canvas,glyph)
    d=ImageDraw.Draw(canvas)

    # Validate that the bright central silhouettes differ, independent
    # of color, frames, labels, and per-level numbering.
    image_core=canvas.crop((U(10),U(8),U(54),U(47)))
    shape=bytes(1 if r>225 and g>225 and b>225 else 0
                for r,g,b,alpha in image_core.getdata())
    assert shape not in silhouette_hashes, f"Repeated pictogram: {name}"
    silhouette_hashes.add(shape)
    d.line([(U(10),U(49)),(U(54),U(49))],fill=(*accent,190),width=U(1))
    d.text((U(12),U(51)),abbr(name),font=FONT_BIG,fill=white)
    label=f"{counts[level]:02}"
    d.text((U(44),U(53)),label,font=FONT_SMALL,fill=tint)
    canvas=canvas.resize((SIZE,SIZE),Image.Resampling.LANCZOS)
    canvas.save(OUT/(name+".png"),optimize=True)

files=sorted(OUT.glob("PCL10_*.png"))
assert len(files)==85, f"Wrong icon count: {len(files)}"
for png in files:
    assert png.stat().st_size>100, png
assert len(silhouette_hashes) == 85, f"Not all 85 silhouettes are unique: {len(silhouette_hashes)}"
print(f"Generated and validated {len(files)} refined 64×64 RGBA PNG gizmos; "
      f"{len(silhouette_hashes)} distinct, color-independent central silhouettes.")
