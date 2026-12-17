#Requires -Version 5.1
<#
.SYNOPSIS
  Recompile, run EditMode tests, sandbox Play Mode, jump to scenes, capture shots, summarize.

.DESCRIPTION
  Drives the already-open Unity Editor via unity CLI (Pipeline). Does not start or close the Editor.
  Scenes: quest:<id|CH-nn>, battle:<encounter>[,<region>], screen:<screen-id>
  Shots land under Screenshots/<Label>/ (default label: verify).

.EXAMPLE
  .\Tools\gf-verify.ps1 -Scenes quest:CH-08,screen:missions -Label p0-v2
  .\Tools\gf-verify.ps1 -Scenes "quest:ch1_formation,screen:formation" -SkipTests
  .\Tools\gf-verify.ps1 -Scenes quest:CH-16,battle:enc_mid_static,screen:missions -Label midgame -VisualDiff -BaselineSet midgame

  -BaselineSet <name>  Screenshots/baseline/<name>/ PNGs override same-named root baselines (e.g. midgame missions).
  -FailOnDiff          With -VisualDiff: any FAIL / size mismatch / nothing compared flips ok=false (exit 1).
  -BattleLogStates closed,open  Capture each battle with the log drawer in each state; "open" shots get a -log_open suffix.
                       Empty (default) leaves the drawer as the game opened it.
  -NoDeterminism  By default the run turns on gf capture_determinism before the sandbox player is created
                  (fixed starter tiers, per-encounter battle seed, combat held after the Round 1 banner) so
                  baselines compare like for like. Pass this to capture live, randomised combat instead.
  -AllowConsoleErrors  Console errors/exceptions logged during Play Mode are listed in the summary and, by
                       default, flip ok=false (exit 1). Pass this to only report them.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string[]] $Scenes,

    [string] $ProjectPath = "",
    [string] $Label = "verify",
    [string] $UnityCli = "",
    [switch] $SkipRecompile,
    [switch] $SkipTests,
    [switch] $KeepPlaying,
    [switch] $VisualDiff,
    [string[]] $BaselineSet = @(),
    [switch] $FailOnDiff,
    [string[]] $BattleLogStates = @(),
    [int] $Width = 1600,
    [int] $Height = 900,
    [int] $TimeoutSec = 180,
    [switch] $AllowConsoleErrors,
    [switch] $NoDeterminism
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Continue"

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

. (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "gf-console-errors.ps1")

$env:UNITY_PROJECT_PATH = $ProjectPath
$shotRoot = Join-Path $ProjectPath "Screenshots\$Label"
New-Item -ItemType Directory -Force -Path $shotRoot | Out-Null

$QuestAlias = @{
    "CH-00" = "ch1_prologue"; "CH-01" = "ch1_recruit_cole"; "CH-02" = "ch1_formation"
    "CH-03" = "ch1_outer_cleanup"; "CH-04" = "ch1_scan_signal"; "CH-05" = "ch1_mining_spur"
    "CH-06" = "ch1_idle_gather"; "CH-07" = "ch1_hull_leak"; "CH-08" = "ch1_two_routes"
    "CH-09" = "ch1_expedition_prep"; "CH-10" = "ch1_open_the_lock"
    "CH-11" = "ch4_second_spur"; "CH-12" = "ch4_abyss_edge"; "CH-13" = "ch4_abyss_beacon"
    "CH-14" = "ch4_line_online"; "CH-15" = "ch5_line_tier"; "CH-16" = "ch5_static_clear"
    "CH-17" = "ch5_module_push"; "CH-18" = "ch5_ration_prep"
    "CH-19" = "ch6_rare_stock"; "CH-20" = "ch6_overcharge_clear"
    "CH-21" = "ch6_echo_scout"; "CH-22" = "ch6_second_signal"
}

$summary = [ordered]@{
    project = $ProjectPath
    label = $Label
    recompile = $null
    tests = $null
    playmode = $null
    scenes = @()
    consoleErrors = @()
    consoleErrorCount = 0
    consoleCheck = $null
    shots = @()
    ok = $true
}

