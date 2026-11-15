#Requires -Version 5.1
<#
.SYNOPSIS
  PowerShell entrypoint for Tools/gf-visual-diff/compare.mjs.

.DESCRIPTION
  Forwards POSIX-style flags (--baseline-dir, --current-dir, --out-dir, --threshold, --masks-dir, etc.)
  and also translates PowerShell-style flags (-BaselineDir, -CurrentDir, -OutDir, -Threshold, -MasksDir, etc.)
  directly to node Tools/gf-visual-diff/compare.mjs.

.EXAMPLE
  .\Tools\gf-visual-diff\compare.ps1 `
    --baseline-dir Screenshots/baseline `
    --current-dir Screenshots/tooling `
    --out-dir Screenshots/diff/tooling `
    --threshold 0.1 `
    --masks-dir Tools/gf-visual-diff/masks
#>

$ErrorActionPreference = "Stop"

$nodeCmd = Get-Command node -ErrorAction SilentlyContinue
if (-not $nodeCmd) {
    throw "Node.js ('node') was not found on PATH."
}

$scriptPath = Join-Path $PSScriptRoot "compare.mjs"
$nodeModules = Join-Path $PSScriptRoot "node_modules"
if (-not (Test-Path -LiteralPath $nodeModules)) {
    throw "Missing local dependencies in $nodeModules. Run 'npm install' inside $PSScriptRoot."
}

$flagMap = @{
    "-BaselineDir"      = "--baseline-dir"
    "-CurrentDir"       = "--current-dir"
    "-OutDir"           = "--out-dir"
    "-Threshold"        = "--threshold"
    "-MaxDiffPercent"   = "--max-diff-percent"
    "-MasksDir"         = "--masks-dir"
    "-RunLabel"         = "--run-label"
    "-Screens"          = "--screens"
    "-FailOnDiff"       = "--fail-on-diff"
    "-Help"             = "--help"
}

$forwarded = @()
foreach ($arg in $args) {
    $s = [string]$arg
    if ($flagMap.ContainsKey($s)) {
        $forwarded += $flagMap[$s]
    } else {
        $forwarded += $s
    }
}

& $nodeCmd.Source $scriptPath @forwarded
exit $LASTEXITCODE
