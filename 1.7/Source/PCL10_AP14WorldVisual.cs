using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

// AP14: exclusively visual layers, independent of gameplay ticks and save-state.
// Materials are shared and alpha is quantized to avoid creating a material per frame.
public static class AP14WorldFx
{
    private static readonly Color32[] Palette = {
        new Color32(255,255,255,255),
        new Color32(81,197,221,255), new Color32(70,155,238,255),
        new Color32(93,105,215,255), new Color32(142,128,232,255),
        new Color32(179,134,241,255), new Color32(166,99,217,255),
        new Color32(206,88,193,255), new Color32(232,124,150,255),
        new Color32(236,82,96,255), new Color32(249,225,164,255)
    };
    public static Color Level(int level) => Palette[Mathf.Clamp(level,0,10)];
    private static readonly Dictionary<string, Texture2D> Textures = new();
    public static void Draw(string mask, Vector3 pos, float size, Color tint, float opacity, float angle=0f)
    {
        if (size <= 0f || opacity <= 0f) return;
        string path = "PCL10/World/Effects/" + mask;
        if (!Textures.TryGetValue(path, out Texture2D tex))
        {
            tex = ContentFinder<Texture2D>.Get(path, false);
            Textures[path] = tex;
        }
        // A source-only CI build may have no external PNGs. Never render BadTex.
        if (tex == null || tex == BaseContent.BadTex) return;
        tint.a = Mathf.Round(Mathf.Clamp01(opacity)*15f)/15f;
        if (tint.a <= 0f) return;
        Material mat = MaterialPool.MatFrom(tex, ShaderDatabase.Transparent, tint);
        pos.y = AltitudeLayer.MoteOverheadLow.AltitudeFor() + .015f;
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(pos,
            Quaternion.Euler(0f,angle,0f), new Vector3(size,1f,size)), mat, 0);
    }
    public static void Impact(Map map, IntVec3 cell, int level, float radius, bool inward=false)
    {
        if (map == null || !cell.InBounds(map)) return;
        map.GetComponent<MapComponent_AP14WorldFx>()?.Add(cell,level,radius,inward);
    }
}

