[CmdletBinding()]
param(
    [string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Rain World',
    [string]$OutputRoot,
    [switch]$Package
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$thumbnail = Get-Item -LiteralPath (Join-Path $PSScriptRoot 'thumbnail.png')
if ($thumbnail.Length -ge 1000000) { throw 'thumbnail.png must be under 1,000,000 bytes.' }
Add-Type -AssemblyName System.Drawing
$image = [System.Drawing.Image]::FromFile($thumbnail.FullName)
try {
    $ratio = $image.Height / $image.Width
    if ($image.RawFormat.Guid -ne [System.Drawing.Imaging.ImageFormat]::Png.Guid -or
        $ratio -lt 0.5616 -or $ratio -gt 0.5634) { throw 'Expected a 16:9 PNG thumbnail.' }
} finally { $image.Dispose() }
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
$profileSource = Join-Path $PSScriptRoot 'src\VirtualController.cs'
$plugin = Join-Path $PSScriptRoot 'src\Plugin.cs'
$tests = Join-Path $PSScriptRoot 'tests\Tests.cs'
$testExe = Join-Path ([IO.Path]::GetTempPath()) ("LastWinTests-" + [guid]::NewGuid().ToString('N') + ".exe")
try {
    & $compiler /nologo /noconfig /reference:System.dll /optimize+ /target:exe "/out:$testExe" $core $profileSource $tests
    if ($LASTEXITCODE -ne 0) { throw 'Could not compile tests.' }
    & $testExe
    if ($LASTEXITCODE -ne 0) { throw 'Tests failed.' }
} finally {
    if (Test-Path -LiteralPath $testExe -PathType Leaf) { Remove-Item -LiteralPath $testExe }
}

$flags = @('/noconfig','/nologo','/nostdlib+','/target:library','/optimize+','/platform:anycpu')
if (!$OutputRoot) { $OutputRoot = Join-Path $PSScriptRoot 'dist' }
$OutputRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)
$mod = Join-Path $OutputRoot 'socdforpad'
$plugins = Join-Path $mod 'plugins'
[void][IO.Directory]::CreateDirectory($plugins)
$dll = Join-Path $plugins 'SOCDforPad.dll'
$ui = Join-Path $PSScriptRoot 'src\PadOptions.cs'
& $compiler @flags @refs /codepage:65001 "/out:$dll" $core $profileSource $plugin $ui
if ($LASTEXITCODE -ne 0) { throw 'Could not compile plugin.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'modinfo.json') -Destination $mod -Force
Copy-Item -LiteralPath $thumbnail.FullName -Destination $mod -Force
Write-Host "Built SOCD for Virtual Controller in $mod"
if ($Package) {
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $info = Get-Content -LiteralPath (Join-Path $mod 'modinfo.json') -Raw -Encoding UTF8 | ConvertFrom-Json
    if ($info.version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version number.' }
    if (!(Select-String -LiteralPath $plugin -SimpleMatch -Pattern ('[BepInPlugin("{0}", "{1}", "{2}")]' -f $info.id,$info.name,$info.version) -Quiet)) {
        throw 'The plugin and modinfo.json must use the same ID, name, and version.'
    }
    $archive = Join-Path $OutputRoot ("SOCD-for-Virtual-Controller-v" + $info.version + '.zip')
    # Only ship public mod files, even if other files are present in the staging directory.
    $entries = [ordered]@{
        'socdforpad/modinfo.json' = (Join-Path $mod 'modinfo.json')
        'socdforpad/thumbnail.png' = (Join-Path $mod 'thumbnail.png')
        'socdforpad/plugins/SOCDforPad.dll' = $dll
        'socdforpad/LICENSE.txt' = (Join-Path $PSScriptRoot 'LICENSE')
    }
    $stream = [IO.File]::Open($archive, [IO.FileMode]::Create, [IO.FileAccess]::Write)
    try {
        $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create, $true)
        try {
            foreach ($entry in $entries.GetEnumerator()) {
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $entry.Value, $entry.Key)
            }
        } finally { $zip.Dispose() }
    } finally { $stream.Dispose() }
    Write-Host "Release archive $archive"
    Write-Host "SHA256 $((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash)"
}
Write-Host 'No files were installed in the game directory.'
