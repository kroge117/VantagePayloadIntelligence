using System;
using System.Linq;
using UnityEngine;
using BepInEx.Configuration;

namespace Vantage
{
    public sealed partial class Plugin
    {
        ConfigEntry<bool> defense;
        void ConfigurePanel()=>defense=new(){Value=true};
        void ForgetHud(){}
        void RenderPanel(){}
        void HidePanel(){}
        void DisposePanel(){}
        static int checks;
        static void Equal(object got,object want,string label)
        {
            if (!Equals(got,want)) throw new Exception(label+" expected "+want+" received "+got);
            checks++;
        }
        void Check(string key,string want)=>Equal(rows[key].text,want,key);
        void Step(float advance=.3f){ Time.unscaledTime+=advance; LateUpdate(); }
        public static void Main()=>new Plugin().Run();

        static WeaponInfo StoreInfo(string name,string prefab,MissileSeeker guidance,float surface,float air)
        {
            var info=new WeaponInfo {shortName=name,weaponName=name,missile=true};
            info.weaponPrefab.name=prefab;
            info.weaponPrefab.component=guidance;
            info.effectiveness.antiSurface=surface;
            info.effectiveness.antiAir=air;
            return info;
        }

        void MixedLoads(System.Collections.Generic.List<Unit> selection)
        {
            var cricket=new Aircraft();
            var main=new WeaponStation();
            var pod=new WeaponStation();
            cricket.weaponStations.Add(main);
            cricket.weaponStations.Add(pod);
            var gun=new Gun {ammo=230};
            gun.info.shortName="GUN 20MM ROT";
            main.Weapons.Add(gun);
            var agm=StoreInfo("AGM-48","AGM1",new OpticalSeeker(),.643f,.5f);
            var rocket=StoreInfo("AGR-24","Rocket2",new LaserSeeker(),.55f,.5f);
            rocket.missile=false;
            rocket.laserGuided=true;
            rocket.weaponName="AGR-24 Kingpin";
            for (int i=0;i<6;i++) main.Weapons.Add(new MountedMissile{info=agm,ammo=1});
            for (int i=0;i<8;i++) pod.Weapons.Add(new MountedMissile{info=rocket,ammo=1});
            selection[0]=cricket;
            Step(0);
            Check(Rules.Arh,"UNKNOWN"); Check(Rules.Agm,"6"); Check(Rules.Rockets,"8");
            Step();
            Check(Rules.Arh,"NONE"); Check(Rules.Sarh,"NONE"); Check(Rules.Ir,"NONE");
            Equal(rows.Count,7,"no duplicate weapon rows");
            Equal(rows[Rules.Gun].caption,"GUN 20MM ROT","single gun prefix");
            Equal(Rules.GunCaption("GUN"),"GUN","bare gun");
            Equal(Rules.GunCaption("M61"),"GUN  M61","gun designation");
            foreach (var w in pod.Weapons) w.ammo=0;
            pod.Notify(); Step(0); Check(Rules.Rockets,"DEPLETED");
            pod.Weapons[0].ammo=1; Step(); Check(Rules.Rockets,"1");
            var optical=StoreInfo("Mystery optic","Optic",new OpticalSeeker(),0,0);
            main.Weapons.Add(new MountedMissile{info=optical,ammo=1});
            Step(); Check("• Mystery optic","1"); Check(Rules.Agm,"6"); Check(Rules.Ir,"NONE");
            Check(Rules.Arh,"NONE"); Check(Rules.Sarh,"NONE");
            main.Weapons.RemoveAll(w=>w.info==agm);
            cricket.weaponManager.Reload(); Step(); Step(); Check(Rules.Agm,"UNKNOWN");
            var other=new Aircraft();
            var rack=new WeaponStation();
            other.weaponStations.Add(rack);
            var radar=StoreInfo("Radar","AAM4",new ARHSeeker(),0,.95f);
            var ir=StoreInfo("Infrared","AAM3",new IRSeeker(),0,.92f);
            for (int i=0;i<13;i++) rack.Weapons.Add(new MountedMissile{info=radar,ammo=1});
            for (int i=0;i<2;i++) rack.Weapons.Add(new MountedMissile{info=ir,ammo=1});
            var unknown=new CustomRail{ammo=1,info=StoreInfo("Mod X","Custom",null,0,0)};
            rack.Weapons.Add(unknown);
            selection[0]=other; Step(0); Step();
            Check(Rules.Arh,"13"); Check(Rules.Ir,"2"); Check(Rules.Sarh,"UNKNOWN");
            Check(Rules.Agm,"UNKNOWN"); Check("• Mod X","1"); Check(Rules.Bomb,"NONE");
            Equal(rows.ContainsKey(Rules.Rockets),false,"rocket row cleared");
            rack.Weapons.Remove(unknown);
            rack.Weapons.Add(new UnsafeRail{ammo=99,info=radar});
            Step(); Check(Rules.Arh,"13+"); Check(Rules.Ir,"2"); Check(Rules.Sarh,"NONE");
            rack.Weapons.RemoveAt(rack.Weapons.Count-1);
            rack.Weapons.Add(new Weapon{info=new WeaponInfo{energy=true,shortName="Laser module"}});
            Step(); Check(Rules.Arh,"13"); Check(Rules.Ir,"2"); Check(Rules.Sarh,"NONE");
            Check("• Laser module","UNKNOWN");
            rack.Weapons.Add(new MountedMissile{info=StoreInfo("Mod strike","Custom",new ARHSeeker(),.9f,.1f),ammo=1});
            Step(); Check(Rules.Arh,"13"); Check(Rules.Sarh,"NONE"); Check(Rules.Agm,"UNKNOWN");
        }

