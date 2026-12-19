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

# AP14.18: regression contracts for deferred persistent level rewards and PE rendering.
progress = Path("1.7/Source/PCL10_PsylinkChoice.cs").read_text()
assert "PCL10_AP1418_levelRewards" in progress
assert "entry.queued |= Through(actual) & ~entry.rewarded;" in progress
assert "entry.queued &= Through(actual);" in progress
assert "PCL10_AP137PawnEditor.LevelEditorOpen" in progress
assert "public override void GameComponentUpdate()" in progress
assert "MarkRewarded(pawn, choice.level);" in progress
assert "QueueEditorRewards(pawn, previous, actual)" in source
assert "ClearFor(pawn)" not in source
assert "SafeAbilityIcon" in source and "Widgets.PlaceholderIconTex" in source
assert "missingIcons.Add(key)" in source
assert "EditorAddHediff" in source and "health.AddHediff(def, brain, dinfo, result)" in source
assert "DrawHealthTexture" in source and "if (texture != null)" in source
assert "link.Part = brain" in source
fuel = ET.parse("1.7/Defs/ThingDefs/PCL10_AP3ReworkThings.xml").getroot()
pool = next(d for d in fuel.findall("ThingDef") if d.findtext("defName") == "PCL10_ChemfuelPool")
assert pool.findtext("useHitPoints") == "true"
assert pool.findtext("statBases/MaxHitPoints") == "100"
# Model of the bitmask state transitions; this checks the arithmetic, not the game API.
through = lambda level: (1 << (max(0, min(10, level)) + 1)) - 2
assert through(0) == 0 and through(1) == 2 and through(10) == 2046
rewarded = through(1)
queued = through(10) & ~rewarded
assert queued.bit_count() == 9
queued &= through(5)
assert queued.bit_count() == 4
rewarded |= queued
assert (through(10) & ~rewarded).bit_count() == 5
rewarded = through(10)
assert (through(10) & ~rewarded) == 0
print("AP14.18 deferred reward, icon, implant and fuel contracts: OK (runtime pending)")

# AP14.31: choosing or dismissing a row cannot spend the pending right.
ui=Path("1.7/Source/PCL10_AP1431ChoiceWindow.cs").read_text()
assert 'TopRightLabel => level.ToString()' in ui and 'Icon(d)' in ui and 'selected.description' in ui
assert 'GainAbility(' not in ui and ui.count('learn(selected)')==1
menu=progress.split('public void OpenSelection',1)[1].split('internal sealed class PsylinkSnapshot',1)[0]
assert 'new Dialog_PCL10Choose' in menu and 'new FloatMenu' not in menu
assert menu.index('CanLearn(')<menu.index('GainAbility(selected)')<menu.index('MarkRewarded(pawn, choice.level)')
