# gf-sdwebui

Batch **character turnaround drafts** through the A1111 / 绘世 (sd-webui-aki v4.10) API,
reproducing the hand-made recipe behind `K:\Galactic Frontier\01-Asra` / `03-Sernia`.
Chinese usage doc: `Documentation/zh-CN/tools/gf-sdwebui.md`.

```powershell
.\Tools\gf-sdwebui\run.ps1 list --group hero
.\Tools\gf-sdwebui\run.ps1 check --wait 600          # API + model/LoRA/ControlNet names
.\Tools\gf-sdwebui\run.ps1 gen cole nyx --seeds 4    # -> K:\Galactic Frontier\Drafts\<id>\
.\Tools\gf-sdwebui\run.ps1 gen --group enemy --seeds 2 --unload-after
.\Tools\gf-sdwebui\run.ps1 gen asra_repro            # reproduction check vs Asra (56).png
.\Tools\gf-sdwebui\run.ps1 gen cole --dry-run        # print payloads only
```

Requires WebUI started with `--api` (绘世启动器 → 启用 API). Before generating, the tool
POSTs ComfyUI `/free` (12 GB GPU: don't run both at full load). Drafts are never written
into `Assets/`; installing one is manual.

| File | Purpose |
| --- | --- |
| `gf_sdwebui.py` | CLI (list / check / gen / sheet / compare / overview); `gen --restore-checkpoint --retries N` |
| `config.json` | API URLs, checkpoint, VAE, negative prompt, profiles `turnaround` / `mech` (legacy sheet) / `mech_single` (single-view machines) |
| `characters.json` | id, group, profile, subject, Danbooru tags, optional seeds / prompt / overrides |
| `poses/` | OpenPose sheets (`forward_first.png` = default, matches Asra (56)) |

Output per character: `<id>_s<seed>.png` (A1111 infotext in PNG `parameters`),
`contact_sheet.jpg`, `manifest.json`.

## Licenses (models are NOT in the repo)

| Asset | Terms |
| --- | --- |
| AWPainting v1.1 (checkpoint) | Individuals may use outputs commercially; companies/organisations need written permission from the author; do not integrate the model into third-party services/platforms. |
| charturnbetalora (CharTurner beta) | Civitai metadata permits selling generated images. |
| control_v11p_sd15_openpose | ControlNet 1.1, OpenRAIL. |
| vae-ft-mse-840000-ema-pruned | Stability AI, MIT. Default VAE. |
| animevae.pt | Leaked NovelAI VAE — legally grey. Only used by `asra_repro` to reproduce old art; don't use for shipping assets. |
| `poses/*.png` | Copied from the user's local WebUI pose collection (`H:\sdWebuiAki\人设-三视图\poses`, `K:\Galactic Frontier`). |

## Card portraits: `fronts` / `cutout` / `picks` / `install`

- `turnaround` now uses `poses/front_first.png` (front, side, side, back + close-up; front in slot 0). Old drafts keep the pose recorded in their manifest (`legacyPose` = forward_first: back, side, front, side).
- Front detection: WD14 tagger ONNX (`SmilingWolf/wd-v1-4-moat-tagger-v2`, Apache-2.0, auto-downloaded to `~/.u2net`), score = looking_at_viewer − max(from_behind, from_side) ≥ 0.20.
- `fronts [--all]`: score only, lists characters without a usable front (`Drafts/_fronts.json`).
- `cutout`: rembg isnet-anime, defringe, standard framing, 1 px inward alpha feather (`card.featherPx`, `--feather 0`), outputs in `Drafts/<id>/card/` incl. a 256x256 `_bust.png`.
  - `--framing standard` (default) scales humans head-top→feet to y=14..582 with the head centred at x=250. That keeps the head inside `GfPortraitCrop`'s top-centred 38 % square (x 136–364, y 0–228). Machines are fitted to their bbox (top 20, max width 470). `--framing legacy` gives the old 570/8/242 fit. `--no-bust` skips the bust.
  - Mech mode (profiles `mech`/`mech_single`) skips front detection. Single-view drafts keep the largest blob; legacy multi-view sheets take the best WD14-scored column. `mech_quality` (no_humans, robot, humanoid penalties, edge touch, debris) is stored in `_card.json`.
- `mech_single` prompt rule: use non-humanoid structure nouns (`quadruped robot`, `tripod legs`, `gun turret`, `quadcopter`, `tank treads`) plus `(full body:1.3)`. Don't use plain `robot` (it gives humanoid mechs) or `object focus` (it gives extreme close-ups). Give each entry its own colour scheme and the shared anti-humanoid `negativeExtra`.
- `picks --all --out <prefix>`: paged pick sheets (best 2 per character).
- `install <id> --pick s<seed>|best [--layers auto|transparent|baked|both] [--tier TierX] [--recut] [--no-bust] [--dry-run] [--force] [--target dir]`:
  - Heroes get `Resources/Images/Cards/Characters/<Key>_01.png` (transparent).
  - Enemies get `<enemy_key>_01.png` (transparent; the runtime lays it over the `<Tier>_Default` of the enemy's stage tier: boss A, elite B, normal C) plus `<enemy_key>.png` (baked on the Tier bg, a fallback for the legacy path).
  - Busts go to `Resources/Images/Cards/Busts/<Key>_01.png`, which `GfPortraitCrop` prefers over the runtime crop.
  - `--pick best` uses the card score (front score / mech quality, preferring single view).
  - Stale cutouts (framing, bust or tier changed) are re-cut automatically.
- `frames [--all] [--json out]`: audits installed `<Key>_01.png` head top / head centre against the bust square.
- The install step itself writes the .meta first (Sprite Single, alpha transparency, no mips, bilinear, clamp, PPU 100, max 2048 / 1024 for enemies / 512 for busts, uncompressed; existing GUID kept), backs up overwritten files to `Drafts/_install_backup/`, refuses `card.protected` hand-made portraits without `--force`, verifies importer settings in the open editor (Assets/Refresh → get_import_settings, set only on mismatch), appends `Assets/Art/CardPortraits/SOURCES.md`.

## Battle backgrounds: `bg list|gen|pick|install` (`bggen.py`)

One 1920x1080 battle backdrop per sector (`outer mining convoy rift abyss anchor`), same checkpoint and
style as the card art. Config: `profiles.bg` + `battleBackground` in `config.json` (sector tags + palette,
seeds per sector, scoring band, install dir, SOURCES file).

```powershell
.\Tools\gf-sdwebui\run.ps1 bg list
.\Tools\gf-sdwebui\run.ps1 bg gen --restore-checkpoint                # all sectors, 6 seeds each, then auto pick
.\Tools\gf-sdwebui\run.ps1 bg gen rift abyss --seeds 4 --seed-offset 6 # re-roll: next 4 derived seeds, old drafts kept
.\Tools\gf-sdwebui\run.ps1 bg pick                                     # re-score, rebuild contact sheets + _picks_overview.jpg
.\Tools\gf-sdwebui\run.ps1 bg install                                  # install the auto picks
.\Tools\gf-sdwebui\run.ps1 bg install outer --pick outer=s4142144245   # install a specific draft
```

- Pipeline (`battleBackground.mode = img2img`, default): a per-sector colour sketch (calm mid-dark nebula in the
  card band, lit craggy masses only at the left/right edges and bottom corners, stars) → img2img 768x432
  (denoise 0.8) + depth ControlNet (`poses/bg_depth_edges.png`, generated by `make_depth_guide`) →
  R-ESRGAN 4x+ to 1536x864 → img2img second pass (hires-fix equivalent, denoise 0.5). `mode = txt2img` uses plain
  txt2img + hires fix + the depth guide; its layout is less reliable (subjects drift to the centre).
- Drafts: `K:\Galactic Frontier\Drafts\_battle_bg\<sector>\bg_<sector>_s<seed>.png` (+ `_init_*.png` sketch,
  `manifest.json`, `_scores.json`, `contact_sheet.jpg` with original + runtime preview (blur + 60 % darken) and
  the card band outlined). Never written into `Assets/`.
- Auto pick (`_scores.json`): higher is better. It penalises edge energy inside the card band (x 12–88 %, y 20–85 %)
  relative to the whole frame, band / frame luminance outside 0.14–0.38 / 0.12–0.42, bright hotspots in the band,
  and WD14 tags for people, text or emblems.
- `install`: R-ESRGAN 4x+ (via WebUI extras; `--upscaler Lanczos` offline) to 1920x1080 →
  `Assets/Resources/Images/Backgrounds/Battle/bg_battle_<sector>.png` + .meta (Sprite Single, no mipmaps,
  max 2048, no alpha, normal-quality compression; GUID kept) + folder metas + an entry in
  `Assets/Art/Backgrounds/SOURCES.md`. It backs up overwritten files and refuses `Images/Placeholder/*` and
  `battleBackground.protected` (Background2). 4x-AnimeSharp is refused.
