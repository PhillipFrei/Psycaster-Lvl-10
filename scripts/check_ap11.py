"""Optional AI bridge source/definition contracts; not a runtime test."""
from pathlib import Path
import re, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
src=(root/'1.7/Source/PCL10_AP11OptionalAI.cs').read_text()
defs={d.findtext('defName'):d for p in (root/'1.7/Defs/AbilityDefs').glob('*.xml') for d in ET.parse(p).getroot() if d.tag=='AbilityDef'}
assert len(defs)==85
about=ET.parse(root/'About/About.xml').getroot()
assert not any((d.text or '').lower()=='metalocif.aipsycasts' for d in about.findall('modDependencies/li/packageId'))
assert 'metalocif.aipsycasts' in [(d.text or '').lower() for d in about.findall('loadAfter/li')]
assert 'ModsConfig.IsActive(ForeignPackage)' in src
assert 'enabled.TryGetValue(d.defName, out bool yes) && yes' in src
assert 'new[] { typeof(Pawn), typeof(Thing) }' in src
assert 'nameof(ReplaceForeignTranspiler)' in src and 'nameof(VerifiedSelfTranspiler)' in src
assert 'OpCodes.Ldarg_1' not in src
assert 'a.AICanTargetNow(target)' in src and 'a.verb.CanHitTarget(target)' in src
assert 'TranscendGate.PermitCount++' in src and 'finally { TranscendGate.PermitCount--; }' in src
names=set()
for field in ('Enemy','EnemyArea','Healing','Protection','Other'):
 body=re.search(r'\b'+field+r'\s*=\s*new\(StringComparer.Ordinal\)\s*\{(.*?)\};',src,re.S)[1]
 if field in ('Enemy','Other'): keys=re.findall(r'"([^"]+)"',body)
 else: keys=re.findall(r'\["([^"]+)"\]\s*=',body)
 assert not names.intersection(keys)
 names.update(keys)
assert all('PCL10_'+key in defs for key in names)
assert all(any(int(defs['PCL10_'+key].findtext('level'))==level for key in names) for level in range(1,11))
for required in ('Phasing','FrostOrb','EmberOrb','Timeshunt','ExecutionRange','TranscendentCausality'):
 assert required in names
for excluded in ('PerfectSkip','Portal','Multicast','MindControl','ReverseTime','Learn','Unmake','Brickgate'):
 assert excluded not in names
for lang in ('German','English'):
 e=ET.parse(root/f'Languages/{lang}/Keyed/PCL10_AP11.xml').getroot()
 assert e.findtext('PCL10_AdvancedEnemyPsylinks') and e.findtext('PCL10_AdvancedEnemyPsylinksDesc')
print(f'AP11: {len(names)} reviewed NPC ability IDs, levels 1–10, optional dependency and source contracts: OK')
