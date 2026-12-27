# Read-only integrity audit

## Scope

VPI observes the player's primary aircraft target only in single-player. It changes its own display, configuration and caches. It registers and removes event listeners. It does not request remote inventory, create targeting commands or patch game methods.

## Source review

- The plugin obtains the local aircraft and reads index zero from the existing target list. Station iteration uses the selected unit's list. Duplicate references are filtered in plugin-owned collections.
- The station update and weapons-loaded callbacks mark cached data dirty. A load event invalidates previous evidence on the next sample. Listeners detach on target change, mission exit and teardown.
- The ammunition path accepts the inspected Gun, MissileLauncher and MountedMissile implementations of GetAmmoTotal, including inherited implementations. An unsupported override yields unknown. The base Weapon implementation returns constant one and is excluded.
- Ejector getters return remaining and maximum ammo. The shared power supply exposes current charge. Private metadata and capacity fields are read via reflection. VPI does not call firing, power draw, rearm, loadout creation, spawn or countermeasure deployment functions.
- Native UI rectangles and font assets supply layout information. Only the VPI canvas and its children are created, positioned and destroyed by VPI. The panel has no graphic raycaster. Input sampling does not consume native actions.

## Compiled DLL checks

Run `Test.ps1` as described in [BUILDING.md](../BUILDING.md). Mono.Cecil checks direct Assembly-CSharp method references against a reviewed list, rejects game field stores and unexpected field-address access, and checks for patching dependencies, reflection writes and common RPC patterns. The diagnostic address loads of station number and reloading state are allowed only immediately before the corresponding primitive ToString call.

The 0.1.2 release passed the compiled checks. The fixtures also compare simulated weapon identities, ammunition, defensive stores, energy and selection before initialization and after sampling. This review cannot establish everything another mod might do inside patched getters. Use a controlled in-game comparison to investigate interactions.
