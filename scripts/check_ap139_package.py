#!/usr/bin/env python3
"""Verify the actual installable ZIP against its exact Git source snapshot."""
import hashlib, json, os, struct, zipfile
from pathlib import Path, PurePosixPath
import xml.etree.ElementTree as ET

def sha(b):
    return hashlib.sha256(b).hexdigest()

mod = Path("Psycaster-Lvl-10-RW1.7-preview.zip")
src = Path("Psycaster-Lvl-10-GitHub-Source.zip")
prefix = "Psycaster-Lvl-10/"
allowed = ("About/", "1.7/Defs/", "1.7/Patches/", "Languages/", "Textures/")
assemblies = {"1.7/Assemblies/PsycasterLevel10.dll", "1.7/Assemblies/PsycasterLevel10.pdb"}
with zipfile.ZipFile(mod) as m, zipfile.ZipFile(src) as s:
    assert m.testzip() is None and s.testzip() is None
    assert s.comment.decode() == os.environ["GITHUB_SHA"]
    for z in (m,s):
        names = z.namelist()
        assert len(names) == len(set(names))
        assert all(not PurePosixPath(n).is_absolute() and ".." not in PurePosixPath(n).parts for n in names)
    assert all(n.startswith(prefix) for n in m.namelist())
    install = {n[len(prefix):] for n in m.namelist() if not n.endswith("/")}
    expected = {n for n in s.namelist() if not n.endswith("/") and n.startswith(allowed)}
    assert install == expected | assemblies, (install-expected-assemblies, expected-install)
    for n in expected:
        data = m.read(prefix+n)
        assert data == s.read(n), n
        if n.endswith(".xml"):
            ET.fromstring(data)
    for n in assemblies:
        assert m.read(prefix+n) == Path(n).read_bytes(), n
    assert m.read(prefix+"1.7/Assemblies/PsycasterLevel10.dll")[:2] == b"MZ"
    assert ET.fromstring(m.read(prefix+"About/About.xml")).findtext("packageId") == "phillipfrei.psycasterlvl10"
    raw = s.read("docs/AP9-Gizmo-SHA256.json")
    assert sha(raw) == "fc8a7e32d86c4442dff503ab1a3308ce47196efeb6c68846f6756497dc8f1920"
    manifest = json.loads(raw)
    assert len(manifest) == 85
    assert {n for n in install if n.startswith("Textures/PCL10/Abilities/") and n.endswith(".png")} == set(manifest)
    for n, digest in manifest.items():
        b = m.read(prefix+n)
        assert sha(b) == digest and struct.unpack(">II", b[16:24]) == (64,64), n
    print("AP13.9: ZIP CRCs, source commit, exact packaged files, XML, approved 85 PNG hashes/dimensions and DLL/PDB verified")
    print("Install files:",len(install),"Source files:",sum(not n.endswith("/") for n in s.namelist()))
    print("Mod DLL SHA256:",sha(m.read(prefix+"1.7/Assemblies/PsycasterLevel10.dll")))
print("Install ZIP SHA256:", sha(mod.read_bytes()))
print("Source ZIP SHA256:", sha(src.read_bytes()))
