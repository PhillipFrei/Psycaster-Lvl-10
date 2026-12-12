using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

/// <summary>Optional UI integration for the verified Pawn Editor 1.2.1 / RW 1.7 layout.
/// No assembly reference, global ability level rewrite or mandatory dependency.</summary>
internal static class PCL10_AP137PawnEditor
{
    internal const string Package = "isorex.pawneditor";
    private const string HarmonyId = "phillipfrei.psycasterlvl10.pawneditor";
    private static FieldInfo? filtersField;
    private static Type? rangeType;
    private static ConstructorInfo? rangeConstructor, toggleConstructor;
    private static object? rangeFilter, currentLevelFilter;
    private static HashSet<AbilityDef> genes = new();
    private static System.WeakReference<Pawn>? currentPawn;
    private static bool filterWarning;

    internal static void Install()
    {
        if (!ModsConfig.IsActive(Package)) return;
        var harmony = new Harmony(HarmonyId);
        var menu = AccessTools.TypeByName("PawnEditor.ListingMenu_Abilities");
        var editor = AccessTools.TypeByName("PawnEditor.Dialog_EditHediff");
        try
        {
            var ctor = menu?.GetConstructor(new[] { typeof(Pawn) });
            filtersField = menu?.GetField("filters", BindingFlags.Static | BindingFlags.NonPublic);
            var rangeGeneric = menu?.Assembly.GetType("PawnEditor.Filter_IntRange`1");
            var toggleGeneric = menu?.Assembly.GetType("PawnEditor.Filter_Toggle`1");
            rangeType = rangeGeneric?.MakeGenericType(typeof(AbilityDef));
            var toggle = toggleGeneric?.MakeGenericType(typeof(AbilityDef));
            rangeConstructor = rangeType?.GetConstructor(new[] {
                typeof(string), typeof(IntRange), typeof(Func<AbilityDef, int>), typeof(bool), typeof(string) });
            toggleConstructor = toggle?.GetConstructor(new[] {
                typeof(string), typeof(Func<AbilityDef, bool>), typeof(bool), typeof(string) });
            if (ctor == null || filtersField == null || !typeof(IList).IsAssignableFrom(filtersField.FieldType) ||
                rangeConstructor == null || toggleConstructor == null)
                Log.Warning("[PCL10/AP13.7/PE] Ability filter signature unavailable; original editor retained.");
            else
                harmony.Patch(ctor, prefix: new HarmonyMethod(typeof(PCL10_AP137PawnEditor), nameof(BeforeAbilityMenu)));
        }
        catch (Exception ex)
        {
            Log.Warning("[PCL10/AP13.7/PE] Ability filter patch not installed: " + ex.Message);
        }

        try
        {
            var listing = editor?.Assembly.GetType("RimUI.Listing_Horizontal");
            var draw = listing == null ? null : AccessTools.DeclaredMethod(editor, "DoContents", new[] { listing });
            if (draw == null || draw.ReturnType != typeof(void) || !typeof(Window).IsAssignableFrom(editor))
                Log.Warning("[PCL10/AP13.7/PE] Level editor signature unavailable; original editor retained.");
            else
                harmony.Patch(draw, transpiler: new HarmonyMethod(typeof(PCL10_AP137PawnEditor), nameof(ReplaceLevelSetter)));
        }
        catch (Exception ex)
        {
            Log.Warning("[PCL10/AP13.7/PE] Level patch not installed: " + ex.Message);
        }
    }

    private static int PsycastLevel(AbilityDef def) =>
        AP13PsycastCatalog.Rejection(def, genes) == null ? def.level : int.MinValue;

    private static bool WithinCurrentLevel(AbilityDef def) =>
        currentPawn != null && currentPawn.TryGetTarget(out var pawn) &&
        pawn != null && !pawn.Dead && PsycastLevel(def) >= 1 &&
        def.level <= Math.Min(10, pawn.GetPsylinkLevel());

