using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>One autonomous, destructible boss core per map, with a rechargeable shield.</summary>
public sealed class CompProperties_AP5SplinterBoss : CompProperties
{
    public float shieldCapacity = 1000f;
    public int lifespanTicks = 12000;
    public int attackEveryTicks = 360;
    public float interceptRadius = 6f;
    public int shieldRegenerationDelay = 1800;

    public CompProperties_AP5SplinterBoss() => compClass = typeof(Comp_AP5SplinterBoss);
}

public sealed class Comp_AP5SplinterBoss : ThingComp
{
    private Pawn dominated;
    private float shield;
    private int age;
    private int lastShieldHitAge;
    private bool initialized;
    private bool resolved;
    private bool dominationStarted;
    private int nextControlAttempt;
    private bool hp305Migrated;

    public CompProperties_AP5SplinterBoss Props =>
        (CompProperties_AP5SplinterBoss)props;

    public Pawn Avatar => dominated;
    public float Shield => shield;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (!hp305Migrated)
        {
            // B304 saves stored absolute HP against a 2200 HP maximum.
            // Retain the remaining health fraction, once, for existing stock bosses.
            if (respawningAfterLoad && parent.MaxHitPoints == 10000 &&
                parent.HitPoints > 0 && parent.HitPoints <= 2200)
                parent.HitPoints = Math.Max(1, (int)Math.Round(parent.HitPoints * (10000d / 2200d)));
            hp305Migrated = true;
        }
        EnsureHostileOwnership();
        if (!initialized)
        {
            shield = Props.shieldCapacity;
            initialized = true;
        }
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref dominated, "PCL10_splinterAvatar");
        Scribe_Values.Look(ref shield, "PCL10_splinterShield", 0f);
        Scribe_Values.Look(ref age, "PCL10_splinterAge", 0);
        Scribe_Values.Look(ref lastShieldHitAge, "PCL10_splinterLastHitAge", 0);
        Scribe_Values.Look(ref initialized, "PCL10_splinterInitialized", false);
        Scribe_Values.Look(ref resolved, "PCL10_splinterResolved", false);
        Scribe_Values.Look(ref dominationStarted, "PCL10_splinterDominationStarted", false);
        Scribe_Values.Look(ref nextControlAttempt, "PCL10_splinterNextControl", 0);
        Scribe_Values.Look(ref hp305Migrated, "PCL10_AP1419_hpMigrated", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            shield = Math.Max(0f, Math.Min(shield, Props.shieldCapacity));
    }

    public void BeginEncounter(Pawn chosen)
    {
        if (parent?.Map == null || chosen == null || chosen.Dead ||
            chosen.Map != parent.Map) return;

        dominated = chosen;
        HediffDef auraDef = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_SplinterAvatarHD");
        if (auraDef != null)
        {
            Hediff aura = dominated.health.AddHediff(auraDef);
            var controller = aura?.TryGetComp<HediffComp_AP5Avatar>();
            if (controller != null) controller.splinter = parent;
        }

        // Do not disable control of the only surviving colonist.
        // Instead give the Splinter a target but keep the one-person colony playable.
        TryDominate();
    }

    private void TryDominate()
    {
        if (resolved || dominated?.Map != parent.Map || dominated.Dead ||
            dominated.Downed || !dominated.Spawned || age < nextControlAttempt)
            return;

        // A single-colonist colony cannot fight if its only pawn becomes uncommandable.
        if (parent.Map.mapPawns.FreeColonists.Count <= 1) return;

        MentalStateDef control = DefDatabase<MentalStateDef>.GetNamedSilentFail(
            "PCL10_SplinterControlled");
        if (control == null) return;

        if (dominated.mindState?.mentalStateHandler?.CurState is MentalState_AP5SplinterControlled)
        {
            dominationStarted = true;
            return;
        }

        bool started = dominated.mindState?.mentalStateHandler?.TryStartMentalState(
            control, "PCL10_SplinterDominatedReason".Translate(), forceWake: true) == true;
        if (started) dominationStarted = true;
        nextControlAttempt = age + 500;
    }

    public override void CompTick()
    {
        base.CompTick();
        if (resolved || !parent.Spawned) return;
        age++;

        if (age >= Props.lifespanTicks)
        {
            Resolve(false);
            if (!parent.Destroyed) parent.Destroy(DestroyMode.Vanish);
            return;
        }

        if (age % 60 == 0)
        {
            EnsureHostileOwnership();
            if (dominated?.Spawned == true) TryDominate();
            InterceptHostileProjectiles();
        }

        if (shield < Props.shieldCapacity &&
            age - lastShieldHitAge >= Props.shieldRegenerationDelay &&
            age % 120 == 0)
            shield = Math.Min(Props.shieldCapacity, shield + 18f);

        if (age % Math.Max(60, Props.attackEveryTicks) == 0)
            PerformBossAttack();
    }

    private void EnsureHostileOwnership()
    {
        if (!parent.Spawned || resolved) return;
        var mech = Faction.OfMechanoids;
        if (mech != null && parent.Faction != mech) parent.SetFaction(mech);
        // Remove a stale deconstruction order from a pre-B305 save.
        var manager = parent.Map.designationManager;
        var order = manager.DesignationOn(parent, DesignationDefOf.Deconstruct);
        if (order != null) manager.RemoveDesignation(order);
    }

    private void InterceptHostileProjectiles()
    {
        if (shield < 5f || parent.Map == null) return;
        Map map = parent.Map;

        foreach (IntVec3 at in GenRadial.RadialCellsAround(parent.Position,
                     Props.interceptRadius, true))
        {
            if (!at.InBounds(map)) continue;
            foreach (Projectile projectile in at.GetThingList(map).OfType<Projectile>().ToList())
            {
                if (shield < 5f) return;
                Thing source = projectile.Launcher;
                if (source == null || source.Destroyed || source == parent ||
                    source == dominated || !source.HostileTo(parent)) continue;

                try
                {
                    if (source.Map == map && source.Spawned)
                    {
                        Projectile returned = GenSpawn.Spawn(
                            ThingMaker.MakeThing(projectile.def),
                            projectile.Position, map) as Projectile;
                        returned?.Launch(parent, projectile.DrawPos, source, source,
                            ProjectileHitFlags.IntendedTarget);
                    }

                    projectile.Destroy(DestroyMode.Vanish);
                    DrainShield(5f);
                    FleckMaker.Static(at, map, FleckDefOf.PsycastAreaEffect, .7f);
                }
                catch (Exception ex)
                {
                    Log.Warning("[PCL10] Splinter reflection skipped: " + ex.Message);
                }
            }
        }
    }

    private void PerformBossAttack()
    {
        Map map = parent.Map;
        if (map == null) return;
        List<Pawn> victims = map.mapPawns.FreeColonists
            .Where(p => p.Spawned && !p.Dead && p != dominated &&
                        p.Position.DistanceTo(parent.Position) <= 25f)
            .ToList();

        if (victims.Count == 0 && dominated?.Spawned == true)
            victims.Add(dominated);
        if (victims.Count == 0) return;

        Pawn target = victims.RandomElement();
        int pattern = (age / Math.Max(60, Props.attackEveryTicks)) % 4;

        switch (pattern)
        {
            case 0:
                // Gravity shock: pull towards the core and deal genuine armor-aware damage.
                IntVec3 toward = target.Position + new IntVec3(
                    Math.Sign(parent.Position.x - target.Position.x), 0,
                    Math.Sign(parent.Position.z - target.Position.z));
                if (toward.InBounds(map) && toward.Standable(map) &&
                    !toward.GetThingList(map).OfType<Pawn>().Any())
                {
                    target.Position = toward;
                    target.Notify_Teleported();
                }
                target.TakeDamage(new DamageInfo(DamageDefOf.Crush, 19f,
                    armorPenetration: .8f, instigator: parent));
                break;
            case 1:
                // Psychic suppression: temporarily prevents full freedom of movement.
                target.stances?.stunner?.StunFor(100, parent);
                break;
            case 2:
                // Burn burst with actual damage and visual effect.
                target.TakeDamage(new DamageInfo(DamageDefOf.Burn, 16f,
                    armorPenetration: .4f, instigator: parent));
                if (target.Spawned)
                    FireUtility.TryStartFireIn(target.Position, map, 1f, parent);
                break;
            default:
                // A forced despair thought is an independent psychic attack.
                ThoughtDef despair = DefDatabase<ThoughtDef>.GetNamedSilentFail(
                    "PCL10_DespairPulseThought");
                if (despair != null)
                    target.needs?.mood?.thoughts?.memories?.TryGainMemory(despair);
                break;
        }

        if (target.Spawned)
            FleckMaker.Static(target.Position, map, FleckDefOf.PsycastAreaEffect, 1.4f);
    }

    /// <summary>Hurting the captive decreases the Splinter's shield instead of killing the captive.</summary>
    public void DrainShieldForAvatar(float damage)
    {
        DrainShield(Math.Max(0f, damage) * 1.25f);
    }

    private void DrainShield(float amount)
    {
        if (amount <= 0f || shield <= 0f) return;
        shield = Math.Max(0f, shield - amount);
        lastShieldHitAge = age;
    }

    public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        base.PostPreApplyDamage(ref dinfo, out absorbed);
        if (absorbed || resolved || dinfo.Amount <= 0f) return;

        if (dinfo.Instigator == dominated)
        {
            absorbed = true;
            return;
        }

        if (shield <= 0f) return;
        float remainder = Math.Max(0f, dinfo.Amount - shield);
        DrainShield(dinfo.Amount);
        if (remainder <= 0f)
        {
            absorbed = true;
            return;
        }
        dinfo.SetAmount(remainder);
    }

    public override string CompInspectStringExtra() =>
        "PCL10_SplinterInspect".Translate(
            shield.ToString("F0"), Props.shieldCapacity.ToString("F0"),
            Math.Max(0f, (Props.lifespanTicks - age) / 2500f).ToString("F1"),
            dominated?.LabelShortCap ?? "—");

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (!DebugSettings.ShowDevGizmos) yield break;
        yield return new Command_Action
        {
            defaultLabel = "DEV: Splinter als besiegt abschließen",
            action = () =>
            {
                Resolve(true);
                if (!parent.Destroyed) parent.Destroy(DestroyMode.Vanish);
            }
        };
        yield return new Command_Action
        {
            defaultLabel = "DEV: Splinter entkommen lassen",
            action = () =>
            {
                Resolve(false);
                if (!parent.Destroyed) parent.Destroy(DestroyMode.Vanish);
            }
        };
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        if (!resolved)
            Resolve(mode == DestroyMode.KillFinalize, previousMap);
        base.PostDestroy(mode, previousMap);
    }

    private void Resolve(bool victory, Map overrideMap = null)
    {
        if (resolved) return;
        resolved = true;
        Map map = overrideMap ?? parent.Map;

        if (dominated != null && !dominated.Dead)
        {
            HediffDef aura = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_SplinterAvatarHD");
            if (aura != null)
                foreach (Hediff state in dominated.health.hediffSet.hediffs
                    .Where(h => h.def == aura).ToList())
                    dominated.health.RemoveHediff(state);

            if (dominationStarted &&
                dominated.mindState?.mentalStateHandler?.CurState is
                    MentalState_AP5SplinterControlled current)
                current.RecoverFromState();

            HediffDef result = DefDatabase<HediffDef>.GetNamedSilentFail(
                victory ? "PCL10_ArchotechResonanceHD" : "PCL10_ArchotechBrandHD");
            if (result != null && !dominated.health.hediffSet.HasHediff(result))
                dominated.health.AddHediff(result);

            if (!victory && !dominated.Dead)
            {
                HediffDef psychicShock =
                    DefDatabase<HediffDef>.GetNamedSilentFail("PsychicShock");
                if (psychicShock != null && !dominated.health.hediffSet.HasHediff(psychicShock))
                    dominated.health.AddHediff(psychicShock);
            }
        }

        var records = Current.Game?.GetComponent<GameComponent_AP5SplinterRecords>();
        if (records != null)
        {
            if (victory) records.wins++;
            else records.losses++;
        }

        map?.GetComponent<MapComponent_AP5ArchotechActivity>()?.ResolveBoss(parent);
        Messages.Message(
            (victory ? "PCL10_SplinterVictory" : "PCL10_SplinterEscape")
                .Translate(dominated?.LabelShortCap ?? "—"),
            MessageTypeDefOf.NeutralEvent);
    }
}

