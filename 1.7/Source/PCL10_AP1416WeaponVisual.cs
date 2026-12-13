using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

// Visual-only per-instance substitution. The original weapon def, equipped
// angle, draw size, verbs, projectile, materials, stats and lifetime are retained.
// No new saved fields: use the existing AP14.13 conjuration tracker.
internal static class AP1416WeaponVisual
{
    private const string BladePath="PCL10/Weapons/SkipBlade";
    private const string RiflePath="PCL10/Weapons/SkipRifle";
    private static readonly Dictionary<string,Texture2D> textures=new();
    private static readonly Dictionary<Graphic,Graphic> blades=new(), rifles=new();
    private static bool failed;

    private static string PathFor(Thing thing)
    {
        if(failed || thing?.def==null || Current.Game==null ||
            Scribe.mode!=LoadSaveMode.Inactive) return null;
        // Reject unrelated defs before consulting the existing item tracker.
        string name=thing.def.defName;
        bool blade=name is "MeleeWeapon_PlasmaSword" or "MeleeWeapon_Gladius";
        if(!blade && name is not ("Gun_ChargeRifle" or "Gun_AssaultRifle")) return null;
        return GameComponent_AP1413Temporary.IsConjuredWeapon(thing,blade)
            ? (blade?BladePath:RiflePath) : null;
    }

    private static Texture2D TextureFor(string path)
    {
        if(textures.TryGetValue(path,out Texture2D tex)) return tex;
        tex=ContentFinder<Texture2D>.Get(path,false);
        if(tex==null || tex==BaseContent.BadTex)
        {
            Log.Warning("[PCL10/AP14.16] Missing optional conjured weapon texture: "+path);
            tex=null;
        }
        textures[path]=tex;
        return tex;
    }

    internal static Graphic GraphicFor(Thing thing,Graphic original)
    {
        if(original==null) return original;
        try
        {
            string path=PathFor(thing);
            if(path==null || TextureFor(path)==null) return original;
            var cache=path==BladePath?blades:rifles;
            if(cache.TryGetValue(original,out Graphic graphic)) return graphic;
            // Keep native scale and graphic offsets, with untinted black/white artwork.
            graphic=GraphicDatabase.Get(typeof(Graphic_Single),path,ShaderDatabase.Cutout,
                original.drawSize,Color.white,Color.white,original.data,null,null);
            cache[original]=graphic??original;
            return cache[original];
        }
        catch(Exception ex)
        {
            Disable(ex);
            return original;
        }
    }

    internal static Texture IconFor(Thing thing,Texture original)
    {
        try
        {
            string path=PathFor(thing);
            if(path==null) return original;
            return TextureFor(path)??original;
        }
        catch(Exception ex)
        {
            Disable(ex);
            return original;
        }
    }

    private static void Disable(Exception ex)
    {
        if(failed) return;
        failed=true;
        Log.Warning("[PCL10/AP14.16] Optional weapon artwork disabled for this session; native graphics retained: "+ex);
    }
}

// Local 1.7.5028 Assembly-CSharp IL confirms Thing.Graphic is used by
// PawnRenderUtility.DrawEquipmentAiming, Thing.DrawAt and Thing.Print.
[HarmonyPatch(typeof(Thing),nameof(Thing.Graphic),MethodType.Getter)]
internal static class Patch_AP1416WeaponGraphic
{
    private static void Postfix(Thing __instance,ref Graphic __result)
        => __result=AP1416WeaponVisual.GraphicFor(__instance,__result);
}

// Widgets.GetIconFor(Thing,...) checks UIIconOverride before native def icons.
[HarmonyPatch(typeof(Thing),nameof(Thing.UIIconOverride),MethodType.Getter)]
internal static class Patch_AP1416WeaponIcon
{
    private static void Postfix(Thing __instance,ref Texture __result)
        => __result=AP1416WeaponVisual.IconFor(__instance,__result);
}
