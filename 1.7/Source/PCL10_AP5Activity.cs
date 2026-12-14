using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using UnityEngine;
using RimWorld.Planet;

namespace PsycasterLevel10;

/// <summary>
/// Map-local Archotech activity, inspired by the established event cadence,
/// independently implemented for the free-choice level 1–10 progression.
/// </summary>
public sealed class MapComponent_AP5ArchotechActivity : MapComponent
{
    public const float Threshold = 3000f;
    public const int WarningTicks = 6000;
    public const int MinimumRepeatTicks = 120000;
    private const float DecayPerTick = .001f;

    private float activity;
    private int lastEventTick = -MinimumRepeatTicks;
    private int pendingEventTick = -1;
    private Thing activeSplinter;
    private bool combatExtendedWarningShown;

    public float Activity => activity;
    public bool Warned => pendingEventTick >= 0;
    public bool HasActiveBoss => activeSplinter != null && activeSplinter.Spawned;
    // Public, read-only status for the in-game mod settings window.
    public int TicksUntilArrival =>
        pendingEventTick < 0 ? 0 : Math.Max(0, pendingEventTick - Find.TickManager.TicksGame);
    public int TicksUntilNextEncounter =>
        Math.Max(0, lastEventTick + MinimumRepeatTicks - Find.TickManager.TicksGame);

    /// <summary>
    /// Reset activity and any upcoming warning on this specific map. A boss
    /// already on the map is deliberately not removed. The encounter cooldown
    /// is deliberately not bypassed.
    /// </summary>
    public void ResetActivityFromSettings()
    {
        activity = 0f;
        pendingEventTick = -1;
    }


