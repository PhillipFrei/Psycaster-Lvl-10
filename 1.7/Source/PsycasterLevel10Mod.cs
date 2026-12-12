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

    public PsycasterLevel10Mod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<PCL10_SplinterSettings>();
        new Harmony("phillipfrei.psycasterlvl10").PatchAll();
        PCL10_AP11OptionalAI.Install();
    }

    public override string SettingsCategory() => "Psycaster Level 1–10";

    public override void DoSettingsWindowContents(Rect inRect)
    {
        Listing_Standard ui = new();
        ui.Begin(inRect);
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
    }
}

public sealed class PCL10_SplinterSettings : ModSettings
{
    public bool enableArchotechSplinter = true;
    public bool enableAdvancedEnemyPsylinks = true;
    public float archotechIntensity = 1f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref enableAdvancedEnemyPsylinks, "PCL10_advancedEnemyPsylinks", true);
        Scribe_Values.Look(ref enableArchotechSplinter, "PCL10_splinterEnabled", true);
        Scribe_Values.Look(ref archotechIntensity, "PCL10_splinterIntensity", 1f);
        archotechIntensity = Mathf.Clamp(archotechIntensity, .25f, 3f);
    }
}
