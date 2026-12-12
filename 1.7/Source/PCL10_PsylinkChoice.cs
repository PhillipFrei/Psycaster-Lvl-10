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

    internal int ClearFor(Pawn pawn) => pending?.RemoveAll(e => e.pawn == pawn) ?? 0;
    internal string PendingLevels(Pawn pawn) => string.Join(",", pending?.Where(e => e.pawn == pawn).Select(e => e.level) ?? Enumerable.Empty<int>());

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
                          AP13Debug.Genuine(def) &&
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
    public static PsylinkSnapshot Capture(Pawn pawn) => pawn == null ? null : new PsylinkSnapshot(pawn);

    public static void Commit(Pawn pawn, PsylinkSnapshot before)
    {
        if (pawn == null || before == null || AP13Debug.ChangingPawn == pawn || !pawn.IsColonist || pawn.abilities == null || Current.Game == null)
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
            if (AP13Debug.Genuine(gained.def)) pawn.abilities.RemoveAbility(gained.def);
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
        if (pawn == null || levelOffset <= 0 || TranscendGate.Permitted || AP13Debug.ChangingPawn == pawn) return true;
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
        AccessTools.Method(typeof(Hediff_Psylink), nameof(Hediff_Psylink.ChangeLevel), new[] { typeof(int), typeof(bool) });

    private static bool Prefix(Hediff_Psylink __instance, ref int __0, ref PsylinkSnapshot __state)
    {
        var pawn = __instance.pawn;
        __state = PsylinkLevelChange.Capture(pawn);
        if (pawn == null || __0 <= 0 || TranscendGate.Permitted || AP13Debug.ChangingPawn == pawn) return true;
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
    }
}

internal static class AP13Debug
{
    [ThreadStatic] internal static Pawn ChangingPawn;
    private static readonly HashSet<string> Excluded = new(StringComparer.OrdinalIgnoreCase)
        { "SuperheroGenesBase.Mod", "SuperheroGenes.Villains", "SuperheroGenes.Heroes" };

    internal static bool Eligible(Pawn p) =>
        Prefs.DevMode && Current.Game != null && p != null && !p.Dead && !p.Destroyed &&
        p.Spawned && p.IsColonist && p.Faction == Faction.OfPlayer && !p.IsSlave && !p.IsPrisoner &&
        p.abilities != null && Find.Selector.SingleSelectedThing == p;

    internal static bool Genuine(AbilityDef d) =>
        d != null && d.IsPsycast && d.level >= 1 && d.level <= 10 &&
        d.abilityClass != null && typeof(Psycast).IsAssignableFrom(d.abilityClass) &&
        !string.IsNullOrEmpty(d.modContentPack?.PackageId) && !Excluded.Contains(d.modContentPack.PackageId) &&
        !d.defName.StartsWith("SHG_", StringComparison.OrdinalIgnoreCase) &&
        !DefDatabase<GeneDef>.AllDefsListForReading.Any(g => g.abilities?.Contains(d) == true);

