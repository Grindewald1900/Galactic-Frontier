---
name: gf-cli-debug
description: >-
  Drives Galactic Frontier sandbox debug via unity CLI command group gf
  (query_quest, new_player, jump_quest, jump_battle, set_deck_slot,
  grant_resource, set_stage, open_screen, capture_screen,   validate_quests,
  validate_economy, validate_locales, validate_icons, simulate_economy, simulate_battle, validate_map,
  report_map) and Tools/gf-verify.ps1 / Tools/gf-map-report.ps1.
  Midgame story displayIds: CH-11…CH-22 (Ch4–6 complete).
  Use when verifying playmode, capturing P0 screenshots, jumping quests/battles,
  or sandboxing a new player without Unity MCP.
---

# GF CLI Debug

**Do not start a new Editor or Unity MCP.** Use the open Editor + `unity` CLI.

## Full docs

Read [Documentation/zh-CN/tools/gf-cli-debug.md](../../../Documentation/zh-CN/tools/gf-cli-debug.md).

## Quick path

```powershell
$env:UNITY_PROJECT_PATH = "<project>"
unity status --until-ready --project-path $env:UNITY_PROJECT_PATH
unity command gf --help
.\Tools\gf-verify.ps1 -Scenes quest:CH-08,screen:missions -Label verify
```

Commands: `unity command gf <name>` — logic lives in `GfDebugSession` / `GfDebugScreens`; MCP tools stay separate.

`gf open_screen` / `capture_screen` screen-id `mainmenu`（别名 main/menu）：进主菜单，无需沙盒存档。

`gf capture_screen --screen-id battle`：已在战斗中则就地截图；否则 `--encounter-id`（可选）进入指定遭遇，默认序章。

`gf jump_battle`：可链式跳转；已在 BattleScene 时先停甲板再 `LaunchEncounter`。中后期残局 `enc_mid_static` / `enc_mid_signal` 默认挂 `sec01_frontier_boss`。`gf simulate_battle` 空 encounter 含这两场。

Map overview (EditMode-safe):

```powershell
unity command gf validate_map --seed 42
unity command gf report_map --seed 42 --size 900
.\Tools\gf-map-report.ps1 -Seed 42 -Label map-levels
```

Play Mode: always `editor set_auto_tick` + `editor.playmode set_run_in_background` before start; wait for `Time.frameCount` change before trusting shots.

## Turnaround drafts (SD WebUI)

`Tools/gf-sdwebui/run.ps1 gen <id...> --seeds N` → `K:\Galactic Frontier\Drafts\<id>\` (needs WebUI `--api`; frees ComfyUI first; never writes Assets/). Data: `characters.json`; recipe: `config.json`; doc: `Documentation/zh-CN/tools/gf-sdwebui.md`.

Card portraits: `run.ps1 fronts --all` (front-view check) → `cutout <id>` → `picks --all --out <prefix>` → `install <id> --pick s<seed> [--dry-run]` (only after the owner picks; writes Resources/Images/Cards/Characters + .meta + Assets/Art/CardPortraits/SOURCES.md, verifies import settings in the open editor).

## Visual regression (required after UI changes)

After layout / theme / card chrome / menu changes, capture fixed 1600×900 shots and compare:

```powershell
.\Tools\gf-verify.ps1 -Scenes @(
  "battle:enc_prologue_sweep",
  "screen:formation",
  "screen:explore",
  "screen:missions",
  "screen:mainmenu",
  "screen:battle_report"
) -Label ui-check -VisualDiff
```

Tool: `Tools/gf-visual-diff` (pixelmatch ISC; `npm install` once in that folder). Baselines: `Screenshots/baseline/`. Masks for starfield/particles: `Tools/gf-visual-diff/masks/`.

Feel-pass themes: `Galactic Frontier/UI/Ensure Feedback|Visual|Motion Theme Asset` → `Resources/Ui/GfUi*Theme`; vocabulary in `Documentation/zh-CN/ui/feedback-vocabulary.md`.
