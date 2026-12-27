using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.SceneManagement;
using Rewired;
using NuclearOption.PhysicalHUD;

namespace Vantage
{
    [BepInPlugin("systems.vantage.payload", "Vantage Payload Intelligence", "0.1.2")]
    public sealed partial class Plugin : BaseUnityPlugin
    {
        ConfigEntry<bool> active, visible, debug;
        ConfigEntry<KeyboardShortcut> key;
        ConfigEntry<int> device, button;
        ConfigEntry<float> x, y, scale, opacity, interval;
        Aircraft own, target;
        FlightHud hud;
        Canvas canvas;
        static readonly FieldInfo CanvasField = typeof(FlightHud).GetField("canvas",
            BindingFlags.NonPublic | BindingFlags.Instance);
        bool held, dirty, logged, draw;
        float next, retry;
        string title;
        readonly List<WeaponStation> watched = new List<WeaponStation>();
        readonly HashSet<Weapon> seen = new HashSet<Weapon>();
        readonly Dictionary<Type,bool> supported = new Dictionary<Type,bool>();
        readonly Dictionary<Weapon,Classification> cache = new Dictionary<Weapon,Classification>();
        readonly Dictionary<string,Row> rows = new Dictionary<string,Row>();
        readonly List<string> obsolete = new List<string>();

        ConfigEntry<float> Slider(string name, float value, float min, float max, string help) =>
            Config.Bind("Panel", name, value, new ConfigDescription(help, new AcceptableValueRange<float>(min,max)));

        void Awake()
        {
            active = Config.Bind("General","Enabled",true,"Run in single player.");
            visible = Config.Bind("Panel","Visible",true,"Display selected aircraft inventory.");
            debug = Config.Bind("General","Diagnostics",false,"Log inventory samples and transitions.");
            key = Config.Bind("Controls","Keyboard",new KeyboardShortcut(KeyCode.F8),"Panel shortcut.");
            device = Config.Bind("Controls","Device",0,"Zero-based index in Rewired joystick list.");
            button = Config.Bind("Controls","Button",-1,"Zero-based button index. Negative disables.");
            x = Slider("X",.96f,0,1,"Horizontal fraction of free space.");
            y = Slider("Y",.28f,0,1,"Vertical fraction of free space.");
            scale = Slider("Scale",1,.5f,2,"Multiplier for native or resolution-based sizing.");
            opacity = Slider("Opacity",.8f,0,1,"Panel background alpha.");
            interval = Slider("RefreshSeconds",.25f,.05f,3,"Fallback sample period in seconds.");
            ConfigurePanel();
            SceneManager.sceneUnloaded += Unloaded;
            debug.SettingChanged += Report;
            Report(null,null);
        }

        void Report(object sender, EventArgs args)
        {
            if (!debug.Value) return;
            Logger.LogInfo("Game " + Application.version + " / " + typeof(Unit).Assembly.FullName +
                " / FlightHud.canvas resolved=" + (CanvasField != null));
            foreach (var pair in new[] {typeof(GameManager),typeof(WeaponManager),typeof(Unit),typeof(WeaponStation)})
                foreach (var m in pair.GetMembers(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static))
                    switch(m.Name)
                    {
                        case "GetLocalAircraft": case "OnWeaponsLoaded": case "GetTargetList": case "weaponStations":
                        case "GetAmmoTotal": case "OnUpdated": case "Rearm":
                            Logger.LogInfo(pair.Name+" "+m); break;
                    }
        }

