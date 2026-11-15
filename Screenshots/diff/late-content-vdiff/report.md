# Visual Regression Report: `late-content-vdiff`

- **Timestamp:** 2026-11-15T20:33:30.094Z
- **Baseline Dir:** `Screenshots/baseline`
- **Current Dir:** `Screenshots/late-content-vdiff`
- **Output Dir:** `Screenshots/diff/late-content-vdiff`
- **Masks Dir:** `Tools/gf-visual-diff/masks`
- **Default Threshold:** `0.1` | **Default Max Diff %:** `0.5%`
- **Summary:** 3 passed, 3 failed, 0 size mismatch, 4 missing in current, 2 unmatched in current

## Comparisons

| Screen | Baseline | Current | Size | Threshold | Masked | Diff Pixels | Diff % | Max % | Status | Diff Image |
| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | --- | --- |
| `battle` | `battle-enc_prologue_sweep.png` | `03-battle-enc_mid_static.png` | 1600x900 | 0.1 | 18.12% | 51634 | 4.3794% | 1% | **FAIL** | [`battle-diff.png`](./battle-diff.png) |
| `battle` | `battle.png` | `04-battle-enc_mid_signal.png` | 1600x900 | 0.1 | 18.12% | 758932 | 64.3697% | 1% | **FAIL** | [`battle-diff.png`](./battle-diff.png) |
| `cards` | `cards.png` | `06-screen-formation.png` | 1600x900 | 0.1 | 0.00% | 8516 | 0.5914% | 1% | **PASS** | [`cards-diff.png`](./cards-diff.png) |
| `explore` | `explore.png` | `07-screen-explore.png` | 1600x900 | 0.12 | 53.33% | 988 | 0.1470% | 2% | **PASS** | [`explore-diff.png`](./explore-diff.png) |
| `mainmenu` | `mainmenu.png` | `08-screen-mainmenu.png` | 1600x900 | 0.12 | 75.89% | 0 | 0.0000% | 2.5% | **PASS** | [`mainmenu-diff.png`](./mainmenu-diff.png) |
| `missions` | `missions.png` | `05-screen-missions.png` | 1600x900 | 0.1 | 0.00% | 182873 | 12.6995% | 1% | **FAIL** | [`missions-diff.png`](./missions-diff.png) |

## Applied Masks

### `battle` (`battle.json`)
Sample mask for battle screen (1600x900). Ignores dynamic bottom HP bars and right-side live combat log while keeping arena, ship, character cards, and top HUD verified.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `battle` (`battle.json`)
Sample mask for battle screen (1600x900). Ignores dynamic bottom HP bars and right-side live combat log while keeping arena, ship, character cards, and top HUD verified.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `explore` (`explore.json`)
Ignore animated star map filler; keep POI/chrome.

- `[80, 120, 1200x640]` — Procedural starfield / map glitter

### `mainmenu` (`mainmenu.json`)
Ignore upper/side starfield; keep brand + menu button column compared.

- `[0, 0, 1600x140]` — Top starfield band
- `[0, 140, 520x620]` — Left starfield beside brand/menu
- `[1080, 140, 520x620]` — Right starfield beside menu column
- `[0, 760, 1600x140]` — Bottom starfield band

## Missing in Current

- `screen-explore.png` (screen: `explore`)
- `screen-formation.png` (screen: `cards`)
- `screen-inventory.png` (screen: `screen-inventory`)
- `settlement.png` (screen: `settlement`)

## Unmatched in Current

- `01-quest-ch5_static_clear.png` (classified as: `missions`)
- `02-quest-ch6_second_signal.png` (classified as: `missions`)

