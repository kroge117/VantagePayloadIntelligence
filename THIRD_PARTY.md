# Third-party dependencies and licensing

VPI has no selected software license. The credits identify development contributions and do not set licensing terms. No third-party license is assigned to the plugin source by this document.

| Component | How VPI uses it | Distribution in this release |
|---|---|---|
| Nuclear Option and its managed assemblies | Local build references and runtime interfaces | No game binaries, assets, copied implementations or game source |
| UnityEngine, Unity UI, TextMeshPro, Mirage and Rewired | Game-supplied runtime and build references | No separate copies |
| BepInEx 5 | Plugin loader, configuration and logging | Installed separately |
| Mono.Cecil | Offline inspection of compiled method and field references | Loaded from the developer's BepInEx core directory |
| .NET SDK and runtime | Compilation and offline tests | Installed separately |
| ConfigurationManager, Eroge Weapon Pack and StandaloneChaff | Optional configuration or compatibility context | No binaries or source included |

Use dependencies obtained through your own authorized installations. Consult each applicable license and the game's modding terms before distributing modified builds or adding any dependency to a package. Keep third-party notices with any material you have permission to redistribute. Do not upload the game's Managed directory, asset files, extracted implementations or your BepInEx installation.

The technical notes describe observed interfaces and behavior. Tests use small simulated objects written for this project. Product names identify compatibility. No endorsement by the game or dependency developers is implied.
