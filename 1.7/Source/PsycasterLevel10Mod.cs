using HarmonyLib;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

/// <summary>RimWorld 1.7 mod with persistent AP5 event configuration.</summary>
public sealed class PsycasterLevel10Mod : Mod
{
    public static PCL10_SplinterSettings Settings;

    public PsycasterLevel10Mod(ModContentPack content) : base(content)
    {
        Settings = GetSettings<PCL10_SplinterSettings>();
        new Harmony("phillipfrei.psycasterlvl10").PatchAll();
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
        ui.End();
    }
}

public sealed class PCL10_SplinterSettings : ModSettings
{
    public bool enableArchotechSplinter = true;
    public float archotechIntensity = 1f;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref enableArchotechSplinter, "PCL10_splinterEnabled", true);
        Scribe_Values.Look(ref archotechIntensity, "PCL10_splinterIntensity", 1f);
        archotechIntensity = Mathf.Clamp(archotechIntensity, .25f, 3f);
    }
}
