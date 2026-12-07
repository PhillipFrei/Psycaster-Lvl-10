using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>One persistent, unspent choice per gained psylink level.</summary>
public sealed class PendingPsycastChoice : IExposable
{
    public Pawn pawn;
    public int level;
    public bool promptedThisSession;

    public PendingPsycastChoice() { }
    public PendingPsycastChoice(Pawn pawn, int level)
    {
        this.pawn = pawn;
        this.level = level;
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "pawn");
        Scribe_Values.Look(ref level, "level", 0);
    }
}

/// <summary>
/// Choices survive save/load and are never silently consumed on menu cancellation.
/// Every earned level queues one choice, even if a single event advances multiple levels.
/// </summary>
public sealed class GameComponent_PsycastChoices : GameComponent
{
    private List<PendingPsycastChoice> pending = new();

    public GameComponent_PsycastChoices(Game game) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pending, "PCL10_pendingPsycastChoices", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            pending ??= new List<PendingPsycastChoice>();
            pending.RemoveAll(entry => entry == null || entry.pawn == null || entry.level < 1 || entry.level > 10);
        }
    }

    public void Enqueue(Pawn pawn, int level)
    {
        if (pawn == null || !pawn.IsColonist || level < 1 || level > 10) return;
        pending ??= new List<PendingPsycastChoice>();
        if (pending.Any(entry => entry.pawn == pawn && entry.level == level)) return;
        pending.Add(new PendingPsycastChoice(pawn, level));
    }

    public PendingPsycastChoice FirstFor(Pawn pawn) =>
        pending?.FirstOrDefault(entry => entry.pawn == pawn);

    public override void GameComponentTick()
    {
        if (pending == null || pending.Count == 0) return;
        if (Find.TickManager.TicksGame % 180 != 0) return;
        // Don't interrupt world generation, loading screens, or another open float menu.
        if (Find.CurrentMap == null || Find.WindowStack.IsOpen(typeof(FloatMenu))) return;
        foreach (var choice in pending)
        {
            if (choice.promptedThisSession || choice.pawn == null || choice.pawn.Map != Find.CurrentMap || !choice.pawn.IsColonist)
                continue;
            choice.promptedThisSession = true;
            OpenSelection(choice);
            break;
        }
    }

    public void OpenSelection(PendingPsycastChoice choice)
    {
        if (choice == null || choice.pawn == null || !pending.Contains(choice)) return;
        var pawn = choice.pawn;
        var available = DefDatabase<AbilityDef>.AllDefsListForReading
            .Where(def => def.level == choice.level &&
                          def.abilityClass != null &&
                          typeof(Psycast).IsAssignableFrom(def.abilityClass) &&
                          !pawn.abilities.AllAbilitiesForReading.Any(known => known.def == def))
            .OrderBy(def => def.label).ThenBy(def => def.defName).ToList();

        List<FloatMenuOption> options = new();
        foreach (var ability in available)
        {
            var selected = ability;
            options.Add(new FloatMenuOption(
                selected.LabelCap + "  —  " + (selected.description ?? "").Split('\n')[0],
                delegate
                {
                    if (pawn.DestroyedOrNull() || pawn.GetPsylinkLevel() < choice.level || !pending.Contains(choice)) return;
                    if (pawn.abilities.AllAbilitiesForReading.Any(known => known.def == selected)) return;
                    pawn.abilities.GainAbility(selected);
                    pending.Remove(choice);
                    Messages.Message("Psycast gelernt: " + selected.LabelCap, pawn, MessageTypeDefOf.PositiveEvent);
                }));
        }

        if (options.Count == 0)
        {
            options.Add(new FloatMenuOption(
                "Keine ungewählte Fähigkeit für Level " + choice.level + " verfügbar (Auswahl bleibt gespeichert).", null));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}

internal sealed class PsylinkSnapshot
{
    public int level;
    public HashSet<AbilityDef> alreadyKnown;

    public PsylinkSnapshot(Pawn pawn)
    {
        level = pawn.GetPsylinkLevel();
        alreadyKnown = pawn.abilities == null
            ? new HashSet<AbilityDef>()
            : pawn.abilities.AllAbilitiesForReading.Select(a => a.def).ToHashSet();
    }
}

internal static class PsylinkLevelChange
{
    public static PsylinkSnapshot Capture(Pawn pawn) => pawn == null ? null : new PsylinkSnapshot(pawn);

    public static void Commit(Pawn pawn, PsylinkSnapshot before)
    {
        if (pawn == null || before == null || !pawn.IsColonist || pawn.abilities == null || Current.Game == null)
            return;
        int newLevel = pawn.GetPsylinkLevel();
        if (newLevel <= before.level) return;

        // Vanilla (and other extensions) may have already awarded a random power.
        // Remove ONLY new psycasts, never already learned powers or non-psycast abilities.
        foreach (var gained in pawn.abilities.AllAbilitiesForReading.ToList())
        {
            if (gained?.def == null || before.alreadyKnown.Contains(gained.def)) continue;
            if (gained.def.level <= 0 || gained.def.level > newLevel ||
                gained.def.abilityClass == null || !typeof(Psycast).IsAssignableFrom(gained.def.abilityClass))
                continue;
            pawn.abilities.abilities.Remove(gained);
        }

        var component = Current.Game.GetComponent<GameComponent_PsycastChoices>();
        if (component == null) return;
        for (int level = Math.Max(1, before.level + 1); level <= Math.Min(newLevel, 10); level++)
            component.Enqueue(pawn, level);
    }
}

internal static class TranscendGate
{
    [ThreadStatic] public static int PermitCount;
    public static bool Permitted => PermitCount > 0;
}

// Royalty ceremonies, anima linking and several direct level-granting effects use this.
[HarmonyPatch(typeof(PawnUtility), nameof(PawnUtility.ChangePsylinkLevel))]
internal static class Patch_PawnUtilityPsylink
{
    private static bool Prefix(Pawn pawn, ref int levelOffset, ref PsylinkSnapshot __state)
    {
        __state = PsylinkLevelChange.Capture(pawn);
        if (pawn == null || levelOffset <= 0 || TranscendGate.Permitted) return true;
        // A multi-level quest reward must not skip the threshold at level six.
        levelOffset = Math.Min(levelOffset, Math.Max(0, 6 - pawn.GetPsylinkLevel()));
        return levelOffset > 0;
    }

    private static void Postfix(Pawn pawn, PsylinkSnapshot __state) =>
        PsylinkLevelChange.Commit(pawn, __state);
}

// Royalty neuroformers upgrade the hediff directly. Capture that path separately.
[HarmonyPatch(typeof(CompUseEffect_InstallImplant), nameof(CompUseEffect_InstallImplant.DoEffect))]
internal static class Patch_InstallNeuroformer
{
    private static void Prefix(CompUseEffect_InstallImplant __instance, Pawn user,
        ref PsylinkSnapshot __state)
    {
        __state = __instance.Props.hediffDef == HediffDefOf.PsychicAmplifier
            ? PsylinkLevelChange.Capture(user) : null;
        if (__instance.parent.def == PCL10_DefOf.PCL10_TranscendedNeuroformer)
            TranscendGate.PermitCount++;
    }

    private static void Postfix(CompUseEffect_InstallImplant __instance, Pawn user, PsylinkSnapshot __state)
    {
        if (__instance.parent.def == PCL10_DefOf.PCL10_TranscendedNeuroformer)
            TranscendGate.PermitCount = Math.Max(0, TranscendGate.PermitCount - 1);
        PsylinkLevelChange.Commit(user, __state);
    }

    // Revoke the temporary permit even if another mod's implant-use logic throws.
    private static Exception Finalizer(CompUseEffect_InstallImplant __instance, Exception __exception)
    {
        if (__exception != null && __instance.parent.def == PCL10_DefOf.PCL10_TranscendedNeuroformer)
            TranscendGate.PermitCount = Math.Max(0, TranscendGate.PermitCount - 1);
        return __exception;
    }
}

// Direct calls to Hediff_Psylink.ChangeLevel may bypass PawnUtility.
[HarmonyPatch]
internal static class Patch_DirectPsylinkChange
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(Hediff_Psylink), nameof(Hediff_Psylink.ChangeLevel));

    private static bool Prefix(Hediff_Psylink __instance, ref int __0, ref PsylinkSnapshot __state)
    {
        var pawn = __instance.pawn;
        __state = PsylinkLevelChange.Capture(pawn);
        if (pawn == null || __0 <= 0 || TranscendGate.Permitted) return true;
        __0 = Math.Min(__0, Math.Max(0, 6 - pawn.GetPsylinkLevel()));
        return __0 > 0;
    }

    private static void Postfix(Hediff_Psylink __instance, PsylinkSnapshot __state) =>
        PsylinkLevelChange.Commit(__instance.pawn, __state);
}

[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
internal static class Patch_PsycastSelectionGizmo
{
    private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
    {
        foreach (var gizmo in __result) yield return gizmo;
        if (!__instance.IsColonist || Current.Game == null) yield break;

        var choices = Current.Game.GetComponent<GameComponent_PsycastChoices>();
        var next = choices?.FirstFor(__instance);
        if (next == null) yield break;
        yield return new Command_Action
        {
            defaultLabel = "Psycast wählen (Level " + next.level + ")",
            defaultDesc = "Wähle einen noch unbekannten Psycast. Die Auswahl bleibt bei Abbruch und beim Speichern erhalten.",
            action = () => choices.OpenSelection(next)
        };
    }
}

// The native psychic entropy tracker otherwise hard-caps usable psycast levels at 6.
// Actual ability use is still constrained by the pawn's psylink and learned abilities.
[HarmonyPatch(typeof(Pawn_PsychicEntropyTracker), nameof(Pawn_PsychicEntropyTracker.MaxAbilityLevel), MethodType.Getter)]
internal static class Patch_PsycastMaxBand
{
    private static void Postfix(ref int __result)
    {
        if (__result == 6) __result = 10;
    }
}