// Scope protection to this one boss def, leaving all ordinary buildings alone.
internal static class AP1419SplinterGuard
{
    internal static bool IsBoss(Thing thing) => thing?.def?.defName == "PCL10_ArchotechSplinter";
}
[HarmonyPatch(typeof(Building), nameof(Building.ClaimableBy))]
internal static class Patch_AP1419SplinterClaim
{
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Building __instance, ref AcceptanceReport __result)
    {
        if (AP1419SplinterGuard.IsBoss(__instance)) __result = false;
    }
}
[HarmonyPatch(typeof(Building), nameof(Building.DeconstructibleBy))]
internal static class Patch_AP1419SplinterDeconstruct
{
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Building __instance, ref AcceptanceReport __result)
    {
        if (AP1419SplinterGuard.IsBoss(__instance)) __result = false;
    }
}
[HarmonyPatch(typeof(Building), nameof(Building.SetFaction), new[] { typeof(Faction), typeof(Pawn) })]
internal static class Patch_AP1419SplinterFaction
{
    private static bool Prefix(Building __instance, Faction newFaction) =>
        !AP1419SplinterGuard.IsBoss(__instance) || newFaction?.IsPlayer != true;
}
[HarmonyPatch(typeof(Thing), nameof(Thing.SetFactionDirect), new[] { typeof(Faction) })]
internal static class Patch_AP1419SplinterDirectFaction
{
    private static bool Prefix(Thing __instance, Faction newFaction) =>
        !AP1419SplinterGuard.IsBoss(__instance) || newFaction?.IsPlayer != true;
}
[HarmonyPatch(typeof(Building), nameof(Building.Destroy), new[] { typeof(DestroyMode) })]
internal static class Patch_AP1419SplinterDestroy
{
    private static bool Prefix(Building __instance, DestroyMode mode) =>
        !AP1419SplinterGuard.IsBoss(__instance) ||
        (mode != DestroyMode.Deconstruct && mode != DestroyMode.Refund);
}

