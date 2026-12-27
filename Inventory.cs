using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Possible=Vantage.Rules.Possible;

namespace Vantage
{
    public sealed partial class Plugin
    {
        static readonly string[] Core = {Rules.Gun, Rules.Arh, Rules.Sarh, Rules.Ir, Rules.Agm, Rules.Bomb};
        static FieldInfo Field(Type type,string name) => type?.GetField(name,
            BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        static readonly FieldInfo Spawned=Field(typeof(Aircraft),"spawnedInPosition");
        static readonly FieldInfo Guided=Field(typeof(Gun),"guidedProjectile");
        static readonly FieldInfo Mount=Field(typeof(Weapon),"mount");
        float nextTrace, retryClassification;
        int stable;
        bool previousComplete;
        sealed class Classification
        {
            public WeaponInfo info;
            public string label,name,reason;
            public bool uncertain;
            public Possible candidates;
            public string gunCaption;
        }
        sealed class Row
        {
            public long count, last=-2;
            public bool present, carried, unreadable, lastPartial;
            public string text, designation, caption;
        }

        void ResetInventory()
        {
            stable=0;
            previousComplete=false;
            reload=false;
            retryClassification=nextTrace=0;
            ResetDefense();
        }

        static MissileSeeker Seek(GameObject obj)
        {
            if (!obj) return null;
            var root=obj.GetComponent<MissileSeeker>();
            return root ? root : obj.GetComponentInChildren<MissileSeeker>(true);
        }

        static Classification Classify(Weapon w,WeaponInfo info)
        {
            string name=info ? info.shortName : null;
            if (string.IsNullOrWhiteSpace(name) && info) name=info.weaponName;
            if (string.IsNullOrWhiteSpace(name)) name=w.name;
            if (string.IsNullOrWhiteSpace(name)) name="UNIDENTIFIED";
            var c=new Classification {info=info,name=name,label="• "+name,uncertain=true,reason="Missing definition"};
            if (!info)
            {
                c.candidates=w is MountedMissile || w is MissileLauncher
                    ? Possible.Guided|Possible.Bomb|Possible.Rocket : Possible.All;
                return c;
            }
            var launcher=w as MissileLauncher;
            var def=launcher ? launcher.missile : w is Gun ? Guided?.GetValue(w) as MissileDefinition : null;
            var prefab=def ? def.unitPrefab : info.weaponPrefab;
            var seeker=Seek(prefab);
            if (!seeker && prefab!=info.weaponPrefab) seeker=Seek(info.weaponPrefab);
            if (!seeker) seeker=Seek(w.gameObject);
            if (!seeker && (w is MountedMissile || info.missile))
            {
                var mount=Mount?.GetValue(w) as WeaponMount;
                if (mount && mount.info && mount.info!=info) seeker=Seek(mount.info.weaponPrefab);
            }
            string kind=seeker is ARHSeeker ? "ARH" : seeker is SARHSeeker ? "SARH" : seeker is IRSeeker ? "IR" :
                seeker is OpticalSeeker ? "OPTICAL" : seeker is LaserSeeker ? "LASER" :
                seeker is ARMSeeker ? "ARM" : null;
            var role=info.effectiveness;
            float ground=Mathf.Max(role.antiSurface,role.antiRadar);
            float air=Mathf.Max(role.antiAir,role.antiMissile);
            if (air==0 && ground==0)
            {
                var missileObj=prefab ? prefab.GetComponent<Missile>() : null;
                var definition=def ? def : missileObj ? ((Unit)missileObj).definition : null;
                if (definition)
                {
                    var r=definition.roleIdentity;
                    ground=Mathf.Max(r.antiSurface,r.antiRadar);
                    air=Mathf.Max(r.antiAir,r.antiMissile);
                }
            }
            bool missile=info.missile || launcher || w is MountedMissile || def || seeker;
            // Guided rockets can be mounted like missiles and have a real LaserSeeker.
            bool rocketFamily=prefab && prefab.name.StartsWith("Rocket",StringComparison.OrdinalIgnoreCase);
            bool rocket=(rocketFamily && info.laserGuided && !info.missile && ground>air &&
                         (!seeker || kind=="LASER")) ||
                (!seeker && (w.GetType().Name.IndexOf("rocket",StringComparison.OrdinalIgnoreCase)>=0 ||
                    (info.weaponName??"").IndexOf("rocket",StringComparison.OrdinalIgnoreCase)>=0));
            string result=Rules.Category(c.label,info.bomb || info.glideBomb,info.gun || w is Gun,missile,ground,air,kind,rocket);
            c.uncertain=result==c.label;
            c.label=result;
            if (result==Rules.Gun) c.gunCaption=Rules.GunCaption(name);
            if (c.uncertain)
            {
                // Only block absence or depletion for roles this object could represent.
                switch(kind)
                {
                    case "ARH": c.candidates=Possible.Arh|Possible.Agm; break;
                    case "SARH": c.candidates=Possible.Sarh|Possible.Agm; break;
                    case "IR": c.candidates=Possible.Ir|Possible.Agm; break;
                    case "OPTICAL": case "ARM": c.candidates=Possible.Agm; break;
                    case "LASER": c.candidates=Possible.Agm|Possible.Rocket; break;
                    default:
                        c.candidates=missile ? Possible.Guided|Possible.Rocket :
                            info.energy ? Possible.None : Possible.All;
                        break;
                }
            }
            c.reason=(seeker ? seeker.GetType().FullName : "no seeker")+" air="+air+" surface="+ground+
                " prefab="+(prefab ? prefab.name : "-")+(c.uncertain ? " unresolved role/guidance" : "");
            return c;
        }

        int Count(Weapon w)
        {
            var type=w.GetType();
            if (!supported.TryGetValue(type,out bool valid))
            {
                var m=type.GetMethod("GetAmmoTotal",Type.EmptyTypes);
                var owner=m?.DeclaringType;
                valid=(owner==typeof(Gun) || owner==typeof(MissileLauncher) || owner==typeof(MountedMissile))
                    && m.GetBaseDefinition().DeclaringType==typeof(Weapon);
                supported[type]=valid;
            }
            return valid ? w.GetAmmoTotal() : -1;
        }

        void Sample()
        {
            bool trace=debug.Value && Time.unscaledTime>=nextTrace;
            if (trace) nextTrace=Time.unscaledTime+2;
            bool rescan=reload || Time.unscaledTime>=retryClassification;
            if (rescan) retryClassification=Time.unscaledTime+2;
            if (reload)
            {
                ResetDefense();
                cache.Clear();
                rows.Clear();
                stable=0;
                previousComplete=false;
                reload=false;
            }
            var stations=target.weaponStations;
            bool ready=manager && Spawned?.GetValue(target) is bool spawned && spawned;
            bool complete=stations!=null && stations.Count>0;
            Possible unresolved=Possible.None;
            if (trace) Logger.LogInfo(title+" stations="+(stations==null ? "?" : stations.Count.ToString())+" spawned="+ready);
            for (int i=watched.Count-1;i>=0;--i)
                if (stations==null || !stations.Contains(watched[i]))
                {
                    watched[i].OnUpdated-=Changed;
                    watched.RemoveAt(i);
                    cache.Clear();
                    stable=0;
                }
            foreach (string key in Core) if (!rows.ContainsKey(key)) rows.Add(key,new Row());
            foreach (var r in rows.Values) { r.present=false; r.unreadable=false; r.count=0; r.designation=null; }
            seen.Clear();
            if (stations!=null) foreach (var s in stations)
            {
                if (s==null) { complete=false; continue; }
                if (!watched.Contains(s)) { watched.Add(s); s.OnUpdated+=Changed; stable=0; }
                var info=s.WeaponInfo;
                if (s.Cargo || (info && (info.cargo || info.jammer || info.troops || info.jato || info.sling))) continue;
                if (s.Weapons==null || s.Weapons.Count==0) { complete=false; continue; }
                foreach (var w in s.Weapons)
                {
                    if (!w) { complete=false; continue; }
                    if (!seen.Add(w)) continue;
                    try
                    {
                        var data=w.info ? w.info : info;
                        if (!cache.TryGetValue(w,out var c) || !ReferenceEquals(c.info,data) || (rescan && c.uncertain))
                            cache[w]=c=Classify(w,data);
                        unresolved|=c.candidates;
                        if (!rows.TryGetValue(c.label,out var r)) rows.Add(c.label,r=new Row());
                        r.present=r.carried=true;
                        if (c.label==Rules.Gun && r.designation==null) r.designation=c.gunCaption;
                        int n=Count(w);
                        if (n<0) r.unreadable=true;
                        else r.count=Rules.Add(r.count,n);
                        if (trace) Logger.LogInfo("Station "+s.Number+" "+w.GetType().FullName+" "+c.name+" "+Rules.Format(n)+
                            " -> "+c.label+" "+c.reason+" reloading="+s.Reloading);
                    }
                    catch (Exception ex) { complete=false; WarnOnce(ex); }
                }
            }
            if (cache.Count>seen.Count) cache.Clear();
            if (complete && ready && previousComplete && stable>0) stable=2;
            else stable=complete && ready ? 1 : 0;
            previousComplete=complete;
            obsolete.Clear();
            foreach (var pair in rows)
            {
                var r=pair.Value;
                bool core=Array.IndexOf(Core,pair.Key)>=0;
                if (!core && !r.present) { obsolete.Add(pair.Key); continue; }
                bool uncertain=(unresolved & Rules.ForRow(pair.Key))!=0;
                bool positive=r.present && r.count>0;
                bool reliable=positive || (complete && !uncertain && !r.unreadable &&
                    (r.present || (stable>=2 && !r.carried)));
                bool lowerBound=positive && (r.unreadable || !complete);
                string state=Rules.State(r.present,reliable,r.count);
                if (state!="AVAILABLE") r.text=state;
                else if (r.last!=r.count || lowerBound!=r.lastPartial)
                    r.text=Rules.Format(r.count)+(lowerBound ? "+" : "");
                if (trace && r.last>=0 && r.count>r.last) Logger.LogInfo("Possible rearm "+pair.Key);
                r.last=state=="AVAILABLE" || state=="DEPLETED" ? r.count : -1;
                r.lastPartial=lowerBound;
                r.caption=r.designation ?? pair.Key;
                if (trace) Logger.LogInfo(pair.Key+" "+r.text);
            }
            foreach (string k in obsolete) rows.Remove(k);
            SampleDefense(ready,trace);
        }

        void WarnOnce(Exception ex)
        {
            if (!logged && debug.Value) { Logger.LogWarning(ex); logged=true; }
        }
    }
}
