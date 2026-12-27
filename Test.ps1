param(
    [Parameter(Mandatory=$true)][string]$CoreDir,
    [string]$Previous
)
$ErrorActionPreference='Stop'
Add-Type -Path (Join-Path $CoreDir 'Mono.Cecil.dll')
function Test-PluginAssembly([string]$path) {
    $dll=[Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path $path).Path)
    try {
        $dll.FullName
        $allowed=@('GameManager::get_gameState','GameManager::GetLocalAircraft',
            'WeaponManager::GetTargetList','Aircraft::get_definition','Weapon::GetAmmoTotal',
            'WeaponStation::add_OnUpdated','WeaponStation::remove_OnUpdated',
            'WeaponManager::add_OnWeaponsLoaded','WeaponManager::remove_OnWeaponsLoaded',
            'FlareEjector::GetAmmo','FlareEjector::GetMaxAmmo','ChaffEjector::GetAmmo',
            'ChaffEjector::GetMaxAmmo','PowerSupply::GetChargeKJ',
            'NuclearOption.UIStyleSystem.ThemeManager::get_Active',
            'NuclearOption.UIStyleSystem.ThemeGroup::get_ColorTheme',
            'NuclearOption.UIStyleSystem.ColorTheme::get_AllClear')
        $calls=@()
        if ($dll.MainModule.AssemblyReferences.Name -match 'Harmony|MonoMod') { throw 'Patching dependency' }
        foreach($t in $dll.MainModule.GetTypes()){
            foreach($m in $t.Methods){
                if(!$m.HasBody){continue}
                foreach($i in $m.Body.Instructions){
                    $o=$i.Operand
                    if ($o -is [Mono.Cecil.FieldReference] -and $o.DeclaringType.Scope.Name -eq 'Assembly-CSharp' -and
                        $i.OpCode.Name -in 'stfld','stsfld','ldflda','ldsflda'){
                        if ($i.OpCode.Name -eq "ldflda" -and $o.FullName -in "System.Byte WeaponStation::Number","System.Boolean WeaponStation::Reloading" -and
                            $i.Next.OpCode.Name -eq "call" -and $i.Next.Operand.FullName -eq "System.String $($o.FieldType.FullName)::ToString()"){ continue }
                        throw "Field write or unreviewed byref access $i"
                    }
                    if ($o -isnot [Mono.Cecil.MethodReference]){continue}
                    if ($o.FullName -match 'System.Reflection.*::(SetValue|Invoke)|::(Rpc|Cmd)|HarmonyLib'){throw "Unexpected invocation $i"}
                    if ($o.DeclaringType.Scope.Name -eq 'Assembly-CSharp'){
                        $name="$($o.DeclaringType.FullName)::$($o.Name)"
                        if ($name -notin $allowed){throw "Review game method $name"}
                        $calls+=$name
                    }
                }
            }
        }
        $calls | Sort-Object -Unique
        "IL audit passed"
    } finally { $dll.Dispose() }
}
if ($Previous) { Test-PluginAssembly $Previous }
Test-PluginAssembly "$PSScriptRoot\bin\Release\netstandard2.1\VantagePayloadIntelligence.dll"
dotnet run --project "$PSScriptRoot\Tests\Fixtures.csproj" -c Release -p:UseSharedCompilation=false
if ($LASTEXITCODE -ne 0){throw 'Fixture tests failed'}

