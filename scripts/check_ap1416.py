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
assert "blade ? \"PCL10_ConjuredBlade\" : \"PCL10_ConjuredRifle\"" in (root/"PCL10_AP4WeaponsMeta.cs").read_text()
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


# AP14.22.2: independently defined, inventory-delivered weapons.
import xml.etree.ElementTree as ET
abilities = {n.findtext("defName"):n for n in ET.parse("1.7/Defs/AbilityDefs/PCL10_AP4Abilities.xml").getroot().findall("AbilityDef")}
for name,level,heat,focus in (("PCL10_Skipblade","5","30","0.2"),("PCL10_Skiprifle","6","38","0.24")):
    ability = abilities[name]
    for key,value in (("level",level),("targetRequired","true"),("cooldownTicksRange","60000"),
                      ("./statBases/Ability_EntropyGain",heat),("./statBases/Ability_PsyfocusCost",focus),
                      ("./verbProperties/range","20"),("./verbProperties/warmupTime","0.75"),
                      ("./verbProperties/targetParams/canTargetSelf","true"),
                      ("./verbProperties/targetParams/canTargetPawns","true"),
                      ("./verbProperties/targetParams/canTargetAnimals","false"),
                      ("./verbProperties/targetParams/canTargetMechs","false"),
                      ("./verbProperties/targetParams/canTargetBuildings","false"),
                      ("./verbProperties/targetParams/canTargetLocations","false")):
        assert ability.findtext(key) == value, (name,key)

defs = ET.parse("1.7/Defs/ThingDefs/PCL10_AP1422ConjuredWeapons.xml").getroot()
base = defs.find("ThingDef[@Name='PCL10_ConjuredWeaponBase']")
assert base.attrib["ParentName"] == "BaseWeapon"
for key,value in (("statBases/Mass","0.01"),("tradeability","None"),("smeltable","false"),("destroyOnDrop","false")):
    assert base.findtext(key)==value,key
things = {n.findtext("defName"):n for n in defs.findall("ThingDef") if n.find("defName") is not None}
blade, rifle, shot = (things[k] for k in ("PCL10_ConjuredBlade","PCL10_ConjuredRifle","PCL10_ConjuredRifleShot"))
for thing, path, power, cooldown in ((blade,"SkipBlade","50","1"),(rifle,"SkipRifle","10","1.5")):
    assert thing.attrib["ParentName"] == "PCL10_ConjuredWeaponBase"
    assert thing.findtext("graphicData/texPath")=="PCL10/Weapons/"+path
    assert thing.findtext("tools/li/power")==power
    assert thing.findtext("tools/li/armorPenetration")=="5"
    assert thing.findtext("tools/li/cooldownTime")==cooldown
    assert thing.find("recipeMaker") is None and thing.find("weaponTags") is None
assert rifle.findtext("statBases/RangedWeapon_Cooldown")=="0.3"
for key,value in (("verbClass","Verb_Shoot"),("burstShotCount","3"),("ticksBetweenBurstShots","4"),("range","34"),("warmupTime","2"),("defaultProjectile","PCL10_ConjuredRifleShot")):
    assert rifle.findtext("verbs/li/"+key)==value,key
for key,value in (("damageAmountBase","10"),("armorPenetrationBase","2.35"),("speed","110"),("stoppingPower","0.5")):
    assert shot.findtext("projectile/"+key)==value,key
weapons = (root/"PCL10_AP4WeaponsMeta.cs").read_text()
guard = weapons.split("internal static bool CanSummonWeapon",1)[1].split("public static void Summon",1)[0]
for contract in ("caster.Spawned","!caster.Dead","recipient.Spawned","!recipient.Dead",
                 "recipient.Map == caster.Map","!recipient.RaceProps.Animal","!recipient.RaceProps.IsMechanoid",
                 "recipient.equipment != null","recipient.inventory?.innerContainer != null"):
    assert contract in guard,contract
assert "DistanceTo(" not in guard and "Faction" not in guard
summon = weapons.split("public static void Summon",1)[1].split("public static void OrganSkip",1)[0]
assert "if (!CanSummonWeapon(caster, recipient)) return;" in summon
assert summon.index("GameComponent_AP1413Temporary.Register(summoned, Find.TickManager.TicksGame + 60000)") < summon.index("recipient.inventory.innerContainer.TryAdd(summoned, false)")
assert "IsConjuredWeapon(summoned, blade)" in summon
assert "if (!added && !summoned.Destroyed) summoned.Destroy(DestroyMode.Vanish);" in summon
assert "GenPlace" not in summon and ".equipment." not in summon
dispatch = (root/"PCL10_AP4Effects.cs").read_text()
assert '"summonblade" or "summonrifle" => AP4WeaponsMeta.CanSummonWeapon(caster, pawn)' in dispatch
assert 'case "summonblade": AP4WeaponsMeta.Summon(caster, true, target.Thing as Pawn);' in dispatch
assert 'case "summonrifle": AP4WeaponsMeta.Summon(caster, false, target.Thing as Pawn);' in dispatch
scaling = (root/"PCL10_AP1414WeaponScaling.cs").read_text()
for contract in ("__instance.CasterPawn","IsConjuredWeapon(weapon,true)","IsConjuredWeapon(weapon,false)",
                 "pawn.GetStatValue(StatDefOf.PsychicSensitivity)",
                 "(blade?50f:10f)*sensitivity","ScalePrimary(__result,amount,5f*sensitivity)",
                 "Armor(ref hit)=penetration", "hit.SetAmount(amount)",
                 "nameof(Projectile.DamageAmount)","nameof(Projectile.ArmorPenetration)",
                 "GameComponent_AP1414ProjectileScaling.Record(__instance",
                 "Mathf.RoundToInt(__result*factor)", "Math.Max(0f,__result*factor)"):
    assert contract in scaling,contract
safety = (root/"PCL10_AP1413Safety.cs").read_text()
assert 'name is "PCL10_ConjuredBlade" or "MeleeWeapon_PlasmaSword" or "MeleeWeapon_Gladius"' in safety
assert 'name is "PCL10_ConjuredRifle" or "Gun_ChargeRifle" or "Gun_AssaultRifle"' in safety
for lang in ("English","German"):
    keys = ET.parse(f"Languages/{lang}/Keyed/PCL10_AP1413.xml").getroot()
    for weapon in ("Skipblade","Skiprifle"):
        for result in ("Success","Failed"):
            assert keys.findtext("PCL10_"+weapon+"Inventory"+result)
print("AP14.22.2: both inventory deliveries, fixed three-shot burst, damage and penetration baselines, scaling and legacy guards verified")
