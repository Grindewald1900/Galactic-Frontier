# Visual Regression Report: `ui-polish1`

- **Timestamp:** 2026-11-16T04:09:48.281Z
- **Baseline Dir:** `Screenshots/baseline`
- **Current Dir:** `Screenshots/ui-polish1`
- **Output Dir:** `Screenshots/diff/ui-polish1`
- **Masks Dir:** `Tools/gf-visual-diff/masks`
- **Baseline Sets:** _(root only)_
- **Default Threshold:** `0.1` | **Default Max Diff %:** `0.5%`
- **Summary:** 3 passed, 2 failed, 0 size mismatch, 7 missing in current, 1 unmatched in current

## Comparisons

| Screen | Baseline | Current | Size | Threshold | Masked | Diff Pixels | Diff % | Max % | Status | Diff Image |
| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | --- | --- |
| `battle-enc_mid_static` | `battle-enc_mid_static.png` | `03-battle-enc_mid_static.png` | 1600x900 | 0.2 | 18.12% | 68002 | 5.7677% | 6% | **PASS** | [`battle-enc_mid_static-diff.png`](./battle-enc_mid_static-diff.png) |
| `battle-enc_prologue_sweep` | `battle-enc_prologue_sweep.png` | `02-battle-enc_prologue_sweep.png` | 1600x900 | 0.1 | 18.12% | 61363 | 5.2046% | 1% | **FAIL** | [`battle-enc_prologue_sweep-diff.png`](./battle-enc_prologue_sweep-diff.png) |
| `quest-ch5_static_clear` | `quest-ch5_static_clear.png` | `01-quest-ch5_static_clear.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`quest-ch5_static_clear-diff.png`](./quest-ch5_static_clear-diff.png) |
| `cards` | `cards.png` | `05-screen-cards.png` | 1600x900 | 0.1 | 0.00% | 244124 | 16.9531% | 1% | **FAIL** | [`cards-diff.png`](./cards-diff.png) |
| `cards` | `screen-formation.png` | `06-screen-formation.png` | 1600x900 | 0.1 | 0.00% | 13220 | 0.9181% | 1% | **PASS** | [`screen-formation-diff.png`](./screen-formation-diff.png) |

## Applied Masks

### `battle-enc_mid_static` (`battle-enc_mid_static.json`)
Ch5-6 subject baseline battle-enc_mid_static: inherits battle.json ignore rects; looser color threshold for hit VFX and sub-pixel card motion on hand-made card art. Captures are taken mid-combat (run-to-run noise 0.2-3.8% at threshold 0.2); a content or layout swap measures 60%+.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `battle-enc_prologue_sweep` (`battle.json`)
Sample mask for battle screen (1600x900). Ignores dynamic bottom HP bars and right-side live combat log while keeping arena, ship, character cards, and top HUD verified.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

## Missing in Current

- `battle.png` (screen: `battle`)
- `explore.png` (screen: `explore`)
- `mainmenu.png` (screen: `mainmenu`)
- `missions.png` (screen: `missions`)
- `screen-explore.png` (screen: `explore`)
- `screen-inventory.png` (screen: `screen-inventory`)
- `settlement.png` (screen: `settlement`)

## Subject Baselines Not Captured (info)

`battle-enc_mid_echo.png`, `battle-enc_mid_overcharge.png`, `battle-enc_mid_patrol.png`, `battle-enc_mid_signal.png`, `quest-ch5_ration_prep.png`, `quest-ch6_overcharge_clear.png`, `quest-ch6_second_signal.png`

## Unmatched in Current

- `04-screen-characters.png` (classified as: `characters`)

