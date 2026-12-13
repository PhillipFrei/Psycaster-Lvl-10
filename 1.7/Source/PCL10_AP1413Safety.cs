using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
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
    public static bool IsTemporary(Thing thing)
    {
        if(thing==null || Current.Game==null) return false;
        if(CurrentTracker?.items.Contains(thing)==true) return true;
        return Find.Maps.Any(m=>m.GetComponent<MapComponent_AP4Conjures>()?.Contains(thing)==true ||
            m.GetComponent<MapComponent_AP4Entomb>()?.Contains(thing)==true);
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
