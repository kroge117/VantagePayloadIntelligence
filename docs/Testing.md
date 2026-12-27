# Tests and verification

Run [the build script](../BUILDING.md) with `-Test` to build the plugin, audit the release binary and run the regression suite.

## Offline coverage

The 0.1.2 release passed 88 fixture assertions. The fixture project links Plugin.cs, Rules.cs, Inventory.cs and Defense.cs, with test substitutes for the game, Unity, BepInEx and Rewired. No-op display methods replace rendering. Production builds exclude all test sources.

- The Cricket fixture uses six AGM-48 and eight AGR-24 rounds. It checks gun label normalization, rocket depletion, replenishment and the removal of obsolete entries.
- A mixed fixture retains 13 ARH and two IR rounds alongside uncertain custom weapons. It checks named fallbacks, late guidance resolution, partial subtotals and rejection of an unsafe getter.
- Additional cases cover aircraft changes, listener removal, multiplayer suppression, HUD visibility signals, held joystick buttons, ownership filtering, countermeasure counts, shared capacitor capacity and recovery from zero charge.
- The integrity checks compare inventory snapshots across initialization and sampling. See [the audit](Integrity.md) for binary inspection details.

## In-game evidence and further checks

The maintainer confirmed in-game operation of the native-style UI, aircraft inventory tracking and defensive display. The offline release validation did not launch the game. The following checks are useful for future builds and are not claims of completed coverage.

- [ ] Compare identical saved missions with VPI removed and installed. Hold the aircraft, hardpoints, stocks, mod order and mission conditions constant. Record native quantities before selection, after selection and after rearming.
- [ ] Select the Cricket and switch to another aircraft. Verify the weapon rows, absence evidence and defensive readings follow the selected aircraft.
- [ ] Compare mixed racks, internal bays, custom seekers, hidden HUD modes and different resolutions. Test HOTAS reconnection and keyboard controls.
- [ ] Compare flare dispensing, chaff ownership and capacitor recharge to independent evidence. Check configuration persistence across upgrades.
- [ ] Check cleanup on mission exit and respawn. Profile matched flights with logging disabled. Repeat optional mod combinations independently before making compatibility claims.
