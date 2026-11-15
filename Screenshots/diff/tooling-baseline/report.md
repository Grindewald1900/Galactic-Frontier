# Visual Regression Report: `tooling-baseline`

- **Timestamp:** 2026-11-15T18:19:29.865Z
- **Baseline Dir:** `Screenshots/baseline`
- **Current Dir:** `Screenshots/tooling-baseline`
- **Output Dir:** `Screenshots/diff/tooling-baseline`
- **Masks Dir:** `Tools/gf-visual-diff/masks`
- **Default Threshold:** `0.1` | **Default Max Diff %:** `0.5%`
- **Summary:** 6 passed, 0 failed, 0 size mismatch, 0 missing in current, 0 unmatched in current

## Comparisons

| Screen | Baseline | Current | Size | Threshold | Masked | Diff Pixels | Diff % | Max % | Status | Diff Image |
| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | --- | --- |
| `battle` | `battle.png` | `01-battle-enc_prologue_sweep.png` | 1600x900 | 0.1 | 18.12% | 0 | 0.0000% | 1% | **PASS** | [`battle-diff.png`](./battle-diff.png) |
| `cards` | `cards.png` | `02-screen-formation.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`cards-diff.png`](./cards-diff.png) |
| `explore` | `explore.png` | `03-screen-explore.png` | 1600x900 | 0.12 | 53.33% | 0 | 0.0000% | 2% | **PASS** | [`explore-diff.png`](./explore-diff.png) |
| `mainmenu` | `mainmenu.png` | `05-screen-mainmenu.png` | 1600x900 | 0.12 | 75.89% | 0 | 0.0000% | 2.5% | **PASS** | [`mainmenu-diff.png`](./mainmenu-diff.png) |
| `missions` | `missions.png` | `04-screen-missions.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`missions-diff.png`](./missions-diff.png) |
| `settlement` | `settlement.png` | `06-screen-battle_report.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1.5% | **PASS** | [`settlement-diff.png`](./settlement-diff.png) |

## Applied Masks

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

