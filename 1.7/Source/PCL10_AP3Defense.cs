using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>Persistent, time-limited protective hediff. Capacity is damage points, not hit points.</summary>
public sealed class HediffCompProperties_AP3Protection : HediffCompProperties
{
    public string kind = "";
    public float capacity = 0f;
    public float dodgePsyfocus = 0.015f;
    public HediffCompProperties_AP3Protection() => compClass = typeof(HediffComp_AP3Protection);
}

public sealed class HediffComp_AP3Protection : HediffComp
{
    private bool initialized;
    private float capacityLeft;
    private int fateChargesLeft = 3;
    public int FateChargesLeft => Props.kind=="fate" ? Math.Max(0,fateChargesLeft) : 0;
    public HediffCompProperties_AP3Protection Props => (HediffCompProperties_AP3Protection)props;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref initialized, "PCL10_shieldInitialized", false);
        Scribe_Values.Look(ref capacityLeft, "PCL10_shieldCapacityLeft", 0f);
        if (Props.kind == "fate") Scribe_Values.Look(ref fateChargesLeft, "PCL10_fateChargesLeft", 3);
    }

    private void EnsureInitialized()
    {
        if (initialized) return;
        capacityLeft = Props.capacity;
        initialized = true;
    }

    public override string CompTipStringExtra
    {
        get
        {
            EnsureInitialized();
            if (Props.kind == "fate") return "PCL10_FateChargesLeft".Translate(fateChargesLeft);
            return Props.kind == "kinetic" ? "Verbleibender Schutz: " + capacityLeft.ToString("F0") : "";
        }
    }

    /// <summary>Returns true only when the hit is fully intercepted, true even for the final charge.</summary>
    public bool TryAbsorb(Pawn pawn, ref DamageInfo dinfo)
    {
        EnsureInitialized();
        bool violence = dinfo.Def != null && dinfo.Amount > 0f && dinfo.Def.ExternalViolenceFor(pawn);
        if (!violence) return false;

        switch (Props.kind)
        {
            case "fate":
                if (AP1421FeedbackDamage.IsSameFactionFeedback(pawn, dinfo)) return false;
                if (dinfo.Instigator != null && !dinfo.Instigator.HostileTo(pawn)) return false;
                // Three guaranteed avoidances of qualifying outside violent hits.
                if (dinfo.HitPart != null && dinfo.HitPart.depth != BodyPartDepth.Outside) return false;
                if (fateChargesLeft <= 0) return false;
                fateChargesLeft--;
                if (pawn.Spawned) AP14WorldFx.Burst(pawn.Map,pawn.Position,"fate");
                if (fateChargesLeft == 0) BreakShield();
                return true;

            case "kinetic":
                // The hit's remainder is processed by the normal body/armor pipeline.
                if (capacityLeft <= 0f) return false;
                // The two approved shield definitions reuse one visual hit response.
                // This executes only after the actual damage/capacity guards.
                if (parent.def.defName == "PCL10_KineticShieldIHD")
                    AP14WorldFx.ShieldHit(pawn,3);
                else if (parent.def.defName == "PCL10_KineticShieldIIHD")
                    AP14WorldFx.ShieldHit(pawn,8);
                float residual = Math.Max(0f, dinfo.Amount - capacityLeft);
                capacityLeft = Math.Max(0f, capacityLeft - dinfo.Amount);
                if (capacityLeft <= 0f) BreakShield();
                if (residual <= 0f) return true;
                dinfo.SetAmount(residual);
                return false;

            case "fire":
                if (dinfo.Def != DamageDefOf.Burn) return false;
                if (parent.def.defName == "PCL10_FireShieldHD")
                    AP14WorldFx.ShieldHit(pawn,3);
                return true;

            case "psychic":
                // Other mods' arbitrary non-damage comps are not intercepted here.
                return dinfo.Def.defName.IndexOf("psychic", StringComparison.OrdinalIgnoreCase) >= 0
                    || dinfo.Def.defName.IndexOf("psycast", StringComparison.OrdinalIgnoreCase) >= 0;

            case "jitter":
                // Like other hostile-hit protection, do not spend focus on allied attacks.
                if (AP1421FeedbackDamage.IsSameFactionFeedback(pawn, dinfo)) return false;
                if (dinfo.Instigator != null && !dinfo.Instigator.HostileTo(pawn)) return false;
                if (pawn.psychicEntropy == null ||
                    pawn.psychicEntropy.CurrentPsyfocus < Props.dodgePsyfocus) return false;
                if (!TryMoveAside(pawn)) return false;
                pawn.psychicEntropy.OffsetPsyfocusDirectly(-Props.dodgePsyfocus);
                return true;
        }

        return false;
    }

    private static bool TryMoveAside(Pawn pawn)
    {
        if (pawn?.Map == null) return false;
        Map map = pawn.Map;
        List<IntVec3> candidates = GenRadial.RadialCellsAround(pawn.Position, 1.9f, false)
            .Where(cell => cell.InBounds(map) && cell.Standable(map)
                && GenSight.LineOfSight(pawn.Position, cell, map)
                && !cell.GetThingList(map).OfType<Pawn>().Any())
            .ToList();
        if (candidates.Count == 0) return false;
        pawn.Position = candidates.RandomElement();
        pawn.Notify_Teleported();
        FleckMaker.Static(pawn.Position, map, FleckDefOf.PsycastAreaEffect, .8f);
        return true;
    }

    private void BreakShield()
    {
        Pawn pawn = parent.pawn;
        if (pawn?.Spawned == true)
            FleckMaker.Static(pawn.Position, pawn.Map, FleckDefOf.PsycastAreaEffect, 1.1f);
        pawn?.health?.RemoveHediff(parent);
    }
}

