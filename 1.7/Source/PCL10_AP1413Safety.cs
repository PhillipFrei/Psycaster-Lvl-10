using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace PsycasterLevel10;

// Absolute expiry survives equipment, caravan and map changes. Legacy map trackers
// transfer their records without resetting the original expiration.
public sealed class GameComponent_AP1413Temporary : GameComponent
{
    private List<Thing> items=new();
    private List<int> expires=new();
    private List<Pawn> illusionOwners=new();
    public GameComponent_AP1413Temporary(Game game) {}
    private static GameComponent_AP1413Temporary CurrentTracker =>
        Current.Game?.GetComponent<GameComponent_AP1413Temporary>();
    public static void Register(Thing thing,int expiry,Pawn illusionOwner=null)
    {
        var c=CurrentTracker;
        if(c==null || thing==null || thing.Destroyed) return;
        int i=c.items.IndexOf(thing);
        if(i>=0) {c.expires[i]=Math.Min(c.expires[i],expiry);return;}
        c.items.Add(thing);c.expires.Add(expiry);c.illusionOwners.Add(illusionOwner);
    }
    public static void RegisterSplit(Thing original,Thing result)
    {
        if(result==null || result==original) return;
        var c=CurrentTracker;
        int i=c?.items.IndexOf(original)??-1;
        if(i>=0) Register(result,c.expires[i],c.illusionOwners[i]);
    }
    public static bool IsTemporary(Thing thing)
    {
        if(thing==null || Current.Game==null) return false;
        if(thing is Pawn pawn && IsIllusion(pawn)) return true;
        if(CurrentTracker?.items.Contains(thing)==true) return true;
        return Find.Maps.Any(m=>m.GetComponent<MapComponent_AP4Conjures>()?.Contains(thing)==true ||
            m.GetComponent<MapComponent_AP4Entomb>()?.Contains(thing)==true);
    }
    internal static bool IsConjuredWeapon(Thing thing,bool blade)
    {
        if(thing==null) return false;
        var c=CurrentTracker;
        int i=c?.items.IndexOf(thing)??-1;
        if(i<0 || c.illusionOwners[i]!=null) return false;
        string name=thing.def.defName;
        return blade ? name is "PCL10_ConjuredBlade" or "MeleeWeapon_PlasmaSword" or "MeleeWeapon_Gladius"
                     : name is "PCL10_ConjuredRifle" or "Gun_ChargeRifle" or "Gun_AssaultRifle";
    }
    public static bool IsIllusion(Pawn pawn) =>
        pawn?.health?.hediffSet?.hediffs.Any(h=>h.def.defName=="PCL10_IllusionHD")==true;
    public static void RegisterIllusionGear(Pawn pawn)
    {
        int expiry=Find.TickManager.TicksGame+15000;
        if(pawn.equipment!=null)
            foreach(Thing item in pawn.equipment.AllEquipmentListForReading) Register(item,expiry,pawn);
        if(pawn.apparel!=null)
            foreach(Thing item in pawn.apparel.WornApparel) Register(item,expiry,pawn);
        if(pawn.inventory!=null)
            foreach(Thing item in pawn.inventory.innerContainer) Register(item,expiry,pawn);
    }
    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref items,"PCL10_AP1413Temporary",LookMode.Reference);
        Scribe_Collections.Look(ref expires,"PCL10_AP1413Expires",LookMode.Value);
        Scribe_Collections.Look(ref illusionOwners,"PCL10_AP1413IllusionOwners",LookMode.Reference);
        if(Scribe.mode==LoadSaveMode.PostLoadInit)
        {
            items??=new();expires??=new();illusionOwners??=new();
            while(illusionOwners.Count<items.Count) illusionOwners.Add(null);
            int n=Math.Min(items.Count,expires.Count);
            if(items.Count>n) items.RemoveRange(n,items.Count-n);
            if(expires.Count>n) expires.RemoveRange(n,expires.Count-n);
            if(illusionOwners.Count>n) illusionOwners.RemoveRange(n,illusionOwners.Count-n);
        }
    }
    public override void GameComponentTick()
    {
        if(Find.TickManager.TicksGame%60!=0) return;
        int now=Find.TickManager.TicksGame;
        for(int i=items.Count-1;i>=0;i--)
        {
            Thing item=items[i];Pawn owner=illusionOwners[i];
            if(item!=null && !item.Destroyed && now<expires[i] &&
                (owner==null || (!owner.Dead && !owner.Destroyed && IsIllusion(owner)))) continue;
            if(item!=null && !item.Destroyed) item.Destroy(DestroyMode.Vanish);
            items.RemoveAt(i);expires.RemoveAt(i);illusionOwners.RemoveAt(i);
        }
    }
}

// Existing and new rifts: normal destruction must release the captive first.
// If even the emergency search cannot find a valid cell, keep the rift intact.
[HarmonyPatch(typeof(ThingWithComps),nameof(ThingWithComps.Destroy))]
internal static class Patch_AP1413RiftDestroy
{
    private static bool Prefix(ThingWithComps __instance)
    {
        var rift=__instance.TryGetComp<Comp_AP4Timeshunt>();
        return rift==null || !rift.HasCaptive || rift.TryRelease(true);
    }
}

[HarmonyPatch(typeof(Building),nameof(Building.Destroy))]
internal static class Patch_AP1413TemporaryBuilding
{
    private static void Prefix(Building __instance,ref DestroyMode __0)
    {
        if(GameComponent_AP1413Temporary.IsTemporary(__instance)) __0=DestroyMode.Vanish;
    }
}

