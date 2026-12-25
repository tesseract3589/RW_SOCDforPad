# Offline contract checks only. No Rain World process, Steam session, or lobby required.
[CmdletBinding()]
param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Rain World',
    [string]$MeadowDir,
    [string]$ModDir = (Join-Path $PSScriptRoot '..\dist\socdforpad')
)
$ErrorActionPreference = 'Stop'
if (!$MeadowDir) {
    $apps = Split-Path -Parent (Split-Path -Parent $GameDir)
    $MeadowDir = Join-Path $apps 'workshop\content\312520\3388224007'
}
Add-Type -Path (Join-Path $GameDir 'BepInEx\core\Mono.Cecil.dll')
function Read-ModMetadata([string]$path) {
    $reader = [Mono.Cecil.ReaderParameters]::new()
    $reader.InMemory = $true
    return [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $path).ProviderPath, $reader)
}
function Assert-Contract([bool]$ok, [string]$name) {
    if (!$ok) { throw "Review compatibility: $name" }
    Write-Host "PASS  $name"
}
function Get-Calls($module, [string]$type, [string]$name) {
    foreach ($method in $module.GetType($type).Methods) {
        if ($method.Name -ne $name) { continue }
        foreach ($i in $method.Body.Instructions) {
            if ($i.Operand -is [Mono.Cecil.MemberReference]) { $i.Operand.FullName }
        }
    }
}
$meadow = Read-ModMetadata (Join-Path $MeadowDir 'plugins\Rain Meadow.dll')
$pad = Read-ModMetadata (Join-Path $ModDir 'plugins\SOCDforPad.dll')
try {
    $id = (Get-Content -LiteralPath (Join-Path $ModDir 'modinfo.json') -Raw -Encoding UTF8 | ConvertFrom-Json).id
    $rm = $meadow.MainModule
    Write-Host "Rain Meadow $($meadow.Name.Version) / $id"
    Assert-Contract ($meadow.Name.Name -ceq 'Rain Meadow' -and $pad.MainModule.AssemblyReferences.Name -notcontains 'Rain Meadow') 'Optional dependency'
    $field = $rm.GetType('RainMeadow.ChatTextBox').Fields | Where-Object Name -eq 'blockInput'
    Assert-Contract ($field.IsPublic -and $field.IsStatic -and $field.FieldType.FullName -eq 'System.Boolean') 'Chat input flag'
    $capture = Get-Calls $rm 'RainMeadow.ChatTextBox' 'ShouldCapture'
    Assert-Contract ($capture -contains $field.FullName) 'Chat capture uses flag'
    $arena = Get-Calls $rm 'RainMeadow.RainMeadow' 'RWInput_PlayerInputLogic_int_int'
    Assert-Contract (($arena -match '::isArenaMode').Count -gt 0 -and ($arena -match 'orig_PlayerInputLogic_int_int::Invoke').Count -gt 0) 'Arena calls original input chain'
    $local = Get-Calls $rm 'RainMeadow.CreatureController' 'CheckInput'
    Assert-Contract (($local -match '::get_isMine').Count -gt 0 -and ($local -match ' RWInput::PlayerInput').Count -gt 0) 'Meadow local input route'
    $remote = Get-Calls $rm 'RainMeadow.OnlineController' 'GetInput'
    Assert-Contract (($remote -match 'RealizedPlayerState::GetInput').Count -gt 0 -and !($remote -match ' RWInput::')) 'Remote input from replicated state'
    $axis = Get-Calls $pad.MainModule 'SOCDforPad.Plugin' 'ReadAxis'
    Assert-Contract (($axis -match 'orig_GetAxis::Invoke').Count -gt 0 -and !($axis -match 'RainMeadow\.')) 'Axis hook preserves original chain'
    $rules = Get-Content -LiteralPath (Join-Path $MeadowDir 'RainMeadow.json') -Raw | ConvertFrom-Json
    Assert-Contract ($rules.sync_required_mods -notcontains $id -and $rules.banned_online_mods -notcontains $id) 'Not in bundled required or banned lists'
    foreach ($name in 'modify\world','levels','modify\levels') {
        if (Test-Path -LiteralPath (Join-Path $ModDir $name)) { throw "Review content sync: $name" }
    }
    foreach ($name in 'meadow-highimpactmods.txt','meadow-bannedmods.txt','meadow-whitelistmods.txt') {
        $path = Join-Path $GameDir "RainWorld_Data\StreamingAssets\$name"
        if (Test-Path -LiteralPath $path) {
            $lines = @(Get-Content -LiteralPath $path | Where-Object { $_.Trim() -and !$_.Trim().StartsWith('//') })
            if ($lines -match [regex]::Escape($id) -or ($name -eq 'meadow-whitelistmods.txt' -and $lines.Count)) {
                Write-Warning "Check local host rules in $name"
            }
        }
    }
    Write-Host 'Static checks only. Lobby rules and two-player behavior require a live test.'
}
finally {
    $meadow.Dispose()
    $pad.Dispose()
}
