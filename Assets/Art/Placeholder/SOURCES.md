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

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_scrap_s44001.png` (2026-11-15 19:05 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44001`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, twisted scrap metal hull fragments pile
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_iron_s44002.png` (2026-11-15 19:06 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44002`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, dense iron ore chunk with rusty metallic facets
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_crystal_s44003.png` (2026-11-15 19:07 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44003`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, refractive cyan crystal sand shard cluster
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_organic_s44004.png` (2026-11-15 19:08 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44004`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, green fungal biomass mat pod
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_energy_s44005.png` (2026-11-15 19:09 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44005`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, compact glowing energy cell cylinder cyan gold
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_biofiber_s44006.png` (2026-11-15 19:10 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44006`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, coiled green biofiber strands spool
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_nav_shard_s44007.png` (2026-11-15 19:11 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44007`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, fractured purple nav mesh crystal fragment
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_alloy_s44008.png` (2026-11-15 19:12 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44008`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, stamped alloy plate panel with rivets
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_parts_s44009.png` (2026-11-15 19:13 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44009`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, repair fasteners bolts seals parts kit
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_ingot_s44010.png` (2026-11-15 19:14 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44010`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, refined metal ingot bar gold accents
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_core_s44011.png` (2026-11-15 19:14 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44011`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, charged crystal energy core orb cyan glow
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_mesh_s44012.png` (2026-11-15 19:15 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44012`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, woven synth mesh fabric square green cyan
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_frame_s44013.png` (2026-11-15 19:17 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44013`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, rigid armor frame chassis silhouette
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_coil_s44014.png` (2026-11-15 19:18 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44014`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, wound reactor coil copper cyan energy
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_thread_s44015.png` (2026-11-15 19:18 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44015`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, spool of ultra-fine nano thread purple
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_repair_s44016.png` (2026-11-15 19:19 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44016`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, field repair kit case with tools
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_ration_s44017.png` (2026-11-15 19:20 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44017`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, compressed field ration pack bar
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_ticket_s44018.png` (2026-11-15 19:21 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44018`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, recruit voucher ticket gold seal
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_res_credits_s44019.png` (2026-11-15 19:22 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44019`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, frontier credit chip gold hexagon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_pulse_rifle_s44020.png` (2026-11-15 19:23 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44020`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, sci-fi pulse energy rifle weapon icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_plasma_blade_s44021.png` (2026-11-15 19:24 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44021`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, plasma edged short blade weapon icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_composite_armor_s44022.png` (2026-11-15 19:24 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44022`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, composite armor chest plate icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_shield_vest_s44023.png` (2026-11-15 19:25 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44023`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, personal shield vest with cyan barrier
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_scope_s44024.png` (2026-11-15 19:26 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44024`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, combat optic scope accessory icon
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_gather_drill_s44025.png` (2026-11-15 19:27 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44025`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, handheld mining gather drill tool
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_energy_pack_s44026.png` (2026-11-15 19:28 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44026`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, portable energy pack backpack cells
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_eq_synth_cloak_s44027.png` (2026-11-15 19:29 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44027`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, adaptive synth cloak fabric hood
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_fac_armor_s44028.png` (2026-11-15 19:29 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44028`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, workshop armor bay module crate
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_fac_reactor_s44029.png` (2026-11-15 19:30 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44029`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, workshop reactor bay module core
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_fac_cargo_s44030.png` (2026-11-15 19:31 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44030`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, workshop cargo bay hold module
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_fac_synth_s44031.png` (2026-11-15 19:32 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44031`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, workshop synth loom bay module
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/icon/icon_item_generic_s44032.png` (2026-11-15 19:33 UTC)
- type: `icon`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_icon_api.json`
- seed: `44032`
- rembg: `True`
- prompt: flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background, generic cargo crate icon slate
- negative: blurry, photo, noisy, cluttered, text watermark, low contrast, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_guard_s45001.png` (2026-11-15 19:35 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45001`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, frontier guard drone armored navy-blue visor gold bureau crest rim light, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_hunter_s45002.png` (2026-11-15 19:35 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45002`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, lean hunter scout predatory visor cyan edge light, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_raider_s45003.png` (2026-11-15 19:35 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45003`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, rift syndicate raider pirate scarred cheek purple accents, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_support_s45004.png` (2026-11-15 19:36 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45004`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, support medic drone soft cyan glow headset, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_boss_s45005.png` (2026-11-15 19:36 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45005`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, capital captain boss commanding stare gold rim light armored collar, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_outer_guard_s45011.png` (2026-11-15 19:36 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45011`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, outer belt escort guard deep navy armor gold accents, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_outer_raider_s45012.png` (2026-11-15 19:36 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45012`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, outer belt lane raider scavenger helm, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mining_guard_s45021.png` (2026-11-15 19:37 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45021`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, mining spur industrial drill barge enforcer mask ore dust, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mining_raider_s45022.png` (2026-11-15 19:37 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45022`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, mining spur ore spotter industrial goggles amber light, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_convoy_hunter_s45031.png` (2026-11-15 19:37 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45031`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, convoy lane escort breaker hunter sharp helm cyan, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_convoy_raider_s45032.png` (2026-11-15 19:37 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45032`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, convoy jam picket operator headset antenna, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_rift_raider_s45041.png` (2026-11-15 19:37 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45041`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, quantum rift warden purple phase accents visor, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### art-pass catalog icons (2026-11-15 19:38 UTC)
- Engine: z_image_turbo_bf16 + qwen_3_4b + ae (workflow z_image_icon_api.json)
- 32 icons `icon_*_s44001–44032` installed to Art/Placeholder + Resources/Images/Placeholder
- Manifest: Tools/gf-comfy/batch_icons.json
- Production lines no longer use Steel/Reactor/Synth legacy icon keys

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_rift_hunter_s45042.png` (2026-11-15 19:38 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45042`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, quantum rift mirror blade hunter purple edge light, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_abyss_guard_s45051.png` (2026-11-15 19:38 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45051`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, abyssal edge host shepherd deep purple bio armor, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_abyss_striker_s45052.png` (2026-11-15 19:38 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45052`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, abyssal leech chorus striker dark purple glow eyes, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_anchor_guard_s45061.png` (2026-11-15 19:38 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45061`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, frontier anchor entropy veil guardian gold cyan rim, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_anchor_boss_s45062.png` (2026-11-15 19:39 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45062`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, frontier anchor core captain commanding gold nexus crest, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mid_static_s45071.png` (2026-11-15 19:39 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45071`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, midgame static field warden crackling helm cyan sparks, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mid_signal_s45072.png` (2026-11-15 19:39 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45072`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, midgame signal jammer operator antenna headset purple cyan, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### art-pass enemy portraits (2026-11-15 19:45 UTC)
- Engine: Illustrious-XL-v1.1 + rembg (portrait_api.json)
- 19 faction/role plates `portrait_enemy_*_s45001–45072` → Art + Resources Placeholder + Cards/Characters
- Manifest: Tools/gf-comfy/batch_portraits.json
- Wired via EnemyPortraitRules / EncounterPartyBuilder