function Invoke-UnityJson {
    param([Parameter(Mandatory = $true)][string[]] $CliArgs)
    $prev = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        $out = & $UnityCli @CliArgs --format json 2>&1
    } finally {
        $ErrorActionPreference = $prev
    }
    $code = $LASTEXITCODE
    $lines = @()
    foreach ($line in @($out)) {
        if ($line -is [System.Management.Automation.ErrorRecord]) {
            $lines += [string]$line.Exception.Message
        } else {
            $lines += [string]$line
        }
    }
    $text = ($lines -join "`n").Trim()
    # Prefer the last JSON object in the stream (commands may print notices first).
    $json = $null
    $candidates = [regex]::Matches($text, '(?s)\{.*\}')
    if ($candidates.Count -gt 0) {
        try { $json = $candidates[$candidates.Count - 1].Value | ConvertFrom-Json } catch { }
    }
    return @{ ExitCode = $code; Raw = $text; Json = $json }
}

function Invoke-Cmd {
    param(
        [Parameter(Mandatory = $true)][string[]] $Command,
        [int] $Timeout = $TimeoutSec
    )
    # CLI-owned flags stay before Editor args; Editor params after "--".
    $cliArgs = @(
        "command",
        "--project-path", $ProjectPath,
        "--timeout", "$Timeout"
    ) + $Command
    return Invoke-UnityJson -CliArgs $cliArgs
}

function Get-ResultPath($result) {
    if (-not $result -or -not $result.Json) { return $null }
    $j = $result.Json
    $data = $null
    if ($j.PSObject.Properties.Name -contains "data") { $data = $j.data }
    if ($null -eq $data) { return $null }
    if ($data -is [string]) { return $null }
    if ($data.PSObject.Properties.Name -contains "path" -and $data.path) { return [string]$data.path }
    if ($data.PSObject.Properties.Name -contains "data" -and $data.data -and
        $data.data.PSObject.Properties.Name -contains "path" -and $data.data.path) {
        return [string]$data.data.path
    }
    if ($j.PSObject.Properties.Name -contains "path" -and $j.path) { return [string]$j.path }
    return $null
}

# Human-readable reason from a failed gf command (JSON message, else the first raw line).
function Get-GfJumpFailure($result) {
    if (-not $result) { return "no response" }
    $j = $result.Json
    if ($j -and $j.PSObject.Properties.Name -contains "message" -and $j.message) { return [string]$j.message }
    if ($result.Raw) {
        $line = ([string]$result.Raw -split "`r?`n" | Where-Object { $_ -match '\S' } | Select-Object -First 1)
        if ($line) { return $line.Trim() }
    }
    return "exit $($result.ExitCode)"
}

function Resolve-QuestId([string] $raw) {
    $key = $raw.Trim()
    if ($QuestAlias.ContainsKey($key.ToUpperInvariant())) {
        return $QuestAlias[$key.ToUpperInvariant()]
    }
    if ($QuestAlias.ContainsKey($key)) { return $QuestAlias[$key] }
    return $key
}

function Expand-Scenes([string[]] $raw) {
    $list = @()
    foreach ($chunk in $raw) {
        foreach ($part in ($chunk -split ",")) {
            $t = $part.Trim()
            if ($t) { $list += $t }
        }
    }
    return $list
}

function Get-PlayFrame {
    $st = Invoke-UnityJson -CliArgs @("status", "--project-path", $ProjectPath)
    $fc = $null
    if ($st.Json -and $st.Json.data -and $st.Json.data.instances) {
        $inst = @($st.Json.data.instances) | Select-Object -First 1
        if ($inst -and ($inst.PSObject.Properties.Name -contains "frameCount")) {
            $fc = $inst.frameCount
        }
    }
    return $fc
}

