# Visual Regression Report: `art-pass`

- **Timestamp:** 2026-11-15T20:02:34.386Z
- **Baseline Dir:** `Screenshots/baseline`
- **Current Dir:** `Screenshots/art-pass`
- **Output Dir:** `Screenshots/diff/art-pass`
- **Masks Dir:** `Tools/gf-visual-diff/masks`
- **Default Threshold:** `0.1` | **Default Max Diff %:** `0.5%`
- **Summary:** 5 passed, 1 failed, 0 size mismatch, 4 missing in current, 3 unmatched in current

## Comparisons

| Screen | Baseline | Current | Size | Threshold | Masked | Diff Pixels | Diff % | Max % | Status | Diff Image |
| --- | --- | --- | --- | --- | --- | ---: | ---: | ---: | --- | --- |
| `battle` | `battle-enc_prologue_sweep.png` | `01-battle-enc_prologue_sweep.png` | 1600x900 | 0.1 | 18.12% | 0 | 0.0000% | 1% | **PASS** | [`battle-diff.png`](./battle-diff.png) |
| `battle` | `battle.png` | `after-battle.png` | 1600x900 | 0.1 | 18.12% | 751945 | 63.7771% | 1% | **FAIL** | [`battle-diff.png`](./battle-diff.png) |
| `cards` | `cards.png` | `03-screen-formation.png` | 1600x900 | 0.1 | 0.00% | 1295 | 0.0899% | 1% | **PASS** | [`cards-diff.png`](./cards-diff.png) |
| `explore` | `explore.png` | `04-screen-explore.png` | 1600x900 | 0.12 | 53.33% | 7959 | 1.1844% | 2% | **PASS** | [`explore-diff.png`](./explore-diff.png) |
| `explore` | `screen-explore.png` | `after-explore.png` | 1600x900 | 0.12 | 53.33% | 0 | 0.0000% | 2% | **PASS** | [`explore-diff.png`](./explore-diff.png) |
| `cards` | `screen-formation.png` | `after-formation.png` | 1600x900 | 0.1 | 0.00% | 0 | 0.0000% | 1% | **PASS** | [`cards-diff.png`](./cards-diff.png) |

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

### `explore` (`explore.json`)
Ignore animated star map filler; keep POI/chrome.

- `[80, 120, 1200x640]` — Procedural starfield / map glitter

## Missing in Current

- `mainmenu.png` (screen: `mainmenu`)
- `missions.png` (screen: `missions`)
- `screen-inventory.png` (screen: `screen-inventory`)
- `settlement.png` (screen: `settlement`)

## Unmatched in Current

- `_rembg_test.png` (classified as: `_rembg_test`)
- `02-screen-inventory.png` (classified as: `inventory`)
- `after-inventory.png` (classified as: `after-inventory`)