        void Unloaded(Scene scene) { ResetMission(); DisposePanel(); }
        void OnDisable() => ResetMission();
        void OnDestroy()
        {
            DisposePanel();
            SceneManager.sceneUnloaded -= Unloaded;
            if (debug != null) debug.SettingChanged -= Report;
            ResetMission();
        }
        void ResetMission()
        {
            ClearTarget();
            own = null;
            hud = null;
            canvas = null;
            held = false;
            supported.Clear();
            ForgetHud();
        }
        void ClearTarget()
        {
            if (debug != null && debug.Value && !ReferenceEquals(target,null)) Logger.LogInfo("Target cleared");
            foreach (var s in watched) s.OnUpdated -= Changed;
            watched.Clear();
            if (!ReferenceEquals(manager,null)) manager.OnWeaponsLoaded -= Loaded;
            manager = null;
            ResetInventory();
            HidePanel();
            seen.Clear();
            cache.Clear();
            rows.Clear();
            obsolete.Clear();
            target = null;
            title = null;
            draw = dirty = false;
        }
        void Changed() => dirty = true;
        WeaponManager manager;
        void Loaded() { dirty = true; reload = true; }
        bool reload;

        bool Hotas()
        {
            if (button.Value < 0 || device.Value < 0 || !ReInput.isReady) return false;
            var sticks = ReInput.controllers.Joysticks;
            if (device.Value >= sticks.Count) return false;
            var stick = sticks[device.Value];
            return button.Value < stick.buttonCount && stick.GetButton(button.Value);
        }

        void LateUpdate()
        {
            draw = false;
            if (Time.unscaledTime < retry) return;
            try
            {
                Tick();
                if (draw) RenderPanel();
                else HidePanel();
            }
            catch (Exception ex)
            {
                ResetMission();
                retry = Time.unscaledTime + 2;
                if (!logged && debug.Value) { Logger.LogWarning(ex); logged = true; }
            }
        }

        void Tick()
        {
            if (!active.Value || GameManager.gameState != GameState.SinglePlayer)
            {
                if (!ReferenceEquals(own,null) || !ReferenceEquals(hud,null)) ResetMission();
                return;
            }
            if (Rules.Rising(Hotas(),ref held) || key.Value.IsDown()) visible.Value = !visible.Value;
            if (!GameManager.GetLocalAircraft(out Aircraft player) || !player || player.disabled ||
                !player.weaponManager || !visible.Value)
            {
                if (!ReferenceEquals(own,null)) { ClearTarget(); own = null; }
                return;
            }
            if (own != player) { ClearTarget(); own = player; }
            var list = player.weaponManager.GetTargetList();
            var selected = list != null && list.Count > 0 ? list[0] as Aircraft : null;
            if (!selected || selected.disabled || !selected.isActiveAndEnabled || selected == player)
            {
                if (!ReferenceEquals(target,null)) ClearTarget();
                return;
            }
            if (target != selected)
            {
                ClearTarget();
                target = selected;
                var def = ((Unit)target).definition;
                title = "TGT: " + (def && !string.IsNullOrEmpty(def.unitName) ? def.unitName : target.name);
                if (debug.Value) Logger.LogInfo(title+" "+target.GetType().FullName);
                next = 0;
            }
            if (!ReferenceEquals(manager,target.weaponManager))
            {
                if (!ReferenceEquals(manager,null)) manager.OnWeaponsLoaded -= Loaded;
                manager = target.weaponManager;
                if (manager) manager.OnWeaponsLoaded += Loaded;
                Loaded();
            }
            bool sampleDue = dirty || Time.unscaledTime >= next;
            if (sampleDue)
            {
                if (dirty && debug.Value && Time.unscaledTime>=nextTrace) Logger.LogInfo(reload ? "Weapons loaded or manager changed" : "Station OnUpdated");
                dirty = false;
                Sample();
                next = Time.unscaledTime + interval.Value;
            }
            if (hud != FlightHud.i || (!canvas && sampleDue))
            {
                ForgetHud();
                hud = FlightHud.i;
                canvas = hud ? CanvasField?.GetValue(hud) as Canvas : null;
            }
            var root = PhysicalHUDRoot.i;
            draw = hud && canvas && canvas.isActiveAndEnabled && (!root || root.isActiveAndEnabled);
        }

    }
}



