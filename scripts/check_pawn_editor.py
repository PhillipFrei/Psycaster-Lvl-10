#!/usr/bin/env python3
"""AP13.7 Pawn Editor source-contract checks; not a runtime UI test."""
from pathlib import Path
import xml.etree.ElementTree as ET
source = Path("1.7/Source/PCL10_AP137PawnEditor.cs").read_text()
mod = Path("1.7/Source/PsycasterLevel10Mod.cs").read_text()
assert 'if (!ModsConfig.IsActive(Package)) return;' in source
assert 'PawnEditor.ListingMenu_Abilities' in source
assert 'PawnEditor.Dialog_EditHediff' in source
assert 'new IntRange(1, 10)' in source
assert 'AP13PsycastCatalog.Rejection(def, genes)' in source
assert 'def.level <= Math.Min(10, pawn.GetPsylinkLevel())' in source
assert 'filters[index] = replacement;' in source and 'filters.Add(available);' in source
assert 'filters.Clear(' not in source and 'def.level =' not in source
assert 'hits.Count != 1' in source
assert 'hediff.SetLevelTo(requested);' in source
assert 'link.def != HediffDefOf.PsychicAmplifier' in source
assert '!PsylinkLevelChange.NativeOnly(pawn)' in source
assert 'AP13Debug.ChangingPawn = pawn;' in source
assert 'finally { AP13Debug.ChangingPawn = null; }' in source
assert 'link.ChangeLevel(requested - previous, false);' in source
assert 'pawn.health.RemoveHediff(link);' in source
assert 'if (actual == requested)' in source
assert 'PCL10_AP137PawnEditor.Install();' in mod
for lang in ("German", "English"):
    keys = ET.parse(f"Languages/{lang}/Keyed/PCL10_PawnEditor.xml").getroot()
    for key in ("PCL10_PE_LevelFilter", "PCL10_PE_LevelFilterDesc", "PCL10_PE_AvailableFilter", "PCL10_PE_AvailableFilterDesc"):
        assert keys.findtext(key)
print("AP13.7 Pawn Editor source contracts: OK (in-game UI test pending)")
