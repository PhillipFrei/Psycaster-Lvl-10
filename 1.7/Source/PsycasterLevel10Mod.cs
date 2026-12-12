using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

/// <summary>RimWorld 1.7 mod with persistent AP5 event configuration.</summary>
public sealed class PsycasterLevel10Mod : Mod
{
    public static PCL10_SplinterSettings Settings;
    private Vector2 activityScroll;
    private Vector2 settingsScroll;
    private Vector2 abilityScroll;

    public PsycasterLevel10Mod(ModContentPack content) : base(content)
    {
        var assembly = typeof(PsycasterLevel10Mod).Assembly;
        var terrainPostfix = typeof(Patch_AP2SpeedTerrain).GetMethod("Postfix",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        Log.Message("[PCL10/AP14.1/G01] startup | mvid=" + assembly.ManifestModule.ModuleVersionId +
            " | terrainPostfix=" + terrainPostfix);
        Settings = GetSettings<PCL10_SplinterSettings>();
        new Harmony("phillipfrei.psycasterlvl10").PatchAll();
        Log.Message("[PCL10/AP14.1/G01] PatchAll completed");
        PCL10_AP137PawnEditor.Install();
        if (!ModsConfig.IsActive(PCL10_AP12AI.PowerfulPackage)) PCL10_AP11OptionalAI.Install();
        PCL10_AP12AI.Install();
    }

    public override string SettingsCategory() => "Psycaster Level 1–10";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Widgets.BeginScrollView(inRect, ref settingsScroll, new Rect(0, 0, inRect.width - 22, 1850));
        Listing_Standard ui = new();
        ui.Begin(new Rect(0, 0, inRect.width - 24, 1850));
        DrawAI(ui);
        ui.Gap(16f);
        ui.CheckboxLabeled("PCL10_SettingsEnable".Translate(),
            ref Settings.enableArchotechSplinter,
            "PCL10_SettingsEnableDesc".Translate());
        ui.Gap(10f);
        ui.Label("PCL10_SettingsIntensity".Translate(Settings.archotechIntensity.ToString("F2")));
        Settings.archotechIntensity = ui.Slider(Settings.archotechIntensity, .25f, 3f);
        ui.Gap(12f);
        ui.Label("PCL10_SettingsCEInfo".Translate());
        if (ModsConfig.IsActive(PCL10_AP11OptionalAI.ForeignPackage))
        {
            ui.Gap(6f);
            ui.CheckboxLabeled("PCL10_AdvancedEnemyPsylinks".Translate(), ref Settings.enableAdvancedEnemyPsylinks,
                "PCL10_AdvancedEnemyPsylinksDesc".Translate());
        }
        ui.Gap(16f);
        ui.Label("PCL10_SettingsActivityHeader".Translate());

        if (Current.Game == null || Find.Maps == null || Find.Maps.Count == 0)
        {
            ui.Label("PCL10_SettingsNoActiveGame".Translate());
        }
        else
        {
            var maps = Find.Maps;
            float viewHeight = Mathf.Min(270f, Mathf.Max(115f, inRect.height - (ModsConfig.IsActive(PCL10_AP11OptionalAI.ForeignPackage) ? 190f : 155f)));
            Rect viewport = ui.GetRect(viewHeight);
            float lineHeight = 93f;
            Rect content = new Rect(0f, 0f, Mathf.Max(200f, viewport.width - 18f),
                Mathf.Max(viewHeight, maps.Count * lineHeight));
            Widgets.BeginScrollView(viewport, ref activityScroll, content);

            for (int i = 0; i < maps.Count; i++)
            {
                Map map = maps[i];
                var state = map.GetComponent<MapComponent_AP5ArchotechActivity>();
                if (state == null) continue;
                float top = i * lineHeight;
                string mapLabel = "PCL10_SettingsMapLabel".Translate(i + 1);
                if (map == Find.CurrentMap)
                    mapLabel += " " + "PCL10_SettingsCurrentMap".Translate();

                string activityLabel = "PCL10_SettingsActivityValue".Translate(
                    state.Activity.ToString("F0"), "3000");
                Widgets.Label(new Rect(0f, top, content.width, 22f), mapLabel + " — " + activityLabel);
                Widgets.FillableBar(new Rect(0f, top + 25f, content.width, 14f),
                    Mathf.Clamp01(state.Activity / MapComponent_AP5ArchotechActivity.Threshold));

                string encounterStatus = state.HasActiveBoss
                    ? "PCL10_SettingsBossActive".Translate()
                    : state.Warned
                        ? "PCL10_SettingsWarningActive".Translate(
                            (state.TicksUntilArrival / 2500f).ToString("F1"))
                        : state.TicksUntilNextEncounter > 0
                            ? "PCL10_SettingsCooldown".Translate(
                                (state.TicksUntilNextEncounter / 60000f).ToString("F1"))
                            : "PCL10_SettingsReady".Translate();

                Widgets.Label(new Rect(0f, top + 44f, content.width, 22f), encounterStatus);
                if (Widgets.ButtonText(new Rect(0f, top + 67f,
                    Mathf.Min(210f, content.width), 24f),
                    "PCL10_SettingsResetActivity".Translate()))
                {
                    state.ResetActivityFromSettings();
                    Messages.Message("PCL10_SettingsResetDone".Translate(mapLabel),
                        MessageTypeDefOf.NeutralEvent);
                }
            }

            Widgets.EndScrollView();
            ui.Gap(5f);
            ui.Label("PCL10_SettingsResetExplanation".Translate());
        }
        ui.End();
        Widgets.EndScrollView();
    }

