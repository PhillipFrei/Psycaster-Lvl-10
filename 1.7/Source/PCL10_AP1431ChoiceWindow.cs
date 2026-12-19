using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace PsycasterLevel10;

internal sealed class Command_PCL10Choose : Command_Action
{
    private readonly int level;
    public override string TopRightLabel => level.ToString();
    public Command_PCL10Choose(int level)
    {
        this.level=level;
        icon=Dialog_PCL10Choose.Head;
        groupable=false;
    }
}

internal sealed class Dialog_PCL10Choose : Window
{
    internal static Texture2D Head => DefDatabase<AbilityDef>.GetNamedSilentFail("PCL10_PsychicCalm")?.uiIcon ?? TexCommand.DesirePower;
    private static Texture2D Icon(AbilityDef d) => d.uiIcon!=null && d.uiIcon!=BaseContent.BadTex ? d.uiIcon : Head;
    private static string Origin(AbilityDef d) => d.modContentPack?.Name ?? d.defName;
    private readonly Pawn pawn;
    private readonly int level;
    private readonly List<AbilityDef> all;
    private readonly Func<AbilityDef,bool> learn;
    private List<AbilityDef> visible;
    private AbilityDef selected;
    private Vector2 leftScroll, rightScroll;
    private string query="";
    private static readonly Color accent=new Color(.49f,.87f,.95f);
    public override Vector2 InitialSize => new Vector2(Mathf.Min(900f,UI.screenWidth-20f),Mathf.Min(636f,UI.screenHeight-20f));

    public Dialog_PCL10Choose(Pawn pawn,int level,List<AbilityDef> all,Func<AbilityDef,bool> learn)
    {
        this.pawn=pawn; this.level=level; this.all=all; this.learn=learn;
        forcePause=true; doCloseX=true; closeOnCancel=true; closeOnAccept=false;
        absorbInputAroundWindow=true; onlyOneOfTypeAllowed=true;
        Filter("");
    }
    private void Filter(string value)
    {
        query=value;
        string search=value.Trim();
        visible=search.Length==0 ? all : all.Where(d=>
            (d.label+" "+Origin(d)+" "+d.description).IndexOf(search,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
        selected=visible.FirstOrDefault();
        leftScroll=rightScroll=Vector2.zero;
    }
    public override void DoWindowContents(Rect rect)
    {
        var font=Text.Font; var anchor=Text.Anchor; var color=GUI.color;
        try { Text.Anchor=TextAnchor.UpperLeft; GUI.color=Color.white; Draw(rect.width,rect.height); }
        finally { Text.Font=font; Text.Anchor=anchor; GUI.color=color; }
    }
    private void Draw(float w,float h)
    {
        float split=Mathf.Floor(w*.44f), x=split+18f, width=w-x;
        GUI.DrawTexture(new Rect(0,0,50,50),Head);
        Text.Font=GameFont.Medium;
        Widgets.Label(new Rect(62,0,w-104,32),"PCL10_ChoosePsycast".Translate(level));
        Text.Font=GameFont.Small;
        GUI.color=accent;
        Widgets.LabelEllipses(new Rect(63,31,w-80,25),pawn.LabelShortCap+"   ·   "+"PCL10_ChoiceCount".Translate(visible.Count,all.Count));
        GUI.color=Color.white;
        Widgets.DrawBoxSolid(new Rect(0,61,w,1),new Color(.44f,.67f,.75f,.5f));
        Widgets.Label(new Rect(0,78,66,28),"PCL10_ChoiceSearch".Translate());
        string next=Widgets.TextField(new Rect(68,73,split-104,32),query);
        if(Widgets.ButtonText(new Rect(split-32,73,32,32),"×")) { next=""; GUI.FocusControl(null); }
        if(next!=query) Filter(next);
        Rect outer=new Rect(0,115,split,h-115);
        float rowWidth=split-18;
        Widgets.BeginScrollView(outer,ref leftScroll,new Rect(0,0,rowWidth,visible.Count*66f));
        try
        {
            for(int i=0;i<visible.Count;i++)
            {
                var d=visible[i]; float y=i*66f;
                Rect row=new Rect(0,y,rowWidth,62);
                Widgets.DrawBoxSolid(row,d==selected ? new Color(.13f,.32f,.39f) : new Color(.09f,.12f,.15f));
                if(d==selected) Widgets.DrawBoxSolid(new Rect(0,y,3,62),accent);
                Widgets.DrawHighlightIfMouseover(row);
                GUI.DrawTexture(new Rect(9,y+7,48,48),Icon(d));
                Widgets.LabelEllipses(new Rect(66,y+8,rowWidth-72,25),d.LabelCap);
                Text.Font=GameFont.Tiny; GUI.color=accent;
                Widgets.LabelEllipses(new Rect(66,y+34,rowWidth-72,23),Origin(d));
                Text.Font=GameFont.Small; GUI.color=Color.white;
                TooltipHandler.TipRegion(row,d.LabelCap+"\n"+Origin(d));
                if(Widgets.ButtonInvisible(row)) { selected=d; rightScroll=Vector2.zero; }
            }
        }
        finally { Widgets.EndScrollView(); }
        if(Widgets.ButtonText(new Rect(x,h-42,width*.36f,42),"PCL10_ChoiceLater".Translate())) { Close(); return; }
        if(selected==null)
        {
            Widgets.Label(new Rect(x,90,width,h-154),all.Count==0 ?
                "PCL10_NoPsycastAvailable".Translate(level) : "PCL10_ChoiceEmpty".Translate());
            return;
        }
        Widgets.DrawBoxSolid(new Rect(x,73,width,h-129),new Color(.09f,.12f,.15f));
        Rect detail=new Rect(x+12,87,width-22,h-157);
        float inner=detail.width-20;
        string desc=string.IsNullOrWhiteSpace(selected.description) ? "PCL10_ChoiceNoDesc".Translate().ToString() : selected.description;
        Text.Font=GameFont.Medium;
        float titleHeight=Text.CalcHeight(selected.LabelCap,inner-82)+4;
        Text.Font=GameFont.Small;
        float start=Mathf.Max(80,titleHeight+34);
        float body=Text.CalcHeight(desc,inner)+12;
        Widgets.BeginScrollView(detail,ref rightScroll,new Rect(0,0,inner,start+body));
        try
        {
            GUI.DrawTexture(new Rect(0,0,68,68),Icon(selected));
            Text.Font=GameFont.Medium;
            Widgets.Label(new Rect(82,0,inner-82,titleHeight),selected.LabelCap);
            Text.Font=GameFont.Small; GUI.color=accent;
            Widgets.LabelEllipses(new Rect(82,titleHeight,inner-82,25),Origin(selected));
            GUI.color=Color.white;
            Widgets.Label(new Rect(0,start,inner,body),desc);
        }
        finally { Widgets.EndScrollView(); }
        if(Widgets.ButtonText(new Rect(x+width*.36f+8,h-42,width*.64f-8,42),"PCL10_ChoiceLearn".Translate()))
        {
            bool ok=learn(selected);
            Close();
            if(!ok) Messages.Message("PCL10_ChoiceChanged".Translate(),MessageTypeDefOf.RejectInput);
        }
    }
}
