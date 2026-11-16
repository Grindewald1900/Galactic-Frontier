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

## `cutout` — card portrait automation

Turnaround draft → 500x600 transparent `<portraitKey>_01` portrait + preview composited the way `CardBase.prefab` layers it at runtime (Tier*_Default 520x600 base, character stretched into a 480x576 inner rect). Auto-picks the front figure (`frontCandidates`, face-skin score) and skips drafts without a front full-body view; rembg `isnet-anime` cutout, white-fringe decontamination, framing measured from the hand-made Asra_01/Sernia_01 (height 570, top 8, centre x 242). Output: `Drafts/<id>/card/`. Optional deps: `requirements-cutout.txt` (installed by run.ps1 on first `cutout`). Never writes to Assets/; installing stays manual.

```powershell
.\Tools\gf-sdwebui\run.ps1 cutout rynn kael
.\Tools\gf-sdwebui\run.ps1 cutout kael --pick s3640598780 --tier TierA
```