public sealed class CompProperties_AP14WorldVisual : CompProperties
{
    public string mode = "";
    public int level;
    public CompProperties_AP14WorldVisual() => compClass = typeof(Comp_AP14WorldVisual);
}
public sealed class Comp_AP14WorldVisual : ThingComp
{
    private CompProperties_AP14WorldVisual Props => (CompProperties_AP14WorldVisual)props;
    private int lastHit = -100000;
    public void NotifyHit() => lastHit = Find.TickManager.TicksGame;
    public override void PostDraw()
    {
        base.PostDraw();
        if (!parent.Spawned || parent.Map != Find.CurrentMap) return;
        int now = Find.TickManager.TicksGame;
        float t = (now % 36000) / 60f;
        float phase = t*2f + parent.thingIDNumber*.173f;
        float pulse = .5f+.5f*Mathf.Sin(phase);
        float size = parent.def.graphicData.drawSize.x;
        Vector3 p = parent.DrawPos;
        Color col = AP14WorldFx.Level(Props.level);
        switch (Props.mode)
        {
            case "cold": case "warm": case "frost": case "ember":
                AP14WorldFx.Draw("Aura",p,size*1.35f,col,.14f+.10f*pulse);
                AP14WorldFx.Draw("EnergyRing",p,size*1.22f,col,.36f,t*22f);
                bool cold = Props.mode=="cold" || Props.mode=="frost";
                for (int i=0;i<3;i++)
                {
                    float a=phase*.6f+i*2.0944f;
                    Vector3 q=p+new Vector3(Mathf.Cos(a)*size*.50f,0f,Mathf.Sin(a)*size*.50f);
                    AP14WorldFx.Draw(cold?"FrostParticle":"FlameMask",q,size*.17f,
                        cold?new Color(.70f,.92f,1f):new Color(1f,.60f,.18f),.50f,a*57.2958f);
                }
                break;
            case "trap":
                AP14WorldFx.Draw("EnergyRing",p,size*1.15f,col,.35f+.25f*pulse);
                break;
            case "screen":
                var screen = parent.TryGetComp<Comp_AP3SkipScreen>();
                if (screen != null)
                {
                    float hit = Mathf.Clamp01(1f-(now-lastHit)/18f);
                    AP14WorldFx.Draw("ShieldField",p,screen.Props.radius*2f,col,.22f+.30f*hit);
                    AP14WorldFx.Draw("EnergyRing",p,screen.Props.radius*2f,col,.30f+.35f*hit);
                    AP14WorldFx.Draw("Aura",p,size*1.3f,col,.25f+.2f*pulse);
                }
                break;
            case "portal":
                AP14WorldFx.Draw("PortalSwirl",p,size*.82f,col,.32f,t*28f);
                AP14WorldFx.Draw("Aura",p,size*1.15f,col,.13f+.13f*pulse);
                break;
            case "gravity": case "reverse":
                var anchor=parent.TryGetComp<Comp_AP4GravityAnchor>();
                if(anchor!=null)
                {
                    float progress=anchor.VisualProgress;
                    float extent=anchor.Props.radius*2f;
                    float fraction=anchor.Props.reverse?progress:1f-progress;
                    AP14WorldFx.Draw("Shockwave",p,Mathf.Max(size,extent*fraction),col,.38f);
                    AP14WorldFx.Draw("EnergyRing",p,extent,col,.16f);
                    AP14WorldFx.Draw("Aura",p,size*1.2f,col,.28f+.24f*pulse);
                }
                break;
            case "rift":
                AP14WorldFx.Draw("Aura",p,size*1.15f,col,.16f+.18f*pulse);
                for(int i=0;i<3;i++)
                {
                    float a=phase+i*2.0944f;
                    AP14WorldFx.Draw("Shard",p+new Vector3(Mathf.Sin(a)*size*.42f,0f,
                        Mathf.Cos(a)*size*.37f),size*.12f,col,.35f+.15f*pulse,a*57.2958f);
                }
                break;
            case "boss":
                Color green=new Color(.58f,.91f,.72f);
                AP14WorldFx.Draw("Aura",p,size*1.25f,green,.20f+.15f*pulse);
                var boss=parent.TryGetComp<Comp_AP5SplinterBoss>();
                if(boss!=null && boss.Shield>0f)
                    AP14WorldFx.Draw("ShieldField",p,boss.Props.interceptRadius*2f,green,
                        .15f+.18f*Mathf.Clamp01(boss.Shield/boss.Props.shieldCapacity));
                break;
        }
    }
}

// Short-lived purely cosmetic impact rings survive the removal of the source object.
// No gameplay state is stored in this component; bounded list and only current map drawn.
public sealed class MapComponent_AP14WorldFx : MapComponent
{
    private sealed class Event
    {
        public IntVec3 cell;
        public int level,start;
        public float radius;
        public bool inward;
    }
    private readonly List<Event> events = new();
    public MapComponent_AP14WorldFx(Map map) : base(map) {}
    public void Add(IntVec3 cell,int level,float radius,bool inward)
    {
        if(events.Count>=48) events.RemoveAt(0);
        events.Add(new Event{cell=cell,level=level,radius=radius,inward=inward,start=Find.TickManager.TicksGame});
    }
    public override void MapComponentTick()
    {
        base.MapComponentTick();
        int now=Find.TickManager.TicksGame;
        events.RemoveAll(e=>now-e.start>=48);
    }
    public override void MapComponentUpdate()
    {
        base.MapComponentUpdate();
        if(map!=Find.CurrentMap || events.Count==0) return;
        int now=Find.TickManager.TicksGame;
        foreach(var e in events)
        {
            float age=now-e.start;
            float f=Mathf.Clamp01(age/48f);
            Color col=AP14WorldFx.Level(e.level);
            Vector3 p=e.cell.ToVector3Shifted();
            if(age<14f) AP14WorldFx.Draw("ImpactFlash",p,Mathf.Min(e.radius*2f,4f+age*.25f),col,.8f*(1f-age/14f));
            float scale=e.inward?1f-f:f;
            AP14WorldFx.Draw("Shockwave",p,Mathf.Max(.4f,e.radius*2f*scale),col,.65f*(1f-f));
        }
    }
}
