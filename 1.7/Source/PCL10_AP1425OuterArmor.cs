using System.Linq;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PsycasterLevel10;

// Only read definition data here. Calling GetStatValue for the wearer or
// apparel from inside this stat part would recurse.
public sealed class StatPart_AP1425OuterArmor : StatPart
{
    private static bool Eligible(Apparel a) =>
        a != null && !a.Destroyed && a.def.useHitPoints &&
        a.def.apparel?.layers?.Count > 0 &&
        a.def.apparel.bodyPartGroups?.Count > 0 &&
        a.def.apparel.LastLayer.defName != "Belt" &&
        DefDatabase<ThingCategoryDef>.GetNamedSilentFail("ApparelArmor") is { } armor &&
        a.def.IsWithinCategory(armor);

    internal static bool IsOuter(Apparel item)
    {
        if (!Eligible(item) || item.Wearer?.apparel == null) return false;
        var props = item.def.apparel;
        // Only higher armor layers covering a shared body group can intercept.
        foreach (var other in item.Wearer.apparel.WornApparel)
        {
            if (other == item || !Eligible(other)) continue;
            var above = other.def.apparel;
            if (above.LastLayer.drawOrder <= props.LastLayer.drawOrder) continue;
            foreach (var group in props.bodyPartGroups)
                if (above.bodyPartGroups.Contains(group)) return false;
        }
        return true;
    }

    private static bool Affected(StatRequest req)
    {
        if (!req.HasThing) return false;
        var piece = req.Thing as Apparel;
        var wearer = piece?.Wearer ?? req.Thing as Pawn;
        var status = wearer?.health?.hediffSet?.hediffs.Find(h=>h.def.defName=="PCL10_ArmorBreakHD");
        return status?.TryGetComp<HediffComp_BrokenArmor>()?.Covers(piece)==true;
    }

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (val > 0f && Affected(req)) val *= 0.5f;
    }

    public override string ExplanationPart(StatRequest req) => Affected(req)
        ? DefDatabase<HediffDef>.GetNamed("PCL10_ArmorBreakHD").LabelCap + ": ×50%" : null;
}

// Persist individual IDs, not Thing references. An empty captured list means
// intrinsic protection was targeted. Missing gear never redirects the effect.
public sealed class HediffCompProperties_BrokenArmor : HediffCompProperties
{
    public HediffCompProperties_BrokenArmor() => compClass=typeof(HediffComp_BrokenArmor);
}

public sealed class HediffComp_BrokenArmor : HediffComp
{
    private List<int> ids;
    private bool captured;

    public override void CompPostPostAdd(DamageInfo? dinfo)
    {
        base.CompPostPostAdd(dinfo);
        Capture();
    }

    private void Capture()
    {
        if(captured || Pawn==null) return;
        ids=new List<int>();
        if(Pawn.apparel!=null)
            foreach(var a in Pawn.apparel.WornApparel)
                if(StatPart_AP1425OuterArmor.IsOuter(a)) ids.Add(a.thingIDNumber);
        captured=true;
    }

    public bool Covers(Apparel piece)
    {
        if(!captured && Scribe.mode==LoadSaveMode.Inactive) Capture();
        if(!captured) return false;
        return piece==null ? ids==null || ids.Count==0 : ids?.Contains(piece.thingIDNumber)==true;
    }

    public override void CompExposeData()
    {
        base.CompExposeData();
        Scribe_Values.Look(ref captured,"pcl10ArmorCaptured",false);
        Scribe_Collections.Look(ref ids,"pcl10BrokenArmorIds",LookMode.Value);
        // Old saves had only a timer. Capture once without applying HP wear again.
        if(Scribe.mode==LoadSaveMode.PostLoadInit && !captured) Capture();
    }
}
