$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$py = Join-Path $here ".venv\Scripts\python.exe"
$env:PYTHONUNBUFFERED = "1"
& $py (Join-Path $here "batch_run.py") --manifest (Join-Path $here "batch_card_art.json") --type card-art --engine illustrious --force --free-every 2
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $py (Join-Path $here "batch_run.py") --manifest (Join-Path $here "batch_backgrounds.json") --type background --engine z_image --force --free-every 2
exit $LASTEXITCODE
