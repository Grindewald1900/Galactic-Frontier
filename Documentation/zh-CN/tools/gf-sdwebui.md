# gf-sdwebui：WebUI 三视图草稿批量生成

`Tools/gf-sdwebui/` 通过绘世（sd-webui-aki v4.10 / A1111 v1.10.1）的 API，按 `01-Asra`、`03-Sernia` 手绘立绘用过的配方批量生成**角色三视图草稿**。产物只是草稿：默认写到 `K:\Galactic Frontier\Drafts\<id>\`，**不会写进 `Assets/`**，挑图、抠图、导入游戏都靠手动。

## 前置

1. 在绘世启动器里勾选「启用 API」（`--api`），启动 WebUI，确认 `http://127.0.0.1:7860/docs` 能打开。
2. 12GB 显卡不要同时让 ComfyUI 和 WebUI 满载。工具生成前会自动 `POST http://127.0.0.1:8188/free` 让 ComfyUI 卸载模型，ComfyUI 没开就跳过。加 `--no-free-comfy` 可关闭这一步。
3. 第一次运行时 `run.ps1` 会创建 `.venv` 并安装 `requirements.txt`。

## 常用命令

```powershell
.\Tools\gf-sdwebui\run.ps1 list                         # 列出 characters.json（--group hero|enemy|repro）
.\Tools\gf-sdwebui\run.ps1 check --wait 600             # 等 API 就绪，校验模型 / VAE / LoRA / ControlNet / 放大器名称
.\Tools\gf-sdwebui\run.ps1 gen asra_repro               # 复刻 Asra (56).png，用来检验配方
.\Tools\gf-sdwebui\run.ps1 gen cole nyx --seeds 4       # 指定角色，每个 4 张
.\Tools\gf-sdwebui\run.ps1 gen --group enemy --seeds 2  # 全部敌人
.\Tools\gf-sdwebui\run.ps1 gen cole --seed 12345 --seed 678
.\Tools\gf-sdwebui\run.ps1 gen kael orin --seeds 2 --seed-offset 2   # 重抽：取第 3、4 个派生种子，旧图保留
.\Tools\gf-sdwebui\run.ps1 gen --all --seeds 2 --restore-checkpoint   # 所有角色和敌人；结束（含 Ctrl+C）后切回原 checkpoint/VAE
.\Tools\gf-sdwebui\run.ps1 gen --all --unload-after     # 结束后卸载 WebUI 模型释放显存
.\Tools\gf-sdwebui\run.ps1 overview --group hero --out heroes.jpg   # 总览：每个角色前 2 张并排、带中文名
.\Tools\gf-sdwebui\run.ps1 gen cole --dry-run           # 只打印 payload，不请求
.\Tools\gf-sdwebui\run.ps1 sheet cole                   # 重建联系表
.\Tools\gf-sdwebui\run.ps1 compare "K:\Galactic Frontier\Drafts\asra_repro\asra_repro_s1462563513.png" "K:\Galactic Frontier\01-Asra\Asra (56).png" --out cmp.jpg   # 复刻校验（MSE/PSNR）
```

- 同名 PNG 已存在时跳过（断电/中断后直接重跑即可续跑，manifest 与联系表会补齐），用 `--force` 覆盖。单张失败默认重试 2 次（`--retries`）。
- API 不可达且没加 `--dry-run` 时，会打印 payload 并返回 3。
- 名称校验失败时会列出 WebUI 里实际可选的名称。

## 输出

