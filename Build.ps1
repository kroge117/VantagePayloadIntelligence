[CmdletBinding()]
param(
    [string]$GameDir = $env:VPI_GAME_DIR,
    [string]$Managed,
    [string]$CoreDir,
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
if ($GameDir) {
    if (!$Managed) { $Managed = Join-Path $GameDir 'NuclearOption_Data/Managed' }
    if (!$CoreDir) { $CoreDir = Join-Path $GameDir 'BepInEx/core' }
}
if (!$Managed -or !$CoreDir) {
    throw 'Supply -GameDir, set VPI_GAME_DIR, or supply both -Managed and -CoreDir. See BUILDING.md.'
}
$Managed = (Resolve-Path -LiteralPath $Managed).Path
$CoreDir = (Resolve-Path -LiteralPath $CoreDir).Path
function Assert-VpiReference([string]$Folder,[string]$File) {
    if (!(Test-Path -LiteralPath (Join-Path $Folder $File) -PathType Leaf)) {
        throw "Missing $File in $Folder. See BUILDING.md for the required local references."
    }
}
foreach ($file in 'mscorlib.dll','System.dll','System.Core.dll','netstandard.dll',
    'Assembly-CSharp.dll','Mirage.dll','Rewired_Core.dll','Unity.TextMeshPro.dll',
    'UnityEngine.UI.dll','UnityEngine.dll','UnityEngine.CoreModule.dll') {
    Assert-VpiReference $Managed $file
}
Assert-VpiReference $CoreDir 'BepInEx.dll'
if ($Test) { Assert-VpiReference $CoreDir 'Mono.Cecil.dll' }
Push-Location -LiteralPath $PSScriptRoot
try {
    dotnet build VantagePayloadIntelligence.sln -c Release "-p:Managed=$Managed" "-p:CoreDir=$CoreDir" -p:UseSharedCompilation=false
    if ($LASTEXITCODE -ne 0) { throw 'Release build failed.' }
    if ($Test) { & "$PSScriptRoot/Test.ps1" -CoreDir $CoreDir }
    Get-FileHash -Algorithm SHA256 -LiteralPath 'bin/Release/netstandard2.1/VantagePayloadIntelligence.dll' |
        Select-Object -ExpandProperty Hash
} finally {
    Pop-Location
}
