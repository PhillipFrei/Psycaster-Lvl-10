"""Merge a compiled mod ZIP with verified textures from an installed mod ZIP.
Usage: python scripts/package_ap14284.py compiled.zip installed.zip new-output.zip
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

def assemble(build, installed, output):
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
            if key not in data:
                matches=[n for n in old.namelist() if (n==path or n.endswith('/'+path)) and '__MACOSX/' not in n]
                if len(matches)!=1:
                    errors.append('Missing or ambiguous: '+path)
                    continue
                data[key]=old.read(matches[0])
            if hashlib.sha256(data[key]).hexdigest()!=digest:
                errors.append('Different hash: '+path)
        if errors: raise ValueError('\n'.join(errors))
    with zipfile.ZipFile(output,'x',zipfile.ZIP_DEFLATED) as out:
        for path in sorted(data): out.writestr(path,data[path])
    with zipfile.ZipFile(output) as out:
        if out.testzip() is not None or any(out.read(k)!=v for k,v in data.items()):
            raise ValueError('Output verification failed')
    print('Verified',len(data),'files including 116 textures')

if __name__=='__main__': assemble(*sys.argv[1:])