    private static bool Managed(AbilityDef d) => Genuine(d) && (PCL10_AP12AI.Own(d) ||
        string.Equals(d.modContentPack.PackageId, "ludeon.rimworld.royalty", StringComparison.OrdinalIgnoreCase));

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
            new("Alle eigenen + Vanilla-Psycasts entfernen (Psylink behalten)", () => Reset(p, false)),
            new("Auch echte Fremd-Psycasts entfernen (Psylink behalten)", () => ConfirmForeign(p)),
            new("Psylink-Level 0–10 setzen", () => Levels(p, false)),
            new("Eigene Psycasts eines Levels freischalten", () => Levels(p, true)),
            new("Alle eigenen Psycasts bis zum aktuellen Level freischalten", () => Grant(p, 0)),
            new("Einzelnen eigenen Psycast wählen", () => Browser(p)),
            new("Psyfokus füllen, Neuralhitze und eigene/Vanilla-CDs zurücksetzen", () => Resources(p)),
            new("Diagnose: ausgewählter Kolonist (Player.log)", () => DiagnosePawn(p)),
            new("Diagnose: alle geladenen AbilityDefs (Player.log)", () => DiagnoseDefs(p)),
            new("Diagnose: Gizmos, Neuroformer, Trainer und Gegenstände (Player.log)", () => DiagnoseResources(p))
        }));
    }

    private static void ConfirmForeign(Pawn p)
    {
        if (!Eligible(p)) return;
        Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption> {
            new("Bestätigen: auch echte Fremd-Psycasts entfernen, keine Genfähigkeiten", () => Reset(p, true)),
            new("Abbrechen", () => { })
        }));
    }

    private static void Reset(Pawn p, bool foreign)
    {
        if (!Idle(p)) return;
        var remove = p.abilities.AllAbilitiesForReading.Where(a => foreign ? Genuine(a.def) : Managed(a.def))
            .Select(a => a.def).Distinct().ToList();
        foreach (var d in remove) p.abilities.RemoveAbility(d);
        int queue = Choices?.ClearFor(p) ?? 0;
        Notice(p, $"{remove.Count} Psycasts entfernt; {queue} offene Auswahl(en) verworfen; Psylink {p.GetPsylinkLevel()}.");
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
            else PawnUtility.ChangePsylinkLevel(p, level - previous, false);
        }
        finally { ChangingPawn = null; }
        foreach (var a in p.abilities.AllAbilitiesForReading.ToList())
            if (!before.Contains(a.def) && Genuine(a.def)) p.abilities.RemoveAbility(a.def);
        int actual = p.GetPsylinkLevel();
        if (actual == level)
        {
            int queue = Choices?.ClearFor(p) ?? 0;
            Notice(p, $"Psylink {previous} → {actual}; {queue} offene Auswahl(en) verworfen.");
        }
        else Notice(p, $"Psylink-Ziel {level} nicht erreicht (Ist {actual}); Auswahlwarteschlange unverändert.");
    }

    private static IEnumerable<AbilityDef> OwnPool(Pawn p) =>
        DefDatabase<AbilityDef>.AllDefsListForReading.Where(d => Managed(d) && PCL10_AP12AI.Own(d) &&
            d.level <= p.GetPsylinkLevel()).OrderBy(d => d.level).ThenBy(d => d.label).ThenBy(d => d.defName);

    private static void Grant(Pawn p, int level)
    {
        if (!Idle(p) || level < 0 || level > p.GetPsylinkLevel()) return;
        var known = p.abilities.AllAbilitiesForReading.Select(a => a.def).ToHashSet();
        var pool = OwnPool(p).Where(d => (level == 0 || d.level == level) && !known.Contains(d)).ToList();
        foreach (var d in pool) p.abilities.GainAbility(d);
        int queue = Choices?.ClearFor(p) ?? 0;
        Notice(p, $"{pool.Count} eigene Psycasts freigeschaltet; {queue} offene Auswahl(en) verworfen.");
    }

    private static void Browser(Pawn p)
    {
        if (!Eligible(p)) return;
        var known = p.abilities.AllAbilitiesForReading.Select(a => a.def).ToHashSet();
        var options = new List<FloatMenuOption>();
        foreach (var d in OwnPool(p))
        {
            Action action = () => {
                if (!Idle(p) || !OwnPool(p).Contains(d) ||
                    p.abilities.AllAbilitiesForReading.Any(a => a.def == d)) return;
                p.abilities.GainAbility(d);
                Choices?.ClearFor(p);
                Notice(p, "Freigeschaltet: " + d.LabelCap);
            };
            options.Add(new FloatMenuOption($"L{d.level} | {d.LabelCap} | {d.defName}", known.Contains(d) ? null : action));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("Keine eigenen Psycasts auf diesem Level.", null));
        Find.WindowStack.Add(new FloatMenu(options));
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
        Log.Message("[PCL10/AP13/DEFS] total=" + defs.Count + " | own=" + defs.Count(PCL10_AP12AI.Own) +
            " | genuine=" + defs.Count(Genuine) + " | ownByLevel=" +
            string.Join(",", defs.Where(PCL10_AP12AI.Own).GroupBy(d => d.level).Select(g => g.Key + ":" + g.Count())));
        foreach (var d in defs)
            Log.Message("[PCL10/AP13/DEF] " + d.defName + "\t" + Clean(d.label) + "\tlevel=" + d.level +
                "\tIsPsycast=" + d.IsPsycast + "\tclass=" + d.abilityClass?.FullName +
                "\tpackage=" + d.modContentPack?.PackageId + "\tmanaged=" + Managed(d) +
                "\tgenuine=" + Genuine(d) + "\taiCanUse=" + d.aiCanUse +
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
        var own = DefDatabase<AbilityDef>.AllDefsListForReading.Where(PCL10_AP12AI.Own)
            .OrderBy(d => d.level).ThenBy(d => d.defName).ToList();
        foreach (var d in own)
            Log.Message("[PCL10/AP13/ICON] " + d.defName + " | path=" + d.iconPath + " | resolved=" + IconStatus(d.uiIcon));
        var things = DefDatabase<ThingDef>.AllDefsListForReading.Where(d =>
            d.defName == "PsychicAmplifier" || d.defName.StartsWith("PCL10_", StringComparison.Ordinal) ||
            d.defName.StartsWith("Psytrainer_PCL10_", StringComparison.Ordinal)).OrderBy(d => d.defName).ToList();
        foreach (var d in things)
        {
            var g = d.graphicData;
            Log.Message("[PCL10/AP13/THING] " + d.defName + " | package=" + d.modContentPack?.PackageId +
                " | texPath=" + g?.texPath + " | graphicClass=" + g?.graphicClass?.FullName +
                " | shader=" + g?.shaderType?.defName + " | drawSize=" + g?.drawSize +
                " | uiIconPath=" + d.uiIconPath + " | uiIcon=" + IconStatus(d.uiIcon));
        }
        foreach (var a in own)
        {
            string key = "Psytrainer_" + a.defName;
            if (DefDatabase<ThingDef>.GetNamedSilentFail(key) == null)
                Log.Warning("[PCL10/AP13/TRAINER] Missing generated def: " + key);
        }
        Notice(p, $"{own.Count} Gizmos und {things.Count} Gegenstands-Defs dokumentiert. NULL ist nicht automatisch ein fehlendes Asset.");
    }

}
