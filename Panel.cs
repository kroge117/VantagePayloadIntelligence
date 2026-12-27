using System.Collections.Generic;
using BepInEx.Configuration;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vantage
{
    public sealed partial class Plugin
    {
        ConfigEntry<bool> anchor,compact,defense,showF,showC,showJ,showBar;
        ConfigEntry<float> dx,dy,gap;
        void ConfigurePanel()
        {
            anchor=Config.Bind("Panel","NativeAnchor",true,"Follow the native weapons HUD when visible.");
            compact=Config.Bind("Panel","Compact",true,"Use compact row spacing.");
            dx=Slider("OffsetX",0,-1600,1600,"Horizontal adjustment in screen pixels.");
            dy=Slider("OffsetY",0,-1200,1200,"Vertical adjustment in screen pixels.");
            gap=Slider("Gap",5,0,100,"Space below the weapons HUD in pixels.");
            defense=Config.Bind("Defensive Systems","Show",true,"Show defensive stores.");
            showF=Config.Bind("Defensive Systems","Flares",true,"Show IR flare count.");
            showC=Config.Bind("Defensive Systems","Chaff",true,"Show radar chaff count.");
            showJ=Config.Bind("Defensive Systems","Capacitor",true,"Show jammer energy.");
            showBar=Config.Bind("Defensive Systems","EnergyBar",true,"Show verified charge fraction.");
        }

        static readonly Color Grey=new Color(.59f,.64f,.59f), Red=new Color(.86f,.43f,.42f),
            Amber=new Color(1,.73f,.25f);
        GameObject overlay;
        RectTransform box;
        Image background,track,fill,divider;
        readonly Image[] sides=new Image[4];
        readonly List<TextMeshProUGUI> labels=new List<TextMeshProUGUI>();
        int used;
        float width,pad,line,top,fontSize;
        void HidePanel() { if (overlay && overlay.activeSelf) overlay.SetActive(false); }
        void DisposePanel() { if (overlay) { overlay.SetActive(false); Destroy(overlay); }
            overlay=null; labels.Clear(); box=null; background=track=fill=divider=null;
            System.Array.Clear(sides,0,sides.Length); }

        static void Place(RectTransform t,float px,float py,float w,float h)
        {
            var pos=new Vector2(Mathf.Round(px),-Mathf.Round(py));
            var size=new Vector2(Mathf.Round(w),Mathf.Round(h));
            if (t.anchoredPosition!=pos) t.anchoredPosition=pos;
            if (t.sizeDelta!=size) t.sizeDelta=size;
        }

        T Part<T>(string id,Transform parent) where T:Graphic
        {
            var go=new GameObject(id,typeof(RectTransform));
            var rt=(RectTransform)go.transform;
            rt.SetParent(parent,false);
            rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0,1);
            var item=go.AddComponent<T>();
            item.raycastTarget=false;
            return item;
        }

        void CreatePanel()
        {
            overlay=new GameObject("VPI",typeof(RectTransform),typeof(Canvas));
            overlay.transform.SetParent(transform,false);
            var layer=overlay.GetComponent<Canvas>();
            layer.renderMode=RenderMode.ScreenSpaceOverlay;
            layer.sortingOrder=10;
            background=Part<Image>("Background",overlay.transform);
            box=background.rectTransform;
            for(int i=0;i<4;i++) sides[i]=Part<Image>("Edge",box);
            divider=Part<Image>("Rule",box);
            track=Part<Image>("Capacity",box);
            fill=Part<Image>("Energy",box);
        }

        void TextCell(string value,float start,float span,Color color,bool right=false)
        {
            if (used==labels.Count)
            {
                var n=Part<TextMeshProUGUI>("Readout",box);
                n.richText=false;
                n.textWrappingMode=TextWrappingModes.NoWrap;
                n.overflowMode=TextOverflowModes.Truncate;
                n.enableAutoSizing=true;
                labels.Add(n);
            }
            var t=labels[used++];
            if (!t.enabled) t.enabled=true;
            if (nativeFont && t.font!=nativeFont) t.font=nativeFont;
            if (t.text!=value) t.text=value;
            var align=right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            if (t.alignment!=align) t.alignment=align;
            if (t.color!=color) t.color=color;
            if (t.fontSizeMax!=fontSize) t.fontSizeMax=fontSize;
            if (t.fontSizeMin!=fontSize*.65f) t.fontSizeMin=fontSize*.65f;
            Place(t.rectTransform,start,top,span,line);
        }

        void Heading(string titleText)
        {
            TextCell(titleText,pad,width-2*pad,green);
            top+=line;
        }

        void Pair(string name,string value)
        {
            float space=width-2*pad;
            float rhs=space*(value.Length>10 ? .49f : .39f);
            TextCell(name,pad,space-rhs-3,green);
            TextCell(value,pad+space-rhs,rhs,value=="UNKNOWN" ? Amber :
                value=="DEPLETED" ? Red : value=="NONE" ? Grey : green,true);
            top+=line;
        }
        void RenderPanel()
        {
            bool attached=Locate() && anchor.Value;
            if (!overlay) CreatePanel();
            bool section=defense.Value && (showF.Value || showC.Value || showJ.Value);
            bool bar=section && showJ.Value && showBar.Value && ratio>=0;
            int lines=2+rows.Count+(section ? 1+(showF.Value?1:0)+(showC.Value?1:0)+(showJ.Value?1:0) : 0);
            float baseSize=fontPixels>0 ? Mathf.Clamp(fontPixels,10,32) : Mathf.Clamp(Screen.height/72f,12,26);
            fontSize=baseSize*scale.Value;
            width=Mathf.Min(Screen.width,Mathf.Max(fontSize*14,
                attached ? weaponRect.width*scale.Value : fontSize*16));
            float px=attached ? weaponRect.xMax-width : (Screen.width-width)*x.Value;
            float py=attached ? weaponRect.yMax+gap.Value : 0;
            float room=Screen.height-py;
            float spacing=compact.Value ? 1.23f : 1.5f;
            if (attached && room<lines*8) { HidePanel(); return; }
            fontSize=Mathf.Min(fontSize,room/(lines*spacing+2));
            pad=Mathf.Max(2,fontSize*.4f);
            line=fontSize*spacing;
            float height=2*pad+lines*line+(section ? pad : 0)+(bar ? pad+2 : 0);
            if (!attached) py=(Screen.height-height)*y.Value;
            px=Mathf.Clamp(px+dx.Value,0,Mathf.Max(0,Screen.width-width));
            py=Mathf.Clamp(py+dy.Value,attached ? weaponRect.yMax : 0,Mathf.Max(0,Screen.height-height));
            if (!overlay.activeSelf) overlay.SetActive(true);
            Place(box,px,py,width,height);
            background.color=new Color(.018f,.033f,.022f,opacity.Value);
            foreach (var edge in sides) edge.color=green;
            Place(sides[0].rectTransform,0,0,width,1);
            Place(sides[1].rectTransform,0,height-1,width,1);
            Place(sides[2].rectTransform,0,0,1,height);
            Place(sides[3].rectTransform,width-1,0,1,height);
            used=0; top=pad;
            Heading("VANTAGE | PAYLOAD INTEL");
            Heading(title);
            foreach (string key in Core) { var r=rows[key]; Pair(r.caption,r.text); }
            foreach (var item in rows)
                if (System.Array.IndexOf(Core,item.Key)<0) Pair(item.Value.caption,item.Value.text);
            divider.enabled=section;
            track.enabled=fill.enabled=bar;
            if (section)
            {
                divider.color=green;
                Place(divider.rectTransform,pad,top+pad*.5f,width-2*pad,1);
                top+=pad;
                Heading("DEFENSIVE SYSTEMS");
                if (showF.Value) Pair("IR FLARES",flares);
                if (showC.Value) Pair("RADAR CHAFF",chaff);
                if (showJ.Value) Pair("JAMMER CAPACITOR",energy);
                if (bar)
                {
                    track.color=new Color(green.r,green.g,green.b,.24f);
                    fill.color=green;
                    Place(track.rectTransform,pad,top+1,width-2*pad,pad);
                    Place(fill.rectTransform,pad,top+1,(width-2*pad)*ratio,pad);
                }
            }
            for (int i=used;i<labels.Count;i++) if (labels[i].enabled) labels[i].enabled=false;
        }
    }
}


