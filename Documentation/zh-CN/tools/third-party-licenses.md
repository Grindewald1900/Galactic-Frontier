# 第三方工具库许可证登记

> 仅登记本项目为商用明确允许的开源库（MIT / BSD / ISC / Apache）。Unity 自带包与已有插件不在此重复列出。

| 库 | 用途 | 许可证 | 版本 / 来源 | 引入阶段 |
| --- | --- | --- | --- | --- |
| LitMotion (`com.annulusgames.lit-motion`) | UI / 战斗卡牌动效 | MIT | **2.0.2** via UPM git `https://github.com/annulusgames/LitMotion.git?path=src/LitMotion/Assets/LitMotion` | tooling |
| UIEffect (`com.coffee.ui-effect`) | 稀有度发光 / 灰度 / 选中描边 | MIT | **5.11.9** via UPM git `https://github.com/mob-sakai/UIEffect.git?path=Packages/src#5.11.9` | tooling |
| ParticleEffectForUGUI (`com.coffee.ui-particle`) | Canvas 出牌拖尾 / 命中爆点 / 资源获得粒子 | MIT | **4.13.1** via UPM git `https://github.com/mob-sakai/ParticleEffectForUGUI.git#4.13.1` | tooling |
| LeanTween | 既有 Nexus 按钮按压缩放 | MIT | 项目内 `Assets/LeanTween/`（已有，未新增副本） | 既有 |
| DOTween | 既有卡牌翻转 / 部分序列 | 见 Demigiant 许可（既有） | `Assets/Plugins/Demigiant/DOTween` | 既有 |

**Mask / ScrollRect：** UIEffect 通过 `IMaterialModifier` 作用在 Graphic 上，与 uGUI Mask / RectMask2D / ScrollRect 兼容；稀有度采样模糊强度限制在 `UiEffectRules.MaxSamplingForMaskedUi`（0.35）以内，避免裁剪发糊。UIParticle 继承 `MaskableGraphic`，同样可被 Mask 裁剪。

Prefab：`Assets/Art/Placeholder/VFX/vfx_play_trail_hit.prefab`、`vfx_resource_gain.prefab`（Resources 镜像：`Prefabs/UI/VFX/`）。生成菜单：`Galactic Frontier → UI → Generate Canvas VFX Prefabs`。

| pixelmatch (+ pngjs) | 视觉回归截图比对 | ISC (+ MIT for pngjs) | `Tools/gf-visual-diff` 本地 `npm`（见该目录 `package-lock.json`） | tooling |
| rembg | AI 生成图标/立绘背景抠图 | MIT | `Tools/gf-comfy/.venv` 本地 `pip`（见 `Tools/gf-comfy/requirements.txt`） | tooling |
| Pillow | AI 生成图像裁切与缩放 | HPND (MIT-CMU-style) | `Tools/gf-comfy/.venv` 本地 `pip`（见 `Tools/gf-comfy/requirements.txt`） | tooling |
| requests | ComfyUI 本地 HTTP API 客户端 | Apache-2.0 | `Tools/gf-comfy/.venv` 本地 `pip`（见 `Tools/gf-comfy/requirements.txt`） | tooling |
| Pillow + requests | WebUI 三视图草稿客户端 | HPND / Apache-2.0 | `Tools/gf-sdwebui/.venv` 本地 `pip`（见 `Tools/gf-sdwebui/requirements.txt`） | tooling |
| rembg + onnxruntime + opencv-python-headless + numpy | `gf-sdwebui cutout` 卡牌立绘抠图 | MIT / MIT / Apache-2.0 / BSD-3 | `Tools/gf-sdwebui/.venv` 本地 `pip`（见 `Tools/gf-sdwebui/requirements-cutout.txt`） | tooling |

### AI 模型权重（本地 Comfy Desktop，仅占位草稿）

| 权重 | 用途 | 许可证 | 来源 | 引入阶段 |
| --- | --- | --- | --- | --- |
| `z_image_turbo_bf16.safetensors` | 图标 / 星域背景默认引擎 | **Apache-2.0** | [Comfy-Org/z_image_turbo](https://huggingface.co/Comfy-Org/z_image_turbo)（diffusion_models） | art-pass |
| `qwen_3_4b.safetensors` | Z-Image 文本编码器 | Apache-2.0（随 z_image_turbo 包） | 同上（text_encoders） | art-pass |
| `ae.safetensors` | Z-Image VAE | Apache-2.0（随 z_image_turbo 包） | 同上（vae） | art-pass |
| `Illustrious-XL-v1.1.safetensors` | 头像 / 卡面插画默认引擎 | 见模型卡（Illustrious / OnomaAI；**非最终商用美术**，仅占位） | 本地 Comfy checkpoints | tooling / art-pass |

> 占位图可随时替换；若发行包内保留 AI 草稿，须在发行清单复述上表许可。Z-Image 系列可商用（Apache-2.0）；Illustrious 权重请以当时模型卡为准，本仓库仅作内部占位草稿。

### AI 模型权重（本地绘世 WebUI，`Tools/gf-sdwebui` 三视图草稿）

| 权重 | 用途 | 许可证 | 来源 | 引入阶段 |
| --- | --- | --- | --- | --- |
| `AWPainting_V1.1fp16.safetensors` | 角色三视图 checkpoint | **个人可商用；公司/团体需作者书面授权；禁止集成到第三方服务** | 本地 `sd-webui-aki-v4.10\models\Stable-diffusion` | tooling |
| `charturnbetalora.safetensors` (CharTurner beta) | 多视图 LoRA | Civitai 授权：允许出售生成图 | 本地 `models\Lora` | tooling |
| `control_v11p_sd15_openpose_fp16` | 姿势控制 | ControlNet 1.1（OpenRAIL） | 本地 `models\ControlNet` | tooling |
| `vae-ft-mse-840000-ema-pruned` | 默认 VAE | MIT（Stability AI） | 本地 `models\VAE\sd1.5` | tooling |
| `animevae.pt` | 仅 `asra_repro` 复刻旧图 | **泄露的 NovelAI VAE，法律灰色，勿用于发行资源** | 本地 `models\VAE\sd1.5` | tooling |
| `isnet-anime.onnx`（SkyTNT anime-segmentation） | `cutout` 动漫人物抠图 | Apache-2.0 | rembg 自动下载到 `%USERPROFILE%\.u2net` | tooling |
| `wd-v1-4-moat-tagger-v2`（SmilingWolf WD14 tagger ONNX） | `cutout`/`fronts` 正面/背面判定 | Apache-2.0 | 首次使用自动下载到 `%USERPROFILE%\.u2net` | tooling |
| `RealESRGAN_x4plus_anime_6B` | 如需放大立绘时使用 | BSD-3（Real-ESRGAN） | 本地 `models\ESRGAN` | tooling |
| `4x-AnimeSharp` | **不使用**（禁止商用） | CC BY-NC-SA 4.0 | 本地 `models\ESRGAN` | — |
