# Visual Regression Report: `feel-pass`

- **Timestamp:** 2026-11-15T20:13:23.716Z
- **Baseline Dir:** `Screenshots/baseline`
- **Current Dir:** `Screenshots/feel-pass`
- **Output Dir:** `Screenshots/diff/feel-pass`
- **Masks Dir:** `Tools/gf-visual-diff/masks`
- **Default Threshold:** `0.1` | **Default Max Diff %:** `0.5%`
- **Summary:** 4 passed, 0 failed, 0 size mismatch, 6 missing in current, 0 unmatched in current

## Comparisons

| Screen | Baseline | Current | Size | Threshold | Masked | Diff Pixels | Diff % | Max % | Status | Diff Image |
| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | --- | --- |
| `battle` | `battle-enc_prologue_sweep.png` | `01-battle-enc_prologue_sweep.png` | 1600x900 | 0.1 | 18.12% | 2257 | 0.1914% | 1% | **PASS** | [`battle-diff.png`](./battle-diff.png) |
| `cards` | `cards.png` | `02-screen-formation.png` | 1600x900 | 0.1 | 0.00% | 749 | 0.0520% | 1% | **PASS** | [`cards-diff.png`](./cards-diff.png) |
| `mainmenu` | `mainmenu.png` | `05-screen-mainmenu.png` | 1600x900 | 0.12 | 75.89% | 0 | 0.0000% | 2.5% | **PASS** | [`mainmenu-diff.png`](./mainmenu-diff.png) |
| `missions` | `missions.png` | `04-screen-missions.png` | 1600x900 | 0.1 | 0.00% | 599 | 0.0416% | 1% | **PASS** | [`missions-diff.png`](./missions-diff.png) |

## Applied Masks

### `battle` (`battle.json`)
Sample mask for battle screen (1600x900). Ignores dynamic bottom HP bars and right-side live combat log while keeping arena, ship, character cards, and top HUD verified.

- `[0, 842, 1410x58]` — Bottom ally/enemy HP bars and status footer
- `[1310, 140, 280x640]` — Live battle log panel whose entries vary per combat tick

### `mainmenu` (`mainmenu.json`)
Ignore upper/side starfield; keep brand + menu button column compared.

- `[0, 0, 1600x140]` — Top starfield band
- `[0, 140, 520x620]` — Left starfield beside brand/menu
- `[1080, 140, 520x620]` — Right starfield beside menu column
- `[0, 760, 1600x140]` — Bottom starfield band

## Missing in Current

- `battle.png` (screen: `battle`)
- `explore.png` (screen: `explore`)
- `screen-explore.png` (screen: `explore`)
- `screen-formation.png` (screen: `cards`)
- `screen-inventory.png` (screen: `screen-inventory`)
- `settlement.png` (screen: `settlement`)

