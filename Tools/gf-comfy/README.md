# gf-comfy

ComfyUI API helper for Galactic Frontier placeholder art.

| Dep | License |
| --- | --- |
| rembg | MIT |
| Pillow | HPND / PIL |
| requests | Apache-2.0 |
| onnxruntime | MIT |

Install into the **local** venv only:

```powershell
cd Tools/gf-comfy
python -m venv .venv
.\.venv\Scripts\python -m pip install -r requirements.txt
```

API default: `http://127.0.0.1:8188`. **Never starts or modifies Comfy Desktop.** If the API is offline, the tool dry-runs and exits 0.

Style guide: `Documentation/zh-CN/art/style-guide.md`.

## Engines (defaults)

| Asset type | Default engine | Why |
| --- | --- | --- |
| `icon` | **z_image** (`z_image_turbo_bf16` + `qwen_3_4b` + `ae` VAE) | Clean silhouette at 48–96px; rembg-friendly; Apache-2.0 weights |
| `background` | **z_image** | Deep navy / UI negative space; fewer text artifacts than Illustrious |
| `portrait` | **illustrious** (`Illustrious-XL-v1.1`) | Anime head-and-shoulders match style-guide; rembg after gen |
| `card-art` | **illustrious** | Vertical 3:4 anime card plates with dark lower third for UI |

Override with `--engine illustrious|z_image`. After a batch on a 32GB host:

```powershell
.\.venv\Scripts\python gf_comfy.py --free
```

## Examples

```powershell
.\.venv\Scripts\python gf_comfy.py --type portrait --subject "enemy raider, predatory visor" --dry-run
.\.venv\Scripts\python gf_comfy.py --type icon --subject "scrap metal crate" --force
.\.venv\Scripts\python gf_comfy.py --type background --engine z_image --subject "mining spur asteroid belt" --seed 44001
.\.venv\Scripts\python gf_comfy.py --rembg-only path\to\a.png path\to\b.png --width 768 --height 768
```

Outputs: `Assets/Art/Placeholder/Generated/<type>/` + append to `SOURCES.md`.

Workflows (API format):

| Engine | Files |
| --- | --- |
| Illustrious checkpoint | `workflows/icon_api.json`, `portrait_api.json`, `card_art_api.json`, `background_api.json` |
| Z-Image Turbo | `workflows/z_image_icon_api.json`, `z_image_background_api.json`, `z_image_card_art_api.json` |

Z-Image graph: `UNETLoader` → `ModelSamplingAuraFlow` + `CLIPLoader(type=lumina2, qwen_3_4b)` + `VAELoader(ae.safetensors)` → `EmptySD3LatentImage` → `KSampler` (8 steps, cfg 1, `res_multistep`/`simple`) → `VAEDecode`. Negative prompt is zeroed via `ConditioningZeroOut`.
