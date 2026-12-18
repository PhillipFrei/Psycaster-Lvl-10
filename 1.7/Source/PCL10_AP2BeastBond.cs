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
    private bool CanBond(LocalTargetInfo target) =>
        target.Thing is Pawn animal && animal.Spawned && !animal.Dead &&
        animal.RaceProps.Animal && !animal.RaceProps.Humanlike &&
        parent.pawn?.Faction != null && animal.Map == parent.pawn.Map &&
        !animal.health.hediffSet.hediffs.Exists(h => h.def.defName == "PCL10_BeastBondHD");

    public override bool Valid(LocalTargetInfo target, bool throwMessages = false) =>
        CanBond(target) && base.Valid(target, throwMessages);

    public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest) =>
        CanBond(target) && base.CanApplyOn(target, dest);

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        if (!CanBond(target)) return;
        base.Apply(target, dest);
        if (target.Thing is not Pawn pawn || pawn.Dead || !pawn.RaceProps.Animal || parent.pawn?.Faction == null) return;
        var def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_BeastBondHD");
        if (def == null || pawn.health.hediffSet.HasHediff(def)) return;
        Hediff bond = pawn.health.AddHediff(def);
        var comp = bond.TryGetComp<HediffComp_AP2BeastBond>();
        if (comp != null)
        {
            comp.originalFaction = pawn.Faction;
            comp.active = true;
            comp.controllingFaction = parent.pawn.Faction;
            if (pawn.Faction != comp.controllingFaction) pawn.SetFaction(comp.controllingFaction);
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
    public Faction controllingFaction;
    public bool active;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_References.Look(ref originalFaction, "PCL10_beastOriginalFaction");
        Scribe_References.Look(ref controllingFaction, "PCL10_beastControllingFaction");
        Scribe_Values.Look(ref active, "PCL10_beastBondActive", false);
    }

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        Pawn pawn = parent.pawn;
        if (active && pawn != null && !pawn.Dead && pawn.Faction == (controllingFaction ?? Faction.OfPlayer)
            && pawn.Faction != originalFaction)
            pawn.SetFaction(originalFaction);
        active = false;
    }
}