function Wait-FramesGrown {
    param([int] $Seconds = 20)
    # Poll unity status instead of job wait: PowerShell strips JSON quotes in --condition.
    $start = Get-PlayFrame
    $deadline = [DateTime]::UtcNow.AddSeconds($Seconds)
    $advanced = $false
    while ([DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 400
        $now = Get-PlayFrame
        if ($null -ne $start -and $null -ne $now -and $now -gt $start) {
            $advanced = $true
            break
        }
        if ($null -eq $start) { $start = $now }
    }
    return @{ ExitCode = $(if ($advanced) { 0 } else { 1 }); Advanced = $advanced; From = $start; To = (Get-PlayFrame) }
}

function Copy-Shot([string] $sourcePath, [string] $destName) {
    if (-not $sourcePath -or -not (Test-Path -LiteralPath $sourcePath)) {
        throw "Screenshot missing: $sourcePath"
    }
    $dest = Join-Path $shotRoot $destName
    Copy-Item -LiteralPath $sourcePath -Destination $dest -Force
    return $dest
}

Write-Host "=== gf-verify: $Label ==="
Write-Host "Project: $ProjectPath"
Write-Host "Scenes:  $($Scenes -join ', ')"

# --- status ---
$status = Invoke-UnityJson -CliArgs @("status", "--until-ready", "--project-path", $ProjectPath, "--timeout", "90")
if ($status.ExitCode -ne 0) {
    throw "Editor not ready (exit $($status.ExitCode)). Open Unity on this project first."
}

# Stop leftover playmode if any
$ed = Invoke-Cmd -Command @("editor", "status")
if ($ed.Json -and $ed.Json.playMode -and $ed.Json.playMode -ne "stopped") {
    Write-Host "Stopping leftover Play Mode..."
    Invoke-Cmd -Command @("editor.playmode", "stop") | Out-Null
    Start-Sleep -Seconds 2
    Invoke-UnityJson -CliArgs @("status", "--until-ready", "--project-path", $ProjectPath, "--timeout", "90") | Out-Null
}

# --- recompile ---
if (-not $SkipRecompile) {
    Write-Host "Recompile..."
    $rc = Invoke-UnityJson -CliArgs @("recompile", "--project-path", $ProjectPath, "--timeout", "300")
    $failed = $false
    if ($rc.Json -and $rc.Json.data) {
        $failed = [bool]($rc.Json.data.failed -or $rc.Json.data.compilationFailed)
    }
    $summary.recompile = @{
        exitCode = $rc.ExitCode
        failed = $failed
        errors = @()
    }
    if ($rc.ExitCode -ne 0 -or $failed) {
        $summary.ok = $false
        throw "Recompile failed."
    }
    Invoke-UnityJson -CliArgs @("status", "--until-ready", "--project-path", $ProjectPath, "--timeout", "120") | Out-Null
} else {
    $summary.recompile = @{ skipped = $true }
}

# --- EditMode tests ---
if (-not $SkipTests) {
    Write-Host "EditMode tests..."
    $tr = Invoke-Cmd -Command @("test", "run", "--", "--mode", "editor", "--timeout", "600") -Timeout 700
    $passed = $null; $failed = $null; $total = $null
    if ($tr.Json -and $tr.Json.PSObject.Properties.Name -contains "data") {
        $d = $tr.Json.data
        if ($d) {
            $passed = $d.passCount; if ($null -eq $passed) { $passed = $d.passed }
            $failed = $d.failCount; if ($null -eq $failed) { $failed = $d.failed }
            $total = $d.testCount; if ($null -eq $total) { $total = $d.total }
        }
    }
    if ($null -eq $total -and $tr.Raw) {
        # test run streams one JSON object per test (NDJSON); count statuses when no summary object.
        $st = @([regex]::Matches($tr.Raw, '"status"\s*:\s*"(\w+)"') | ForEach-Object { $_.Groups[1].Value })
        if ($st.Count -gt 0) {
            $total = $st.Count
            $passed = @($st | Where-Object { $_ -eq "Passed" }).Count
            $failed = @($st | Where-Object { $_ -eq "Failed" }).Count
        }
    }
    $summary.tests = @{
        exitCode = $tr.ExitCode
        passed = $passed
        failed = $failed
        total = $total
    }
    if ($tr.ExitCode -ne 0 -or ($failed -is [int] -and $failed -gt 0)) {
        Write-Warning "EditMode tests reported failure (exit $($tr.ExitCode), failed=$failed). Continuing to Play Mode shots."
        $summary.ok = $false
    }
} else {
    $summary.tests = @{ skipped = $true }
}

# --- playmode ---
# Console cursor before Play Mode: only errors logged from here on are counted (not stale ones).
$consoleStart = Get-GfConsoleCursor (Invoke-Cmd -Command @("console", "get", "--", "--tail", "1")).Json
Write-Host "Enter Play Mode..."
Invoke-Cmd -Command @("editor", "set_auto_tick") | Out-Null
Invoke-Cmd -Command @("editor.playmode", "set_run_in_background") | Out-Null
$start = Invoke-Cmd -Command @("editor.playmode", "start")
Invoke-UnityJson -CliArgs @("status", "--until-ready", "--project-path", $ProjectPath, "--timeout", "120") | Out-Null
$frames = Wait-FramesGrown -Seconds 25
if ($frames.ExitCode -ne 0) {
    Write-Warning "frameCount did not advance (exit $($frames.ExitCode)). Shots may be frozen."
    $summary.ok = $false
}
$summary.playmode = @{
    startExit = $start.ExitCode
    framesAdvanced = ($frames.ExitCode -eq 0)
}

try {
    if (-not $NoDeterminism) {
        # Must precede new_player: starter tiers are rolled when the sandbox fleet is granted.
        $det = Invoke-Cmd -Command @("gf", "capture_determinism", "--", "--enabled", "true")
        $summary.captureDeterminism = ($det.ExitCode -eq 0)
        if ($det.ExitCode -ne 0) {
            $summary.ok = $false
            Write-Warning "gf capture_determinism failed: $(Get-GfJumpFailure $det)"
        }
    } else {
        $summary.captureDeterminism = $false
    }
    Write-Host "Sandbox new player..."
    $np = Invoke-Cmd -Command @("gf", "new_player") -Timeout 120
    $summary.scenes += @{ step = "new_player"; exitCode = $np.ExitCode; raw = $np.Raw }
    if ($np.ExitCode -ne 0) {
        $summary.ok = $false
        throw "gf new_player failed: $($np.Raw)"
    }
    # MainScene load + settle
    Wait-FramesGrown -Seconds 30 | Out-Null
    Start-Sleep -Seconds 2

    $sceneList = Expand-Scenes $Scenes
    $index = 0
    foreach ($spec in $sceneList) {
        $index++
        $kind, $rest = $spec.Split(":", 2)
        if (-not $rest) { throw "Bad scene spec (need kind:value): $spec" }
        $kind = $kind.Trim().ToLowerInvariant()
        $rest = $rest.Trim()
        Write-Host "Scene [$index] $kind : $rest"

        $step = [ordered]@{ spec = $spec; kind = $kind; exitCode = -1; path = $null }
        switch ($kind) {
            "quest" {
                $qid = Resolve-QuestId $rest
                $jq = Invoke-Cmd -Command @("gf", "jump_quest", "--", "--quest-id", $qid) -Timeout 120
                $step.questId = $qid
                $step.jumpExit = $jq.ExitCode
                $step.jumpRaw = $jq.Raw
                if ($jq.ExitCode -ne 0) {
                    $summary.ok = $false
                    Write-Warning "jump_quest failed for $qid"
                }
                $cap = Invoke-Cmd -Command @(
                    "gf", "capture_screen", "--",
                    "--screen-id", "missions",
                    "--width", "$Width",
                    "--height", "$Height"
                ) -Timeout 180
                $step.exitCode = $cap.ExitCode
                $step.captureRaw = $cap.Raw
                $src = Get-ResultPath $cap
                if ($src) {
                    $name = ("{0:D2}-quest-{1}.png" -f $index, ($qid -replace '[^\w\-]', '_'))
                    $dest = Copy-Shot $src $name
                    $step.path = $dest
                    $summary.shots += $dest
                } else {
                    $summary.ok = $false
                    Write-Warning "No capture path for quest $qid"
                }
            }
            "battle" {
                $parts = $rest.Split(",", 2)
                $enc = $parts[0].Trim()
                $region = if ($parts.Count -gt 1) { $parts[1].Trim() } else { "" }
                $battleArgs = @("gf", "jump_battle", "--", "--encounter-id", $enc)
                if ($region) { $battleArgs += @("--region-id", $region) }
                $jb = Invoke-Cmd -Command $battleArgs -Timeout 120
                $step.encounterId = $enc
                $step.regionId = $region
                $step.jumpExit = $jb.ExitCode
                if ($jb.ExitCode -ne 0) {
                    # Never capture after a failed jump: the screen still shows the previous battle.
                    $summary.ok = $false
                    $step.skipped = "jump_battle failed: " + (Get-GfJumpFailure $jb)
                    Write-Warning "jump_battle failed for $enc - capture skipped ($($step.skipped))"
                    break   # leaves the switch only; the step is recorded below
                }
                Wait-FramesGrown -Seconds 20 | Out-Null
                $logStates = @($BattleLogStates | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ })
                if ($logStates.Count -eq 0) { $logStates = @("") }
                $step.paths = @()
                foreach ($logState in $logStates) {
                    # --encounter-id makes capture_screen refuse a battle on screen that is not $enc.
                    $capArgs = @(
                        "gf", "capture_screen", "--",
                        "--screen-id", "battle",
                        "--encounter-id", $enc,
                        "--width", "$Width",
                        "--height", "$Height"
                    )
                    if ($logState) { $capArgs += @("--battle-log", $logState) }
                    $cap = Invoke-Cmd -Command $capArgs -Timeout 180
                    $step.exitCode = $cap.ExitCode
                    $src = Get-ResultPath $cap
                    if ($src) {
                        $suffix = if ($logState -eq "open") { "-log_open" } else { "" }
                        $name = ("{0:D2}-battle-{1}{2}.png" -f $index, ($enc -replace '[^\w\-]', '_'), $suffix)
                        $dest = Copy-Shot $src $name
                        $step.path = $dest
                        $step.paths += $dest
                        $summary.shots += $dest
                    } else {
                        $summary.ok = $false
                        Write-Warning "No capture path for battle $enc ($logState)"
                    }
                }
            }
            "screen" {
                $sid = $rest.ToLowerInvariant()
                $cap = Invoke-Cmd -Command @(
                    "gf", "capture_screen", "--",
                    "--screen-id", $sid,
                    "--width", "$Width",
                    "--height", "$Height"
                ) -Timeout 180
                $step.exitCode = $cap.ExitCode
                $src = Get-ResultPath $cap
                if ($src) {
                    $name = ("{0:D2}-screen-{1}.png" -f $index, ($sid -replace '[^\w\-]', '_'))
                    $dest = Copy-Shot $src $name
                    $step.path = $dest
                    $summary.shots += $dest
                } else {
                    $summary.ok = $false
                    Write-Warning "No capture path for screen $sid"
                }
            }
            default { throw "Unknown scene kind '$kind' (use quest|battle|screen)" }
        }
        $summary.scenes += $step
    }

    # console errors since $consoleStart (all scenes). The old call passed --count (not a console get
    # parameter), got usage text instead of JSON and silently reported 0; see Tools/gf-console-errors.ps1.
    $ceArgs = @("console", "get", "--", "--level", "error", "--tail", "2000")
    if ($null -ne $consoleStart.cursor -and $consoleStart.session) {
        $ceArgs += @("--since", "$($consoleStart.cursor)", "--since-session", $consoleStart.session)
    }
    $ce = Invoke-Cmd -Command $ceArgs
    if (-not $ce.Json) {
        $first = ($ce.Raw -split "`n")[0]
        $summary.consoleCheck = "failed: console get returned no JSON (exit $($ce.ExitCode)): $first"
        $summary.ok = $false
        Write-Warning $summary.consoleCheck
    } else {
        $errSummary = Get-GfConsoleErrorSummary (Get-GfConsoleEntries $ce.Json)
        $end = Get-GfConsoleCursor $ce.Json
        $summary.consoleErrors = @($errSummary.lines)
        $summary.consoleErrorCount = $errSummary.total
        $note = "since seq $($consoleStart.cursor)"
        if ((Get-GfProp $ce.Json "reset") -eq $true) { $note = "cursor reset (editor reloaded); last 2000 entries" }
        if ((Get-GfProp $ce.Json "dropped") -eq $true) { $note += "; older entries were dropped from the capture buffer" }
        if ($null -ne $consoleStart.groundTruthErrors -and $null -ne $end.groundTruthErrors -and
            $end.groundTruthErrors -ge $consoleStart.groundTruthErrors) {
            $gtDelta = $end.groundTruthErrors - $consoleStart.groundTruthErrors
            $note += "; editor error counter +$gtDelta"
            if ($gtDelta -gt $summary.consoleErrorCount) { $summary.consoleErrorCount = $gtDelta }
        }
        $summary.consoleCheck = $note
        if ($summary.consoleErrorCount -gt 0) {
            Write-Warning "Console errors during Play Mode: $($summary.consoleErrorCount) ($note)"
            foreach ($l in @($errSummary.lines | Select-Object -First 8)) { Write-Warning "  $l" }
            if (-not $AllowConsoleErrors) { $summary.ok = $false }
        }
    }
}
finally {
    if (-not $KeepPlaying) {
        Write-Host "Exit Play Mode..."
        Invoke-Cmd -Command @("editor.playmode", "stop") | Out-Null
        Invoke-Cmd -Command @("editor", "set_auto_tick", "--", "--enabled", "false") | Out-Null
        Invoke-UnityJson -CliArgs @("status", "--until-ready", "--project-path", $ProjectPath, "--timeout", "90") | Out-Null
    }
}

