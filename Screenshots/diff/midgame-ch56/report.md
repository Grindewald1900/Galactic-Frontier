# Visual Regression Report: `midgame-ch56`

- **Timestamp:** 2026-11-15T23:45:43.311Z
- **Baseline Dir:** `Screenshots/baseline`
- **Current Dir:** `Screenshots/midgame-ch56`
- **Output Dir:** `Screenshots/diff/midgame-ch56`
- **Masks Dir:** `Tools/gf-visual-diff/masks`
- **Baseline Sets:** `midgame`
- **Default Threshold:** `0.1` | **Default Max Diff %:** `0.5%`
- **Summary:** 10 passed, 0 failed, 0 size mismatch, 8 missing in current, 0 unmatched in current

## Comparisons

| Screen | Baseline | Current | Size | Threshold | Masked | Diff Pixels | Diff % | Max % | Status | Diff Image |
| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | --- | --- |
| `battle-enc_mid_echo` | `battle-enc_mid_echo.png` | `09-battle-enc_mid_echo.png` | 1600x900 | 0.2 | 18.12% | 45472 | 3.8568% | 6% | **PASS** | [`battle-enc_mid_echo-diff.png`](./battle-enc_mid_echo-diff.png) |
| `battle-enc_mid_overcharge` | `battle-enc_mid_overcharge.png` | `08-battle-enc_mid_overcharge.png` | 1600x900 | 0.2 | 18.12% | 24417 | 2.0710% | 6% | **PASS** | [`battle-enc_mid_overcharge-diff.png`](./battle-enc_mid_overcharge-diff.png) |
| `battle-enc_mid_patrol` | `battle-enc_mid_patrol.png` | `06-battle-enc_mid_patrol.png` | 1600x900 | 0.2 | 18.12% | 39943 | 3.3878% | 6% | **PASS** | [`battle-enc_mid_patrol-diff.png`](./battle-enc_mid_patrol-diff.png) |
| `battle-enc_mid_signal` | `battle-enc_mid_signal.png` | `10-battle-enc_mid_signal.png` | 1600x900 | 0.2 | 18.12% | 32838 | 2.7852% | 6% | **PASS** | [`battle-enc_mid_signal-diff.png`](./battle-enc_mid_signal-diff.png) |
| `battle-enc_mid_static` | `battle-enc_mid_static.png` | `07-battle-enc_mid_static.png` | 1600x900 | 0.2 | 18.12% | 52044 | 4.4142% | 6% | **PASS** | [`battle-enc_mid_static-diff.png`](./battle-enc_mid_static-diff.png) |
| `quest-ch5_ration_prep` | `quest-ch5_ration_prep.png` | `02-quest-ch5_ration_prep.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`quest-ch5_ration_prep-diff.png`](./quest-ch5_ration_prep-diff.png) |
| `quest-ch5_static_clear` | `quest-ch5_static_clear.png` | `01-quest-ch5_static_clear.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`quest-ch5_static_clear-diff.png`](./quest-ch5_static_clear-diff.png) |
| `quest-ch6_overcharge_clear` | `quest-ch6_overcharge_clear.png` | `03-quest-ch6_overcharge_clear.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`quest-ch6_overcharge_clear-diff.png`](./quest-ch6_overcharge_clear-diff.png) |
| `quest-ch6_second_signal` | `quest-ch6_second_signal.png` | `04-quest-ch6_second_signal.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`quest-ch6_second_signal-diff.png`](./quest-ch6_second_signal-diff.png) |
| `missions` | `midgame/missions.png` | `05-screen-missions.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`midgame_missions-diff.png`](./midgame_missions-diff.png) |

## Applied Masks

### `battle-enc_mid_echo` (`battle-enc_mid_echo.json`)
Ch5-6 subject baseline battle-enc_mid_echo: inherits battle.json ignore rects; looser color threshold for hit VFX and sub-pixel card motion on hand-made card art. Captures are taken mid-combat (run-to-run noise 0.2-3.8% at threshold 0.2); a content or layout swap measures 60%+.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `battle-enc_mid_overcharge` (`battle-enc_mid_overcharge.json`)
Ch5-6 subject baseline battle-enc_mid_overcharge: inherits battle.json ignore rects; looser color threshold for hit VFX and sub-pixel card motion on hand-made card art. Captures are taken mid-combat (run-to-run noise 0.2-3.8% at threshold 0.2); a content or layout swap measures 60%+.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `battle-enc_mid_patrol` (`battle-enc_mid_patrol.json`)
Ch5-6 subject baseline battle-enc_mid_patrol: inherits battle.json ignore rects; looser color threshold for hit VFX and sub-pixel card motion on hand-made card art. Captures are taken mid-combat (run-to-run noise 0.2-3.8% at threshold 0.2); a content or layout swap measures 60%+.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `battle-enc_mid_signal` (`battle-enc_mid_signal.json`)
Ch5-6 subject baseline battle-enc_mid_signal: inherits battle.json ignore rects; looser color threshold for hit VFX and sub-pixel card motion on hand-made card art. Captures are taken mid-combat (run-to-run noise 0.2-3.8% at threshold 0.2); a content or layout swap measures 60%+.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `battle-enc_mid_static` (`battle-enc_mid_static.json`)
Ch5-6 subject baseline battle-enc_mid_static: inherits battle.json ignore rects; looser color threshold for hit VFX and sub-pixel card motion on hand-made card art. Captures are taken mid-combat (run-to-run noise 0.2-3.8% at threshold 0.2); a content or layout swap measures 60%+.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

## Missing in Current

- `battle.png` (screen: `battle`)
- `cards.png` (screen: `cards`)
- `explore.png` (screen: `explore`)
- `mainmenu.png` (screen: `mainmenu`)
- `screen-explore.png` (screen: `explore`)
- `screen-formation.png` (screen: `cards`)
- `screen-inventory.png` (screen: `screen-inventory`)
- `settlement.png` (screen: `settlement`)

## Subject Baselines Not Captured (info)

`battle-enc_prologue_sweep.png`

