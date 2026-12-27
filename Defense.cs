using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Vantage
{
    public sealed partial class Plugin
    {
        static readonly FieldInfo Stations=Field(typeof(CountermeasureManager),"countermeasureStations"),
            Devices=Field(typeof(CountermeasureManager).GetNestedType("CountermeasureStation",
                BindingFlags.Public|BindingFlags.NonPublic),"countermeasures"),
            Supply=Field(typeof(RadarJammer),"powerSupply"),
            MaxCharge=Field(typeof(PowerSupply),"maxCharge"),
            Extra=Field(typeof(PowerSupply),"extraCapacitance"),
            Activated=Field(typeof(RadarJammer),"lastActivated");
        readonly List<Countermeasure> children=new List<Countermeasure>();
        readonly HashSet<Countermeasure> devices=new HashSet<Countermeasure>();
        string flares,chaff,energy;
        float ratio,priorCharge,priorMax,nextScan;
        int defenseSamples;
        PowerSupply lastSupply;
        long priorF,priorFM,priorC,priorCM;

        void ResetDefense()
        {
            children.Clear();
            devices.Clear();
            lastSupply=null;
            defenseSamples=0;
            nextScan=0;
            flares=chaff=energy="UNKNOWN";
            priorCharge=priorMax=ratio=-1;
            priorF=priorFM=priorC=priorCM=-1;
        }

        void SampleDefense(bool ready,bool trace)
        {
            if (!defense.Value || !ready || target.countermeasureManager==null)
            { ResetDefense(); return; }
            try
            {
                devices.Clear();
                bool known=true;
                var list=Stations?.GetValue(target.countermeasureManager) as IList;
                if (list==null || Devices==null) known=false;
                else for (int i=0;i<list.Count;i++)
                {
                    var group=list[i]==null ? null : Devices.GetValue(list[i]) as IList;
                    if (group==null) { known=false; continue; }
                    for (int j=0;j<group.Count;j++)
                    {
                        var cm=group[j] as Countermeasure;
                        if (!cm || cm.aircraft!=target) known=false;
                        else devices.Add(cm);
                    }
                }
                // Optional dispensers can be parented to this aircraft outside the manager.
                if (Time.unscaledTime>=nextScan)
                {
                    children.Clear();
                    target.GetComponentsInChildren<Countermeasure>(true,children);
                    nextScan=Time.unscaledTime+1;
                }
                foreach (var cm in children)
                    if (cm && cm.aircraft==target && cm.gameObject.activeInHierarchy) devices.Add(cm);
                long f=0,fm=0,c=0,cmx=0;
                RadarJammer jammer=null;
                bool other=false,conflict=false;
                foreach (var item in devices)
                {
                    if (item is FlareEjector fe)
                        Merge(ref f,ref fm,fe.GetAmmo(),fe.GetMaxAmmo());
                    else if (item is ChaffEjector ce)
                        Merge(ref c,ref cmx,ce.GetAmmo(),ce.GetMaxAmmo());
                    else if (item is RadarJammer jam)
                    {
                        if (jammer && Supply?.GetValue(jammer)!=Supply?.GetValue(jam)) conflict=true;
                        jammer=jam;
                    }
                    else other=true;
                }
                defenseSamples=known ? Math.Min(2,defenseSamples+1) : 0;
                bool absence=defenseSamples==2 && !other;
                if (!known || (fm==0 && !absence)) f=-1;
                if (!known || (cmx==0 && !absence)) c=-1;
                if (f!=priorF || fm!=priorFM) flares=Rules.Store(f,fm,known);
                if (c!=priorC || cmx!=priorCM) chaff=Rules.Store(c,cmx,known);
                priorF=f; priorFM=fm; priorC=c; priorCM=cmx;
                var power=jammer && !conflict && known ? Supply?.GetValue(jammer) as PowerSupply : null;
                if (power && MaxCharge?.GetValue(power) is float cap && Extra?.GetValue(power) is float extra)
                {
                    float now=power.GetChargeKJ(), max=cap+extra;
                    if (power!=lastSupply || now!=priorCharge || max!=priorMax) energy=Rules.Energy(now,max);
                    ratio=energy=="UNKNOWN" ? -1 : Mathf.Clamp01(now/max);
                    if (trace)
                    {
                        bool recent=Activated?.GetValue(jammer) is float t && t>0 &&
                            Time.timeSinceLevelLoad>=t && Time.timeSinceLevelLoad-t<.05f;
                        Logger.LogInfo("Jammer recent activation="+recent+" sampled energy increase="+
                            (power==lastSupply && now>priorCharge));
                    }
                    priorCharge=now; priorMax=max;
                }
                else { ratio=-1; energy=!jammer && absence ? "NONE" : "UNKNOWN"; }
                lastSupply=power;
                if (trace) Logger.LogInfo("Flares "+flares+" chaff "+chaff+" capacitor "+energy);
            }
            catch(Exception ex) { ResetDefense(); WarnOnce(ex); }
        }

        static void Merge(ref long n,ref long max,int value,int capacity)
        {
            if (capacity<=0 || value<0 || value>capacity) { n=max=-1; return; }
            n=Rules.Add(n,value);
            max=Rules.Add(max,capacity);
        }
    }
}
