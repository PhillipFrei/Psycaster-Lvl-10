from pathlib import Path
import xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]
src=(root/'1.7/Source/PCL10_AP12AI.cs').read_text()
assert 'd.IsPsycast' in src and 'Excluded.Contains(package)' in src
assert all(x in src for x in ('SuperheroGenesBase.Mod','SuperheroGenes.Villains','SuperheroGenes.Heroes','Mlie.PowerfulPsycastAI','current.def.abilityCasting','current.ability != null','a.AICanTargetNow(target)','a.CanApplyOn(target)','a.verb.CanHitTarget(target)','!a.CanCast','job.ability == best','!ExternalActive'))
assert 'StartJob(' not in src and 'EndCurrentJob(' not in src and 'transpiler:' not in src
tree=ET.parse(root/'1.7/Defs/ThinkTreeDefs/PCL10_AP12.xml').getroot()
assert tree.findtext('ThinkTreeDef/insertTag')=='Humanlike_PostMentalState'
assert tree.find('ThinkTreeDef/thinkRoot').get('Class')=='PsycasterLevel10.JobGiver_PCL10Psycasts'
for lang in ('German','English'):
 assert ET.parse(root/f'Languages/{lang}/Keyed/PCL10_AP12.xml').getroot().findtext('PCL10_AP12_Title')
print('AP12.1 source contracts: OK (not a runtime test)')
