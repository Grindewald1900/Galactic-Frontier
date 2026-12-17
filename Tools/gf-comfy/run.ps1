#Requires -Version 5.1
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$py = Join-Path $here ".venv\Scripts\python.exe"
if (-not (Test-Path -LiteralPath $py)) {
    Write-Host "Creating venv..."
    python -m venv (Join-Path $here ".venv")
    & $py -m pip install -r (Join-Path $here "requirements.txt")
}
& $py (Join-Path $here "gf_comfy.py") @args
exit $LASTEXITCODE
