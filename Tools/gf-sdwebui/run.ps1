#Requires -Version 5.1
# gf-sdwebui wrapper: creates .venv on first run, then forwards all args.
#   .\Tools\gf-sdwebui\run.ps1 check --wait 600
#   .\Tools\gf-sdwebui\run.ps1 gen cole nyx --seeds 4
$ErrorActionPreference = "Continue"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$py = Join-Path $here ".venv\Scripts\python.exe"
if (-not (Test-Path -LiteralPath $py)) {
    python -m venv (Join-Path $here ".venv")
    & $py -m pip install --disable-pip-version-check -q -r (Join-Path $here "requirements.txt") 2>&1 | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "pip install failed" }
}
$env:PYTHONIOENCODING = "utf-8"
& $py (Join-Path $here "gf_sdwebui.py") @args
exit $LASTEXITCODE
