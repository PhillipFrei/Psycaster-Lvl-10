using System.Linq;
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
        a.def.apparel.LastLayer.defName != "Belt";

    internal static bool IsOuter(Apparel item)
    {
        if (!Eligible(item) || item.Wearer?.apparel == null) return false;
        var props = item.def.apparel;
        // A helmet must not hide a vest. A coat covering the torso must
        // protect an undershirt even if its sleeves extend beyond the coat.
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
        if (req.Thing is Pawn pawn) return pawn.health?.hediffSet?.hediffs.Exists(h => h.def.defName == "PCL10_ArmorBreakHD") == true && pawn.apparel?.WornApparel.Any(Eligible) != true;
        if (req.Thing is not Apparel a || a.Wearer?.health?.hediffSet == null)
            return false;
        return a.Wearer.health.hediffSet.hediffs.Exists(h => h.def.defName == "PCL10_ArmorBreakHD")
            && IsOuter(a);
    }

    public override void TransformValue(StatRequest req, ref float val)
    {
        if (val > 0f && Affected(req)) val *= 0.5f;
    }

    public override string ExplanationPart(StatRequest req) => Affected(req)
        ? DefDatabase<HediffDef>.GetNamed("PCL10_ArmorBreakHD").LabelCap + ": ×50%" : null;
}
