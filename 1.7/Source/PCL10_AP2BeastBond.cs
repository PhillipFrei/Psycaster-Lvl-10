using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>Temporarily bond with a living animal, restoring its original faction on expiry.</summary>
public sealed class CompProperties_AP2BeastBond : CompProperties_AbilityEffect
{
    public CompProperties_AP2BeastBond() => compClass = typeof(CompAbilityEffect_AP2BeastBond);
}
public sealed class CompAbilityEffect_AP2BeastBond : CompAbilityEffect
{
    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
    {
        return base.CanApplyOn(target, dest) &&
            target.Thing is Pawn pawn && !pawn.Dead &&
            pawn.RaceProps.Animal && pawn.Faction != Faction.OfPlayer;
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        if (target.Thing is not Pawn pawn || pawn.Dead || !pawn.RaceProps.Animal) return;
        var def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_BeastBondHD");
        if (def == null) return;
        Hediff bond = pawn.health.AddHediff(def);
        var comp = bond.TryGetComp<HediffComp_AP2BeastBond>();
        if (comp != null)
        {
            comp.originalFaction = pawn.Faction;
            comp.active = true;
            pawn.SetFaction(Faction.OfPlayer);
        }
    }
}

public sealed class HediffCompProperties_AP2BeastBond : HediffCompProperties
{
    public HediffCompProperties_AP2BeastBond() => compClass = typeof(HediffComp_AP2BeastBond);
}
public sealed class HediffComp_AP2BeastBond : HediffComp
{
    public Faction originalFaction;
    public bool active;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_References.Look(ref originalFaction, "PCL10_beastOriginalFaction");
        Scribe_Values.Look(ref active, "PCL10_beastBondActive", false);
    }

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        Pawn pawn = parent.pawn;
        if (active && pawn != null && !pawn.Dead && pawn.Faction == Faction.OfPlayer)
            pawn.SetFaction(originalFaction);
        active = false;
    }
}
