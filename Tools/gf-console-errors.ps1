# Shared helpers for reading Unity console errors from `unity command console get --format json`.
# Dot-source from gf-verify.ps1 (and tests). Pure functions over parsed JSON: no Unity calls here.
#
# Why this exists: gf-verify used to call `console get -- --level error --count 50`. `--count` is not a
# console get parameter (valid: --tail, --level, --since, --since-session), so the CLI printed usage and
# no JSON, and the error list silently stayed empty. The response also carries `entries` at the top
# level, which the old parser (data.items / data.entries / items) never looked at. Result: consoleErrors=0
# while the console was flooded with "Particle Velocity curves must all be in the same mode".

$script:GfErrorLevels = @("error", "exception", "assert")

function Get-GfProp {
    <# StrictMode-safe property read: $null when the object or property is missing. #>
    param($Object, [string] $Name)
    if ($null -eq $Object -or $Object -is [string] -or $Object -is [ValueType]) { return $null }
    $p = $Object.PSObject.Properties[$Name]
    if ($null -eq $p) { return $null }
    return $p.Value
}

function Get-GfConsoleEntries {
    <# Entries from a console get response: top-level `entries`, or wrapped under `data` / `data.data`. #>
    param($Json)
    if ($null -eq $Json) { return @() }
    $data = Get-GfProp $Json "data"
    foreach ($node in @($Json, $data, (Get-GfProp $data "data"))) {
        $list = Get-GfProp $node "entries"
        if ($null -eq $list) { $list = Get-GfProp $node "items" }
        if ($null -ne $list) { return @($list) }
    }
    return @()
}

function Test-GfConsoleErrorEntry {
    <# True for error / exception / assert entries (by level or Unity logType). #>
    param($Entry)
    if ($null -eq $Entry) { return $false }
    $level = [string](Get-GfProp $Entry "level")
    $type = [string](Get-GfProp $Entry "logType")
    return ($script:GfErrorLevels -contains $level.ToLowerInvariant()) -or
           ($script:GfErrorLevels -contains $type.ToLowerInvariant())
}

function Get-GfConsoleErrorSummary {
    <#
      Groups error entries by message (first line). Returns
        @{ total = <int>; distinct = @(@{ message; count }) sorted by count desc; lines = @("Nx message") }
    #>
    param([object[]] $Entries)
    $groups = [ordered]@{}
    $total = 0
    foreach ($e in @($Entries)) {
        if (-not (Test-GfConsoleErrorEntry $e)) { continue }
        $msg = [string](Get-GfProp $e "message")
        if (-not $msg) { $msg = [string](Get-GfProp $e "text") }
        $msg = ($msg -split "`r?`n")[0].Trim()
        if (-not $msg) { $msg = "(empty message)" }
        $total++
        if ($groups.Contains($msg)) { $groups[$msg]++ } else { $groups[$msg] = 1 }
    }
    $distinct = @($groups.GetEnumerator() | Sort-Object -Property Value -Descending |
        ForEach-Object { [pscustomobject]@{ message = $_.Key; count = $_.Value } })
    $lines = @($distinct | ForEach-Object { "$($_.count)x $($_.message)" })
    return [ordered]@{ total = $total; distinct = $distinct; lines = $lines }
}

function Get-GfConsoleCursor {
    <# @{ cursor; session; groundTruthErrors } from a console get response (any level / tail). #>
    param($Json)
    $r = [ordered]@{ cursor = $null; session = $null; groundTruthErrors = $null }
    if ($null -eq $Json) { return $r }
    $node = $Json
    if ($null -eq (Get-GfProp $Json "cursor") -and $null -ne (Get-GfProp $Json "data")) { $node = Get-GfProp $Json "data" }
    $r.cursor = Get-GfProp $node "cursor"
    $session = Get-GfProp $node "session"
    if ($null -ne $session) { $r.session = [string]$session }
    $gt = Get-GfProp (Get-GfProp $node "groundTruth") "consoleErrors"
    if ($null -ne $gt) { $r.groundTruthErrors = [int]$gt }
    return $r
}
