# CI-22 Cricket • 0.1.2 correction

The reference game build was 0.35.4_ca7bba923b6c. The investigation examined the local resources.assets WeaponInfo records, followed each weaponPrefab reference to its GameObject and matched the attached MonoScript IDs to globalgamemanagers.assets. The managed WeaponInfo and RoleIdentity layouts identify the serialized fields. The IDs below document this installation only. VPI does not depend on numeric asset IDs.

| Weapon | WeaponInfo ID | Prefab | Guidance | antiSurface | antiAir | missile | laserGuided |
|---|---|---|---|---|---|---|---|
| AGM-48 | 74442 | AGM1 | OpticalSeeker, script 1413 | 0.643 | 0.5 | true | false |
| AGR-24 Kingpin | 74524 | Rocket2 | LaserSeeker, script 665 | 0.55 | 0.5 | false | true |

Both prefabs contain a Missile component. Both have zero antiRadar and antiMissile scores. A Missile component alone cannot distinguish a guided rocket. AGR-18 also uses the Rocket prefab family, a laser flag, a clear missile flag and the same role scores. No game assets are packaged.

## Root cause and correction

In 0.1.1 optical and laser guidance mapped to a null seeker kind. Both weapons had positive air scores, so the surface-only AGM rule failed. The rocket hint also required no seeker. An unresolved missile with null kind marked all four guided categories uncertain. The final reliability check invalidated positive aggregates too. This explains the reported pattern without a fault in station counting.

The new rules check bomb flags first and preserve ARH, SARH and IR handling. A laser-guided Rocket-family prefab with the missile flag clear, surface dominance and laser or pending guidance is a rocket. A surface-dominant optical, laser or anti-radiation missile is AGM after rocket checks. There is no AGM-48 or AGR-24 name lookup. Unknowns keep individual names. Ambiguous optical or anti-radiation guidance only affects AGM. Laser guidance can affect rockets and AGM. An ambiguous radar or IR seeker affects its corresponding air category and AGM. A missile with no guidance evidence can still block NONE for all plausible guided categories. Completely missing definitions are handled conservatively.

A positive value counts classified stores, independently of unclassified entries. A plus suffix means the verified subtotal has an unreadable same-category counter or incomplete station enumeration. Ambiguous zero remains UNKNOWN. NONE requires two complete spawned observations and no competing evidence. Optional rockets disappear with their last station and show DEPLETED when a valid retained counter reaches zero.

The quantities 6 and 8 came from a reported Cricket loadout and were used in a simulated loadout. Native definitions establish classification properties only. Modified prefabs with different roles or unconventional identifiers may still fall back to a named entry. 

## Native lifecycle from CIL

1. WeaponManager.InitializeWeaponManager reads Aircraft.loadout, can assign AircraftParameters.DefaultPlayerLoadout, listens to onLoadoutChanged and calls SpawnWeapons. The loadout callback can repeat that process.
2. SpawnWeapons removes existing weapons, iterates the loadout, calls LoadHardpointSet, organizes stations and finally invokes OnWeaponsLoaded. LoadHardpointSet checks mount eligibility and can remove or spawn mounts. VPI does not even call Loadout.mounts because that getter initializes runtimeMounts on first access.
3. WeaponStation.RegisterWeapon checks membership, attaches the weapon, associates it with the station and records WeaponInfo. Unit.weaponStations is the source of the displayed inventory. VPI reads every non-cargo weapon reference once per sample across stations, including racks and bays. It adds no theoretical mount capacity.
4. CombatHUD.SelectUnit calls WeaponManager.AddTargetList, which inserts at zero. GetTargetList returns the existing list. Only index zero of the local player's list is observed. A non-aircraft primary selection clears the view.
5. Station OnUpdated and manager OnWeaponsLoaded are public Action events. A load event invalidates classifications and prior evidence. Target changes clear the old subscriptions. Polling catches silent ammo updates. Unresolved definitions are retried every two seconds on the next sample.

## Radar guidance

MountedMissile's RailLaunch state machine passes WeaponInfo.weaponPrefab to Spawner.SpawnMissile. MissileLauncher exposes MissileDefinition missile and its inherited UnitDefinition.unitPrefab. Gun has a private guidedProjectile definition. Missile.Awake resolves MissileSeeker on its GameObject. The inspected ARHSeeker, SARHSeeker and IRSeeker are distinct MissileSeeker subclasses with matching GetSeekerType strings. VPI looks at the launch prefab root first, then children and alternative associated objects. It checks runtime inheritance without invoking third-party guidance methods.

## Reliability and limits

NONE requires two complete observations after the spawn flag and manager are available, without conflicting evidence. A missing reference invalidates totals. A previously observed category that disappears without a load event remains UNKNOWN. A retained valid counter at zero gives DEPLETED. If a custom system omits a whole station without any signal, VPI cannot establish that fact from the standard list. Two observations are a practical initialization check. They cannot prove that a later plugin will not add stores.

The inspected file ErogeWeaponPack0.3.6.1.dll reports assembly version 0.3.9.0. It includes LoongRound derived from MountedMissile, custom firing behavior and a YJ20Seeker derived from MissileSeeker. Its replacement code can install a seeker on a prefab. Base-compatible weapons are handled through the same station path. Unrecognized seeker types do not automatically become ARH. Custom salvo bookkeeping, component replacement after a successful classification and multiple seekers on one object need live checks. No hard dependency or fixed aircraft list is included.

## Native HUD

FlightHud.EnableCanvas toggles its private canvas GameObject. The physical HUD root can also be disabled by the leaderboard UI. VPI checks these visibility signals. It reads WeaponCMStatus, CombatHUD.weaponStatus, WeaponStatus, countermeasure labels and ChargeIndicator, including readout and chargeBar. Cached live RectTransform corners are projected into screen space, filtering invalid and full-screen candidates and taking the upper-right union. The lower edge sets the anchor. Inactive elements are ignored. Width can expand for legibility. Missing bounds trigger a periodic lookup and X/Y fallback.

WeaponCMStatus.RefreshColors uses ThemeManager.Active.ColorTheme.AllClear for positive ammunition. VPI reads that same theme color where green, samples native TMP font assets and size, and uses its own canvas without raycasters. The dark panel background and border are approximations. Other overlays and nonstandard HUD locations can conflict with the fallback position. Physical 3D or custom HUDs may require manual placement.