        void Run()
        {
            var a=new Aircraft();
            var b=new Aircraft();
            var selection=GameManager.own.weaponManager.list;
            selection.Add(a);
            var gun=new Gun{ammo=49}; gun.info.shortName="G20";
            var radar=new CustomRail{ammo=1};
            radar.info.weaponPrefab.component=new ARHSeeker();
            radar.info.effectiveness.antiAir=1;
            radar.info.effectiveness.antiSurface=1;
            var sarh=new MissileLauncher{ammo=3,missile=new(){unitPrefab=new(){component=new SARHSeeker()}}};
            sarh.info.effectiveness.antiAir=2;
            var ir=new MountedMissile{ammo=1};
            ir.info.weaponPrefab.component=new IRSeeker();
            ir.info.effectiveness.antiSurface=1;
            var s=new WeaponStation{Weapons={gun,radar,sarh,ir}};
            a.weaponStations.Add(s);
            a.weaponStations.Add(new(){Weapons={radar,new Gun{ammo=11}}});
            var fe=new FlareEjector{aircraft=a,ammo=84,max=120};
            var ce=new ChaffEjector{aircraft=a,ammo=36,max=120};
            var jam=new RadarJammer{aircraft=a};
            var supply=jam.powerSupply;
            supply.charge=320; supply.maxCharge=400; supply.extraCapacitance=100;
            a.countermeasureManager.Add(fe);
            a.countermeasureManager.Add(jam);
            a.extra.Add(ce); a.extra.Add(fe);
            a.extra.Add(new ChaffEjector{aircraft=b,ammo=50,max=50});
            string Snapshot()=>string.Join(",",a.weaponStations.SelectMany(st=>st.Weapons)
                .Select(w=>w.GetHashCode()+":"+w.ammo+":"+w.info.GetHashCode()))+
                $" {fe.ammo}/{fe.max} {ce.ammo}/{ce.max} {supply.charge}/{supply.maxCharge}/{supply.extraCapacitance} {selection[0].GetHashCode()}";
            var before=Snapshot();
            Awake(); debug.Value=true;
            Equal(Snapshot(),before,"initialization");
            Step(); Check(Rules.Bomb,"UNKNOWN"); Step();
            Equal(Snapshot(),before,"sampling");
            Check(Rules.Gun,"60"); Check(Rules.Arh,"1"); Check(Rules.Sarh,"3");
            Check(Rules.Agm,"1"); Check(Rules.Ir,"NONE"); Check(Rules.Bomb,"NONE");
            Equal(flares,"84 / 120","flare deduplication");
            Equal(chaff,"36 / 120","chaff ownership");
            Equal(energy,"320 / 500 kJ","capacity");
            Equal(ratio,.64f,"bar");
            Equal(s.Listeners,1,"one subscription");
            radar.ammo=0; fe.ammo=0; ce.ammo=0; supply.charge=0;
            s.Notify(); Step(0);
            Check(Rules.Arh,"DEPLETED");
            Equal(flares,"DEPLETED","empty flares"); Equal(chaff,"DEPLETED","empty chaff");
            Equal(energy,"0 / 500 kJ","rechargeable");
            supply.charge=15; radar.ammo=1; fe.ammo=90; Step();
            Check(Rules.Arh,"1"); Equal(energy,"15 / 500 kJ","recharge"); Equal(flares,"90 / 120","rearm");
            var other=new WeaponStation{Weapons={new Gun{ammo=72}}}; b.weaponStations.Add(other);
            selection[0]=b; Step(0);
            Check(Rules.Gun,"72"); Check(Rules.Arh,"UNKNOWN"); Step(); Check(Rules.Arh,"NONE");
            Equal(chaff,"NONE","different target");
            Equal(s.Listeners,0,"detach station"); Equal(a.weaponManager.Listeners,0,"detach manager");
            var custom=new UnsafeRail{ammo=5}; custom.info.missile=true;
            other.Weapons.Add(custom); b.weaponManager.Reload(); Step(0);
            Equal(custom.ammo,5,"untrusted override skipped");
            Check(Rules.Sarh,"UNKNOWN"); Check(Rules.Arh,"UNKNOWN");
            custom.info.weaponPrefab.component=new ARHSeeker(); custom.info.effectiveness.antiAir=1;
            Step(2.1f); Check(Rules.Arh,"UNKNOWN"); Check(Rules.Sarh,"NONE");
            other.Weapons.Add(null); Step(); Check(Rules.Gun,"72+");
            other.Weapons.RemoveAt(2); b.disabled=true; Step();
            Equal(rows.Count,0,"destruction");
            selection.Clear(); Step(); Equal(draw,false,"deselection");
            selection.Add(a); Step();
            var stick=new Rewired.Stick{down=true}; Rewired.ReInput.controllers.Joysticks.Add(stick);
            button.Value=0; Step(); Step(); Equal(visible.Value,false,"held HOTAS");
            stick.down=false; Step(); stick.down=true; Step(); Equal(visible.Value,true,"new press");
            FlightHud.i.SetVisible(false); Step(); Equal(draw,false,"HUD hidden");
            FlightHud.i.SetVisible(true); Step(); Equal(draw,true,"HUD shown");
            sarh.info.effectiveness.antiAir=0; a.weaponManager.Reload(); Step(); Step();
            Check(Rules.Sarh,"UNKNOWN"); Check(Rules.Arh,"1");
            sarh.info.effectiveness.antiAir=2; Step(2.1f); Check(Rules.Sarh,"3");
            Equal(a.weaponManager.Listeners,1,"single manager listener");
            MixedLoads(selection);
            selection[0]=a; Step();
            GameManager.gameState=GameState.Multiplayer; Step();
            Equal(target,null,"multiplayer"); Equal(s.Listeners,0,"session cleanup");
            GameManager.gameState=GameState.SinglePlayer; Step();
            GameManager.own=new Aircraft(); Step(); Equal(rows.Count,0,"respawn");
            Unloaded(default); OnDestroy();
            Equal(a.weaponManager.Listeners,0,"mission cleanup");
            Equal(Rules.Category("X",false,false,true,0,1,"IR",false),Rules.Ir,"IR");
            Equal(Rules.Category("X",true,false,true,0,1,"ARH",false),Rules.Bomb,"bomb");
            Equal(Rules.Category("X",false,false,true,0,0,"SARH",false),"X","unknown role");
            Equal(Rules.Category("X",false,false,false,0,0,null,true),"ROCKETS","rocket");
            Equal(Rules.Store(22,20,true),"UNKNOWN","invalid stores");
            Equal(Rules.Energy(1,0),"UNKNOWN","invalid energy");
            Console.WriteLine(checks+" fixture assertions passed");
        }
    }
}
