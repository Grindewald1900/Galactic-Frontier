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
| `config.json` | API URLs, checkpoint, VAE, negative prompt, profiles `turnaround` / `mech` |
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
- `cutout`: rembg isnet-anime, defringe, fit 570/8/242, 1 px inward alpha feather (`card.featherPx`, `--feather 0`), outputs in `Drafts/<id>/card/`.
- `picks --all --out <prefix>`: paged pick sheets (best 2 per character).
- `install <id> --pick s<seed> [--dry-run] [--force] [--target dir]`: heroes → `Resources/Images/Cards/Characters/<Key>_01.png` (transparent), enemies → `<enemy_key>.png` (baked on Tier bg). Writes the .meta first (Sprite Single, alpha transparency, no mips, bilinear, clamp, PPU 100, max 2048 / 1024 for enemies, uncompressed; existing GUID kept), backs up overwritten files to `Drafts/_install_backup/`, refuses `card.protected` hand-made portraits without `--force`, verifies importer settings in the open editor (Assets/Refresh → get_import_settings, set only on mismatch), appends `Assets/Art/CardPortraits/SOURCES.md`.