[HarmonyPatch(typeof(Pawn),nameof(Pawn.Kill))]
internal static class Patch_AP1413IllusionDeath
{
    [ThreadStatic] private static bool fading;
    private static bool Prefix(Pawn __instance)
    {
        if(!GameComponent_AP1413Temporary.IsIllusion(__instance)) return true;
        if(!fading && !__instance.Destroyed)
        {
            fading=true;
            try {__instance.Destroy(DestroyMode.Vanish);}
            finally {fading=false;}
        }
        return false;
    }
}


// Native signatures checked against the supplied 1.7 Assembly-CSharp.dll.
// These guards are per instance; normal vanilla definitions and gear are unchanged.
[HarmonyPatch(typeof(Thing),nameof(Thing.Smeltable),MethodType.Getter)]
internal static class Patch_AP1413Smeltable
{
    private static void Postfix(Thing __instance,ref bool __result)
    {
        if(__result && GameComponent_AP1413Temporary.IsTemporary(__instance)) __result=false;
    }
}
[HarmonyPatch(typeof(Thing),nameof(Thing.SmeltProducts))]
internal static class Patch_AP1413SmeltProducts
{
    private static bool Prefix(Thing __instance,ref IEnumerable<Thing> __result)
    {
        if(!GameComponent_AP1413Temporary.IsTemporary(__instance)) return true;
        __result=Enumerable.Empty<Thing>();
        return false;
    }
}
[HarmonyPatch(typeof(Tradeable),nameof(Tradeable.TraderWillTrade),MethodType.Getter)]
internal static class Patch_AP1413Trade
{
    private static void Postfix(Tradeable __instance,ref bool __result,List<Thing> ___thingsColony,List<Thing> ___thingsTrader)
    {
        if(!__result) return;
        if((___thingsColony?.Any(GameComponent_AP1413Temporary.IsTemporary)??false) ||
           (___thingsTrader?.Any(GameComponent_AP1413Temporary.IsTemporary)??false))
            __result=false;
    }
}
[HarmonyPatch]
internal static class Patch_AP1413Stack
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(Thing),nameof(Thing.CanStackWith),new[]{typeof(Thing)});
        yield return AccessTools.DeclaredMethod(typeof(ThingWithComps),nameof(Thing.CanStackWith),new[]{typeof(Thing)});
    }
    private static void Postfix(Thing __instance,Thing other,ref bool __result)
    {
        if(__result && (GameComponent_AP1413Temporary.IsTemporary(__instance) ||
            GameComponent_AP1413Temporary.IsTemporary(other))) __result=false;
    }
}
[HarmonyPatch]
internal static class Patch_AP1413Split
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(Thing),nameof(Thing.SplitOff),new[]{typeof(int)});
        yield return AccessTools.DeclaredMethod(typeof(ThingWithComps),nameof(Thing.SplitOff),new[]{typeof(int)});
    }
    private static void Postfix(Thing __instance,Thing __result)
        => GameComponent_AP1413Temporary.RegisterSplit(__instance,__result);
}
[HarmonyPatch(typeof(TransferableUtility),nameof(TransferableUtility.TransferAsOne))]
internal static class Patch_AP1413TransferGrouping
{
    private static void Postfix(Thing a,Thing b,ref bool __result)
    {
        if(__result && a!=b && (GameComponent_AP1413Temporary.IsTemporary(a) ||
            GameComponent_AP1413Temporary.IsTemporary(b))) __result=false;
    }
}

// Prevent ordinary automatic map removal while a pawn is still stored in a rift.
// Explicit map abandonment and modded removal paths remain playtest cases.
[HarmonyPatch]
internal static class Patch_AP1413MapRemoval
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        foreach(Type type in new[]{typeof(MapParent),typeof(Settlement),typeof(Site),typeof(DestroyedSettlement),typeof(SpaceMapParent)})
        {
            MethodInfo method=AccessTools.DeclaredMethod(type,"ShouldRemoveMapNow",new[]{typeof(bool).MakeByRefType()});
            if(method!=null) yield return method;
        }
    }
    private static void Postfix(MapParent __instance,ref bool alsoRemoveWorldObject,ref bool __result)
    {
        if(!__result || __instance.Map==null) return;
        ThingDef def=DefDatabase<ThingDef>.GetNamedSilentFail("PCL10_TimeshuntRift");
        if(def==null) return;
        if(__instance.Map.listerThings.ThingsOfDef(def).Any(t=>t.TryGetComp<Comp_AP4Timeshunt>()?.HasCaptive==true))
        {
            __result=false;
            alsoRemoveWorldObject=false;
        }
    }
}


// Original Fire Shield requirement includes protection from ignition itself,
// not only the subsequent qualifying Burn damage.
[HarmonyPatch(typeof(FireUtility),nameof(FireUtility.TryAttachFire))]
internal static class Patch_AP1414FireShieldIgnition
{
    private static bool Prefix(Thing t)
    {
        if(t is not Pawn pawn || pawn.Dead) return true;
        HediffDef shield=DefDatabase<HediffDef>.GetNamedSilentFail("PCL10_FireShieldHD");
        if(shield==null || !pawn.health.hediffSet.HasHediff(shield)) return true;
        if(pawn.Spawned) AP14WorldFx.ShieldHit(pawn,3);
        return false;
    }
}

[HarmonyPatch(typeof(WorkGiver_DoBill),"IsUsableIngredient")]
internal static class Patch_AP1413Ingredient
{
    private static void Postfix(Thing t,ref bool __result)
    {
        if(__result && GameComponent_AP1413Temporary.IsTemporary(t)) __result=false;
    }
}