/// <summary>Intercepts damage before applying body/armor damage (as required by Fate Weaving).</summary>
[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.PreApplyDamage))]
internal static class Patch_AP3Protection
{
    private static bool Prefix(ref DamageInfo dinfo, out bool absorbed, Pawn ___pawn)
    {
        absorbed = false;
        if (___pawn?.health?.hediffSet == null) return true;
        // The precedence deliberately guarantees that a Fate charge is spent before a kinetic pool.
        var protection = ___pawn.health.hediffSet.hediffs
            .Where(h => h.def.defName.StartsWith("PCL10_", StringComparison.Ordinal))
            .Select(h => h.TryGetComp<HediffComp_AP3Protection>())
            .Where(comp => comp != null)
            .OrderBy(comp => comp.Props.kind == "fate" ? 0 :
                             comp.Props.kind == "jitter" ? 1 :
                             comp.Props.kind == "psychic" ? 2 :
                             comp.Props.kind == "fire" ? 3 : 4)
            .ToList();

        foreach (var comp in protection)
        {
            var incoming = dinfo;
            if (comp.TryAbsorb(___pawn, ref incoming))
            {
                absorbed = true;
                return false;
            }
            // DamageInfo is passed by ref; partial kinetic absorption reduces the
            // actual attack to its residual amount, keeping armor calculations intact.
            dinfo = incoming;
        }
        return true;
    }
}

public sealed class CompProperties_AP3ShieldCast : CompProperties_AbilityEffect
{
    public string hediff = "";
    public float radius = 0f;
    public bool group = false;
    public CompProperties_AP3ShieldCast() => compClass = typeof(CompAbilityEffect_AP3ShieldCast);
}

public sealed class CompAbilityEffect_AP3ShieldCast : CompAbilityEffect
{
    public new CompProperties_AP3ShieldCast Props => (CompProperties_AP3ShieldCast)props;

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        Pawn caster = parent.pawn;
        if (caster?.Map == null) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(Props.hediff);
        if (def == null) return;

        if (!Props.group)
        {
            if (target.Thing is Pawn pawn && !pawn.Dead)
                Grant(pawn, def);
            return;
        }

        foreach (Pawn pawn in caster.Map.mapPawns.AllPawnsSpawned)
            if (!pawn.Dead && pawn.Position.DistanceTo(target.Cell) <= Props.radius)
                Grant(pawn, def);
        FleckMaker.Static(target.Cell, caster.Map, FleckDefOf.PsycastAreaEffect, 1.7f);
    }

    private static void Grant(Pawn pawn, HediffDef def)
    {
        foreach (Hediff existing in pawn.health.hediffSet.hediffs.Where(h => h.def == def).ToList())
            pawn.health.RemoveHediff(existing);
        pawn.health.AddHediff(def);
    }
}

/// <summary>A stationary non-lethal screen, intercepting hostile projectiles crossing its radius.</summary>
public sealed class CompProperties_AP3SkipScreen : CompProperties
{
    public int durationTicks = 30000;
    public float radius = 6f;
    public CompProperties_AP3SkipScreen() => compClass = typeof(Comp_AP3SkipScreen);
}