    private void DrawAI(Listing_Standard ui)
    {
        ui.Label("PCL10_AP12_Title".Translate());
        if (PCL10_AP12AI.ExternalActive) ui.Label("PCL10_AP12_External".Translate());
        ui.CheckboxLabeled("PCL10_AP12_Enabled".Translate(), ref Settings.aiEnabled);
        ui.CheckboxLabeled("PCL10_AP12_Allies".Translate(), ref Settings.aiAllies);
        ui.CheckboxLabeled("PCL10_AP12_Own".Translate(), ref Settings.aiOwn);
        ui.CheckboxLabeled("PCL10_AP12_Vanilla".Translate(), ref Settings.aiVanilla);
        ui.Label("PCL10_AP12_EnemyChance".Translate((Settings.aiEnemyChance * 100).ToString("F0")));
        Settings.aiEnemyChance = ui.Slider(Settings.aiEnemyChance, 0, 1);
        ui.Label("PCL10_AP12_HighChance".Translate((Settings.aiHighChance * 100).ToString("F0")));
        Settings.aiHighChance = ui.Slider(Settings.aiHighChance, 0, 1);
        ui.Label("PCL10_AP12_MaxLevel".Translate(Settings.aiMaxLevel));
        Settings.aiMaxLevel = Mathf.RoundToInt(ui.Slider(Settings.aiMaxLevel, 6, 10));
        ui.Label("PCL10_AP12_MaxHighCasts".Translate(Settings.aiMaxHighCasts));
        Settings.aiMaxHighCasts = Mathf.RoundToInt(ui.Slider(Settings.aiMaxHighCasts, 1, 4));
        ui.Label("PCL10_AP12_Resources".Translate(("PCL10_AP12_Resource" + Settings.aiResourceMode).Translate()));
        Settings.aiResourceMode = Mathf.RoundToInt(ui.Slider(Settings.aiResourceMode, 0, 2));
        for (int i = 0; i < 10; i++)
        {
            ui.Label("PCL10_AP12_Weight".Translate(i + 1, Settings.aiWeights[i]));
            Settings.aiWeights[i] = Mathf.RoundToInt(ui.Slider(Settings.aiWeights[i], 0, 100));
        }
        ui.Label("PCL10_AP12_Casts".Translate());
        var casts = DefDatabase<AbilityDef>.AllDefsListForReading.Where(d => d.IsPsycast && (PCL10_AP12AI.Own(d) || d.modContentPack?.PackageId == "ludeon.rimworld.royalty")).OrderBy(d => d.level).ThenBy(d => d.label).ToList();
        Rect area = ui.GetRect(250f);
        Widgets.BeginScrollView(area, ref abilityScroll, new Rect(0, 0, area.width - 20, Mathf.Max(250, casts.Count * 24)));
        for (int i = 0; i < casts.Count; i++)
        {
            var d = casts[i];
            bool value = !Settings.aiDisabledCasts.Contains(d.defName);
            bool previous = value;
            Widgets.CheckboxLabeled(new Rect(0, i * 24, area.width - 24, 24), d.level + " – " + d.LabelCap, ref value);
            if (value != previous) { if (value) Settings.aiDisabledCasts.Remove(d.defName); else Settings.aiDisabledCasts.Add(d.defName); }
        }
        Widgets.EndScrollView();
    }
}

