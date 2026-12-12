"""AP9 asset identity and AP10 definition/packaging contracts (not an in-game test)."""
from pathlib import Path
import hashlib,json,re,struct,xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
manifest=json.loads((root/'docs/AP9-Gizmo-SHA256.json').read_text())
abilities={d.findtext('defName'):d for p in (root/'1.7/Defs').rglob('*.xml') for d in ET.parse(p).getroot() if d.tag=='AbilityDef' and (d.findtext('defName') or '').startswith('PCL10_')}
assert len(abilities)==len(manifest)==85
for name,d in abilities.items():
 path='Textures/'+d.findtext('iconPath')+'.png'
 b=(root/path).read_bytes()
 assert hashlib.sha256(b).hexdigest()==manifest[path],path
 assert b[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>II',b[16:24])==(64,64),path
 assert 1 <= int(d.findtext('level')) <= 10
assert len(set(manifest.values()))==85
source=(root/'1.7/Source/PCL10_PsytrainerTrade.cs').read_text()
prices=[int(x) for x in re.search(r'MarketValues = \{([^}]+)',source)[1].split(',')]
weights=[float(x.strip().removesuffix('f')) for x in re.search(r'LevelWeights = \{([^}]+)',source)[1].split(',')]
assert prices==[1000,2000,3500,5000,7500,10000,15000,20000,30000,50000]
assert len(weights)==10 and all(a>b>0 for a,b in zip(weights,weights[1:]))
patch=ET.parse(root/'1.7/Patches/PCL10_PsytrainerTraders.xml').getroot()
traders=re.findall(r'defName="([^"]+)"',patch.findtext('Operation/xpath'))
assert set(traders)=={'Caravan_Outlander_Exotic','Base_Outlander_Standard','Base_Empire_Standard','Empire_Caravan_TraderGeneral','Orbital_Empire','Orbital_Exotic','Orbital_BulkGoods','Orbital_CombatSupplier','Orbital_PirateMerchant'}
assert patch.find('Operation/value/li').get('Class')=='PsycasterLevel10.StockGenerator_PCL10Psytrainers'
workflow=(root/'.github/workflows/build-preview.yml').read_text()
assert 'scripts/generate_gizmos.py' not in workflow
assert 'scripts/check_ap10.py' in workflow
# No handwritten trainer definitions/recipes: the engine creates exactly one per AbilityDef.
for p in (root/'1.7/Defs').rglob('*.xml'):
 for d in ET.parse(p).getroot():
  assert not (d.findtext('defName') or '').startswith('Psytrainer_PCL10_')
  if d.tag=='RecipeDef':
   assert not any(n.tag.startswith('Psytrainer_PCL10_') for n in d.iter())
print('AP10: 85 approved AP9 PNG hashes/dimensions, prices 1–10, decreasing level weights, 9 traders, no duplicate trainer defs/recipes: OK')

# AP13.7: native use-effect uniqueness, strict order and non-destructive mismatch audit.
use = (root/'1.7/Source/PCL10_Transmutation.cs').read_text()
assert 'effectCount != 1 || destroyCount != 1' in use
assert '!(effect.OrderPriority > destroy.OrderPriority)' in use
assert 'state.stackBefore - remaining' in use
assert 'Native transaction mismatch; inspect foreign patches.' in use
assert 'nameof(ThingDefGenerator_Neurotrainer.ImpliedThingDefs), new[] { typeof(bool) }' in source
assert 'ExcludedDefs.FieldType != typeof(List<ThingDef>)' in source
progress = (root/'1.7/Source/PCL10_PsylinkChoice.cs').read_text()
assert 'nameof(CompUseEffect_InstallImplant.DoEffect), new[] { typeof(Pawn) }' in progress
assert 'TranscendGate.PermittedFor(pawn) ||\n            !PsylinkLevelChange.NativeOnly(pawn)' in progress
