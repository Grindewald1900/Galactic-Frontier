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

Dynamic regions (starfield, particles, live logs) are masked in `Tools/gf-visual-diff/masks/`.
