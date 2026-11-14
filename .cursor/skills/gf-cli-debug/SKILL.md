---
name: gf-cli-debug
description: >-
  Drives Galactic Frontier sandbox debug via unity CLI command group gf
  (query_quest, new_player, jump_quest, jump_battle, set_deck_slot,
  grant_resource, set_stage, open_screen, capture_screen, validate_quests,
  validate_economy, simulate_economy, simulate_battle) and Tools/gf-verify.ps1.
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

Play Mode: always `editor set_auto_tick` + `editor.playmode set_run_in_background` before start; wait for `Time.frameCount` change before trusting shots.
