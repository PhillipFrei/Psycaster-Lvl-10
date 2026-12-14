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
public sealed class AP1418LevelReward : IExposable
{
    public Pawn pawn;
    public int rewarded;
    public int queued;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "pawn");
        Scribe_Values.Look(ref rewarded, "rewarded", 0);
        Scribe_Values.Look(ref queued, "queued", 0);
    }
}

public sealed class GameComponent_PsycastChoices : GameComponent
{
    private List<PendingPsycastChoice> pending = new();
    private List<AP1418LevelReward> levelRewards = new();
    private const int RewardMask = 2046; // bits 1 through 10
    private bool flushingEditorRewards;

    private static int Through(int level) => (1 << (Math.Clamp(level, 0, 10) + 1)) - 2;
    private AP1418LevelReward RewardFor(Pawn pawn) => levelRewards?.FirstOrDefault(e => e?.pawn == pawn);
    private bool Rewarded(Pawn pawn, int level) => ((RewardFor(pawn)?.rewarded ?? 0) & (1 << level)) != 0;
    private bool Queued(Pawn pawn, int level) => ((RewardFor(pawn)?.queued ?? 0) & (1 << level)) != 0;

    // Legacy saves contain abilities and pending rights, but no record of spent rights.
    // Infer only already-known genuine levels, never auto-grant merely on load.
    private AP1418LevelReward GetRewardState(Pawn pawn, int previous)
    {
        var entry = RewardFor(pawn);
        if (entry != null) return entry;
        entry = new AP1418LevelReward { pawn = pawn };
        var genes = AP13PsycastCatalog.GeneAbilities();
        if (pawn.abilities != null)
            foreach (var a in pawn.abilities.AllAbilitiesForReading)
                if (a?.def != null && a.def.level <= previous &&
                    AP13PsycastCatalog.Rejection(a.def, genes) == null &&
                    !pending.Any(c => c.pawn == pawn && c.level == a.def.level))
                    entry.rewarded |= 1 << a.def.level;
        levelRewards.Add(entry);
        return entry;
    }

    internal void MarkRewarded(Pawn pawn, int level)
    {
        if (level < 1 || level > 10) return;
        var entry = GetRewardState(pawn, level - 1);
        entry.rewarded |= 1 << level;
        entry.queued &= ~(1 << level);
        ClearLevelFor(pawn, level);
    }

    internal void QueueEditorRewards(Pawn pawn, int previous, int actual)
    {
        if (pawn == null || pawn.Dead || pawn.abilities == null || !PsylinkLevelChange.NativeOnly(pawn) ||
            actual < 0 || actual > 10 || pawn.GetPsylinkLevel() != actual) return;
        var entry = GetRewardState(pawn, previous);
        // Keep spent rights forever. A slider dragged down before closing does not
        // award levels above its final position. A later ascent may fill missing legacy levels.
        entry.queued &= Through(actual);
        if (actual > previous)
            entry.queued |= Through(actual) & ~entry.rewarded;
        Log.Message("[PCL10/AP14.18/REWARD] editor " + pawn.thingIDNumber + " " + previous + " -> " + actual +
            " | rewarded=" + entry.rewarded + " queued=" + entry.queued);
    }

    public override void GameComponentUpdate()
    {
        base.GameComponentUpdate();
        if (flushingEditorRewards || Scribe.mode != LoadSaveMode.Inactive ||
            PCL10_AP137PawnEditor.LevelEditorOpen || AP13Debug.ChangingPawn != null ||
            levelRewards == null || !levelRewards.Any(e => e != null && e.queued != 0)) return;
        flushingEditorRewards = true;
        try
        {
            foreach (var entry in levelRewards.ToList())
            {
                if (entry == null || entry.queued == 0) continue;
                var pawn = entry.pawn;
                if (pawn == null || pawn.Destroyed || pawn.Dead) { entry.queued = 0; continue; }
                if (pawn.abilities == null || !PsylinkLevelChange.NativeOnly(pawn)) continue;
                int actual = pawn.GetPsylinkLevel();
                if (actual < 0 || actual > 10) continue;
                entry.queued &= Through(actual) & ~entry.rewarded;
                if (entry.queued == 0) continue;
                var pool = AP13PsycastCatalog.Available(pawn, AP13PsycastSource.All, 0, false);
                for (int level = 1; level <= actual; level++)
                {
                    int bit = 1 << level;
                    if ((entry.queued & bit) == 0) continue;
                    entry.queued &= ~bit; // one attempt; never repeat an exception every GUI frame
                    try
                    {
                        var candidates = pool.Where(d => d.level == level &&
                            AP13PsycastCatalog.CanLearn(pawn, d, AP13PsycastSource.All)).ToList();
                        if (candidates.Count == 0)
                        {
                            Log.Warning("[PCL10/AP14.18/REWARD] No available psycast for " + pawn.thingIDNumber + " L" + level);
                            Enqueue(pawn, level); // preserve an unspent right for a colonist
                            continue;
                        }
                        var selected = candidates[Rand.Range(0, candidates.Count)];
                        pawn.abilities.GainAbility(selected);
                        if (!pawn.abilities.AllAbilitiesForReading.Any(a => a?.def == selected))
                        {
                            Enqueue(pawn, level);
                            continue;
                        }
                        MarkRewarded(pawn, level);
                        Log.Message("[PCL10/AP14.18/REWARD] granted " + pawn.thingIDNumber + " L" + level + " " + selected.defName);
                    }
                    catch (Exception ex)
                    {
                        Enqueue(pawn, level);
                        Log.Warning("[PCL10/AP14.18/REWARD] grant failed for " + pawn.thingIDNumber + " L" + level + ": " + ex.Message);
                    }
                }
            }
        }
        finally { flushingEditorRewards = false; }
    }

