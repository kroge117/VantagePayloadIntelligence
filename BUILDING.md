# Build and verify VPI 0.1.2

Run the commands below in PowerShell at the repository root. The build reads your local installations and writes only to the build directories. It does not install the plugin.

## Prerequisites

- A local copy of Nuclear Option. The reference build used 0.35.4 with its complete `NuclearOption_Data/Managed` folder.
- BepInEx 5 for the game. The reference build used 5.4.23.5. Keep `BepInEx.dll` and `Mono.Cecil.dll` in the core folder for building and auditing respectively.
- For exact reproduction, use .NET SDK 7.0.306 with the .NET 7 runtime for the fixtures. Check the selected version with `dotnet --version`. This is a historical toolchain. Other SDK versions can produce different DLL hashes. The plugin itself targets .NET Standard 2.1.
- PowerShell with permission to run the included scripts. No NuGet game packages, optional aircraft mods or ConfigurationManager assembly are required.

## Standard installation

```powershell
$game = Read-Host 'Nuclear Option installation directory'
.\Build.ps1 -GameDir $game -Test
```

You can set the session variable `$env:VPI_GAME_DIR = $game` and run `.\Build.ps1 -Test` again. Do not commit your paths. If your directories are separate, supply both explicitly.

```powershell
$managed = Read-Host 'Game Managed directory'
$core = Read-Host 'BepInEx core directory'
.\Build.ps1 -Managed $managed -CoreDir $core -Test
```

## Direct build and separate tests

```powershell
dotnet build VantagePayloadIntelligence.sln -c Release "-p:GameDir=$game"
.\Test.ps1 -CoreDir (Join-Path $game 'BepInEx/core')
```

The project also accepts MSBuild properties `Managed` and `CoreDir` to override these paths. It references the game's framework assemblies, Assembly-CSharp, UnityEngine modules, Unity UI, TextMeshPro, Rewired, Mirage and BepInEx with copy-local disabled. If references are unresolved, verify the complete Managed directory and exact file names in the project.

The test script checks the Release DLL using Mono.Cecil and runs the independent fixture project. To run only the simulated tests without game dependencies, use `dotnet run --project Tests/Fixtures.csproj -c Release`. The fixture sources are excluded from the plugin build.

## Verify the output

The expected release file is `bin/Release/netstandard2.1/VantagePayloadIntelligence.dll`. Compare the SHA-256 shown by Build.ps1 with the release checksums. For a mismatch, check the selected SDK, local assembly versions and source revision before distributing a build. Copy only the plugin DLL into the game's `BepInEx/plugins` directory. Never package the reference folders.