### Generated `Assets/Art/Placeholder/Generated/card-art/card-art_card_attack_s46001.png` (2026-11-15 19:46 UTC)
- type: `card-art`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/card_art_api.json`
- seed: `46001`
- rembg: `False`
- prompt: vertical card illustration, sci-fi anime, subject upper half, dark lower half for UI overlay, galactic frontier, attack archetype warrior with pulse rifle upper half, dark navy lower half empty for card text, gold cyan accents
- negative: watermark, low contrast, text UI, cropped face

### Generated `Assets/Art/Placeholder/Generated/card-art/card-art_card_defense_s46002.png` (2026-11-15 19:46 UTC)
- type: `card-art`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/card_art_api.json`
- seed: `46002`
- rembg: `False`
- prompt: vertical card illustration, sci-fi anime, subject upper half, dark lower half for UI overlay, galactic frontier, defense archetype armored guard with shield vest upper half, dark navy lower half empty for card text
- negative: watermark, low contrast, text UI, cropped face

### Generated `Assets/Art/Placeholder/Generated/card-art/card-art_card_skill_s46003.png` (2026-11-15 19:46 UTC)
- type: `card-art`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/card_art_api.json`
- seed: `46003`
- rembg: `False`
- prompt: vertical card illustration, sci-fi anime, subject upper half, dark lower half for UI overlay, galactic frontier, skill archetype magician caster with energy glyphs upper half, dark navy lower half empty for card text, cyan glow
- negative: watermark, low contrast, text UI, cropped face

### Generated `Assets/Art/Placeholder/Generated/card-art/card-art_card_tech_s46004.png` (2026-11-15 19:47 UTC)
- type: `card-art`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/card_art_api.json`
- seed: `46004`
- rembg: `False`
- prompt: vertical card illustration, sci-fi anime, subject upper half, dark lower half for UI overlay, galactic frontier, tech archetype mechanician engineer with coil tools upper half, dark navy lower half empty for card text, gold accents
- negative: watermark, low contrast, text UI, cropped face

