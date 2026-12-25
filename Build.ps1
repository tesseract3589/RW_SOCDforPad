[CmdletBinding()]
param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Rain World',
    [string]$OutputRoot
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw "Missing C# compiler at $compiler" }
$managed = Join-Path $GameDir 'RainWorld_Data\Managed'
$lib = @(
    (Join-Path $GameDir 'BepInEx\core\BepInEx.dll'),
    (Join-Path $GameDir 'BepInEx\plugins\HOOKS-Assembly-CSharp.dll')
)
foreach ($name in 'mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule',
    'UnityEngine.InputLegacyModule','UnityEngine.IMGUIModule','Rewired_Core','Assembly-CSharp') {
    $lib += Join-Path $managed "$name.dll"
}
$refs = foreach ($item in $lib) {
    if (!(Test-Path -LiteralPath $item -PathType Leaf)) { throw "Missing reference $item. Check -GameDir." }
    "/reference:$item"
}
$core = Join-Path $PSScriptRoot 'src\LastWin.cs'
$plugin = Join-Path $PSScriptRoot 'src\Plugin.cs'
$tests = Join-Path $PSScriptRoot 'tests\Tests.cs'
$testExe = Join-Path ([IO.Path]::GetTempPath()) ("LastWinTests-" + [guid]::NewGuid().ToString('N') + ".exe")
try {
    & $compiler /nologo /noconfig /optimize+ /target:exe "/out:$testExe" $core $tests
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile tests.' }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
} finally {
    if (Test-Path -LiteralPath $testExe -PathType Leaf) { Remove-Item -LiteralPath $testExe }
}

$flags = @('/noconfig','/nologo','/nostdlib+','/target:library','/optimize+','/platform:anycpu')
if (!$OutputRoot) { $OutputRoot = Join-Path $PSScriptRoot 'dist' }
$mod = Join-Path $OutputRoot 'socdforpad'
$plugins = Join-Path $mod 'plugins'
[void][IO.Directory]::CreateDirectory($plugins)
$dll = Join-Path $plugins 'SOCDforPad.dll'
$ui = Join-Path $PSScriptRoot 'src\PadOptions.cs'
& $compiler @flags @refs /codepage:65001 "/out:$dll" $core $plugin $ui
if ($LASTEXITCODE -ne 0) { throw 'Could not compile plugin.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'modinfo.json') -Destination $mod -Force
Write-Host "Built SOCD for Pad in $mod"
Write-Host 'No files were installed in the game directory.'