public sealed class Comp_AP3SkipScreen : ThingComp
{
    public Pawn owner;
    private int age;
    public CompProperties_AP3SkipScreen Props => (CompProperties_AP3SkipScreen)props;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref owner, "PCL10_screenCaster");
        Scribe_Values.Look(ref age, "PCL10_screenAge", 0);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (++age >= Props.durationTicks) { parent.Destroy(DestroyMode.Vanish); return; }
        if (!parent.Spawned || owner == null) return;
        Map map = parent.Map;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, Props.radius, true))
        {
            if (!cell.InBounds(map)) continue;
            foreach (Projectile projectile in cell.GetThingList(map).OfType<Projectile>().ToList())
            {
                // Stationary screen only intercepts live hostile projectiles, not allied bullets.
                if (projectile.Launcher == null || !projectile.Launcher.HostileTo(owner)) continue;
                projectile.Destroy(DestroyMode.Vanish);
                parent.TryGetComp<Comp_AP14WorldVisual>()?.NotifyHit();
                FleckMaker.Static(cell, map, FleckDefOf.PsycastAreaEffect, .55f);
            }
        }
    }

    public override string CompInspectStringExtra() =>
        "Schutzradius " + Props.radius.ToString("F0") + " • " +
        Math.Max(0, (Props.durationTicks - age) / 2500f).ToString("F1") + " Spielstunden";
}

public sealed class CompProperties_AP3ScreenCast : CompProperties_AbilityEffect
{
    public string screenDef = "PCL10_SkipscreenThing";
    public CompProperties_AP3ScreenCast() => compClass = typeof(CompAbilityEffect_AP3ScreenCast);
}

public sealed class CompAbilityEffect_AP3ScreenCast : CompAbilityEffect
{
    public new CompProperties_AP3ScreenCast Props => (CompProperties_AP3ScreenCast)props;

    public override void DrawEffectPreview(LocalTargetInfo target)
    {
        base.DrawEffectPreview(target);
        if (!target.IsValid || Find.CurrentMap == null || parent.pawn?.Map != Find.CurrentMap ||
            !target.Cell.InBounds(Find.CurrentMap)) return;
        var screen = DefDatabase<ThingDef>.GetNamedSilentFail(Props.screenDef);
        float radius = screen?.GetCompProperties<CompProperties_AP3SkipScreen>()?.radius ?? 0f;
        if (radius > 0f) GenDraw.DrawRadiusRing(target.Cell, radius);
    }

    public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
    {
        base.Apply(target, dest);
        Pawn caster = parent.pawn;
        if (caster?.Map == null || !target.Cell.InBounds(caster.Map) ||
            !target.Cell.Standable(caster.Map)) return;
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(Props.screenDef);
        if (def == null) return;
        Thing thing = GenSpawn.Spawn(ThingMaker.MakeThing(def), target.Cell, caster.Map);
        var screen = thing.TryGetComp<Comp_AP3SkipScreen>();
        if (screen != null) screen.owner = caster;
        FleckMaker.Static(target.Cell, caster.Map, FleckDefOf.PsycastAreaEffect, 1.6f);
    }
}


/// <summary>Potential Unleashed leaves a temporary, save-safe exhaustion hediff.</summary>
public sealed class HediffCompProperties_AP3Exhaustion : HediffCompProperties
{
    public string exhaustHediff = "";
    public HediffCompProperties_AP3Exhaustion() => compClass = typeof(HediffComp_AP3Exhaustion);
}
public sealed class HediffComp_AP3Exhaustion : HediffComp
{
    public HediffCompProperties_AP3Exhaustion Props =>
        (HediffCompProperties_AP3Exhaustion)props;

    public override void CompPostPostRemoved()
    {
        base.CompPostPostRemoved();
        Pawn pawn = parent.pawn;
        if (pawn == null || pawn.Dead) return;
        HediffDef exhaustion = DefDatabase<HediffDef>.GetNamedSilentFail(Props.exhaustHediff);
        if (exhaustion == null) return;
        foreach (Hediff old in pawn.health.hediffSet.hediffs.Where(h => h.def == exhaustion).ToList())
            pawn.health.RemoveHediff(old);
        pawn.health.AddHediff(exhaustion);
    }
}
