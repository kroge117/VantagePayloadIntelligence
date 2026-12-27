using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vantage
{
    public sealed partial class Plugin
    {
        readonly List<RectTransform> bounds=new List<RectTransform>();
        readonly List<TMP_Text> samples=new List<TMP_Text>();
        readonly Vector3[] corners=new Vector3[4];
        float nextLookup;
        TMP_FontAsset nativeFont;
        Color green;
        float fontPixels;
        Rect weaponRect;

        void ForgetHud()
        {
            bounds.Clear();
            samples.Clear();
            nativeFont=null;
            nextLookup=0;
        }
        void Track(Component part)
        {
            if (!part) return;
            var r=part.transform as RectTransform;
            if (r && !bounds.Contains(r)) bounds.Add(r);
            if (part is TMP_Text text) samples.Add(text);
        }
        void Inspect(Component app,params string[] names)
        {
            if (!app) return;
            Track(app);
            foreach (var name in names)
            {
                var value=Field(app.GetType(),name)?.GetValue(app);
                if (value is Component part) Track(part);
                if (value is GameObject go) Track(go.transform);
            }
        }

        void ResolveHud()
        {
            bounds.Clear();
            samples.Clear();
            nextLookup=Time.unscaledTime+2;
            var combat=CombatHUD.i;
            Inspect(canvas.GetComponentInChildren<WeaponCMStatus>(true),
                "weaponName","weaponAmmo","weaponImage","flaresValue","jammerValueBar","jammerValue");
            var status=combat ? Field(typeof(CombatHUD),"weaponStatus")?.GetValue(combat) as WeaponStatus : null;
            Inspect(status ? status : canvas.GetComponentInChildren<WeaponStatus>(true),
                "panel","weaponPanel","nameText","ammoText","weaponImage");
            Inspect(combat,"countermeasureBackground","countermeasureName","countermeasureAmmo");
            Inspect(canvas.GetComponentInChildren<ChargeIndicator>(true),"readout","chargeBar");
            if (debug.Value) Logger.LogInfo("HUD candidate rectangles="+bounds.Count+" labels="+samples.Count);
        }

        // Convert corners to top-left screen pixels without moving the source objects.
        bool Measure(RectTransform rt,Camera camera,out Rect rect)
        {
            rect=default;
            if (!rt || !rt.gameObject.activeInHierarchy) return false;
            rt.GetWorldCorners(corners);
            var min=new Vector2(float.MaxValue,float.MaxValue);
            var max=new Vector2(float.MinValue,float.MinValue);
            for (int i=0;i<4;i++)
            {
                var p=RectTransformUtility.WorldToScreenPoint(camera,corners[i]);
                p.y=Screen.height-p.y;
                min=Vector2.Min(min,p);
                max=Vector2.Max(max,p);
            }
            rect=Rect.MinMaxRect(min.x,min.y,max.x,max.y);
            return rect.width>1 && rect.height>1 && rect.width<Screen.width*.48f &&
                rect.height<Screen.height*.55f && rect.center.x>Screen.width*.55f &&
                rect.center.y<Screen.height*.55f && min.x>=0 && max.x<=Screen.width+3;
        }

        bool Locate()
        {
            if ((bounds.Count==0 || !bounds[0]) && Time.unscaledTime>=nextLookup) ResolveHud();
            var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            var theme=NuclearOption.UIStyleSystem.ThemeManager.Active;
            green=theme && theme.ColorTheme ? theme.ColorTheme.AllClear : new Color(.42f,1,.48f);
            if (green.g<=green.r || green.g<=green.b) green=new Color(.42f,1,.48f);
            fontPixels=0;
            bool found=false;
            foreach (var t in samples)
            {
                if (!t || !t.font) continue;
                if (!nativeFont) nativeFont=t.font;
                if (!t.isActiveAndEnabled || !Measure(t.rectTransform,cam,out var tr)) continue;
                nativeFont=t.font;
                fontPixels=t.fontSize*tr.height/Mathf.Max(1,t.rectTransform.rect.height);
                var color=t.color;
                if (!theme && color.g>color.r && color.g>color.b) green=new Color(color.r,color.g,color.b,1);
                break;
            }
            foreach (var rt in bounds)
            {
                if (!Measure(rt,cam,out var r)) continue;
                weaponRect=found ? Rect.MinMaxRect(Mathf.Min(weaponRect.xMin,r.xMin),Mathf.Min(weaponRect.yMin,r.yMin),
                    Mathf.Max(weaponRect.xMax,r.xMax),Mathf.Max(weaponRect.yMax,r.yMax)) : r;
                found=true;
            }
            if (!found && Time.unscaledTime>=nextLookup) ResolveHud();
            return found && weaponRect.width<Screen.width*.48f;
        }
    }
}

