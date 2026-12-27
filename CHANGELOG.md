# Changelog

## 0.1.2

- Recognize surface-dominant optical missiles, including the native AGM-48, and display guided AGR-24 rounds under ROCKETS.
- Separate absence checks from verified positive quantities. Unresolved guidance only blocks plausible categories. Preserve individual named entries and mark incomplete positive subtotals with +.
- Reuse gun designations that already begin with GUN. Leave the panel, anchoring, defensive tracking, configuration keys, control logic and single-player guard unchanged.
- Expand offline coverage to 88 assertions. The install ZIP places the DLL directly in BepInEx/plugins.

## 0.1.1

- Replaced the cyan IMGUI panel with a separate green TextMeshPro canvas. Added native font sampling, HUD bounds tracking, thin borders, manual offsets and compact spacing. Removed the status footer.
- Kept the six core categories in a fixed order and separated unavailable data from confirmed absence and depletion.
- Changed radar seeker detection to follow the actual launch prefab. Added positive tied-role handling, definition role fallback, late classification retries and loadout event invalidation.
- Added flare, chaff and shared capacitor measurements with independent display controls.
- Restricted virtual ammunition reads to inspected implementations. Unsupported custom overrides now return UNKNOWN.
- Added compiled IL checks, a simulated lifecycle test project and an in-game A/B checklist. Retained the single-player guard, configuration identity and original controls.

## 0.1.0

- Initial single-player inventory panel, selected-target tracking, station updates and configurable keyboard and HOTAS controls.
