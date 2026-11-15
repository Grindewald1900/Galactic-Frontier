---
name: gf-unity-ugui
description: >-
  Galactic Frontier Unity C# and uGUI workflow: prefer unity CLI + gf commands,
  change numbers via Domain rules/tests/simulators first, run visual diff after
  UI changes, use GfUiMotion/GfUiEffect/GfUiVfx and gf-comfy for polish.
---

# GF Unity / uGUI

## Prefer CLI

Use open Editor + `unity` CLI (`unity-cli` skill) and `gf` (`gf-cli-debug`). Do not start Unity MCP.

## Change order

1. **Numbers / rules** → Domain `*Rules` + EditMode tests + `gf validate_*` / `simulate_*`.
2. **UI** → Nexus theme/factory; motion/effects via `GfUiMotion`, `GfUiEffect`, `GfUiVfx`.
3. **Verify** → recompile → EditMode → `gf-verify.ps1` shots → **`-VisualDiff` after UI changes**.

## Visual diff rule

Any layout / theme / card chrome / menu change must re-capture 1600×900 shots and compare to `Screenshots/baseline/` (`Tools/gf-visual-diff`).

## Art

Style: `Documentation/zh-CN/art/style-guide.md`. Generate: `Tools/gf-comfy` (offline → dry-run). Log sources in `Assets/Art/Placeholder/SOURCES.md`.
