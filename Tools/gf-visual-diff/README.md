# gf-visual-diff

Local visual regression for Galactic Frontier screenshots using **pixelmatch** (ISC).

| Dep | License | Version (lock) |
| --- | --- | --- |
| pixelmatch | ISC | see `package-lock.json` / `^8.0.0` |
| pngjs | MIT | see `package-lock.json` / `^7.0.0` |

Dependencies live under `Tools/gf-visual-diff/node_modules` only — never install globally.

```powershell
cd Tools/gf-visual-diff
npm install
```

## Capture rule

**After any UI layout / chrome / theme change, re-capture screens and run visual diff before merging.**

Baselines: fixed **1600×900**, prefer sandbox seed **42** / deterministic `gf` jumps. Store under `Screenshots/baseline/<screen>.png`.

Supported screens: `battle`, `cards`, `explore`, `missions`, `mainmenu`, `settlement`.

## Compare

```powershell
.\Tools\gf-visual-diff\compare.ps1 `
  --baseline-dir Screenshots/baseline `
  --current-dir Screenshots/tooling `
  --out-dir Screenshots/diff/tooling `
  --threshold 0.1 `
  --masks-dir Tools/gf-visual-diff/masks
```

Reports: `report.json` + `report.md` + `*-diff.png` in `--out-dir`.

Masks (`masks/<screen>.json`) can set `ignoreRects`, per-screen `threshold`, and `maxDiffPercent` for starfield / particles / live logs.

## Pairing

1. **subject** — `quest-<id>.png` / `battle-<encounter>.png` ↔ `NN-quest-<id>.png` / `NN-battle-<encounter>.png` (newest shot wins if a label folder holds several).
2. **exact** — same filename.
3. **screen** — canonical `<screen>.png` ↔ best-ranked current shot for that screen (newest wins ties).

Subject baselines are never used as a generic fallback; uncaptured ones are listed under
"Subject Baselines Not Captured (info)" instead of "Missing in Current".

`--baseline-set <name>` (gf-verify `-BaselineSet`) layers `Screenshots/baseline/<name>/*.png` over the root
for context-dependent screens, e.g. `midgame/missions.png`. See `Screenshots/baseline/README.md`.

Masks: `masks/<baseline-stem>.json` is tried before `masks/<screen>.json`; `"extends": "battle"` inherits
the parent mask's `ignoreRects` (and unset threshold / maxDiffPercent).

`gf-verify -FailOnDiff` passes `--fail-on-diff` and turns any FAIL into `ok=false`; the summary JSON
records `visualDiff.compared/passed/failed/failures`.

## Bootstrap baselines

```powershell
# subject baselines from a run (quest-*/battle-*), no canonical screens
.\Tools\gf-visual-diff\bootstrap-baselines.ps1 -SourceDir Screenshots/midgame-ch56 -Subjects -Screens none
# one canonical screen into a set folder
.\Tools\gf-visual-diff\bootstrap-baselines.ps1 -SourceDir Screenshots/midgame-ch56 -Set midgame -Screens missions
```

```powershell
.\Tools\gf-visual-diff\bootstrap-baselines.ps1 -SourceDir Screenshots/tooling
```

## Via gf-verify

```powershell
.\Tools\gf-verify.ps1 -Scenes @(
  "battle:enc_prologue_sweep",
  "screen:formation",
  "screen:explore",
  "screen:missions",
  "screen:mainmenu",
  "screen:battle_report"
) -Label tooling -VisualDiff
```
