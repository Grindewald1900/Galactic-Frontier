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

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_guard_drone_armored_visor_s42101.png` (2026-11-15 18:27 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42101`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy guard drone, armored visor
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_hunter_scout_lean_predatory_face_s42102.png` (2026-11-15 18:27 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42102`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy hunter scout, lean predatory face
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_raider_pirate_scarred_cheek_s42103.png` (2026-11-15 18:27 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42103`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy raider pirate, scarred cheek
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_support_medic_drone_soft_cyan_glow_s42104.png` (2026-11-15 18:27 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42104`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy support medic drone, soft cyan glow
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_boss_capital_captain_commanding_stare_s42105.png` (2026-11-15 18:28 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42105`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy boss capital captain, commanding stare
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_static_field_warden_crackling_helm_s42106.png` (2026-11-15 18:28 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42106`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy static field warden, crackling helm
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_signal_jammer_operator_headset_antenna_s42107.png` (2026-11-15 18:28 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42107`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy signal jammer operator, headset antenna
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_abyss_edge_sentinel_deep_purple_accents_s42108.png` (2026-11-15 18:28 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42108`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy abyss edge sentinel, deep purple accents
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_frontier_brigand_ragged_cloak_s42109.png` (2026-11-15 18:28 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42109`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy frontier brigand, ragged cloak
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mining_claim_enforcer_industrial_mask_s42110.png` (2026-11-15 18:29 UTC)
- type: `portrait`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `42110`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, enemy mining claim enforcer, industrial mask
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_scrap_metal_pile_icon_s42201.png` (2026-11-15 18:29 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42201`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, scrap metal pile icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_iron_ore_chunk_icon_s42202.png` (2026-11-15 18:29 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42202`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, iron ore chunk icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_crystal_shard_icon_s42203.png` (2026-11-15 18:29 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42203`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, crystal shard icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_organic_biomass_pod_icon_s42204.png` (2026-11-15 18:29 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42204`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, organic biomass pod icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_energy_cell_icon_s42205.png` (2026-11-15 18:34 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42205`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, energy cell icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_alloy_ingot_icon_s42206.png` (2026-11-15 18:34 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42206`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, alloy ingot icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_repair_parts_kit_icon_s42207.png` (2026-11-15 18:34 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42207`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, repair parts kit icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_nav_shard_fragment_icon_s42208.png` (2026-11-15 18:34 UTC)
- type: `icon`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `42208`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, nav shard fragment icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/compare_icon_illustrious_s43001.png` (2026-11-15 18:59 UTC)
- type: `icon`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/icon_api.json`
- seed: `43001`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, compare scrap metal crate icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/compare_icon_z_image_s43001.png` (2026-11-15 19:00 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `43001`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, compare scrap metal crate icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/background/compare_bg_z_image_s43002.png` (2026-11-15 19:01 UTC)
- type: `background`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_background_api.json`
- seed: `43002`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, compare outer belt deep navy starfield with distant station silhouette
- negative: busy UI, watermark, high noise, overexposed

### Generated `Assets/Art/Placeholder/Generated/background/compare_bg_illustrious_s43002.png` (2026-11-15 19:02 UTC)
- type: `background`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/background_api.json`
- seed: `43002`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, compare outer belt deep navy starfield with distant station silhouette
- negative: busy UI, watermark, high noise, overexposed

### art-pass rembg reprocess (2026-11-15 19:03 UTC)
- Applied `rembg` to previous tooling batch: 10 portraits + 8 icons under `Generated/`.
- Re-copied role portraits to `enemy_guard/hunter/raider/support/boss` (Art + Resources + Cards/Characters).
- Re-copied icons to `res_scrap/iron/crystal/organic/energy/alloy/parts/nav_shard`.
- rembg version: 2.0.69 (MIT).

### Model compare samples (2026-11-15 19:03 UTC)
- `Generated/icon/compare_icon_illustrious_s43001.png` vs `compare_icon_z_image_s43001.png` (seed 43001) → **default icon = z_image**
- `Generated/background/compare_bg_z_image_s43002.png` vs `compare_bg_illustrious_s43002.png` (seed 43002) → **default background = z_image**
- Portraits/card-art remain **illustrious** (anime style-guide fit).