    public MapComponent_AP5ArchotechActivity(Map map) : base(map) {}

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref activity, "PCL10_archotechActivity", 0f);
        Scribe_Values.Look(ref lastEventTick, "PCL10_lastSplinter", -MinimumRepeatTicks);
        Scribe_Values.Look(ref pendingEventTick, "PCL10_pendingSplinter", -1);
        Scribe_References.Look(ref activeSplinter, "PCL10_activeSplinter");
        Scribe_Values.Look(ref combatExtendedWarningShown, "PCL10_warnedAboutCE", false);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            activity = Math.Max(0f, Math.Min(activity, 9999f));
            // The original boss may have been destroyed while a map was reloaded.
            if (activeSplinter != null && activeSplinter.Destroyed)
                activeSplinter = null;
        }
    }

    public void AddCast(Pawn caster, AbilityDef ability)
    {
        if (caster?.Map != map || !caster.IsColonist || ability == null ||
            !ability.defName.StartsWith("PCL10_", StringComparison.Ordinal) ||
            ability.level < 7 || ability.level > 10 || !CanRun()) return;

        if (HasActiveBoss) return;
        float multiplier = PsycasterLevel10Mod.Settings?.archotechIntensity ?? 1f;
        float amount = (100f + 25f * (ability.level - 7)) * Math.Max(.25f, multiplier);
        activity = Math.Min(9999f, activity + amount);
    }

    public override void MapComponentTick()
    {
        base.MapComponentTick();
        if (Find.TickManager.TicksGame % 250 != 0) return;

        activity = Math.Max(0f, activity - DecayPerTick * 250f);

        if (!CanRun())
        {
            pendingEventTick = -1;
            return;
        }

        // Def loading and save references may yield a missing active boss pointer;
        // scan for a surviving one before deciding to create a new encounter.
        if (!HasActiveBoss)
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_ArchotechSplinter");
            if (def != null)
                activeSplinter = map.listerThings.ThingsOfDef(def)
                    .FirstOrDefault(t => t.Spawned && !t.Destroyed);
        }
        if (HasActiveBoss) return;

        Pawn candidate = PickVictim();
        if (candidate == null)
        {
            // Do not spawn a boss while everyone is in caravans or unsuitable.
            pendingEventTick = -1;
            return;
        }

        int now = Find.TickManager.TicksGame;
        if (pendingEventTick < 0)
        {
            if (activity <= Threshold || now < lastEventTick + MinimumRepeatTicks) return;
            pendingEventTick = now + WarningTicks;
            Messages.Message("PCL10_SplinterWarning".Translate(), candidate,
                MessageTypeDefOf.ThreatBig);
            return;
        }

        if (now < pendingEventTick) return;
        SpawnBoss(candidate);
    }

    private bool CanRun()
    {
        if (PsycasterLevel10Mod.Settings?.enableArchotechSplinter == false) return false;
        // This boss uses vanilla projectiles and damage. Do not silently run under CE.
        if (ModLister.HasActiveModWithName("Combat Extended"))
        {
            if (!combatExtendedWarningShown && map.IsPlayerHome)
            {
                combatExtendedWarningShown = true;
                Messages.Message("PCL10_SplinterCEInactive".Translate(), MessageTypeDefOf.CautionInput);
            }
            return false;
        }
        return true;
    }

    private Pawn PickVictim()
    {
        HediffDef brand = DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_ArchotechBrandHD");
        return map.mapPawns.FreeColonists
            .Where(p => p != null && p.Spawned && !p.Dead && !p.Downed &&
                        p.GetPsylinkLevel() >= 7 &&
                        p.GetStatValue(StatDefOf.PsychicSensitivity) > 0f &&
                        (brand == null || !p.health.hediffSet.HasHediff(brand)))
            .OrderByDescending(p => p.GetPsylinkLevel()).FirstOrDefault();
    }

    private void SpawnBoss(Pawn candidate)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_ArchotechSplinter");
        if (def == null || candidate?.Map != map)
        {
            pendingEventTick = -1;
            return;
        }

        List<IntVec3> cells = GenRadial.RadialCellsAround(candidate.Position, 12f, true)
            .Where(c => c.InBounds(map) && c.Standable(map) &&
                        c.DistanceTo(candidate.Position) >= 8f &&
                        !c.GetThingList(map).Any(t => t is Building or Pawn))
            .ToList();

        if (cells.Count == 0)
        {
            // Try again after a short cooldown rather than spawning inside a wall.
            pendingEventTick = Find.TickManager.TicksGame + 2500;
            return;
        }

        IntVec3 pos = cells.RandomElement();
        Thing thing = ThingMaker.MakeThing(def);
        if (Faction.OfMechanoids != null) thing.SetFaction(Faction.OfMechanoids);
        Thing spawned = GenSpawn.Spawn(thing, pos, map);
        Comp_AP5SplinterBoss comp = spawned.TryGetComp<Comp_AP5SplinterBoss>();
        if (comp == null)
        {
            spawned.Destroy(DestroyMode.Vanish);
            pendingEventTick = -1;
            Log.Error("[PCL10] Archotech Splinter spawned without boss component.");
            return;
        }

        activeSplinter = spawned;
        activity = 0f;
        pendingEventTick = -1;
        lastEventTick = Find.TickManager.TicksGame;
        comp.BeginEncounter(candidate);
        FleckMaker.Static(pos, map, FleckDefOf.PsycastAreaEffect, 4f);
        Messages.Message("PCL10_SplinterArrived".Translate(candidate.LabelShortCap),
            candidate, MessageTypeDefOf.ThreatBig);
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
    }

    public void ResolveBoss(Thing boss)
    {
        if (boss == null || activeSplinter == boss)
        {
            activeSplinter = null;
            pendingEventTick = -1;
            activity = 0f;
            lastEventTick = Find.TickManager.TicksGame;
        }
    }

    /// <summary>Explicit debug trigger; no alteration to source or reference folders.</summary>
    public void DebugCall()
    {
        lastEventTick = Find.TickManager.TicksGame - MinimumRepeatTicks;
        activity = Threshold + 500f;
        pendingEventTick = Find.TickManager.TicksGame + 250;
    }

    public void DebugReset()
    {
        ResetActivityFromSettings();
    }
}

