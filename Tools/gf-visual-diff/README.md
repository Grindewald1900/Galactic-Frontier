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

## Bootstrap baselines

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
