using HarmonyLib;
using Verse;

namespace PsycasterLevel10;

/// <summary>RimWorld 1.7 mod initialization; installs progression and UI patches.</summary>
public sealed class PsycasterLevel10Mod : Mod
{
    public PsycasterLevel10Mod(ModContentPack content) : base(content)
    {
        new Harmony("phillipfrei.psycasterlvl10").PatchAll();
    }
}
