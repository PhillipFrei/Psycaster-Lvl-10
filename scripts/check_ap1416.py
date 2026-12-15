"""Check visual-only weapon source and approved texture overlay.
CI verifies source and manifest; --overlay verifies all two actual PNGs in
the completed install ZIP. The existing AP14.8 check covers the 26 world PNGs.
"""
import argparse,hashlib,struct,zipfile,zlib
from pathlib import Path
p=argparse.ArgumentParser()
p.add_argument("--overlay",type=Path)
args=p.parse_args()
root=Path("1.7/Source")
s=(root/"PCL10_AP1416WeaponVisual.cs").read_text()
manifest={}
for line in Path("docs/AP14.16-WeaponTexture-SHA256.txt").read_text().splitlines():
    digest,path=line.split(None,1)
    assert len(digest)==64 and path not in manifest
    manifest[path]=digest
assert set(manifest)=={"Textures/PCL10/Weapons/SkipBlade.png","Textures/PCL10/Weapons/SkipRifle.png"}
for name in manifest:
    assert '"'+name.removeprefix("Textures/").removesuffix(".png")+'"' in s
assert 'GameComponent_AP1413Temporary.IsConjuredWeapon(thing,blade)' in s
assert 'nameof(Thing.Graphic),MethodType.Getter' in s
assert 'nameof(Thing.UIIconOverride),MethodType.Getter' in s
assert 'original.drawSize,Color.white,Color.white,original.data' in s
assert 'ShaderDatabase.Cutout' in s and 'return original;' in s
assert 'failed=true;' in s and 'BaseContent.BadTex' in s
assert "DamageInfo" not in s and "Scribe_Values" not in s and "ThingDefOf" not in s
assert "blade ? \"MeleeWeapon_PlasmaSword\" : \"Gun_ChargeRifle\"" in (root/"PCL10_AP4WeaponsMeta.cs").read_text()
print("AP14.16: two per-instance graphic/icon paths, native fallback and existing tracker confirmed")
if args.overlay:
    with zipfile.ZipFile(args.overlay) as z:
        assert z.testzip() is None
        found={n.removeprefix("Psycaster-Lvl-10/"):n for n in z.namelist()
               if "/PCL10/Weapons/" in n and n.endswith(".png")}
        assert set(found)==set(manifest)
        for name,digest in manifest.items():
            b=z.read(found[name])
            assert hashlib.sha256(b).hexdigest()==digest,name
            assert b[:8]==b"\x89PNG\r\n\x1a\n" and struct.unpack(">IIBB",b[16:26])==(256,256,8,6),name
            pos=8
            while pos<len(b):
                n=struct.unpack_from(">I",b,pos)[0];end=pos+12+n
                assert end<=len(b)
                assert zlib.crc32(b[pos+4:end-4])==struct.unpack_from(">I",b,end-4)[0]
                pos=end
            assert pos==len(b)
    print("AP14.16: two approved 256x256 RGBA weapon PNGs, exact hashes and chunk CRCs verified")
else:
    print("AP14.16: weapon artwork external; final ZIP MUST pass --overlay")


# AP14.22.1: inventory delivery, scope of scaling and approved original costs.
import xml.etree.ElementTree as ET
abilities = {n.findtext("defName"):n for n in ET.parse("1.7/Defs/AbilityDefs/PCL10_AP4Abilities.xml").getroot().findall("AbilityDef")}
blade = abilities["PCL10_Skipblade"]
for key,value in (("level","5"),("targetRequired","true"),("cooldownTicksRange","60000"),
                  ("./statBases/Ability_EntropyGain","30"),("./statBases/Ability_PsyfocusCost","0.2"),
                  ("./verbProperties/range","20"),("./verbProperties/warmupTime","0.75"),
                  ("./verbProperties/targetParams/canTargetSelf","true"),
                  ("./verbProperties/targetParams/canTargetPawns","true"),
                  ("./verbProperties/targetParams/canTargetAnimals","false"),
                  ("./verbProperties/targetParams/canTargetMechs","false"),
                  ("./verbProperties/targetParams/canTargetBuildings","false"),
                  ("./verbProperties/targetParams/canTargetLocations","false")):
    assert blade.findtext(key) == value, key
weapons = (root/"PCL10_AP4WeaponsMeta.cs").read_text()
guard = weapons.split("internal static bool CanSummonBlade",1)[1].split("public static void Summon",1)[0]
for contract in ("caster.Spawned","!caster.Dead","recipient.Spawned","!recipient.Dead",
                 "recipient.Map == caster.Map","!recipient.RaceProps.Animal","!recipient.RaceProps.IsMechanoid",
                 "recipient.equipment != null","recipient.inventory?.innerContainer != null"):
    assert contract in guard,contract
assert "DistanceTo(" not in guard and "Faction" not in guard
summon = weapons.split("public static void Summon",1)[1].split("public static void OrganSkip",1)[0]
delivery = summon.split("if (blade)\n",1)[1].split("// Skiprifle retains",1)[0]
assert "if (blade && !CanSummonBlade(caster, recipient)) return;" in summon
assert delivery.index("GameComponent_AP1413Temporary.Register(summoned, Find.TickManager.TicksGame + 60000)") < delivery.index("recipient.inventory.innerContainer.TryAdd(summoned, false)")
assert "IsConjuredWeapon(summoned, true)" in delivery
assert "if (!added && !summoned.Destroyed) summoned.Destroy(DestroyMode.Vanish);" in delivery
assert "GenPlace" not in delivery and ".equipment." not in delivery
assert "GenPlace.TryPlaceThing(summoned, caster.Position, map, ThingPlaceMode.Near)" in summon
dispatch = (root/"PCL10_AP4Effects.cs").read_text()
assert '"summonblade" => AP4WeaponsMeta.CanSummonBlade(caster, pawn)' in dispatch
assert 'case "summonblade": AP4WeaponsMeta.Summon(caster, true, target.Thing as Pawn);' in dispatch
assert 'case "summonrifle": AP4WeaponsMeta.Summon(caster, false);' in dispatch
scaling = (root/"PCL10_AP1414WeaponScaling.cs").read_text()
blade_scale = scaling.split("internal static class Patch_AP1414Blade",1)[1].split("public sealed class GameComponent_AP1414ProjectileScaling",1)[0]
for contract in ("__instance.CasterPawn","IsConjuredWeapon(__instance.EquipmentSource,true)",
                 "pawn.GetStatValue(StatDefOf.PsychicSensitivity)",
                 "float amount=50f*sensitivity*(melee==null?1f:pawn.GetStatValue(melee));",
                 "if(first) {hit.SetAmount(amount);first=false;}"):
    assert contract in blade_scale,contract
print("AP14.22.1: targeted inventory-only Skipblade, 50 HP primary baseline and original temporary-weapon guards verified")
