# Configuration • 0.1.2

The GUID remains systems.vantage.payload. The settings file is BepInEx/config/systems.vantage.payload.cfg. Edit with the game closed or use ConfigurationManager. Existing section names and keys are preserved, including RefreshSeconds under Panel. New keys receive defaults.

| Section | Key | Default | Behavior |
|---|---|---|---|
| General | Enabled | true | Single-player observation |
| General | Diagnostics | false | Log bindings and targeted snapshots, normally spaced by at least two seconds per target |
| Controls | Keyboard | F8 | BepInEx keyboard shortcut |
| Controls | Device | 0 | Zero-based position in Rewired's joystick list |
| Controls | Button | -1 | Negative disables HOTAS. Zero selects the first button |
| Panel | Visible | true | Shared persisted toggle for keyboard and joystick |
| Panel | NativeAnchor | true | Follow valid upper-right weapon and countermeasure rectangles |
| Panel | X, Y | 0.96, 0.28 | Normalized fallback/manual location in available space. Set X to 1 for right alignment |
| Panel | OffsetX, OffsetY | 0, 0 | Signed screen pixel adjustments in either mode. Positive moves right or down. Anchored mode clamps to the bottom of the measured HUD |
| Panel | Gap | 5 | Vertical anchored spacing, 0–100 pixels |
| Panel | Scale | 1 | Multiplier from 0.5 to 2 applied to native or fallback size |
| Panel | Opacity | 0.8 | Background alpha from 0 to 1 |
| Panel | Compact | true | Tighter row spacing |
| Panel | RefreshSeconds | 0.25 | Poll every 0.05–3 s. Target changes and observed weapon events bypass this delay |
| Defensive Systems | Show | true | Master switch for defensive sampling and display |
| Defensive Systems | Flares | true | IR flare row |
| Defensive Systems | Chaff | true | Radar chaff row |
| Defensive Systems | Capacitor | true | Jammer energy row |
| Defensive Systems | EnergyBar | true | Bar when charge and capacity are valid |

A held joystick button toggles once per press. Rewired device order may change after reconnecting hardware. VPI never consumes an input, so choose a free button. Neither configuration nor a shortcut unlocks multiplayer. If another display occupies the fallback area, use manual positioning. For very narrow screens reduce Scale.

