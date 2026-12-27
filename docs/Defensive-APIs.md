# Defensive systems API mapping

| Evidence in the supplied assemblies | VPI behavior |
|---|---|
| Aircraft.countermeasureManager → private countermeasureStations → nested CountermeasureStation.countermeasures | Iterate the actual registered devices. Retain unique references belonging to the selected aircraft. Supplement with a target-only child scan at most once per second during stable tracking |
| FlareEjector.GetAmmo() / GetMaxAmmo() | Read Countermeasure.ammo and private maxAmmo. Awake records the initial capacity. Aggregate validated values for all detected flare ejectors |
| ChaffEjector.GetAmmo() / GetMaxAmmo() | Same pattern, tracked independently from flares. No assumption that radar jamming implies chaff |
| RadarJammer.AttachToUnit | Establishes a private powerSupply reference. Its presence identifies installed native jammer equipment, not proof that it can transmit now |
| PowerSupply.GetChargeKJ() | Returns charge directly. ChargeIndicator.UpdateDisplay uses this getter. The display rounds to one decimal place at most |
| PowerSupply.GetCharge() | Its denominator is maxCharge + extraCapacitance. VPI reads those two fields for the effective maximum. No division by a possibly zero fraction |
| PowerSupply.FixedUpdate and RadarJammer.Fire | The game updates charge and draws power. VPI only samples. Zero is displayed as 0 / maximum kJ, never DEPLETED |
| RadarJammer.UpdateHUD and lastActivated | Native presentation checks a 0.05 s window. Diagnostics record a recent activation when observed and a positive energy delta between samples. Neither proves continuous jamming or an exact recharge rate |

The capacitor is the jammer's shared supply. Multiple jammers on the same supply are counted once. Conflicting supplies, invalid ranges or unavailable required fields yield UNKNOWN. The bar is displayed only for a valid fraction. Unrecognized countermeasures prevent a confident absence decision. Two readable samples are required before showing NONE. Missing manager data or an unconfirmed spawn keeps the section unknown. The first observation of an optional unregistered child can lag by the child scan interval plus one poll.

## StandaloneChaff

The inspected StandaloneChaff.dll reports assembly version 1.0.0.0. ChaffDispenser.Fit checks GameManager.IsLocalAircraft before Mount. Mount attaches a native ChaffEjector and sets its aircraft. The plugin also contains flare capacity adjustment code. VPI never calls Fit, Mount, service, selection or presentation patches. It ignores the global player dispenser and any other aircraft's devices. This build of StandaloneChaff alone does not establish chaff on an AI Revoker.

A different plugin exposing only an external private counter with no registered or attached native component is outside this detector. NONE concerns observable native-compatible stores only. Rapid swaps, hidden virtual inventories, pod-only jammers and nonstandard aircraft require testing. No external plugin is required.