`K:\Galactic Frontier\Drafts\<id>\`

- `<id>_s<seed>.png`：PNG 的 `parameters` 里嵌了 A1111 infotext，可以直接拖进 WebUI 的「图片信息」复用参数。
- `contact_sheet.jpg`：该角色全部草稿的缩略图。
- `manifest.json`：每张图的种子、尺寸、耗时、姿势图和 infotext。

## 复刻校验结果（2026-11-15）

- `asra_repro` 生成的 infotext 与 `Asra (56).png` 逐字一致（含 ControlNet、Hires、LoRA hash），同一环境重复生成逐像素一致。
- 但与 2025-02-05 的原图不是同一张：MSE≈5482、PSNR≈10.7 dB。构图、四视角站位、白发尖耳、黑夹克红裙配色都对得上，口罩、长外套、发型细节不同，背景顶部还多了一条深色渐变。
- 已排除的因素：batch 4（原图是批量 4 张中的第 2 张）、姿势图 RGBA/RGB、`batch_cond_uncond`、`cross_attention_optimization` 覆盖、ENSD/RNG（infotext 未记录，说明是默认值）。
- 原因应是 infotext 不记录的运行时差异（显卡驱动、xformers 内核等）。结论：配方可用，但不能保证逐像素复刻旧图。

注意：`gen` 会把 WebUI 当前 checkpoint/VAE 切到 AWPainting/所选 VAE；加 `--restore-checkpoint` 会在结束后切回运行前的模型。
## 配方（config.json）

| 项 | 值 |
| --- | --- |
| Checkpoint | `AWPainting_V1.1fp16` |
| VAE | 默认 `vae-ft-mse-840000-ema-pruned.safetensors`。`animevae.pt` 只给 `asra_repro` 复刻用 |
| Clip skip | 2 |
| 采样 | DPM++ 2M、Karras 调度、25 步、CFG 7 |
| 尺寸 | 768×320，Hires ×2（R-ESRGAN 4x+，重绘幅度 0.6），输出 1536×640 |
| LoRA | `<lora:charturnbetalora:0.5>`（仅 `turnaround` profile） |
| ControlNet | `control_v11p_sd15_openpose_fp16`，预处理器 none，权重 1.0，Crop and Resize，Balanced，姿势图 `poses/forward_first.png` |
| 正向 | `masterpiece,best quality,{subject},simple background,(white background:1.5),multiple views,` + `game cg,ban,faux_traditional_media,science fiction,` + 角色标签 + LoRA |
| 负向 | `NSFW,blurry,low quality,lowres,worstquality,watermark,bad hands,missing fingers,fused fingers,extra legs,bad feet,(fat:1.2),` |

有两个 profile：

- `turnaround`：人形角色和人形敌人，使用 CharTurner 和 OpenPose。
- `turnaround` 额外负面词（`negativeExtra`）：`mecha,giant robot,skull,background objects,scenery,gradient background,dark background`，压掉背景杂物和顶部深色渐变带。
- `mech`：机械、无人机类敌人，`(no humans:1.3),robot,drone,machine,(full body:1.2),multiple views,from side,from front`，负面词 `mecha,gundam,(humanoid:1.3),android,power armor,close-up,cropped,...`；不挂 CharTurner、不用 OpenPose。旧版带 `mecha` 会出高达式特写裁切。
- 男性角色 `subject` 用 `1boy,male focus`（老兵/舰长再加 `mature male`），并自动追加 config 的 `maleNegative`（`(1girl:1.3),(female:1.3),breasts,long eyelashes,feminine,makeup,lipstick`）；标签里再给脸部/体型特征（stubble/beard/square jaw/muscular/short hair/bald）。只写 `1boy` 时 AWPainting 容易画成少女，长发也会把男性拉向女性化。
- 每个条目可写 `negativeExtra`（追加负面词，例如守卫机 `(humanoid:1.5),bipedal,arms,human head`）；机甲条目在 `tags` 里写各自配色（如 `olive drab and rust orange color scheme`）。

## characters.json

```json
{ "id": "cole", "group": "hero", "portraitKey": "Cole", "profile": "turnaround",
  "subject": "1boy", "tags": "adult,short black hair,...", "seeds": [123], "seedCount": 4,
  "extra": "追加标签", "negativeExtra": "追加负面词", "lora": {"name": "charturnbetalora", "weight": 0.3},
  "pose": "poses/PoseTemplate1.png",
  "overrides": {"steps": 30, "width": 704, "vae": "animevae.pt", "hiresUpscaler": "Latent"},
  "prompt": "整段覆盖（复刻用）" }