/// <summary>Links a controlled pawn to the boss that is spending its shield to protect it.</summary>
public sealed class HediffCompProperties_AP5Avatar : HediffCompProperties
{
    public HediffCompProperties_AP5Avatar() => compClass = typeof(HediffComp_AP5Avatar);
}

public sealed class HediffComp_AP5Avatar : HediffComp
{
    public Thing splinter;

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_References.Look(ref splinter, "PCL10_avatarSplinter");
    }

    public bool TryProtect(ref DamageInfo dinfo)
    {
        if (splinter == null || !splinter.Spawned || dinfo.Amount <= 0f)
            return false;
        Comp_AP5SplinterBoss boss = splinter.TryGetComp<Comp_AP5SplinterBoss>();
        if (boss == null) return false;

        // Divert most violence from the pawn onto the boss shield.
        boss.DrainShieldForAvatar(dinfo.Amount);
        dinfo.SetAmount(Math.Max(.1f, dinfo.Amount * .15f));
        return true;
    }
}

[HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.PreApplyDamage))]
[HarmonyPriority(Priority.High)]
internal static class Patch_AP5AvatarProtection
{
    private static void Prefix(ref DamageInfo dinfo, Pawn ___pawn)
    {
        if (___pawn?.health?.hediffSet == null || dinfo.Def == null) return;
        HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_SplinterAvatarHD");
        var aura = def == null ? null : ___pawn.health.hediffSet.GetFirstHediffOfDef(def);
        var comp = aura?.TryGetComp<HediffComp_AP5Avatar>();
        if (comp != null && dinfo.Def.ExternalViolenceFor(___pawn))
            comp.TryProtect(ref dinfo);
    }
}
