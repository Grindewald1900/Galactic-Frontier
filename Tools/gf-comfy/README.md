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

```powershell
.\.venv\Scripts\python gf_comfy.py --type portrait --subject "enemy raider, predatory visor" --dry-run
.\.venv\Scripts\python gf_comfy.py --type icon --subject "scrap metal crate" --ckpt Illustrious-XL-v1.1.safetensors
```

Outputs: `Assets/Art/Placeholder/Generated/<type>/` + append to `SOURCES.md`.
Workflows (API format): `workflows/*_api.json`.

Checkpoint names must match what ComfyUI exposes on `/object_info` (this machine currently lists Illustrious XL variants; turbo/anima may live under diffusion_models and need different graph nodes).
