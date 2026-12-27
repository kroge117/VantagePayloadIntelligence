// Test-only substitutes. Excluded from the shipping project.
using System;
using System.Collections.Generic;
using UnityEngine;
using BepInEx.Configuration;

namespace UnityEngine
{
    class Obj
    {
        public string name="fixture";
        public static implicit operator bool(Obj o)=>o!=null;
    }
    class GameObject:Obj
    {
        public bool activeInHierarchy=true;
        public object component;
        public T GetComponent<T>() where T:class=>component as T;
        public T GetComponentInChildren<T>(bool all) where T:class=>component as T;
    }
    class Behaviour:Obj
    {
        public GameObject gameObject=new();
        public bool isActiveAndEnabled=true;
    }
    class Canvas:Behaviour {}
    static class Application { public static string version="fixture"; }
    static class Time { public static float unscaledTime,timeSinceLevelLoad; }
    enum KeyCode { F8 }
    static class Mathf
    {
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float Clamp01(float f)=>Math.Clamp(f,0,1);
    }
}
namespace UnityEngine.SceneManagement
{
    struct Scene {}
    static class SceneManager { public static event Action<Scene> sceneUnloaded; }
}
namespace Rewired
{
    static class ReInput
    {
        public static bool isReady=true;
        public static ControllerList controllers=new();
    }
    class ControllerList { public List<Stick> Joysticks=new(); }
    class Stick { public int buttonCount=1; public bool down; public bool GetButton(int n)=>down; }
}
namespace NuclearOption.PhysicalHUD
{
    class PhysicalHUDRoot:Behaviour { public static PhysicalHUDRoot i=new(); }
}
namespace BepInEx.Configuration
{
    class ConfigEntry<T>
    {
        public event EventHandler SettingChanged;
        public T Value;
    }
    class ConfigDescription { public ConfigDescription(string s,object range){} }
    class AcceptableValueRange<T> { public AcceptableValueRange(T a,T b){} }
    class KeyboardShortcut { public KeyboardShortcut(KeyCode k){} public bool IsDown()=>false; }
    class Settings
    {
        public ConfigEntry<T> Bind<T>(string section,string key,T value,object help)=>new(){Value=value};
    }
}
namespace BepInEx
{
    class BepInPlugin:Attribute { public BepInPlugin(string id,string name,string version){} }
    public class BaseUnityPlugin
    {
        internal Settings Config=new();
        internal Log Logger=new();
    }
    class Log
    {
        public void LogInfo(object o){}
        public void LogWarning(object o)=>throw new Exception(o.ToString());
    }
}
enum GameState {SinglePlayer,Multiplayer}
static class GameManager
{
    public static Aircraft own=new();
    public static GameState gameState;
    public static bool GetLocalAircraft(out Aircraft p){ p=own;return p; }
}
class FlightHud:Behaviour { public static FlightHud i=new(); Canvas canvas=new(); public void SetVisible(bool v)=>canvas.isActiveAndEnabled=v; }
class Unit:Behaviour
{
    public bool disabled;
    public UnitDefinition definition=new();
    public List<WeaponStation> weaponStations=new();
}
class Aircraft:Unit
{
    public bool spawnedInPosition=true;
    public WeaponManager weaponManager=new();
    public CountermeasureManager countermeasureManager=new();
    public List<Countermeasure> extra=new();
    public void GetComponentsInChildren<T>(bool all,List<Countermeasure> output)=>output.AddRange(extra);
}
class WeaponManager:Obj
{
    public event Action OnWeaponsLoaded;
    public List<Unit> list=new();
    public List<Unit> GetTargetList()=>list;
    public void Reload()=>OnWeaponsLoaded?.Invoke();
    public int Listeners=>OnWeaponsLoaded?.GetInvocationList().Length??0;
}
class WeaponStation
{
    public event Action OnUpdated;
    public int Listeners=>OnUpdated?.GetInvocationList().Length??0;
    public void Notify()=>OnUpdated?.Invoke();
    public List<Weapon> Weapons=new();
    public WeaponInfo WeaponInfo;
    public int Number;
    public bool Cargo,Reloading;
}
class RoleIdentity { public float antiRadar,antiSurface,antiAir,antiMissile; }
class UnitDefinition:Obj { public string unitName="Test"; public RoleIdentity roleIdentity=new(); }
class MissileDefinition:UnitDefinition { public GameObject unitPrefab; }
class WeaponInfo:Obj
{
    public string shortName,weaponName;
    public bool laserGuided,energy,missile,gun,bomb,glideBomb,cargo,jammer,troops,jato,sling;
    public RoleIdentity effectiveness=new();
    public GameObject weaponPrefab=new();
}
class WeaponMount:Obj { public WeaponInfo info; }
class Weapon:Behaviour
{
    public WeaponInfo info=new();
    public int ammo;
    protected WeaponMount mount;
    public virtual int GetAmmoTotal()=>1;
}
class Gun:Weapon { MissileDefinition guidedProjectile; public override int GetAmmoTotal()=>ammo; }
class MountedMissile:Weapon { public override int GetAmmoTotal()=>ammo; }
class CustomRail:MountedMissile {}
class UnsafeRail:MountedMissile { public override int GetAmmoTotal()=>--ammo; }
class MissileLauncher:Weapon { public MissileDefinition missile; public override int GetAmmoTotal()=>ammo; }
class Missile:Unit {}
class MissileSeeker:Behaviour {}
class ARHSeeker:MissileSeeker {}
class SARHSeeker:MissileSeeker {}
class IRSeeker:MissileSeeker {}
class CountermeasureManager
{
    class CountermeasureStation { public List<Countermeasure> countermeasures=new(); }
    List<CountermeasureStation> countermeasureStations=new();
    public void Add(Countermeasure cm)=>countermeasureStations.Add(new(){countermeasures={cm}});
}
class Countermeasure:Behaviour { public Aircraft aircraft; }
class Ejector:Countermeasure
{
    public int ammo,max;
    public int GetAmmo()=>ammo;
    public int GetMaxAmmo()=>max;
}
class FlareEjector:Ejector {}
class ChaffEjector:Ejector {}
class RadarJammer:Countermeasure { public PowerSupply powerSupply=new(); public float lastActivated; }
class PowerSupply:Behaviour
{
    public float charge,maxCharge,extraCapacitance;
    public float GetChargeKJ()=>charge;
}
class OpticalSeeker:MissileSeeker {}
class LaserSeeker:MissileSeeker {}
class ARMSeeker:MissileSeeker {}
