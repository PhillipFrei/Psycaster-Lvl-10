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