public sealed class PCL10_SplinterSettings : ModSettings
{
    public bool enableArchotechSplinter = true;
    public bool aiEnabled = true, aiOwn = true, aiVanilla = true, aiAllies = true;
    public float aiEnemyChance = .15f, aiHighChance = .20f;
    public int aiMaxLevel = 10, aiMaxHighCasts = 2, aiResourceMode = 1;
    public List<int> aiWeights = new() { 30,25,18,12,10,5,40,30,20,10 };
    public List<string> aiDisabledCasts = new();
    public bool enableAdvancedEnemyPsylinks = true;
    public float archotechIntensity = 1f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref aiEnabled, "AP12_enabled", true);
        Scribe_Values.Look(ref aiOwn, "AP12_own", true);
        Scribe_Values.Look(ref aiVanilla, "AP12_vanilla", true);
        Scribe_Values.Look(ref aiAllies, "AP12_allies", true);
        Scribe_Values.Look(ref aiEnemyChance, "AP12_enemyChance", .15f);
        Scribe_Values.Look(ref aiHighChance, "AP12_highChance", .20f);
        Scribe_Values.Look(ref aiMaxLevel, "AP12_maxLevel", 10);
        Scribe_Values.Look(ref aiMaxHighCasts, "AP12_maxHighCasts", 2);
        Scribe_Values.Look(ref aiResourceMode, "AP12_resourceMode", 1);
        Scribe_Collections.Look(ref aiWeights, "AP12_weights", LookMode.Value);
        Scribe_Collections.Look(ref aiDisabledCasts, "AP12_disabledCasts", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            if (aiWeights == null || aiWeights.Count != 10) aiWeights = new() {30,25,18,12,10,5,40,30,20,10};
            aiDisabledCasts ??= new();
            for(int i=0;i<10;i++) aiWeights[i] = Mathf.Clamp(aiWeights[i],0,100);
            aiEnemyChance = Mathf.Clamp01(aiEnemyChance); aiHighChance = Mathf.Clamp01(aiHighChance);
            aiMaxLevel = Mathf.Clamp(aiMaxLevel,6,10); aiMaxHighCasts = Mathf.Clamp(aiMaxHighCasts,1,4);
            aiResourceMode = Mathf.Clamp(aiResourceMode,0,2);
        }
        Scribe_Values.Look(ref enableAdvancedEnemyPsylinks, "PCL10_advancedEnemyPsylinks", true);
        Scribe_Values.Look(ref enableArchotechSplinter, "PCL10_splinterEnabled", true);
        Scribe_Values.Look(ref archotechIntensity, "PCL10_splinterIntensity", 1f);
        archotechIntensity = Mathf.Clamp(archotechIntensity, .25f, 3f);
    }
}
