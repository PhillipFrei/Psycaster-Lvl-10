using System;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>
/// Permanent post-Splinter win reward: +10 percentage points of Psyfocus
/// every half in-game hour (1250 ticks). 100% is the hard upper bound.
/// This stacks with normal meditation/regeneration, not with duplicate
/// Archotech Resonance hediffs (the boss award is already non-stacking).
/// </summary>
public sealed class HediffCompProperties_AP5PassivePsyfocus : HediffCompProperties
{
    public int intervalTicks = 1250;
    public float psyfocusAmount = 0.10f;

    public HediffCompProperties_AP5PassivePsyfocus()
    {
        compClass = typeof(HediffComp_AP5PassivePsyfocus);
    }
}

public sealed class HediffComp_AP5PassivePsyfocus : HediffComp
{
    private int progressTicks;
    public HediffCompProperties_AP5PassivePsyfocus Props =>
        (HediffCompProperties_AP5PassivePsyfocus)props;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref progressTicks, "PCL10_resonancePsyfocusProgress", 0);
    }

    public override void CompPostTick(ref float severityAdjustment)
    {
        base.CompPostTick(ref severityAdjustment);
        Pawn pawn = parent.pawn;
        if (pawn == null || pawn.Dead || pawn.psychicEntropy == null)
            return;

        if (++progressTicks < Math.Max(1, Props.intervalTicks))
            return;

        progressTicks = 0;
        float current = pawn.psychicEntropy.CurrentPsyfocus;
        if (current < 1f)
            pawn.psychicEntropy.OffsetPsyfocusDirectly(
                Math.Min(Math.Max(0f, Props.psyfocusAmount), 1f - current));
    }

    public override string CompTipStringExtra =>
        "PCL10_ResonanceFocusTooltip".Translate(
            (Props.psyfocusAmount * 100f).ToString("F0"),
            (Props.intervalTicks / 2500f).ToString("F1"));
}
