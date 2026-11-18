#Requires -Version 5.1
# Plain PowerShell checks (no Pester needed): powershell -File Tools/tests/gf-console-errors.tests.ps1
Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "..\gf-console-errors.ps1")
$fail = 0
function Check([string] $name, [bool] $cond) {
    if ($cond) { Write-Host "PASS $name" } else { Write-Host "FAIL $name"; $script:fail++ }
}

# Shape returned by `unity command console get --format json` (entries at top level).
$top = @'
{"entries":[
 {"seq":1,"level":"error","logType":"Error","message":"Particle Velocity curves must all be in the same mode","stackTrace":"x"},
 {"seq":2,"level":"error","logType":"Error","message":"Particle Velocity curves must all be in the same mode","stackTrace":"x"},
 {"seq":3,"level":"log","logType":"Log","message":"[BATTLE] Round 2"},
 {"seq":4,"level":"warn","logType":"Warning","message":"Ellipsis missing"},
 {"seq":5,"level":"error","logType":"Exception","message":"MissingReferenceException: The object of type 'Image' has been destroyed\nat Foo"}
],"cursor":5,"session":"abc","returned":5,"dropped":false,"reset":false,
 "counts":{"error":3,"warn":1,"log":1},"groundTruth":{"consoleErrors":42}}
'@ | ConvertFrom-Json

$entries = Get-GfConsoleEntries $top
Check "top-level entries are read" ($entries.Count -eq 5)
$sum = Get-GfConsoleErrorSummary $entries
Check "counts errors and exceptions, not logs/warnings" ($sum.total -eq 3)
Check "groups identical messages" ($sum.distinct.Count -eq 2 -and $sum.distinct[0].count -eq 2)
Check "first line only" ($sum.lines -contains "1x MissingReferenceException: The object of type 'Image' has been destroyed")
$cur = Get-GfConsoleCursor $top
Check "cursor/session/groundTruth" ($cur.cursor -eq 5 -and $cur.session -eq "abc" -and $cur.groundTruthErrors -eq 42)

# Wrapped shape (older pipeline responses).
$wrapped = '{"success":true,"data":{"entries":[{"level":"error","message":"boom"}],"cursor":9,"session":"s"}}' | ConvertFrom-Json
Check "data.entries wrapper" ((Get-GfConsoleErrorSummary (Get-GfConsoleEntries $wrapped)).total -eq 1)
Check "data cursor wrapper" ((Get-GfConsoleCursor $wrapped).cursor -eq 9)

# The old failure mode: CLI printed usage text, no JSON -> must not look like "0 errors, all good".
Check "no JSON gives no entries" (@(Get-GfConsoleEntries $null).Count -eq 0)

if ($fail -gt 0) { Write-Host "$fail check(s) failed"; exit 1 }
Write-Host "all gf-console-errors checks passed"
exit 0
