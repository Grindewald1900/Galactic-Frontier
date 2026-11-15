#Requires -Version 5.1
<#
.SYNOPSIS
  Copies existing screenshots (default: Screenshots/tooling) into Screenshots/baseline/
  using canonical screen names when baselines are missing.

.DESCRIPTION
  Maps existing captures by fuzzy filename patterns:
    battle     -> *-battle-*.png (e.g. 01-battle-*.png)
    cards      -> *-screen-cards*.png, *-screen-formation*.png, *formation*.png, *deck*.png
    explore    -> *-screen-explore*.png, *starmap*.png, *star_map*.png
    missions   -> *-screen-missions*.png, *-quest-*.png
    mainmenu   -> *-screen-mainmenu*.png, *mainmenu*.png
    settlement -> *-screen-battle_report*.png, *battle_report*.png, *settlement*.png

  Existing files in Screenshots/baseline/ are preserved unless -Force is passed.

.EXAMPLE
  .\Tools\gf-visual-diff\bootstrap-baselines.ps1
  .\Tools\gf-visual-diff\bootstrap-baselines.ps1 -SourceDir Screenshots/ui/after -Force
#>
[CmdletBinding()]
param(
    [string] $SourceDir = "Screenshots/tooling",
    [string] $BaselineDir = "Screenshots/baseline",
    [switch] $Force
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$srcPath = if ([System.IO.Path]::IsPathRooted($SourceDir)) { $SourceDir } else { Join-Path $repoRoot $SourceDir }
$dstPath = if ([System.IO.Path]::IsPathRooted($BaselineDir)) { $BaselineDir } else { Join-Path $repoRoot $BaselineDir }

if (-not (Test-Path -LiteralPath $srcPath)) {
    throw "Source directory not found: $srcPath"
}

New-Item -ItemType Directory -Force -Path $dstPath | Out-Null

$files = @(Get-ChildItem -LiteralPath $srcPath -Filter "*.png" -File | Sort-Object Name)
if ($files.Count -eq 0) {
    Write-Warning "No PNG files found in $srcPath"
    exit 0
}

# Ordered pattern priority per canonical screen
$mappings = [ordered]@{
    "battle"     = @("battle.png", "*-battle-*.png", "*battle*.png")
    "cards"      = @("cards.png", "*-screen-cards*.png", "*-screen-formation*.png", "*cards*.png", "*formation*.png", "*deck*.png")
    "explore"    = @("explore.png", "*-screen-explore*.png", "*starmap*.png", "*star_map*.png", "*explore*.png")
    "missions"   = @("missions.png", "*-screen-missions*.png", "*-quest-*.png", "*missions*.png", "*quest*.png")
    "mainmenu"   = @("mainmenu.png", "*-screen-mainmenu*.png", "*mainmenu*.png", "*main_menu*.png")
    "settlement" = @("settlement.png", "battle_report.png", "*-screen-battle_report*.png", "*battle_report*.png", "*settlement*.png")
}

function Find-Match([string[]] $patterns, $candidates) {
    foreach ($pat in $patterns) {
        foreach ($f in $candidates) {
            if ($f.Name -like $pat) {
                # Prevent battle_report from matching battle
                if ($pat -like "*battle*" -and $pat -notlike "*battle_report*" -and $f.Name -like "*battle_report*") {
                    continue
                }
                # Prevent quest_formation from matching cards when screen-formation isn't what matched
                if ($pat -like "*formation*" -and $pat -notlike "*-screen-formation*" -and $f.Name -like "*-quest-*") {
                    continue
                }
                return $f
            }
        }
    }
    return $null
}

Write-Host "=== bootstrap-baselines ==="
Write-Host "Source:   $srcPath"
Write-Host "Baseline: $dstPath"

$copied = 0
$skipped = 0
$missing = @()

foreach ($screen in $mappings.Keys) {
    $destFile = Join-Path $dstPath "$screen.png"
    if ((Test-Path -LiteralPath $destFile) -and (-not $Force)) {
        Write-Host "  [KEEP]    $screen.png (already exists)"
        $skipped++
        continue
    }

    $match = Find-Match $mappings[$screen] $files
    if ($null -ne $match) {
        Copy-Item -LiteralPath $match.FullName -Destination $destFile -Force
        Write-Host "  [COPY]    $screen.png <- $($match.Name)"
        $copied++
    } else {
        Write-Host "  [MISSING] $screen.png (no match in $SourceDir)"
        $missing += $screen
    }
}

Write-Host ""
Write-Host "Done: copied=$copied, kept=$skipped, missing=$($missing.Count)"
if ($missing.Count -gt 0) {
    Write-Host "Screens without a match in '$SourceDir': $($missing -join ', ')"
}
