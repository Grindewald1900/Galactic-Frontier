# Visual regression baselines

Canonical PNGs for `Tools/gf-visual-diff` (fixed **1600×900**).

| File | Screen |
| --- | --- |
| `battle.png` | BattleScene |
| `cards.png` | Formation / deck |
| `explore.png` | Star map |
| `missions.png` | Missions / quest |
| `mainmenu.png` | Main menu |
| `settlement.png` | Battle report / settlement |

Capture with `gf-verify.ps1` (or `gf capture_screen`), then `bootstrap-baselines.ps1`, or copy manually.

## Subject baselines (one quest / encounter)

`quest-<questId>.png` and `battle-<encounterId>.png` pair **only** with the gf-verify shot of the
same id (`NN-quest-<questId>.png` / `NN-battle-<encounterId>.png`). They never act as the generic
`missions.png` / `battle.png` fallback, so prologue baselines are not compared against Ch5–6 content.

| File | Content |
| --- | --- |
| `battle-enc_prologue_sweep.png` | Prologue battle |
| `quest-ch5_static_clear.png` / `quest-ch5_ration_prep.png` | Missions board, chapter 5 page (CH-16 / CH-18) |
| `quest-ch6_overcharge_clear.png` / `quest-ch6_second_signal.png` | Missions board, chapter 6 page (CH-20 / CH-22) |
| `battle-enc_mid_patrol.png` … `battle-enc_mid_signal.png` | Ch5–6 battles (patrol, static, overcharge, echo, signal); masks `Tools/gf-visual-diff/masks/battle-enc_mid_*.json` |

## Baseline sets

`<set>/<screen>.png` overrides the root PNG of the same name when a run passes
`gf-verify -BaselineSet <set>` (compare `--baseline-set <set>`). Root PNGs stay the fallback.

| Set | File | Content |
| --- | --- | --- |
| `midgame/` | `missions.png` | `screen:missions` after jumping to CH-22 (chapter 6 page + chapter chips) |

Ch5–6 run (all compare against midgame baselines; prologue baselines untouched):

```powershell
.\Tools\gf-verify.ps1 -Scenes @(
  "quest:CH-16","quest:CH-18","quest:CH-20","quest:CH-22","screen:missions",
  "battle:enc_mid_patrol","battle:enc_mid_static","battle:enc_mid_overcharge",
  "battle:enc_mid_echo","battle:enc_mid_signal"
) -Label midgame-ch56 -VisualDiff -BaselineSet midgame -FailOnDiff
```

Refresh (only after an intended change; existing files are kept unless `-Force`):

```powershell
.\Tools\gf-visual-diff\bootstrap-baselines.ps1 -SourceDir Screenshots/<label> -Subjects -Screens none
.\Tools\gf-visual-diff\bootstrap-baselines.ps1 -SourceDir Screenshots/<label> -Set midgame -Screens missions
```

Dynamic regions (starfield, particles, live logs) are masked in `Tools/gf-visual-diff/masks/`.