    public GameComponent_PsycastChoices(Game game) { }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref pending, "PCL10_pendingPsycastChoices", LookMode.Deep);
        Scribe_Collections.Look(ref levelRewards, "PCL10_AP1418_levelRewards", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            pending ??= new List<PendingPsycastChoice>();
            levelRewards ??= new List<AP1418LevelReward>();
            levelRewards.RemoveAll(e => e == null || e.pawn == null);
            foreach (var entry in levelRewards) { entry.rewarded &= RewardMask; entry.queued &= RewardMask & ~entry.rewarded; }
            pending.RemoveAll(entry => entry == null || entry.pawn == null || entry.level < 1 || entry.level > 10);
        }
    }

    public void Enqueue(Pawn pawn, int level)
    {
        if (pawn == null || !pawn.IsColonist || level < 1 || level > 10) return;
        pending ??= new List<PendingPsycastChoice>();
        if (Rewarded(pawn, level) || pending.Any(entry => entry.pawn == pawn && entry.level == level)) return;
        pending.Add(new PendingPsycastChoice(pawn, level));
    }

    internal int ClearFor(Pawn pawn)
    {
        var entry = RewardFor(pawn);
        if (entry != null) entry.queued = 0;
        return pending?.RemoveAll(e => e.pawn == pawn) ?? 0;
    }
    internal int ClearLevelFor(Pawn pawn, int level) => pending?.RemoveAll(e => e.pawn == pawn && e.level == level) ?? 0;
    internal string PendingLevels(Pawn pawn) => string.Join(",", pending?.Where(e => e.pawn == pawn).Select(e => e.level) ?? Enumerable.Empty<int>());

    public PendingPsycastChoice FirstFor(Pawn pawn) =>
        pending?.Where(entry => entry.pawn == pawn && entry.level <= pawn.GetPsylinkLevel() && !Rewarded(pawn, entry.level) && !Queued(pawn, entry.level))
            .OrderBy(entry => entry.level).FirstOrDefault();

    public override void GameComponentTick()
    {
        if (pending == null || pending.Count == 0) return;
        if (Find.TickManager.TicksGame % 180 != 0) return;
        // Don't interrupt world generation, loading screens, or another open float menu.
        if (Find.CurrentMap == null || PCL10_AP137PawnEditor.LevelEditorOpen || Find.WindowStack.IsOpen(typeof(FloatMenu))) return;
        foreach (var choice in pending)
        {
            if (choice.promptedThisSession || choice.pawn == null || Rewarded(choice.pawn, choice.level) || Queued(choice.pawn, choice.level) || choice.pawn.Map != Find.CurrentMap || !choice.pawn.IsColonist ||
                choice.pawn.abilities == null || choice.level > choice.pawn.GetPsylinkLevel())
                continue;
            choice.promptedThisSession = true;
            OpenSelection(choice);
            break;
        }
    }

    public void OpenSelection(PendingPsycastChoice choice)
    {
        if (choice == null || choice.pawn == null || choice.pawn.abilities == null ||
            !choice.pawn.IsColonist || choice.level > choice.pawn.GetPsylinkLevel() || !pending.Contains(choice) || Rewarded(choice.pawn, choice.level) || Queued(choice.pawn, choice.level)) return;
        var pawn = choice.pawn;
        var available = AP13PsycastCatalog.Available(pawn, AP13PsycastSource.All, choice.level, false);

        List<FloatMenuOption> options = new();
        foreach (var ability in available)
        {
            var selected = ability;
            options.Add(new FloatMenuOption(
                AP13PsycastCatalog.Display(selected) + "  —  " + (selected.description ?? "").Split('\n')[0],
                delegate
                {
                    if (pawn.DestroyedOrNull() || pawn.Dead || !pawn.IsColonist || pawn.abilities == null ||
                        !pending.Contains(choice) || Rewarded(pawn, choice.level) || Queued(pawn, choice.level) || pawn.GetPsylinkLevel() < choice.level ||
                        selected.level != choice.level || !AP13PsycastCatalog.CanLearn(pawn, selected, AP13PsycastSource.All)) return;
                    pawn.abilities.GainAbility(selected);
                    if (!pawn.abilities.AllAbilitiesForReading.Any(known => known.def == selected)) return;
                    MarkRewarded(pawn, choice.level);
                    Messages.Message("PCL10_PsycastLearned".Translate(selected.LabelCap), pawn, MessageTypeDefOf.PositiveEvent);
                }));
        }

        if (options.Count == 0)
        {
            options.Add(new FloatMenuOption(
                "PCL10_NoPsycastAvailable".Translate(choice.level), null));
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
    // Three native paths can nest. Only the outermost native progression for this
    // pawn owns the snapshot. No shared cross-pawn suppression; finalizers release on errors.
    [ThreadStatic] private static Dictionary<Pawn, PsylinkSnapshot> active;

    internal static bool NativeOnly(Pawn pawn) => pawn?.health != null &&
        pawn.health.hediffSet.hediffs.OfType<Hediff_Psylink>().All(h => h.def == HediffDefOf.PsychicAmplifier) &&
        pawn.health.hediffSet.hediffs.OfType<Hediff_Psylink>().Count() <= 1;

    public static PsylinkSnapshot Capture(Pawn pawn)
    {
        if (pawn == null || !pawn.IsColonist || pawn.abilities == null || Current.Game == null ||
            AP13Debug.ChangingPawn == pawn || !NativeOnly(pawn)) return null;
        int level = pawn.GetPsylinkLevel();
        if (level < 0 || level > 10) return null;
        active ??= new Dictionary<Pawn, PsylinkSnapshot>();
        if (active.ContainsKey(pawn)) return null;
        var state = new PsylinkSnapshot(pawn);
        active.Add(pawn, state);
        return state;
    }

    internal static bool ActiveFor(Pawn pawn) => pawn != null && active?.ContainsKey(pawn) == true;

    public static void Release(Pawn pawn, PsylinkSnapshot state)
    {
        if (state != null && pawn != null && active != null &&
            active.TryGetValue(pawn, out var current) && ReferenceEquals(current, state))
            active.Remove(pawn);
    }

    public static void Finish(Pawn pawn, PsylinkSnapshot state)
    {
        if (state == null) return;
        try { Commit(pawn, state); }
        finally { Release(pawn, state); }
    }

    private static void Commit(Pawn pawn, PsylinkSnapshot before)
    {
        if (pawn == null || before == null || AP13Debug.ChangingPawn == pawn || !pawn.IsColonist || pawn.abilities == null || Current.Game == null)
            return;
        int newLevel = pawn.GetPsylinkLevel();
        if (!NativeOnly(pawn) || newLevel < 0 || newLevel > 10 || newLevel <= before.level) return;

        // The native random grant is already suppressed in our transaction.
        // Keep the defensive cleanup restricted to native/own grants at newly earned levels;
        // never infer that a simultaneous foreign grant belongs to this transaction.
        foreach (var gained in pawn.abilities.AllAbilitiesForReading.ToList())
        {
            if (gained?.def == null || before.alreadyKnown.Contains(gained.def)) continue;
            if (gained.def.level <= before.level || gained.def.level > newLevel) continue;
            if (AP13PsycastCatalog.Managed(gained.def)) pawn.abilities.RemoveAbility(gained.def);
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
    [ThreadStatic] private static Dictionary<Pawn, int> implantPermits;
    internal static bool PermittedFor(Pawn pawn) => Permitted || AP13Debug.ChangingPawn == pawn ||
        (pawn != null && implantPermits?.ContainsKey(pawn) == true);
    internal static void EnterImplant(Pawn pawn)
    {
        implantPermits ??= new Dictionary<Pawn, int>();
        implantPermits.TryGetValue(pawn, out int n);
        implantPermits[pawn] = n + 1;
    }
    internal static void LeaveImplant(Pawn pawn)
    {
        if (implantPermits == null || pawn == null || !implantPermits.TryGetValue(pawn, out int n)) return;
        if (n <= 1) implantPermits.Remove(pawn); else implantPermits[pawn] = n - 1;
    }
}

// Royalty ceremonies, anima linking and several direct level-granting effects use this.
[HarmonyPatch(typeof(PawnUtility), nameof(PawnUtility.ChangePsylinkLevel), new[] { typeof(Pawn), typeof(int), typeof(bool) })]
internal static class Patch_PawnUtilityPsylink
{
    private static bool Prefix(Pawn pawn, ref int levelOffset, ref PsylinkSnapshot __state)
    {
        __state = PsylinkLevelChange.Capture(pawn);
        if (pawn == null || levelOffset <= 0 || TranscendGate.PermittedFor(pawn) ||
            !PsylinkLevelChange.NativeOnly(pawn)) return true;
        // A multi-level quest reward must not skip the threshold at level six.
        levelOffset = (int)Math.Min(levelOffset, Math.Max(0L, 6L - (pawn.GetMainPsylinkSource()?.level ?? 0)));
        return levelOffset > 0;
    }

    private static void Postfix(Pawn pawn, PsylinkSnapshot __state) =>
        PsylinkLevelChange.Finish(pawn, __state);

    private static Exception Finalizer(Pawn pawn, PsylinkSnapshot __state, Exception __exception)
    {
        PsylinkLevelChange.Release(pawn, __state);
        return __exception;
    }
}

// Royalty neuroformers upgrade the hediff directly. Capture that path separately.
[HarmonyPatch(typeof(CompUseEffect_InstallImplant), nameof(CompUseEffect_InstallImplant.DoEffect), new[] { typeof(Pawn) })]
internal static class Patch_InstallNeuroformer
{
    private sealed class ImplantState
    {
        internal PsylinkSnapshot snapshot;
        internal bool permit;
    }

    private static void Prefix(CompUseEffect_InstallImplant __instance, Pawn user, ref ImplantState __state)
    {
        if (user == null || __instance.Props.hediffDef != HediffDefOf.PsychicAmplifier) return;
        __state = new ImplantState { snapshot = PsylinkLevelChange.Capture(user) };
        if (__instance.parent.def == PCL10_DefOf.PCL10_TranscendedNeuroformer)
        {
            TranscendGate.EnterImplant(user);
            __state.permit = true;
        }
    }

    private static void Close(Pawn user, ImplantState state)
    {
        if (state?.permit != true) return;
        state.permit = false;
        TranscendGate.LeaveImplant(user);
    }

    private static void Postfix(Pawn user, ImplantState __state)
    {
        Close(user, __state);
        PsylinkLevelChange.Finish(user, __state?.snapshot);
    }

    private static Exception Finalizer(Pawn user, ImplantState __state, Exception __exception)
    {
        Close(user, __state);
        PsylinkLevelChange.Release(user, __state?.snapshot);
        return __exception;
    }
}

// Direct calls to Hediff_Psylink.ChangeLevel may bypass PawnUtility.
[HarmonyPatch]
internal static class Patch_DirectPsylinkChange
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(Hediff_Psylink), nameof(Hediff_Psylink.ChangeLevel), new[] { typeof(int), typeof(bool) });

    private static bool Prefix(Hediff_Psylink __instance, ref int __0, ref PsylinkSnapshot __state)
    {
        var pawn = __instance.pawn;
        if (__instance.def != HediffDefOf.PsychicAmplifier) return true;
        __state = PsylinkLevelChange.Capture(pawn);
        if (pawn == null || __0 <= 0 || TranscendGate.PermittedFor(pawn)) return true;
        __0 = (int)Math.Min(__0, Math.Max(0L, 6L - __instance.level));
        return __0 > 0;
    }

    private static void Postfix(Hediff_Psylink __instance, PsylinkSnapshot __state) =>
        PsylinkLevelChange.Finish(__instance.pawn, __state);

    private static Exception Finalizer(Hediff_Psylink __instance, PsylinkSnapshot __state, Exception __exception)
    {
        PsylinkLevelChange.Release(__instance.pawn, __state);
        return __exception;
    }
}

// The native helper both awards a random cast and sends its letter. During our
// native free-choice transaction, suppress that helper, not the level/entropy changes.
// Direct additions outside these transactions and all NPC/foreign psylinks stay native.
[HarmonyPatch]
internal static class Patch_AP13NativeRandomGrant
{
    private static MethodBase TargetMethod() =>
        AccessTools.Method(typeof(Hediff_Psylink), "TryGiveAbilityOfLevel", new[] { typeof(int), typeof(bool) });

    private static bool Prefix(Hediff_Psylink __instance) =>
        __instance.def != HediffDefOf.PsychicAmplifier ||
        (!PsylinkLevelChange.ActiveFor(__instance.pawn) && AP13Debug.ChangingPawn != __instance.pawn);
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
            defaultLabel = "PCL10_ChoosePsycast".Translate(next.level),
            defaultDesc = "PCL10_ChoosePsycastDesc".Translate(),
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


// AP13.1: test-only command; separate from all approved ability textures.
[HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
internal static class Patch_AP13DebugGizmo
{
    private static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
    {
        foreach (var g in __result) yield return g;
        if (!AP13Debug.Eligible(__instance)) yield break;
        yield return new Command_Action {
            defaultLabel = "DEV: Psycaster",
            defaultDesc = "AP13-Testwerkzeuge für genau diesen Kolonisten.",
            icon = TexCommand.DesirePower,
            action = () => AP13Debug.Open(__instance)
        };
        // AP14.21.1: cooldown-only reset; no removal or resource refill.
        yield return new Command_Action {
            defaultLabel = "DEV: Abklingzeiten auf 0",
            defaultDesc = "Setzt nur die Abklingzeiten der eigenen Psycaster-Level-10-Zauber dieses Kolonisten zurück. Psyfokus, Neuralhitze und andere Fähigkeiten bleiben unverändert.",
            icon = TexCommand.DesirePower,
            action = () => AP13Debug.ResetOwnCooldowns(__instance)
        };
        yield return new Command_Action {
            defaultLabel = "DEV: Psycasts zurücksetzen",
            defaultDesc = "Alle echten Psycasts dieses Kolonisten entfernen. Psylink, Genfähigkeiten und andere Fähigkeiten behalten. Bestätigung erforderlich.",
            icon = TexCommand.DesirePower,
            action = () => AP13Debug.ConfirmReset(__instance, true)
        };
    }
}

// One catalog for learning, browsing, reset and diagnostics. Never patch global
// AbilityDef.level/IsPsycast or another mod's general ability list.
internal enum AP13PsycastSource { All, Own, Vanilla, Foreign }

internal static class AP13PsycastCatalog
{
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
        { "SuperheroGenesBase.Mod", "SuperheroGenes.Villains", "SuperheroGenes.Heroes" };

    internal static HashSet<AbilityDef> GeneAbilities() =>
        DefDatabase<GeneDef>.AllDefsListForReading.Where(g => g?.abilities != null)
            .SelectMany(g => g.abilities).Where(d => d != null).ToHashSet();

    internal static string Rejection(AbilityDef d, HashSet<AbilityDef> genes)
    {
        if (d == null) return "null";
        string package = d.modContentPack?.PackageId;
        if (string.IsNullOrEmpty(package) || string.IsNullOrEmpty(d.defName)) return "missing-origin-or-id";
        if (Excluded.Contains(package) || d.defName.StartsWith("SHG_", StringComparison.OrdinalIgnoreCase))
            return "superhero-genes";
        if (genes.Contains(d)) return "gene-granted";
        if (!d.IsPsycast || d.abilityClass == null || !typeof(Psycast).IsAssignableFrom(d.abilityClass))
            return "not-native-psycast";
        if (d.level < 1 || d.level > 10) return "outside-level-1-10";
        return null;
    }

    internal static bool Genuine(AbilityDef d) => Rejection(d, GeneAbilities()) == null;

    internal static AP13PsycastSource Source(AbilityDef d) =>
        d != null && !string.IsNullOrEmpty(d.defName) && PCL10_AP12AI.Own(d) ? AP13PsycastSource.Own :
        string.Equals(d?.modContentPack?.PackageId, "ludeon.rimworld.royalty", StringComparison.OrdinalIgnoreCase)
            ? AP13PsycastSource.Vanilla : AP13PsycastSource.Foreign;

    internal static bool Matches(AbilityDef d, AP13PsycastSource source) =>
        source == AP13PsycastSource.All || Source(d) == source;

    internal static bool Managed(AbilityDef d) => Genuine(d) && Source(d) != AP13PsycastSource.Foreign;

    internal static string SourceName(AP13PsycastSource source) => source switch
    {
        AP13PsycastSource.Own => "Eigene Psycasts",
        AP13PsycastSource.Vanilla => "Vanilla / Royalty",
        AP13PsycastSource.Foreign => "Andere Mods",
        _ => "Alle echten Psycasts"
    };

    internal static string Display(AbilityDef d) =>
        "L" + d.level.ToString("00") + " | " + d.LabelCap + " [" +
        (Source(d) == AP13PsycastSource.Foreign ? d.modContentPack.PackageId : SourceName(Source(d))) + "]";

    // Fresh snapshot per operation: one GeneDef scan, no stale static cache across games.
    // Unknown abilities only. Numeric ordering, stable name/package/ID tie-breaks.
    internal static List<AbilityDef> Available(Pawn pawn, AP13PsycastSource source, int level, bool byName)
    {
        if (pawn?.abilities == null || pawn.Dead || level < 0 || level > 10) return new List<AbilityDef>();
        int max = pawn.GetPsylinkLevel();
        if (max < 1 || max > 10 || level > max) return new List<AbilityDef>();
        var genes = GeneAbilities();
        var known = pawn.abilities.AllAbilitiesForReading.Where(a => a?.def != null).Select(a => a.def).ToHashSet();
        var defs = DefDatabase<AbilityDef>.AllDefsListForReading.Where(d =>
            Rejection(d, genes) == null && Matches(d, source) && d.level <= max &&
            (level == 0 || d.level == level) && !known.Contains(d));
        var ordered = byName
            ? defs.OrderBy(d => d.label ?? d.defName, StringComparer.CurrentCultureIgnoreCase).ThenBy(d => d.level)
            : defs.OrderBy(d => d.level).ThenBy(d => d.label ?? d.defName, StringComparer.CurrentCultureIgnoreCase);
        return ordered.ThenBy(d => d.modContentPack.PackageId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.defName, StringComparer.Ordinal).ToList();
    }

    internal static bool CanLearn(Pawn pawn, AbilityDef d, AP13PsycastSource source)
    {
        if (pawn?.abilities == null || pawn.Dead || !Genuine(d) || !Matches(d, source)) return false;
        int max = pawn.GetPsylinkLevel();
        return max >= d.level && max <= 10 && !pawn.abilities.AllAbilitiesForReading.Any(a => a?.def == d);
    }

    internal static List<AbilityDef> ResetTargets(Pawn pawn, bool foreign)
    {
        var genes = GeneAbilities();
        return pawn.abilities.AllAbilitiesForReading.Select(a => a?.def).Where(d =>
            Rejection(d, genes) == null && (foreign || Source(d) != AP13PsycastSource.Foreign))
            .Distinct().OrderBy(d => d.level).ThenBy(d => d.defName, StringComparer.Ordinal).ToList();
    }
}

internal static class AP13Debug
{
    [ThreadStatic] internal static Pawn ChangingPawn;
    internal static bool Eligible(Pawn p) =>
        Prefs.DevMode && Current.Game != null && p != null && !p.Dead && !p.Destroyed &&
        p.Spawned && p.IsColonist && p.Faction == Faction.OfPlayer && !p.IsSlave && !p.IsPrisoner &&
        p.abilities != null && Find.Selector.SingleSelectedThing == p;

    internal static bool Genuine(AbilityDef d) => AP13PsycastCatalog.Genuine(d);

    private static bool Managed(AbilityDef d) => AP13PsycastCatalog.Managed(d);

    private static bool Idle(Pawn p)
    {
        if (!Eligible(p)) return false;
        var job = p.CurJob;
        if (p.InMentalState || job?.ability != null || job?.def?.abilityCasting == true ||
            p.jobs == null || p.jobs.jobQueue.Count != 0)
        {
            Messages.Message("DEV: Erst aktive Fähigkeit beenden und Auftragswarteschlange leeren.",
                p, MessageTypeDefOf.RejectInput);
            return false;
        }
        return true;
    }

    private static GameComponent_PsycastChoices Choices => Current.Game?.GetComponent<GameComponent_PsycastChoices>();
    private static void Notice(Pawn p, string msg)
    {
        Log.Message("[PCL10/AP13] " + p.LabelShort + ": " + msg);
        Messages.Message("DEV: " + msg, p, MessageTypeDefOf.NeutralEvent);
    }

    internal static void Open(Pawn p)
    {
        if (!Eligible(p)) return;
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption> {
            new("Alle eigenen + Vanilla-Psycasts entfernen (Psylink behalten)", () => ConfirmReset(p, false)),
            new("Alle echten Psycasts einschließlich Fremdmods entfernen", () => ConfirmReset(p, true)),
            new("Psylink-Level 0–10 setzen", () => Levels(p, false)),
            new("Eigene Psycasts eines Levels freischalten", () => Levels(p, true)),
            new("Alle eigenen Psycasts bis zum aktuellen Level freischalten", () => Grant(p, 0)),
            new("Psycast-Browser: eigene / Vanilla / andere Mods", () => Browser(p)),
            new("Psyfokus füllen, Neuralhitze und eigene/Vanilla-CDs zurücksetzen", () => Resources(p)),
            new("Diagnose: ausgewählter Kolonist (Player.log)", () => DiagnosePawn(p)),
            new("Diagnose: alle geladenen AbilityDefs (Player.log)", () => DiagnoseDefs(p)),
            new("Diagnose: Gizmos, Neuroformer, Trainer und Gegenstände (Player.log)", () => DiagnoseResources(p))
        }));
    }

    internal static void ConfirmReset(Pawn p, bool foreign)
    {
        if (!Idle(p)) return;
        var targets = AP13PsycastCatalog.ResetTargets(p, foreign);
        string counts = string.Join(", ", targets.GroupBy(AP13PsycastCatalog.Source)
            .Select(g => AP13PsycastCatalog.SourceName(g.Key) + ": " + g.Count()));
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption> {
            new($"Bestätigen: {targets.Count} Psycasts entfernen ({counts}); offene Auswahl verwerfen", () => Reset(p, foreign)),
            new("Abbrechen (nichts verändern)", () => { })
        }));
    }

    private static void Reset(Pawn p, bool foreign)
    {
        if (!Idle(p)) return;
        var remove = AP13PsycastCatalog.ResetTargets(p, foreign);
        foreach (var d in remove)
            if (AP13PsycastCatalog.Genuine(d)) p.abilities.RemoveAbility(d);
        var remaining = p.abilities.AllAbilitiesForReading.Select(a => a?.def).ToHashSet();
        int n = remove.Count(d => !remaining.Contains(d));
        // A provider may expose non-removable abilities. Do not claim success or
        // discard pending choices on partial removal.
        int queue = n == remove.Count ? Choices?.ClearFor(p) ?? 0 : 0;
        foreach (var d in remove.Where(remaining.Contains))
            Log.Warning("[PCL10/AP13/RESET] Nicht entfernt: " + d.defName);
        Notice(p, $"{n}/{remove.Count} Psycasts entfernt; {queue} offene Auswahl(en) verworfen; Psylink {p.GetPsylinkLevel()}.");
    }

    private static void Levels(Pawn p, bool grant)
    {
        if (!Eligible(p)) return;
        var options = new List<FloatMenuOption>();
        for (int l = grant ? 1 : 0; l <= 10; l++)
        {
            int level = l;
            Action action = () => { if (grant) Grant(p, level); else SetLevel(p, level); };
            options.Add(new FloatMenuOption("Level " + level, grant && level > p.GetPsylinkLevel() ? null : action));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void SetLevel(Pawn p, int level)
    {
        if (!Idle(p) || level < 0 || level > 10 || ChangingPawn != null) return;
        // Native GetPsylinkLevel sums Hediff_Psylink instances, but ChangePsylinkLevel
        // only edits the main PsychicAmplifier. Refuse mixed or duplicate sources rather than guess.
        var links = p.health.hediffSet.hediffs.OfType<Hediff_Psylink>().ToList();
        if (links.Count > 1 || links.Any(x => x.def != HediffDefOf.PsychicAmplifier))
        { Notice(p, "Leveländerung gesperrt: mehrere oder fremde Psylink-Quellen. Erst Diagnose auswerten."); return; }
        int previous = p.GetPsylinkLevel();
        int native = links.Count == 0 ? 0 : links[0].level;
        if (previous < 0 || previous > 10 || native != previous)
        { Notice(p, "Ungültiger/abweichender Ist-Level " + previous + " (native Quelle " + native + "): zuerst Diagnose, keine automatische Reparatur."); return; }
        if (previous == level) { Notice(p, "Psylink bereits " + level + "."); return; }
        var before = p.abilities.AllAbilitiesForReading.Select(a => a.def).ToHashSet();
        ChangingPawn = p;
        try
        {
            // Pawn-specific permit via ChangingPawn; no shared TranscendGate bypass.
            if (level == 0)
            {
                var h = p.GetMainPsylinkSource();
                if (h != null && h.def == HediffDefOf.PsychicAmplifier) p.health.RemoveHediff(h);
            }
            else
            {
                // In 1.7 PawnUtility creates a new Hediff_Level at 1 BEFORE
                // applying the offset. Create it with offset zero, then use measured delta.
                if (p.GetMainPsylinkSource() == null)
                    PawnUtility.ChangePsylinkLevel(p, 0, false);
                int current = p.GetPsylinkLevel();
                if (p.GetMainPsylinkSource()?.level == current && current >= 1 && current <= 10 && current != level)
                    PawnUtility.ChangePsylinkLevel(p, level - current, false);
            }
        }
        finally { ChangingPawn = null; }
        foreach (var a in p.abilities.AllAbilitiesForReading.ToList())
            if (!before.Contains(a.def) && Managed(a.def)) p.abilities.RemoveAbility(a.def);
        int actual = p.GetPsylinkLevel();
        if (actual == level)
        {
            Choices?.QueueEditorRewards(p, previous, actual);
            Notice(p, $"Psylink {previous} → {actual}; Aufstiegsbelohnungen vorgemerkt.");
        }
        else Notice(p, $"Psylink-Ziel {level} nicht erreicht (Ist {actual}); Auswahlwarteschlange unverändert.");
    }

    private static void Grant(Pawn p, int level)
    {
        if (!Idle(p)) return;
        var pool = AP13PsycastCatalog.Available(p, AP13PsycastSource.Own, level, false);
        int gained = 0, queue = 0;
        foreach (var d in pool)
        {
            if (!AP13PsycastCatalog.CanLearn(p, d, AP13PsycastSource.Own)) continue;
            p.abilities.GainAbility(d);
            if (!p.abilities.AllAbilitiesForReading.Any(a => a?.def == d)) continue;
            gained++;
            queue += Choices?.ClearLevelFor(p, d.level) ?? 0;
            Choices?.MarkRewarded(p, d.level);
        }
        Notice(p, $"{gained}/{pool.Count} eigene Psycasts freigeschaltet; {queue} Auswahlrecht(e) der betroffenen Level verworfen.");
    }

    private static void Browser(Pawn p)
    {
        if (!Eligible(p)) return;
        var options = new List<FloatMenuOption>();
        foreach (AP13PsycastSource source in Enum.GetValues(typeof(AP13PsycastSource)))
        {
            var selected = source;
            int n = AP13PsycastCatalog.Available(p, selected, 0, false).Count;
            options.Add(new FloatMenuOption(AP13PsycastCatalog.SourceName(selected) + " (" + n + " unbekannt)",
                () => BrowserSort(p, selected)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void BrowserSort(Pawn p, AP13PsycastSource source)
    {
        if (!Eligible(p)) return;
        var all = AP13PsycastCatalog.Available(p, source, 0, false);
        var options = new List<FloatMenuOption> {
            new("Alle verfügbaren – nach Level 01–10", () => BrowserResults(p, source, 0, false)),
            new("Alle verfügbaren – alphabetisch", () => BrowserResults(p, source, 0, true))
        };
        for (int l = 1; l <= 10; l++)
        {
            int level = l;
            int n = all.Count(d => d.level == level);
            Action open = () => BrowserResults(p, source, level, true);
            options.Add(new FloatMenuOption($"Nur Level {level:00} ({n})", n == 0 ? null : open));
        }
        options.Add(new FloatMenuOption("Zurück: Herkunft", () => Browser(p)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static void BrowserResults(Pawn p, AP13PsycastSource source, int level, bool byName)
    {
        if (!Eligible(p)) return;
        var options = new List<FloatMenuOption>();
        foreach (var d in AP13PsycastCatalog.Available(p, source, level, byName))
        {
            options.Add(new FloatMenuOption(AP13PsycastCatalog.Display(d) + " | " + d.defName, () =>
            {
                if (!Idle(p) || (level != 0 && d.level != level) || !AP13PsycastCatalog.CanLearn(p, d, source)) return;
                p.abilities.GainAbility(d);
                if (!p.abilities.AllAbilitiesForReading.Any(a => a?.def == d)) return;
                Choices?.ClearLevelFor(p, d.level);
                Notice(p, "Freigeschaltet: " + AP13PsycastCatalog.Display(d));
            }));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("Keine unbekannten echten Psycasts in diesem Bereich.", null));
        options.Add(new FloatMenuOption("Zurück: Level / Sortierung", () => BrowserSort(p, source)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    internal static void ResetOwnCooldowns(Pawn p)
    {
        if (!Idle(p)) return;
        var genes = AP13PsycastCatalog.GeneAbilities();
        var own = p.abilities.AllAbilitiesForReading.Where(a =>
            a?.def != null && AP13PsycastCatalog.Rejection(a.def, genes) == null &&
            AP13PsycastCatalog.Source(a.def) == AP13PsycastSource.Own).ToList();
        var cooling = own.Where(a => a.CooldownTicksRemaining > 0).ToList();
        foreach (var a in cooling)
            a.ResetCooldown();
        int remaining = own.Count(a => a.CooldownTicksRemaining > 0);
        Notice(p, $"Eigene Psycast-CDs: {cooling.Count - cooling.Count(a => a.CooldownTicksRemaining > 0)} zurückgesetzt, {remaining} noch aktiv; {own.Count} eigene Psycasts geprüft.");
    }

    private static void Resources(Pawn p)
    {
        if (!Idle(p) || p.GetPsylinkLevel() <= 0 || p.psychicEntropy == null) return;
        p.psychicEntropy.OffsetPsyfocusDirectly(Math.Max(0f, 1f - p.psychicEntropy.CurrentPsyfocus));
        p.psychicEntropy.RemoveAllEntropy();
        int n = 0;
        foreach (var a in p.abilities.AllAbilitiesForReading.Where(a => Managed(a.def)))
        { a.ResetCooldown(); n++; }
        Notice(p, $"Psyfokus {p.psychicEntropy.CurrentPsyfocus:P0}; Hitze {p.psychicEntropy.EntropyValue}; {n} eigene/Vanilla-CDs zurückgesetzt.");
    }

    private static string Clean(string s) => (s ?? "").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");

    private static void DiagnosePawn(Pawn p)
    {
        if (!Eligible(p)) return;
        var t = p.psychicEntropy;
        var h = p.GetMainPsylinkSource();
        Log.Message("[PCL10/AP13/PAWN] " + p.LabelShort + " | psylink=" + p.GetPsylinkLevel() +
            " | severity=" + h?.Severity + " | stage=" + h?.CurStageIndex +
            " | maxAbilityLevel=" + t?.MaxAbilityLevel + " | focus=" + t?.CurrentPsyfocus +
            " | entropy=" + t?.EntropyValue + " | maxEntropy=" + t?.MaxEntropy +
            " | sensitivity=" + p.GetStatValue(StatDefOf.PsychicSensitivity) +
            " | entropyStat=" + p.GetStatValue(StatDefOf.PsychicEntropyMax) +
            " | recoveryStat=" + p.GetStatValue(StatDefOf.PsychicEntropyRecoveryRate) +
            " | pending=" + Choices?.PendingLevels(p));
        var links = p.health.hediffSet.hediffs.OfType<Hediff_Psylink>().ToList();
        Log.Message("[PCL10/AP13/LEVEL] nativeOnly=" + PsylinkLevelChange.NativeOnly(p) + " | sources=" + links.Count +
            " | rawLevelSum=" + links.Sum(x => (long)x.level) +
            " | nativeMaxSeverity=" + HediffDefOf.PsychicAmplifier.maxSeverity +
            " | nativeStages=" + string.Join(",", HediffDefOf.PsychicAmplifier.stages?.Select(s => s.minSeverity) ?? Enumerable.Empty<float>()));
        foreach (var link in links)
            Log.Message("[PCL10/AP13/LEVELSOURCE] " + link.def.defName + " | rawLevel=" + link.level + " | severity=" + link.Severity +
                " | maxSeverity=" + link.def.maxSeverity + " | stage=" + link.CurStageIndex + " | package=" + link.def.modContentPack?.PackageId);
        foreach (var method in new MethodBase[] {
            AccessTools.Method(typeof(PawnUtility), nameof(PawnUtility.GetPsylinkLevel), new[] { typeof(Pawn) }),
            AccessTools.Method(typeof(PawnUtility), nameof(PawnUtility.ChangePsylinkLevel), new[] { typeof(Pawn), typeof(int), typeof(bool) }),
            AccessTools.Method(typeof(Hediff_Psylink), nameof(Hediff_Psylink.ChangeLevel), new[] { typeof(int), typeof(bool) }),
            AccessTools.Method(typeof(Hediff_Psylink), "TryGiveAbilityOfLevel", new[] { typeof(int), typeof(bool) }),
            AccessTools.PropertyGetter(typeof(Pawn_PsychicEntropyTracker), nameof(Pawn_PsychicEntropyTracker.MaxAbilityLevel)),
            AccessTools.PropertyGetter(typeof(AbilityDef), nameof(AbilityDef.IsPsycast)) })
        {
            if (method == null) continue;
            var patches = Harmony.GetPatchInfo(method);
            Log.Message("[PCL10/AP13/LEVELPATCH] " + method.DeclaringType?.FullName + "." + method.Name +
                " | owners=" + (patches == null ? "(none)" : string.Join(",", patches.Owners)));
        }
        foreach (var x in p.health.hediffSet.hediffs)
            Log.Message("[PCL10/AP13/HEDIFF] " + x.def.defName + " | severity=" + x.Severity + " | stage=" + x.CurStageIndex);
        foreach (var a in p.abilities.AllAbilitiesForReading)
            Log.Message("[PCL10/AP13/KNOWN] " + a.def.defName + " | level=" + a.def.level +
                " | psycast=" + a.def.IsPsycast + " | managed=" + Managed(a.def) + " | cd=" + a.CooldownTicksRemaining);
        foreach (var stat in new[] { StatDefOf.PsychicSensitivity, StatDefOf.PsychicEntropyMax, StatDefOf.PsychicEntropyRecoveryRate })
        {
            try
            {
                float value = p.GetStatValue(stat);
                string explanation = stat.Worker.GetExplanationFull(StatRequest.For(p), stat.toStringNumberSense, value);
                Log.Message("[PCL10/AP13/STAT] " + stat.defName + " | " + value + "\n" + explanation);
            }
            catch (Exception ex) { Log.Warning("[PCL10/AP13/STAT] " + stat.defName + " | " + ex.Message); }
        }
        Notice(p, "Kolonisten-Diagnose in Player.log geschrieben.");
    }

    private static void DiagnoseDefs(Pawn p)
    {
        if (!Eligible(p)) return;
        var defs = DefDatabase<AbilityDef>.AllDefsListForReading.OrderBy(d => d.level).ThenBy(d => d.defName).ToList();
        var geneDefs = AP13PsycastCatalog.GeneAbilities();
        var genuine = defs.Where(d => AP13PsycastCatalog.Rejection(d, geneDefs) == null).ToHashSet();
        foreach (var group in defs.GroupBy(d => AP13PsycastCatalog.Rejection(d, geneDefs) ?? "accepted"))
            Log.Message("[PCL10/AP13/FILTER] " + group.Key + " | count=" + group.Count());
        foreach (var group in genuine.GroupBy(d => d.modContentPack.PackageId))
            Log.Message("[PCL10/AP13/SOURCE] " + group.Key + " | count=" + group.Count() +
                " | levels=" + string.Join(",", group.GroupBy(d => d.level).OrderBy(g => g.Key).Select(g => g.Key + ":" + g.Count())));
        Log.Message("[PCL10/AP13/DEFS] total=" + defs.Count + " | own=" + defs.Count(PCL10_AP12AI.Own) +
            " | genuine=" + genuine.Count + " | ownByLevel=" +
            string.Join(",", defs.Where(PCL10_AP12AI.Own).GroupBy(d => d.level).Select(g => g.Key + ":" + g.Count())));
        var expected = new[] { 9, 9, 10, 10, 9, 9, 9, 8, 7, 5 };
        var own = defs.Where(PCL10_AP12AI.Own).ToList();
        for (int l = 1; l <= 10; l++)
        {
            int n = own.Count(d => d.level == l && genuine.Contains(d));
            Log.Message("[PCL10/AP13/LEVELAUDIT] L" + l + " | expected=" + expected[l - 1] + " | genuineOwn=" + n + " | match=" + (n == expected[l - 1]));
        }
        Log.Message("[PCL10/AP13/LEVELAUDIT] intMaxValue=" + defs.Count(d => d.level == int.MaxValue) +
            " | nonPsycastIntMaxValue=" + defs.Count(d => !d.IsPsycast && d.level == int.MaxValue) +
            " | rawPsycastsOutside1to10=" + defs.Count(d => d.IsPsycast && (d.level < 1 || d.level > 10)) +
            " | ownOutside1to10=" + own.Count(d => d.level < 1 || d.level > 10));
        foreach (var d in defs)
            Log.Message("[PCL10/AP13/DEF] " + d.defName + "\t" + Clean(d.label) + "\tlevel=" + d.level +
                "\tIsPsycast=" + d.IsPsycast + "\tclass=" + d.abilityClass?.FullName +
                "\tpackage=" + d.modContentPack?.PackageId + "\tmanaged=" + (genuine.Contains(d) && AP13PsycastCatalog.Source(d) != AP13PsycastSource.Foreign) +
                "\tgenuine=" + genuine.Contains(d) + "\tfilter=" + (AP13PsycastCatalog.Rejection(d, geneDefs) ?? "accepted") +
                "\taiCanUse=" + d.aiCanUse +
                "\tcd=" + d.cooldownTicksRange + "\trange=" + d.verbProperties?.range +
                "\twarmup=" + d.verbProperties?.warmupTime + "\ticonPath=" + d.iconPath +
                "\tuiIcon=" + IconStatus(d.uiIcon));
        Notice(p, $"{defs.Count} geladene AbilityDefs in Player.log dokumentiert.");
    }

    // Runtime fields, not proof of correct rendering. Null/unresolved and fallback are separate statuses.
    private static string IconStatus(UnityEngine.Texture2D tex)
    {
        if (tex == null) return "NULL";
        if (tex == BaseContent.BadTex) return "BADTEX";
        return Clean(tex.name) + "@" + tex.width + "x" + tex.height;
    }

    private static void DiagnoseResources(Pawn p)
    {
        if (!Eligible(p)) return;
        AP133Resources.Diagnose();
        Notice(p, "AP13.3: Ressourcenprüfung in Player.log geschrieben. Rendering und Sound weiterhin im Spiel prüfen.");
    }

}


// AP13.3: binding the existing intended vanilla silhouette to the actual loaded
// ThingDef avoids relying on an unverified hardcoded Royalty texture path.
// This runs after the first XML cross-reference resolution, before deferred
// ThingDef graphic/UI initialization (verified against the 1.7.5028 DLL).
[HarmonyPatch(typeof(DefGenerator), nameof(DefGenerator.GenerateImpliedDefs_PreResolve), new[] { typeof(bool) })]
internal static class Patch_AP133ResourceBinding
{
    private static void Prefix(bool __0)
    {
        if (__0) return; // Do not change already cached graphics during XML hot reload.
        AP133Resources.BindNeuroformerPaths();
    }
}

internal static class AP133Resources
{
    internal const string OldNeuroformerPath = "Things/Item/Special/PsylinkNeuroformer";
    internal const string OwnPackage = "phillipfrei.psycasterlvl10";
    internal static readonly string[] SharedGraphicIds = {
        "PCL10_ColdOrbThing", "PCL10_WarmOrbThing", "PCL10_FrostOrbThing", "PCL10_EmberOrbThing",
        "PCL10_PsychicTrap", "PCL10_SkipscreenThing", "PCL10_TimeshuntRift", "PCL10_PortalThing",
        "PCL10_GravityAnchor", "PCL10_ReverseGravityAnchor", "PCL10_EmbedTrap",
        "PCL10_ArchotechSplinter", "PCL10_TranscendedNeuroformer"
    };
    internal static readonly string[] OtherOwnGraphicIds = {
        "PCL10_FlameBoltProjectile", "PCL10_DartSkyfaller", "PCL10_ChemfuelPool",
        "PCL10_AP4MeteorSkyfaller", "PCL10_CataclysmSkyfaller"
    };
    private static readonly string[] ExternalThingIds = {
        "PsychicAmplifier", "MeleeWeapon_PlasmaSword", "Gun_ChargeRifle",
        "MeleeWeapon_Gladius", "Gun_AssaultRifle", "Wall", "BlocksGranite", "Steel"
    };

    internal static void BindNeuroformerPaths()
    {
        var native = DefDatabase<ThingDef>.GetNamedSilentFail("PsychicAmplifier");
        var source = native?.graphicData;
        if (source == null || source.graphicClass != typeof(Graphic_Single) ||
            string.IsNullOrEmpty(source.texPath))
        {
            Log.Warning("[PCL10/AP13.3/BIND] Vanilla PsychicAmplifier has no compatible single graphic; original paths kept.");
            return;
        }

        int changed = 0, same = 0, skipped = 0;
        foreach (string id in SharedGraphicIds)
        {
            var d = DefDatabase<ThingDef>.GetNamedSilentFail(id);
            var g = d?.graphicData;
            // Do not alter another mod's def or override an intentional texture/class patch.
            if (g == null || !string.Equals(d.modContentPack?.PackageId, OwnPackage, StringComparison.OrdinalIgnoreCase) ||
                ReferenceEquals(g, source) || g.graphicClass != typeof(Graphic_Single) ||
                !string.Equals(g.texPath, OldNeuroformerPath, StringComparison.Ordinal))
            {
                skipped++;
                Log.Message("[PCL10/AP13.3/BIND] skipped " + id + " | original=" + g?.texPath);
                continue;
            }

            // Preserve each object's existing tint, dimensions, shader, glow, mechanics and ID.
            if (g.texPath != source.texPath) { g.texPath = source.texPath; changed++; }
            else same++;
        }
        // No texture lookup here: play-data loading can run off the main thread.
        Log.Message("[PCL10/AP13.3/BIND] nativePath=" + source.texPath + " | changed=" + changed +
            " | alreadySame=" + same + " | skipped=" + skipped + " | assetResolution=pending");
    }

    private static string TextureStatus(UnityEngine.Texture2D tex)
    {
        if (tex == null) return "NULL";
        if (tex == BaseContent.BadTex) return "BADTEX";
        return tex.name + "@" + tex.width + "x" + tex.height;
    }

    private static string DirectTexture(string path)
    {
        if (string.IsNullOrEmpty(path)) return "NO_EXPLICIT_PATH";
        try
        {
            var tex = ContentFinder<UnityEngine.Texture2D>.Get(path, false);
            return tex == null ? "NOT_FOUND_BY_CONTENTFINDER" : TextureStatus(tex);
        }
        catch (Exception ex) { return "LOOKUP_ERROR:" + ex.GetType().Name + ":" + ex.Message; }
    }

    private static void GraphicReport(string owner, GraphicData g)
    {
        if (g == null) { Log.Message("[PCL10/AP13.3/GRAPHIC] " + owner + " | NO_GRAPHIC_DATA"); return; }
        // Multi/collection/linked graphics can use a directory or directional suffixes.
        // A failed exact lookup in those cases is NOT evidence of a missing asset.
        bool single = g.graphicClass == typeof(Graphic_Single);
        string direct = single ? DirectTexture(g.texPath) : "CLASS_SPECIFIC_LOOKUP_NOT_TESTED";
        string actual = "CLASS_SPECIFIC_RENDER_NOT_TESTED";
        if (single)
        {
            try { actual = TextureStatus(g.Graphic?.MatSingle?.mainTexture as UnityEngine.Texture2D); }
            catch (Exception ex) { actual = "GRAPHIC_ERROR:" + ex.GetType().Name + ":" + ex.Message; }
        }
        Log.Message("[PCL10/AP13.3/GRAPHIC] " + owner + " | path=" + g.texPath +
            " | class=" + g.graphicClass?.FullName + " | shader=" + (g.shaderType?.defName ?? "(native default)") +
            " | maskPath=" + g.maskPath + " | size=" + g.drawSize + " | color=" + g.color +
            " | direct=" + direct + " | materialTexture=" + actual);
    }

    private static void SoundReport(string owner, string id)
    {
        var sound = DefDatabase<SoundDef>.GetNamedSilentFail(id);
        Log.Message("[PCL10/AP13.3/SOUND] " + owner + " | " + id +
            " | " + (sound == null ? "DEF_NOT_FOUND" : "defined=" + !sound.isUndefined +
                " | subSounds=" + (sound.subSounds?.Count ?? 0)) + " | playback=NOT_TESTED");
    }

    private static void ThingReport(string id)
    {
        var d = DefDatabase<ThingDef>.GetNamedSilentFail(id);
        if (d == null) { Log.Warning("[PCL10/AP13.3/THING] " + id + " | DEF_NOT_FOUND"); return; }
        Log.Message("[PCL10/AP13.3/THING] " + id + " | package=" + d.modContentPack?.PackageId +
            " | uiIconPath=" + d.uiIconPath + " | uiIcon=" + TextureStatus(d.uiIcon) +
            " | uiIconColor=" + d.uiIconColor +
            " | explicitUiTexture=" + DirectTexture(d.uiIconPath));
        GraphicReport(id, d.graphicData);
        if (d.skyfaller != null)
        {
            var sky = d.skyfaller;
            Log.Message("[PCL10/AP13.3/SKYFALLER] " + id + " | shadow=" + sky.shadow +
                " | shadowDirect=" + DirectTexture(sky.shadow) + " | motesPerCell=" + sky.motesPerCell);
            foreach (var sound in new[] { sky.impactSound, sky.anticipationSound, sky.floatingSound })
                if (sound != null) SoundReport(id, sound.defName);
        }
        if (d.mote?.landSound != null) SoundReport(id, d.mote.landSound.defName);
    }

    internal static void Diagnose()
    {
        if (!UnityData.IsInMainThread)
        {
            Log.Warning("[PCL10/AP13.3] Resource probe must run on the main thread.");
            return;
        }
        var own = DefDatabase<AbilityDef>.AllDefsListForReading.Where(PCL10_AP12AI.Own)
            .OrderBy(d => d.level).ThenBy(d => d.defName).ToList();
        var flecks = new HashSet<string>(StringComparer.Ordinal) { "PsycastPsychicEffect", "PsycastAreaEffect" };
        int correctTrainers = 0, validIcons = 0;
        foreach (var a in own)
        {
            string icon = TextureStatus(a.uiIcon);
            if (a.uiIcon != null && a.uiIcon != BaseContent.BadTex && a.uiIcon.width == 64 && a.uiIcon.height == 64)
                validIcons++;
            Log.Message("[PCL10/AP13.3/ICON] " + a.defName + " | path=" + a.iconPath +
                " | uiIcon=" + icon + " | direct=" + DirectTexture(a.iconPath));
            if (a.comps != null)
                foreach (var effect in a.comps.OfType<CompProperties_AbilityFleckOnTarget>())
                {
                    if (effect.fleckDef != null) flecks.Add(effect.fleckDef.defName);
                    if (effect.fleckDefs != null)
                        foreach (var f in effect.fleckDefs) if (f != null) flecks.Add(f.defName);
                }

            string trainerId = "Psytrainer_" + a.defName;
            var trainer = DefDatabase<ThingDef>.GetNamedSilentFail(trainerId);
            bool linked = trainer != null && ReferenceEquals(
                trainer.GetCompProperties<CompProperties_UseEffect_GainAbility>()?.ability, a);
            if (linked) correctTrainers++;
            Log.Message("[PCL10/AP13.3/TRAINER] " + trainerId + " | exists=" + (trainer != null) + " | abilityLink=" + linked);
            ThingReport(trainerId);
        }

        foreach (string id in SharedGraphicIds.Concat(OtherOwnGraphicIds).Concat(ExternalThingIds))
            ThingReport(id);
        // Record extra dynamically generated own objects if another patch has introduced any.
        var explicitIds = SharedGraphicIds.Concat(OtherOwnGraphicIds).ToHashSet();
        foreach (var d in DefDatabase<ThingDef>.AllDefsListForReading.Where(d =>
            d.defName.StartsWith("PCL10_", StringComparison.Ordinal) && !explicitIds.Contains(d.defName)))
            ThingReport(d.defName);

        foreach (string id in flecks.OrderBy(x => x, StringComparer.Ordinal))
        {
            var f = DefDatabase<FleckDef>.GetNamedSilentFail(id);
            if (f == null) { Log.Warning("[PCL10/AP13.3/FLECK] " + id + " | DEF_NOT_FOUND"); continue; }
            Log.Message("[PCL10/AP13.3/FLECK] " + id + " | class=" + f.fleckSystemClass?.FullName +
                " | randomGraphics=" + (f.randomGraphics?.Count ?? 0));
            if (f.graphicData != null) GraphicReport(id, f.graphicData);
            if (f.randomGraphics != null)
                for (int i = 0; i < f.randomGraphics.Count; i++) GraphicReport(id + "/" + i, f.randomGraphics[i]);
            if (f.landSound != null) SoundReport(id, f.landSound.defName);
        }
        SoundReport("Neuroformer", "PsyAmpInstalled");
        SoundReport("Meteor", "DropPod_Fall");
        var terrain = DefDatabase<TerrainDef>.GetNamedSilentFail("WaterDeep");
        Log.Message("[PCL10/AP13.3/TERRAIN] WaterDeep | exists=" + (terrain != null));
        Log.Message("[PCL10/AP13.3/DEVICON] DesirePower | " + TextureStatus(TexCommand.DesirePower));
        Log.Message("[PCL10/AP13.3/SUMMARY] ownAbilities=" + own.Count + " | valid64UiIcons=" + validIcons +
            " | linkedTrainers=" + correctTrainers + " | expected=85 | visual/audioRuntimeTest=OPEN");
    }
}
