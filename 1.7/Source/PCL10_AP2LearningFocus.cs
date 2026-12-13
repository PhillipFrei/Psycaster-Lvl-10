using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>AP2: exactly 10,000 base XP, selected by player; scaled by psychic sensitivity.</summary>
public sealed class CompProperties_AP2Learn : CompProperties_AbilityEffect
{
    public float baseExperience = 10000f;
    public CompProperties_AP2Learn() => compClass = typeof(CompAbilityEffect_AP2Learn);
}
public sealed class CompAbilityEffect_AP2Learn : CompAbilityEffect
{
    public new CompProperties_AP2Learn Props => (CompProperties_AP2Learn)props;

    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
    {
        if (!base.CanApplyOn(target, dest)) return false;
        return target.Thing is Pawn pawn && !pawn.Dead && pawn.skills != null &&
            pawn.skills.skills.Any(s => !s.TotallyDisabled);
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        Pawn pawn = target.Thing as Pawn;
        if (pawn?.skills == null || pawn.Dead) return;
        var available = pawn.skills.skills.Where(s => !s.TotallyDisabled).OrderBy(s => s.def.label).ToList();
        if (available.Count == 0) return;
        float sensitivity = Math.Max(0f, pawn.GetStatValue(StatDefOf.PsychicSensitivity));
        float earned = Props.baseExperience * sensitivity;
        var prepared=AP1413Selections.ActiveFor(parent.pawn,"PCL10_Learn");
        if(prepared!=null)
        {
            SkillRecord selected=pawn.skills.GetSkill(prepared.skill);
            if(selected!=null && !selected.TotallyDisabled)
            {
                selected.Learn(earned);
                Messages.Message("PCL10_LearnedExperience".Translate(pawn.LabelShortCap,selected.def.LabelCap,
                    Math.Round(earned,0).ToString("F0")),pawn,MessageTypeDefOf.PositiveEvent);
            }
            return;
        }
        if (parent.pawn?.Faction != Faction.OfPlayer)
        {
            available.RandomElement().Learn(earned);
            return;
        }

        Map castMap=parent.pawn?.Map;
        var menu = new List<FloatMenuOption>();
        foreach (SkillRecord skill in available)
        {
            SkillRecord selected = skill;
            menu.Add(new FloatMenuOption(selected.def.LabelCap, () =>
            {
                if (pawn.Dead || pawn.skills == null || selected.TotallyDisabled ||
                    !pawn.Spawned || pawn.Map!=castMap || parent.pawn?.Map!=castMap || parent.pawn.Dead) return;
                selected.Learn(earned);
                Messages.Message("PCL10_LearnedExperience".Translate(pawn.LabelShortCap, selected.def.LabelCap,
                    Math.Round(earned, 0).ToString("F0")), pawn, MessageTypeDefOf.PositiveEvent);
            }));
        }
        Find.WindowStack.Add(new FloatMenu(menu));
    }
}

/// <summary>AP2: four in-game hours for a full focus bar; ends at full focus.</summary>
public sealed class HediffCompProperties_AP2EntropicFocus : HediffCompProperties
{
    public float psyfocusPerTick = 0.0001f;
    public float heatPerTick = 0.003f;
    public HediffCompProperties_AP2EntropicFocus() => compClass = typeof(HediffComp_AP2EntropicFocus);
}
public sealed class HediffComp_AP2EntropicFocus : HediffComp
{
    public HediffCompProperties_AP2EntropicFocus Props =>
        (HediffCompProperties_AP2EntropicFocus)props;

    public override void CompPostTick(ref float severityAdjustment)
    {
        base.CompPostTick(ref severityAdjustment);
        Pawn pawn = parent.pawn;
        if (pawn?.psychicEntropy == null || pawn.Dead)
            return;
        if (pawn.psychicEntropy.CurrentPsyfocus >= 0.99999f)
        {
            pawn.health.RemoveHediff(parent);
            return;
        }

        float toAdd = Math.Min(Props.psyfocusPerTick,
            Math.Max(0f, 1f - pawn.psychicEntropy.CurrentPsyfocus));
        // Preserve the agreed per-tick cost. If the native tracker rejects heat,
        // pause this effect until heat can be accepted; do not grant free focus.
        if (toAdd <= 0f) return;
        if (Props.heatPerTick > 0f && !pawn.psychicEntropy.TryAddEntropy(Props.heatPerTick))
            return;
        pawn.psychicEntropy.OffsetPsyfocusDirectly(toAdd);
    }
}
