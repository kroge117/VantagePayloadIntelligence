# VANTAGE | Payload Intelligence (VPI)

**Real-time aircraft payload and defensive systems intelligence for Nuclear Option.**

VANTAGE Payload Intelligence is a lightweight BepInEx plugin that displays the selected aircraft's remaining weapon inventory and defensive system information through a compact, native-style avionics interface.

Designed to improve situational awareness while maintaining the visual identity of Nuclear Option.

## Features

### Payload Intelligence
- Automatic selected aircraft tracking.
- Live ammunition monitoring.
- ARH, SARH and IR missile classification.
- Gun ammunition tracking.
- Air-to-ground missile tracking.
- Bomb and rocket inventory tracking.
- Depleted, unavailable and absent weapon indicators.
- Support for native and compatible modded weapons.

### Defensive Systems
- Remaining IR flare inventory.
- Radar chaff detection where installed.
- Current and maximum jammer capacitor energy.
- Dynamic capacitor energy bar.
- Automatic defensive system updates.

### Native UI Integration
- Native avionics-inspired font and colour scheme.
- Dynamic positioning beneath the native weapons interface.
- Automatic panel resizing.
- Configurable scale, opacity and positioning.
- Native HUD visibility synchronization.

### Controls
- Configurable keyboard shortcut.
- HOTAS joystick button support.
- BepInEx ConfigurationManager integration.
- Default toggle: F8.

## Performance

VPI uses event-driven inventory tracking, cached weapon classifications and periodic fallback sampling to minimize processing overhead.

Preliminary in-game Mod Diagnostics results for v0.1.2:

| Measurement | Result |
|---|---:|
| Average LateUpdate execution | 0.006 ms |
| Peak LateUpdate execution | 0.020 ms |
| Recorded calls | 110 |

These measurements represent the sampled plugin update method, not total rendering or system-wide performance overhead.

## Read-Only Architecture

VPI observes aircraft information without intentionally modifying aircraft loadouts, ammunition quantities, countermeasures, AI behaviour or flight characteristics.

The plugin has undergone static integrity checks and 88 offline regression assertions.

## Requirements

- Nuclear Option 0.35.4
- BepInEx 5
- BepInEx ConfigurationManager (optional)

## Installation

1. Download the latest release.
2. Extract the installation archive into your Nuclear Option directory.
3. Ensure VantagePayloadIntelligence.dll is located in BepInEx/plugins.
4. Launch Nuclear Option.
5. Select an aircraft in a single-player mission.

Press F8 to toggle the panel.

## Compatibility

Designed to support native and compatible modded aircraft and weapons, including optional detection of StandaloneChaff countermeasure systems.

Some unconventional modded weapons may require additional classification support.

## Multiplayer

VPI is currently restricted to single-player gameplay.

## Development Status

Current version: v0.1.2

This is an early development release. Feedback, bug reports and compatibility reports are welcome.

## Credits

Developed by Cryptic Kay under VANTAGE Systems, with development and technical assistance from OpenAI Codex and ChatGPT.

Not affiliated with or endorsed by the developers of Nuclear Option.