# --- optional visual regression ---
if ($VisualDiff) {
    Write-Host "Visual diff..."
    $comparePs1 = Join-Path $ProjectPath "Tools\gf-visual-diff\compare.ps1"
    $baselineDir = Join-Path $ProjectPath "Screenshots\baseline"
    $diffOut = Join-Path $ProjectPath "Screenshots\diff\$Label"
    if (-not (Test-Path -LiteralPath $comparePs1)) {
        Write-Warning "gf-visual-diff missing: $comparePs1"
        $summary.ok = $false
        $summary.visualDiff = @{ skipped = $false; error = "missing compare.ps1" }
    } elseif (-not (Test-Path -LiteralPath (Join-Path $ProjectPath "Tools\gf-visual-diff\node_modules"))) {
        Write-Warning "Run npm install inside Tools/gf-visual-diff before -VisualDiff."
        $summary.ok = $false
        $summary.visualDiff = @{ skipped = $false; error = "missing node_modules" }
    } else {
        $vdArgs = @(
            "--baseline-dir", $baselineDir,
            "--current-dir", $shotRoot,
            "--out-dir", $diffOut,
            "--run-label", $Label,
            "--masks-dir", (Join-Path $ProjectPath "Tools\gf-visual-diff\masks"),
            "--threshold", "0.1"
        )
        $sets = @($BaselineSet | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
        if ($sets.Count -gt 0) { $vdArgs += @("--baseline-set", ($sets -join ",")) }
        if ($FailOnDiff) { $vdArgs += "--fail-on-diff" }
        $vd = & $comparePs1 @vdArgs
        $vdCode = $LASTEXITCODE
        foreach ($line in @($vd)) { Write-Host "  $line" }
        $reportPath = Join-Path $diffOut "report.json"
        $summary.visualDiff = [ordered]@{
            exitCode = $vdCode
            baselineSets = $sets
            outDir = $diffOut
            report = $reportPath
        }
        if (Test-Path -LiteralPath $reportPath) {
            try {
                $rep = Get-Content -LiteralPath $reportPath -Raw -Encoding UTF8 | ConvertFrom-Json
                $summary.visualDiff.compared = $rep.summary.totalCompared
                $summary.visualDiff.passed = $rep.summary.passed
                $summary.visualDiff.failed = $rep.summary.failed
                $summary.visualDiff.sizeMismatch = $rep.summary.sizeMismatch
                $summary.visualDiff.failures = @($rep.results | Where-Object { $_.status -ne "pass" } |
                    ForEach-Object {
                        $pct = if ($_.PSObject.Properties["diffPercent"]) { "$($_.diffPercent)%" } else { "" }
                        "$($_.baselineFile) vs $($_.currentFile): $($_.status) $pct"
                    })
            } catch {
                Write-Warning "Could not read $reportPath : $($_.Exception.Message)"
            }
        }
        if ($vdCode -ne 0) {
            Write-Warning "Visual diff exited $vdCode (report may still be useful)."
            # Soft-fail by default; -FailOnDiff passes --fail-on-diff and makes a FAIL flip ok.
            if ($FailOnDiff) { $summary.ok = $false }
        }
    }
} else {
    $summary.visualDiff = @{ skipped = $true }
}

$outJson = Join-Path $shotRoot "gf-verify-summary.json"
($summary | ConvertTo-Json -Depth 8) | Set-Content -LiteralPath $outJson -Encoding UTF8
Write-Host ""
Write-Host "=== Summary ==="
Write-Host "ok=$($summary.ok)  shots=$($summary.shots.Count)  consoleErrors=$($summary.consoleErrorCount) ($($summary.consoleErrors.Count) distinct)"
Write-Host "Wrote $outJson"
foreach ($s in $summary.shots) { Write-Host "  $s" }
if (-not $summary.ok) { exit 1 }
exit 0