```

- 没写 `seeds` 时，按 id 的 CRC32 派生固定种子，重跑结果可复现。
- 已收录：
  - 名册中还没有手绘立绘的 37 名角色：Cole，以及 P5.1a/P5.1b/Batch3 的其余角色。标签依据 `19-characters-and-progression.md` 的背景设定；Batch3 的 Pax/Ion/Seraph/Flint 没有设定，标签为暂拟。
  - 18 个敌人：`enemy_*` 对应 `EnemyPortraitRules` 的 key。
  - `asra_repro`：复刻校验项。
- Asra、Magki、Sernia、Ibalon 已有手绘立绘，不在列表里。

## 许可证注意

- **AWPainting v1.1**：个人可以商用产出；公司或团体使用需要作者书面许可；不得把模型集成进第三方服务；按作者要求不公开声明模型关联。
- **CharTurner (charturnbetalora)**：Civitai 授权允许出售生成图。
- **animevae.pt**：泄露的 NovelAI VAE，法律上是灰色地带。只用于复刻旧图，正式资源请用默认的 vae-ft-mse。
- 详见 `Tools/gf-sdwebui/README.md` 和 [third-party-licenses.md](third-party-licenses.md)。

## 卡牌立绘自动化：`fronts` / `cutout` / `picks` / `install`

游戏是**运行时叠层**（`CardBase.prefab`）：`BaseColor` 显示 `Images/Cards/Background/<Tier>_Default`（520x600），`Character` 显示 `Images/Cards/Characters/<portraitKey>_01`（500x600 透明 PNG，拉伸到 120x144 的内框）。所以英雄只需要透明的 `<Key>_01.png`。敌人走 `cardEntity.portraitKey`，同一张图同时铺 BaseColor 和 Character，所以敌人安装的是烘焙在 Tier 背景上的不透明整卡 `<enemy_key>.png`。

### 姿势模板（正面固定在第 1 格）

`turnaround` 默认姿势改为 `poses/front_first.png`（= 绘世人设包里的 `backward_first.png`，名字有误导：第 1 格才是带完整脸部关键点的正面）：**正面、侧面、侧面、背面 + 特写**。旧的 `forward_first.png` 实际是 背、侧、正、侧，而且模型经常把第 3 格也画成背面 → 很多旧草稿没有正面全身。`config.card.frontSlots` 记录每个模板的正面格；`manifest.json` 记录每张草稿用的姿势，旧草稿无记录时按 `legacyPose`（forward_first）处理。`asra_repro` 固定用 forward_first 以保持复刻。

### 正面判定

用 WD14 动漫标签模型（`SmilingWolf/wd-v1-4-moat-tagger-v2`，Apache-2.0，ONNX，首次使用自动下载约 330 MB 到 `%USERPROFILE%\.u2net\`）给每个候选格打分：`looking_at_viewer − max(from_behind, from_side)`，≥ 0.20 视为可用正面（测试集正面 ≥ 0.42，背/侧 ≤ 0.13）。模型缺失时回退到肤色启发式（较弱）。

```powershell
.\Tools\gf-sdwebui\run.ps1 fronts --all                 # 只打分不抠图，列出没有可用正面的角色 -> Drafts\_fronts.json
.\Tools\gf-sdwebui\run.ps1 cutout rynn kael              # 该角色全部草稿：自动取正面，无正面的跳过
.\Tools\gf-sdwebui\run.ps1 cutout kael --pick s3640598780 --tier TierA
.\Tools\gf-sdwebui\run.ps1 cutout --all --new-only       # 只处理还没抠过的草稿
.\Tools\gf-sdwebui\run.ps1 picks --all --out K:\...\pick # 每个角色分数最高的 2 张预览，分页 pick_01.jpg ...
```

`cutout` 流程：姿势列 + 白底空隙定位人物 → 正面判定 → rembg `isnet-anime` 抠图 → 保留主连通域、去白边、内部 alpha 置 255 → 人物高 570 / 顶部 8 / 中心 x=242 → **向内 1px 羽化**（`config.card.featherPx`，`--feather 0` 关闭；只柔化轮廓内侧，不外扩）→ `Drafts/<id>/card/`：`<Key>_01_s<seed>.png`、`<Key>_s<seed>_preview_<Tier>.png`、`_review.jpg`、`_card.json`（敌人另有 `_baked_<Tier>.png`）。

### 安装进游戏

```powershell
.\Tools\gf-sdwebui\run.ps1 install rynn --pick s3928524731 --dry-run   # 先看计划
.\Tools\gf-sdwebui\run.ps1 install rynn --pick s3928524731
.\Tools\gf-sdwebui\run.ps1 install enemy_boss --pick s3143876920 --tier TierA
```

- 英雄 → `Assets/Resources/Images/Cards/Characters/<portraitKey>_01.png`（透明 500x600）；敌人 → `<portraitKey>.png`（烘焙 520x600）。
- 先写 `.meta` 再写 PNG：Sprite / Single / alphaIsTransparency / 无 mipmap / Bilinear / Clamp / PPU 100 / max 2048（敌人 1024，与 `PlaceholderIconImporter` 对 `enemy_*` 的强制设置一致）/ 不压缩。已有 `.meta` 时**保留 GUID**。
- 覆盖前把旧 PNG + .meta 备份到 `Drafts\_install_backup\<时间>_<Key>\`；`config.card.protected`（Asra_01、Sernia_01、Magki_01、Ibalon_01、Ibalon、Luna、Luna2）默认拒绝覆盖，需 `--force`。
- 编辑器开着时：`unity command editor invoke_menu --path Assets/Refresh` → `asset get_import_settings` 回读校验，不一致才 `set_import_settings` 强制；编辑器没开时 .meta 已写好，下次导入即生效（`--no-editor` 跳过）。
- 追加来源记录到 `Assets/Art/CardPortraits/SOURCES.md`（草稿路径、seed、姿势、取第几格、抠图参数、checkpoint/VAE/LoRA/ControlNet、许可：**AWPainting 仅限个人商用**）。
- `--target <dir>` / `--dest-name` / `--sources` 用于测试，`--recut` 用新参数重新抠图，`--figure N` 强制取某一格。

依赖：`requirements-cutout.txt`（rembg MIT、onnxruntime MIT、opencv-python-headless Apache-2.0、numpy BSD-3），首次 `cutout`/`fronts`/`install` 由 run.ps1 自动安装。不使用 4x-AnimeSharp（CC BY-NC-SA）；如需放大用 RealESRGAN_x4plus_anime_6B（BSD-3）。
