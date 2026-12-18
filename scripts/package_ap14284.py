"""Merge a compiled mod ZIP with verified textures from an installed mod ZIP.
Usage: python scripts/package_ap14284.py compiled.zip installed.zip new-output.zip [seals.zip]
Use --legacy-seals in place of seals.zip only for an explicitly labelled legacy variant.
The original archives are read-only. Run from the repository root.
"""
import hashlib, json, sys, zipfile
from pathlib import Path
from xml.etree import ElementTree as ET

ROOT = 'Psycaster-Lvl-10/'
def expected():
    entries = json.loads(Path('docs/AP9-Gizmo-SHA256.json').read_text())
    if len(entries) != 85:
        raise ValueError('Expected 85 ability icons')
    for manifest, prefix in [('AP14-WorldTexture-SHA256.txt', 'Textures/PCL10/World/'),
                             ('AP14.16-WeaponTexture-SHA256.txt', ''),
                             ('AP14.25-Seal.sha256', '')]:
        for line in Path('docs',manifest).read_text().splitlines():
            if not line.strip(): continue
            digest, name = line.split(None,1)
            key = prefix + name.strip()
            if key in entries or not key.startswith('Textures/') or '..' in key:
                raise ValueError(key)
            entries[key] = digest
    if len(entries) != 116:
        raise ValueError('Incomplete texture manifest')
    return entries

def assemble(build, installed, output, seals=None):
    seal_paths={line.split(None,1)[1].strip() for line in Path('docs/AP14.25-Seal.sha256').read_text().splitlines() if line.strip()}
    if len(seal_paths)!=3: raise ValueError('Seal manifest')
    substitutes={
        'MassReflectSeal.png':'Effects/EnergyRing.png',
        'KineticSeal.png':'Effects/ShieldField.png',
        'SkipSeal.png':'SkipScreen.png'
    }
    legacy = seals=='--legacy-seals'
    if seals and not legacy:
        with zipfile.ZipFile(seals) as extra:
            overlay={n:extra.read(ROOT+n) for n in seal_paths}
    else: overlay={}
    with zipfile.ZipFile(build) as src, zipfile.ZipFile(installed) as old:
        data = {}
        for n in src.namelist():
            if n.endswith('/'): continue
            if not n.startswith(ROOT) or '..' in n or n in data or '\\' in n:
                raise ValueError(n)
            data[n] = src.read(n)
            if n.endswith('.xml'): ET.fromstring(data[n])
        if not data[ROOT+'1.7/Assemblies/PsycasterLevel10.dll'].startswith(b'MZ'):
            raise ValueError('Missing DLL')
        errors=[]
        for path, digest in expected().items():
            key=ROOT+path
            if path in seal_paths and legacy:
                original='Textures/PCL10/World/'+substitutes[Path(path).name]
                if ROOT+original not in data:
                    errors.append('Missing legacy artwork: '+original)
                    continue
                data[key]=data[ROOT+original]
                digest=expected()[original]
            elif path in overlay:
                data[key]=overlay[path]
            if key not in data:
                matches=[n for n in old.namelist() if (n==path or n.endswith('/'+path)) and '__MACOSX/' not in n]
                if len(matches)!=1:
                    errors.append('Missing or ambiguous: '+path)
                    continue
                data[key]=old.read(matches[0])
            if hashlib.sha256(data[key]).hexdigest()!=digest:
                errors.append('Different hash: '+path)
        if errors: raise ValueError('\n'.join(errors))
    check(data)
    if legacy: print('Legacy artwork for the three seals, not the approved AP14.25 artwork')
    with zipfile.ZipFile(output,'x',zipfile.ZIP_DEFLATED) as out:
        for path in sorted(data): out.writestr(path,data[path])
    with zipfile.ZipFile(output) as out:
        if out.testzip() is not None or any(out.read(k)!=v for k,v in data.items()):
            raise ValueError('Output verification failed')
    print('Verified',len(data),'files including 116 textures')

def check(data):
    import struct, zlib
    def require(ok, label):
        if not ok: raise ValueError(label)
    require(len({n.casefold() for n in data})==len(data),'Duplicate path')
    require(sum(n.endswith('.png') for n in data)==116,'Texture count')
    abilities={}
    for n,b in data.items():
        if n.endswith('.png'):
            require(b[:8]==b'\x89PNG\r\n\x1a\n',n)
            i=8
            while i<len(b):
                end=i+12+struct.unpack_from('>I',b,i)[0]
                require(end<=len(b) and zlib.crc32(b[i+4:end-4])==struct.unpack_from('>I',b,end-4)[0],n)
                i=end
            require(b[-8:-4]==b'IEND',n)
        if '/Defs/' not in n or not n.endswith('.xml'): continue
        xml=ET.fromstring(b)
        for node in xml.findall('AbilityDef'):
            name=node.findtext('defName')
            require(name and name not in abilities,n)
            abilities[name]=node
        for tag in ('texPath','iconPath'):
            for node in xml.iter(tag):
                if (node.text or '').startswith('PCL10/'):
                    require(ROOT+'Textures/'+node.text+'.png' in data,node.text)
    require(len(abilities)==85,'Ability count')
    require(abilities['PCL10_Meteor'].findtext('hostile')=='true','Meteor')
    require(abilities['PCL10_BeastBond'].findtext('verbProperties/range')=='36','Beast bond')
    dll=data[ROOT+'1.7/Assemblies/PsycasterLevel10.dll']
    for name in ('BlockYield','HediffComp_BrokenArmor','LogEntry_PCL10Spell','StopStun','get_EffectComps'):
        require(name.encode() in dll,name)

if __name__=='__main__': assemble(*sys.argv[1:])