### Generated `Assets/Art/Placeholder/Generated/background/background_bg_outer_s47001.png` (2026-11-15 19:48 UTC)
- type: `background`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_background_api.json`
- seed: `47001`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, outer belt frontier haven deep navy starfield distant wreck silhouettes gold cyan stars right side, center dark for UI
- negative: busy UI, watermark, high noise, overexposed

### Generated `Assets/Art/Placeholder/Generated/background/background_bg_mining_s47002.png` (2026-11-15 19:49 UTC)
- type: `background`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_background_api.json`
- seed: `47002`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, mining spur asteroid belt ore veins amber dust nebula deep navy, center left dark for UI
- negative: busy UI, watermark, high noise, overexposed

### Generated `Assets/Art/Placeholder/Generated/background/background_bg_convoy_s47003.png` (2026-11-15 19:50 UTC)
- type: `background`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_background_api.json`
- seed: `47003`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, convoy trade lane with faint ship lights deep navy cyan trails, center dark for UI
- negative: busy UI, watermark, high noise, overexposed

### Generated `Assets/Art/Placeholder/Generated/background/background_bg_rift_s47004.png` (2026-11-15 19:51 UTC)
- type: `background`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_background_api.json`
- seed: `47004`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, quantum rift purple phase tear in space deep navy, rift glow on right, center dark for UI
- negative: busy UI, watermark, high noise, overexposed

### Generated `Assets/Art/Placeholder/Generated/background/background_bg_abyss_s47005.png` (2026-11-15 19:52 UTC)
- type: `background`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_background_api.json`
- seed: `47005`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, abyssal edge dark purple void fog deep navy, sparse gold stars upper right, center dark for UI
- negative: busy UI, watermark, high noise, overexposed

### Generated `Assets/Art/Placeholder/Generated/background/background_bg_anchor_s47006.png` (2026-11-15 19:53 UTC)
- type: `background`
- engine: `z_image`
- model: `z_image_turbo_bf16.safetensors`
- workflow: `Tools/gf-comfy/workflows/z_image_background_api.json`
- seed: `47006`
- rembg: `False`
- prompt: cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier, frontier anchor beacon megastructure silhouette deep navy gold cyan rim light right, center dark for UI
- negative: busy UI, watermark, high noise, overexposed

### art-pass card-art (2026-11-15 19:56 UTC)
- Engine: Illustrious-XL-v1.1 (card_art_api.json)
- 4 plates card_attack/defense/skill/tech → Images/Cards/Art/
- Wired via CardArtRules into Card.SetImage / NexusCardVisual

### art-pass region backgrounds (2026-11-15 19:56 UTC)
- Engine: z_image_turbo (z_image_background_api.json)
- bg_outer/mining/convoy/rift/abyss/anchor → Images/Placeholder/
- Wired via RegionBackgroundRules into ExploreScreen + BattleChrome

### art-pass verify shots (2026-11-15 20:02 UTC)
- Screenshots/art-pass/01-battle, 02-inventory, 03-formation, 04-explore (1600x900)
- Baselines refreshed under Screenshots/baseline/
- Importer: PlaceholderIconImporter now covers Cards/Characters, Cards/Art, bg_* plates

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mid_overcharge_s45081.png` (2026-11-15 20:26 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45081`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, industrial overcharge raider crackling orange energy helm amber sparks, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mid_echo_s45082.png` (2026-11-15 20:26 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45082`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, signal echo scout lean antenna visor purple cyan pulse, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### Generated `Assets/Art/Placeholder/Generated/portrait/portrait_enemy_mid_patrol_s45083.png` (2026-11-15 20:26 UTC)
- type: `portrait`
- engine: `checkpoint`
- model: `Illustrious-XL-v1.1.safetensors`
- workflow: `Tools/gf-comfy/workflows/portrait_api.json`
- seed: `45083`
- rembg: `True`
- prompt: anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background, workshop patrol guard navy industrial helm gold rim light, head and shoulders
- negative: full body cropped badly, extra limbs, blurry face, watermark, busy background

### art-pass rollback: card-art plates removed (2026-11-15)
- Removed the 4 AI card-art plates (card_attack/defense/skill/tech, seeds 46001-46004) from `Art/Placeholder/`, `Generated/card-art/` and `Resources/Images/Cards/Art/`. They are recoverable from commit `ce3e9d1`. Their generation entries above are kept as history only.
- `Card.SetImage` and `NexusCardVisual` use the hand-made `Images/Cards/Background/Tier*_Default.png` card backgrounds again, with no archetype override.
- `PlaceholderIconImporter` no longer touches hand-made portraits in `Images/Cards/Characters`. It only manages the generated `enemy_*` portraits there (Single, max 1024). Hand-made portraits such as Asra_01, Sernia_01, Magki_01, Ibalon_01 and Luna keep their own import settings (max 2048).
- gf-comfy portraits now default to `rembg: false`, because u2net left semi-transparent ghosting on dark enemy portraits.