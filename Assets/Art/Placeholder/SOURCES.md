# Placeholder Art Sources

All icons in this folder are **procedurally generated placeholders** (64×64 PNG) created for the 2026-11 UI sprint.
They are not third-party downloads; replace them with final art later.

## Naming

| Prefix | Meaning |
| --- | --- |
| `res_*` | Resources / materials / intermediates / consumables (unique per catalog item) |
| `eq_*` | Equipment placeholders (one per `eq_*` def) |
| `fac_*` | Workshop facility-module item placeholders |
| `tier_*` | Card rarity badges (E–SS) |
| `quest_*` | Quest type markers (story, onboarding, expedition, ship, loop) |
| `item_generic` | Fallback item icon |
| `ui_*` | UI feedback glyphs |
| `ui_starfield` | 1920×1080 procedural night sky for main-menu chrome (Nexus deep blue + gold/cyan stars) |
| `enemy_*` | Enemy card portraits by role (`enemy_guard` / `hunter` / `raider` / `support` / `boss`); copied to `Images/Cards/Characters/` |

Regenerate with menu **Galactic Frontier → UI → Generate Item Placeholder Icons** (`PlaceholderIconGenerator`).  
Starfield alone: **Galactic Frontier → UI → Generate Starfield Placeholder**.

Midgame additions: `res_nav_shard` (航网残片) — purple procedural tile for `mat_nav_shard`.

## Runtime path

Copies also live under `Assets/Resources/Images/Placeholder/` for `Resources.Load`.
Canonical editable copies: `Assets/Art/Placeholder/`.

## Style

Flat shapes, NexusTheme-aligned colors (gold/cyan/green/purple, slate), white outline, optional letter badge.

## Motion

Button press / reward appear use the existing project LeanTween under `Assets/LeanTween/` (MIT, already vendored). Do not add a second copy under Plugins.

Battle card hover / hit shake / damage pop / panel enter use **LitMotion** (`com.annulusgames.lit-motion` 2.0.2, MIT) via `GfUiMotion` + `Resources/Ui/GfUiMotionTheme`. See `Documentation/zh-CN/tools/third-party-licenses.md`.

Canvas VFX under `Assets/Art/Placeholder/VFX/` are procedural ParticleSystem + **ParticleEffectForUGUI** (`com.coffee.ui-particle` 4.13.1, MIT) prefabs (`vfx_play_trail_hit`, `vfx_resource_gain`). Regenerate: **Galactic Frontier → UI → Generate Canvas VFX Prefabs**.
