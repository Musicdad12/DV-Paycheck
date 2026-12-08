param(
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\Derail Valley',
    [string]$Sdk = 'C:\Program Files\Unity\Hub\Editor\6000.6.7f1\Editor\Data\DotNetSdk',
    [string]$Output = (Join-Path $PSScriptRoot 'release\DV Paycheck')
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'DerailValley_Data\Managed'
$roslyn = Get-ChildItem -LiteralPath (Join-Path $Sdk 'sdk') -Directory |
    Sort-Object Name -Descending | Select-Object -First 1
$compiler = Join-Path $roslyn.FullName 'Roslyn\bincore\csc.dll'
$references = @(
    'mscorlib', 'System', 'System.Core', 'netstandard', 'Assembly-CSharp', 'WorldStreamer',
    'UnityEngine.CoreModule', 'UnityEngine.PhysicsModule', 'UnityEngine.AnimationModule', 'UnityEngine.AudioModule',
    'UnityEngine.IMGUIModule', 'UnityEngine.InputLegacyModule',
    'DV.Inventory', 'DV.Interaction', 'DV.ThingTypes', 'DV.CabControls.Spec', 'DV.UserManagement',
    'DV.Common', 'DV.Utils', 'Newtonsoft.Json', 'UnityModManager\0Harmony',
    'UnityModManager\UnityModManager'
) | ForEach-Object { "/reference:$(Join-Path $managed "$_.dll")" }
$sources = Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName
New-Item -ItemType Directory -Force -Path $Output | Out-Null
$arguments = @($compiler, '/nologo', '/nostdlib', '/target:library', '/optimize+', '/deterministic+',
    "/out:$(Join-Path $Output 'DV Paycheck.dll')") + $references + $sources
& (Join-Path $Sdk 'dotnet.exe') @arguments
if ($LASTEXITCODE -ne 0) { throw 'DV Paycheck compilation failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Info.json'),(Join-Path $PSScriptRoot 'README.txt') -Destination $Output
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'art\Logo.dvpx') -Destination $Output
& (Join-Path $env:WINDIR 'System32\WindowsPowerShell\v1.0\powershell.exe') -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'MakeFontArt.ps1') -Output $Output
if ($LASTEXITCODE -ne 0) { throw 'DV Paycheck font artwork generation failed.' }