    // Pawn Editor initializes its static filter list in its type constructor.
    // Patch the instance constructor, not the static initializer, so this also
    // works when StaticConstructorOnStartup has already run.
    private static void BeforeAbilityMenu(Pawn __0)
    {
        try
        {
            genes = AP13PsycastCatalog.GeneAbilities();
            currentPawn = __0 == null ? null : new System.WeakReference<Pawn>(__0);
            if (filtersField?.GetValue(null) is not IList filters) return;
            // Keep the same filter instances after first replacement: Pawn Editor
            // caches active filters between openings. The window is single-instance.
            if (rangeFilter != null && filters.Contains(rangeFilter) &&
                currentLevelFilter != null && filters.Contains(currentLevelFilter)) return;
            var old = filters.Cast<object>().Where(f => f != null && f.GetType() == rangeType).ToList();
            if (old.Count != 1)
            {
                if (!filterWarning) Log.Warning("[PCL10/AP13.7/PE] Unexpected level filter list; left unchanged.");
                filterWarning = true;
                return;
            }
            // Replace only the original generic level filter; retain mod-source
            // filter, search, item list, native grant action and normal abilities.
            var replacement = rangeConstructor!.Invoke(new object[] {
                "PCL10_PE_LevelFilter".Translate().ToString(), new IntRange(1, 10),
                (Func<AbilityDef, int>)PsycastLevel, false, "PCL10_PE_LevelFilterDesc".Translate().ToString() });
            var available = toggleConstructor!.Invoke(new object[] {
                "PCL10_PE_AvailableFilter".Translate().ToString(),
                (Func<AbilityDef, bool>)WithinCurrentLevel, false, "PCL10_PE_AvailableFilterDesc".Translate().ToString() });
            int index = filters.IndexOf(old[0]);
            filters[index] = replacement;
            filters.Add(available);
            rangeFilter = replacement;
            currentLevelFilter = available;
            Log.Message("[PCL10/AP13.7/PE] Psycast filters installed (1–10 and current level).");
        }
        catch (Exception ex)
        {
            if (!filterWarning) Log.Warning("[PCL10/AP13.7/PE] Ability filter unavailable: " + ex.Message);
            filterWarning = true;
        }
    }

    // Exact verified IL: Dialog_EditHediff.DoContents calls the native
    // Hediff_Level.SetLevelTo(int) once. All other hediff editing stays native.
    private static IEnumerable<CodeInstruction> ReplaceLevelSetter(IEnumerable<CodeInstruction> instructions)
    {
        var list = instructions.ToList();
        var original = AccessTools.Method(typeof(Hediff_Level), nameof(Hediff_Level.SetLevelTo), new[] { typeof(int) });
        var wrapper = AccessTools.Method(typeof(PCL10_AP137PawnEditor), nameof(SetEditorLevel));
        var hits = list.Select((instruction, index) => (instruction, index))
            .Where(x => original != null && x.instruction.Calls(original)).ToList();
        if (original == null || original.ReturnType != typeof(void) || wrapper == null ||
            hits.Count != 1 || hits[0].instruction.blocks.Count != 0)
        {
            Log.Warning("[PCL10/AP13.7/PE] Unexpected level setter IL; original editor retained.");
            return list;
        }
        int i = hits[0].index;
        // The stack already contains the Hediff_Level and requested int. Add
        // the dialog instance so zero can remove the amplifier and close it.
        var loadDialog = new CodeInstruction(OpCodes.Ldarg_0);
        loadDialog.labels.AddRange(list[i].labels);
        list[i] = loadDialog;
        list.Insert(i + 1, new CodeInstruction(OpCodes.Call, wrapper));
        Log.Message("[PCL10/AP13.7/PE] Native psylink editor setter bound.");
        return list;
    }

    private static void SetEditorLevel(Hediff_Level hediff, int requested, Window dialog)
    {
        if (hediff is not Hediff_Psylink link || link.def != HediffDefOf.PsychicAmplifier)
        {
            hediff.SetLevelTo(requested);
            return;
        }
        var pawn = link.pawn;
        if (requested == link.level) return; // editor draws every frame
        if (requested < 0 || requested > 10 || pawn == null || pawn.Dead ||
            !PsylinkLevelChange.NativeOnly(pawn) || pawn.GetMainPsylinkSource() != link ||
            pawn.GetPsylinkLevel() != link.level || AP13Debug.ChangingPawn != null)
            return;

        int previous = link.level;
        AP13Debug.ChangingPawn = pawn;
        try
        {
            if (requested == 0)
                pawn.health.RemoveHediff(link);
            else
                link.ChangeLevel(requested - previous, false);
        }
        finally { AP13Debug.ChangingPawn = null; }

        int actual = pawn.GetPsylinkLevel();
        if (actual == requested)
        {
            int removedChoices = Current.Game?.GetComponent<GameComponent_PsycastChoices>()?.ClearFor(pawn) ?? 0;
            Log.Message("[PCL10/AP13.7/PE] Editor psylink " + previous + " -> " + actual +
                "; pending choices cleared=" + removedChoices);
            if (actual == 0) dialog.Close();
        }
        else Log.Warning("[PCL10/AP13.7/PE] Editor psylink requested=" + requested + " actual=" + actual);
    }
}