/// <summary>Postfix only counts successful player psycasts of level 7–10.</summary>
[HarmonyPatch(typeof(Verb_CastAbility), "TryCastShot")]
internal static class Patch_AP5ArchotechCastActivity
{
    private static readonly FieldInfo AbilityField =
        AccessTools.Field(typeof(Verb_CastAbility), "ability");
    private static readonly PropertyInfo AbilityProperty =
        AccessTools.Property(typeof(Verb_CastAbility), "Ability");

    private static void Postfix(Verb_CastAbility __instance, bool __result)
    {
        if (!__result || __instance?.CasterPawn is not Pawn caster ||
            caster.Map == null || !caster.IsColonist) return;
        try
        {
            Ability ability = AbilityField?.GetValue(__instance) as Ability ??
                              AbilityProperty?.GetValue(__instance) as Ability;
            if (ability?.def == null || ability.def.level < 7 ||
                ability.def.abilityClass == null ||
                !typeof(Psycast).IsAssignableFrom(ability.def.abilityClass))
                return;
            caster.Map.GetComponent<MapComponent_AP5ArchotechActivity>()
                ?.AddCast(caster, ability.def);
        }
        catch (Exception ex)
        {
            Log.Warning("[PCL10] Failed to register Archotech activity: " + ex.Message);
        }
    }
}

[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
internal static class Patch_AP5ArchotechStatusGizmo
{
    private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
    {
        foreach (Gizmo gizmo in __result) yield return gizmo;
        if (__instance?.Map == null || !__instance.IsColonist ||
            __instance.GetPsylinkLevel() < 7) yield break;

        MapComponent_AP5ArchotechActivity activity =
            __instance.Map.GetComponent<MapComponent_AP5ArchotechActivity>();
        if (activity == null) yield break;
        if (!DebugSettings.ShowDevGizmos) yield break;
        yield return new Command_Action
        {
            defaultLabel = "DEV: Archotech Splinter auslösen",
            action = activity.DebugCall
        };
        yield return new Command_Action
        {
            defaultLabel = "DEV: Archotech-Aktivität zurücksetzen",
            action = activity.DebugReset
        };
    }
}

// Native RW1.7 right-hand controls layout: reserve one row in the same
// ref curBaseY used by the date/weather display. No pawn selection required.
[HarmonyPatch(typeof(GlobalControlsUtility), nameof(GlobalControlsUtility.DoDate),
    new[] { typeof(float), typeof(float), typeof(float) }, new[] { ArgumentType.Normal, ArgumentType.Normal, ArgumentType.Ref })]
internal static class Patch_AP1419ArchotechReadout
{
    private static void Postfix(float leftX, float width, ref float curBaseY)
    {
        if (Current.Game == null || !WorldRendererUtility.DrawingMap || Find.CurrentMap == null ||
            PsycasterLevel10Mod.Settings?.enableArchotechSplinter == false) return;
        var activity = Find.CurrentMap.GetComponent<MapComponent_AP5ArchotechActivity>();
        if (activity == null) return;
        const float rowHeight = 22f;
        curBaseY -= rowHeight;
        var oldFont = Text.Font;
        var oldAnchor = Text.Anchor;
        try
        {
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(leftX, curBaseY, width, rowHeight),
                "PCL10_ArchotechStatus".Translate(activity.Activity.ToString("F0")));
        }
        finally { Text.Font = oldFont; Text.Anchor = oldAnchor; }
    }
}

/// <summary>Global saved win/loss counters for balance and debug tracking.</summary>
public sealed class GameComponent_AP5SplinterRecords : GameComponent
{
    public int wins;
    public int losses;
    public GameComponent_AP5SplinterRecords(Game game) {}

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref wins, "PCL10_splinterWins", 0);
        Scribe_Values.Look(ref losses, "PCL10_splinterLosses", 0);
    }
}
