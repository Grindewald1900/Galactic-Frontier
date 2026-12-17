#Requires -Version 5.1
<#
.SYNOPSIS
  Validate Galactic Frontier maps and write Markdown + PNG overview via unity CLI.

.DESCRIPTION
  Uses the already-open Editor (gf validate_map / gf report_map). Copies PNGs into
  Screenshots/<Label>/ when -Label is set.

.EXAMPLE
  .\Tools\gf-map-report.ps1 -Seed 42 -Label map-levels
#>
[CmdletBinding()]
param(
    [int] $Seed = 42,
    [int] $Size = 900,
    [string] $ProjectPath = "",
    [string] $Label = "",
    [string] $UnityCli = "",
    [switch] $SkipRecompile
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

if (-not $ProjectPath) {
    $here = Split-Path -Parent $MyInvocation.MyCommand.Path
    $ProjectPath = (Resolve-Path (Join-Path $here "..")).Path
}
if (-not $UnityCli) {
    $UnityCli = Join-Path $env:LOCALAPPDATA "Unity\bin\unity.exe"
}
if (-not (Test-Path -LiteralPath $UnityCli)) {
    throw "unity CLI not found: $UnityCli"
}

$env:UNITY_PROJECT_PATH = $ProjectPath

function Invoke-UnityJson {
    param([Parameter(Mandatory = $true)][string[]] $CliArgs)
    $out = & $UnityCli @CliArgs --format json 2>&1
    $text = ($out | ForEach-Object { "$_" }) -join "`n"
    $jsonStart = $text.IndexOf("{")
    if ($jsonStart -lt 0) { throw "No JSON from unity: $text" }
    return $text.Substring($jsonStart) | ConvertFrom-Json
}

if (-not $SkipRecompile) {
    Write-Host "recompile..."
    $rc = Invoke-UnityJson @("recompile", "--project-path", $ProjectPath)
    if (-not $rc.success) { throw "recompile failed" }
}

Write-Host "gf validate_map seed=$Seed"
$val = Invoke-UnityJson @(
    "command", "gf", "validate_map",
    "--seed", "$Seed",
    "--project-path", $ProjectPath
)
# Pipeline named commands often print raw JSON without a CLI envelope.
$valOk = $true
if ($null -ne $val.success) { $valOk = [bool]$val.success }
if ($val.data -and $null -ne $val.data.ok) { $valOk = [bool]$val.data.ok }
elseif ($null -ne $val.ok) { $valOk = [bool]$val.ok }

Write-Host "gf report_map seed=$Seed size=$Size"
$rep = Invoke-UnityJson @(
    "command", "gf", "report_map",
    "--seed", "$Seed", "--size", "$Size",
    "--project-path", $ProjectPath
)

function Get-Prop($obj, [string[]] $names) {
    foreach ($n in $names) {
        if ($null -eq $obj) { continue }
        $p = $obj.PSObject.Properties[$n]
        if ($p -and $null -ne $p.Value -and "$($p.Value)" -ne "") { return $p.Value }
        if ($obj.data) {
            $dp = $obj.data.PSObject.Properties[$n]
            if ($dp -and $null -ne $dp.Value -and "$($dp.Value)" -ne "") { return $dp.Value }
        }
    }
    return $null
}

$md = Get-Prop $rep @("markdownPath")
$uPng = Get-Prop $rep @("universePng")
$sPng = Get-Prop $rep @("sectorPng")

Write-Host "markdown: $md"
Write-Host "universe: $uPng"
Write-Host "sector:   $sPng"

if ($Label -and $uPng -and $sPng) {
    $dest = Join-Path $ProjectPath "Screenshots\$Label"
    New-Item -ItemType Directory -Force -Path $dest | Out-Null
    Copy-Item -LiteralPath $uPng -Destination (Join-Path $dest "map-universe-s$Seed.png") -Force
    Copy-Item -LiteralPath $sPng -Destination (Join-Path $dest "map-sector-s$Seed.png") -Force
    if ($md) {
        Copy-Item -LiteralPath $md -Destination (Join-Path $dest "map-overview-s$Seed.md") -Force
    }
    Write-Host "copied to Screenshots/$Label/"
}

if (-not $valOk) {
    Write-Warning "Map validation reported issues (see markdown)."
    exit 1
}
Write-Host "OK"
exit 0
