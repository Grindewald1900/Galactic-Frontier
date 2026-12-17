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

有三个 profile：

- `turnaround`：人形角色和人形敌人，使用 CharTurner 和 OpenPose。
- `turnaround` 额外负面词（`negativeExtra`）：`mecha,giant robot,skull,background objects,scenery,gradient background,dark background`，压掉背景杂物和顶部深色渐变带。
- `mech`（旧）：机械、无人机类敌人，`(no humans:1.3),robot,drone,machine,(full body:1.2),multiple views,from side,from front`，负面词 `mecha,gundam,(humanoid:1.3),android,power armor,close-up,cropped,...`；不挂 CharTurner、不用 OpenPose。旧版带 `mecha` 会出高达式特写裁切。这个 profile 会出多视图拼图，现已不用。
- `mech_single`（现用，10 个机械敌人）：**单视图、单主体**。正向 `masterpiece,best quality,no humans,{tags}(full body:1.3),centered,simple background,(white background:1.6),game cg,faux_traditional_media,science fiction,`，512×640 → Hires ×2（1024×1280，重绘 0.55），不挂 LoRA、不用 ControlNet。负面 `(multiple views:1.4),reference sheet,turnaround,(mecha:1.3),gundam,(close-up:1.5),(cropped:1.5),(out of frame:1.5),portrait,upper body,dark background,...`。
  - 经验：tags 里写**非人形结构名词**（`robot animal`/`quadruped robot`/`tripod legs`/`gun turret`/`quadcopter`/`tank treads`/`floating drone`）+ `(full body:1.3)`；**不要写 `robot`**（AWPainting 会画成人形机甲）、也不要写 `object focus`（会出极端特写）。
  - 每个机械条目的 `negativeExtra` 统一为 `(humanoid:1.5),(humanoid robot:1.5),(1girl:1.5),(1boy:1.5),human,bipedal,human head,face,android,cyborg,power armor,camera,photography,photorealistic,`，`tags` 里写各自配色（守卫机 olive drab and rust orange、支援机 white and teal、静电塔 silver and electric blue ……），保证同屏可区分。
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
  - 22 个敌人：`enemy_*` 对应 `EnemyPortraitRules` 的 key（12 个人形 `turnaround` + 10 个机械 `mech_single`）。`note` 写明对应的游戏敌人，例如 `enemy_mid_static` = Static Pylon / Static Drone、`enemy_mid_echo` = Echo Scout / Echo Relay / Lane Skimmer。
  - fix5 新增：`enemy_mid_patrol`、`enemy_mid_overcharge`、`enemy_mid_echo`（机械）和 `enemy_outer_guard`（人形）。
  - `asra_repro`：复刻校验项。
- Asra、Magki、Sernia、Ibalon 已有手绘立绘，不在列表里。

## 许可证注意

- **AWPainting v1.1**：个人可以商用产出；公司或团体使用需要作者书面许可；不得把模型集成进第三方服务；按作者要求不公开声明模型关联。
- **CharTurner (charturnbetalora)**：Civitai 授权允许出售生成图。
- **animevae.pt**：泄露的 NovelAI VAE，法律上是灰色地带。只用于复刻旧图，正式资源请用默认的 vae-ft-mse。
- 详见 `Tools/gf-sdwebui/README.md` 和 [third-party-licenses.md](third-party-licenses.md)。

## 卡牌立绘自动化：`fronts` / `cutout` / `picks` / `install`

游戏是**运行时叠层**（`CardBase.prefab`）：`BaseColor` 显示 `Images/Cards/Background/<Tier>_Default`（520x600），`Character` 显示 `Images/Cards/Characters/<portraitKey>_01`（500x600 透明 PNG，拉伸到 120x144 的内框）。

- 英雄只需要透明的 `<Key>_01.png`。
- 敌人（fix5 起）和英雄一样：`Card.SetEnemyImage` 先找透明的 `<enemy_key>_01`。找到时，BaseColor 显示按敌人 `CharacterTier` 选的 `<Tier>_Default`，Character 显示透明立绘，并显示 Tier 角标。规则在 `EnemyCardArtRules`。
- 敌人 Tier 按关卡阶段定：boss → TierA、精英 → TierB、普通 → TierC（`EncounterPartyBuilder` 用 `EnemyTierRules.InferStageType`）。
- 没有透明版的敌人回退到旧的烘焙整卡 `<enemy_key>.png`（两层都铺这张、不显示角标）。所以 `install` 对敌人默认两种都装。
- HP/能量条在独立的嵌套 Canvas（sorting +2，`CardReadabilityRules.BarSortingOffset`）上，始终压在立绘和受击特效之上。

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

`cutout` 流程：姿势列 + 白底空隙定位人物 → 正面判定 → rembg `isnet-anime` 抠图 → 保留主连通域、去白边、内部 alpha 置 255 → **统一取景**（见下）→ **向内 1px 羽化**（`config.card.featherPx`，`--feather 0` 关闭；只柔化轮廓内侧，不外扩）→ `Drafts/<id>/card/`：`<Key>_01_s<seed>.png`、头像 `<Key>_01_s<seed>_bust.png`、`<Key>_s<seed>_preview_<Tier>.png`、`_review.jpg`、`_card.json`（敌人另有 `_baked_<Tier>.png`）。

### 统一取景（`--framing standard`，默认）

`config.card.framing` = `standard`。旧版是 `legacy`（人物高 570 / 顶 8 / 中心 x=242，按包围盒，头顶位置随发型/道具浮动 9–37 px）。

- 人形：在 500x600 画布上，从头顶到脚底缩放到 **头顶 y=14、脚底 y=582**，**头部中心 x=250**。
  - 头顶的判定：从上往下，第一行最宽不透明段 ≥ 人物高 4.5% 的位置（这样能跳过呆毛、天线）。
  - 头中心取其下 8% 高度内各行最宽段中心的中位数。
  - 头顶上方有武器/道具会被裁掉时，退回整体包围盒适配；太宽时整体缩小。
- 机械：按主体包围盒缩放。顶部留 20，最大宽 470，水平居中、底部对齐脚底线。
- 半身区检查：`GfPortraitCrop` 取顶部居中、边长为图高 38% 的方块（500x600 上是 x 136–364、y 0–228）。头部不在里面时，cutout 打印 `HEAD-OUTSIDE-BUST`。
- 头像 `_bust.png` 是 256x256。
  - 人形：以头为中心，边长取人物高 0.40，从头顶上方 4% 开始。
  - 机械：顶部居中，边长 min(宽, 0.6×高)。

### 机械 mech 模式

`profile` 为 `mech` / `mech_single` 的条目会自动走 mech 模式：不做正面判定、不按姿势列切格。

- 单视图草稿（高 ≥ 0.9×宽，`mech_single` 的输出）：抠图后取最大的主体连通域。
- 旧多视图拼图：按白底空隙切列，用 WD14 给每列打分，取最好的一列。
- `mech_quality` = `no_humans + 0.5·max(robot, mecha) − max(1girl/1boy/humanoid 等坏标签) − 0.25·贴边 − 0.2·多余碎块 − 0.3（填充率 < 8%）`，写进 `_card.json`。

```powershell
.\Tools\gf-sdwebui\run.ps1 cutout enemy_mid_static --new-only --tier TierC
.\Tools\gf-sdwebui\run.ps1 cutout cole --pick s3217970089 --framing legacy --no-bust   # 旧取景、不出头像
```


### 安装进游戏

```powershell
.\Tools\gf-sdwebui\run.ps1 install rynn --pick s3928524731 --dry-run   # 先看计划
.\Tools\gf-sdwebui\run.ps1 install rynn --pick s3928524731
.\Tools\gf-sdwebui\run.ps1 install enemy_boss --pick s3143876920 --tier TierA
.\Tools\gf-sdwebui\run.ps1 install enemy_mid_static --pick best --tier TierC   # 自动挑分数最高的已抠图草稿
.\Tools\gf-sdwebui\run.ps1 install cole --pick s3217970089 --recut              # 用当前取景重新抠再装
.\Tools\gf-sdwebui\run.ps1 frames --all --json K:\...\frames.json             # 检查已安装立绘的头部位置
```

- `--pick best`：按 `card_score` 选。人形看正面分；机械看 `mech_quality`，并优先单视图。`picks` 也按这个分数排序。
- `--layers auto|transparent|baked|both`。`auto` 的含义：
  - 英雄：只装透明 `<Key>_01.png`。
  - 敌人：装透明 `<key>_01.png`，再装按 `--tier` 烘焙的 `<key>.png`，后者给旧代码路径兜底。
- 头像：装到 `Assets/Resources/Images/Cards/Busts/<Key>_01.png`（256x256，max 512），文件名和立绘 sprite 相同。`GfPortraitCrop.CreateBust` 先 `Resources.Load("Images/Cards/Busts/" + sprite.name)`，找到就直接用；找不到再回退到 uvRect 运行时裁切。手绘立绘没有头像，继续走裁切。`--no-bust` 跳过头像。
- 已抠的图取景/头像/Tier 跟当前参数不一致时，install 会自动重抠。

- 英雄 → `Assets/Resources/Images/Cards/Characters/<portraitKey>_01.png`（透明 500x600）；敌人 → `<portraitKey>_01.png`（透明 500x600）+ `<portraitKey>.png`（烘焙 520x600）；头像 → `Cards/Busts/<Key>_01.png`。
- 先写 `.meta` 再写 PNG：Sprite / Single / alphaIsTransparency / 无 mipmap / Bilinear / Clamp / PPU 100 / max 2048（敌人 1024，与 `PlaceholderIconImporter` 对 `enemy_*` 的强制设置一致）/ 不压缩。已有 `.meta` 时**保留 GUID**。
- 覆盖前把旧 PNG + .meta 备份到 `Drafts\_install_backup\<时间>_<Key>\`；`config.card.protected`（Asra_01、Sernia_01、Magki_01、Ibalon_01、Ibalon、Luna、Luna2）默认拒绝覆盖，需 `--force`。
- 编辑器开着时：`unity command editor invoke_menu --path Assets/Refresh` → `asset get_import_settings` 回读校验，不一致才 `set_import_settings` 强制；编辑器没开时 .meta 已写好，下次导入即生效（`--no-editor` 跳过）。
- 追加来源记录到 `Assets/Art/CardPortraits/SOURCES.md`（草稿路径、seed、姿势、取第几格、抠图参数、checkpoint/VAE/LoRA/ControlNet、许可：**AWPainting 仅限个人商用**）。
- `--target <dir>` / `--dest-name` / `--sources` 用于测试，`--recut` 用新参数重新抠图，`--figure N` 强制取某一格，`--framing standard|legacy`。

依赖：`requirements-cutout.txt`（rembg MIT、onnxruntime MIT、opencv-python-headless Apache-2.0、numpy BSD-3），首次 `cutout`/`fronts`/`install` 由 run.ps1 自动安装。不使用 4x-AnimeSharp（CC BY-NC-SA）；如需放大用 RealESRGAN_x4plus_anime_6B（BSD-3）。


## 战斗背景：`bg list|gen|pick|install`（`bggen.py`）

每个星区一张 1920x1080 战斗背景（`outer` 外缘带、`mining` 矿脉支线、`convoy` 护航航道、`rift` 量子裂隙、`abyss` 深渊边界、`anchor` 边境锚点），和卡牌立绘用同一个 checkpoint（AWPainting）、同一套画风。配置在 `config.json` 的 `profiles.bg` 和 `battleBackground`：每个星区的提示词和配色、每区张数、打分区域、安装目录、来源记录文件。

```powershell
.\Tools\gf-sdwebui\run.ps1 bg list
.\Tools\gf-sdwebui\run.ps1 bg gen --restore-checkpoint                # 全部星区，每区 6 张，跑完自动打分选图；结束后切回原 checkpoint/VAE
.\Tools\gf-sdwebui\run.ps1 bg gen rift abyss --seeds 4 --seed-offset 6 # 重抽：取后面 4 个派生种子，旧草稿保留
.\Tools\gf-sdwebui\run.ps1 bg pick                                     # 重新打分，重建联系表和 _picks_overview.jpg
.\Tools\gf-sdwebui\run.ps1 bg install                                  # 安装自动选中的图
.\Tools\gf-sdwebui\run.ps1 bg install outer --pick outer=s4142144245   # 指定某张草稿
```

### 生成流程（`battleBackground.mode`）

- `img2img`（默认）：
  1. 按星区配色画一张构图草图：卡牌区是平静的中暗星云，只在左右两侧和底角放有亮边的岩块/结构，再撒星点。
  2. img2img 768x432（重绘幅度 0.8），同时挂深度 ControlNet（`poses/bg_depth_edges.png`，由 `make_depth_guide` 自动生成：中间黑=远处空旷，两侧亮=近景）。
  3. R-ESRGAN 4x+ 放大到 1536x864，再做一次 img2img 细化（重绘幅度 0.5，相当于 hires fix）。
- `txt2img`：只用提示词 + hires fix + 深度图。主体容易跑到画面中间，构图不稳，只作备选。
- 提示词统一带 `no humans`、`floating in outer space`；负面词压掉人物、文字、logo、船锚/徽记、画面正中的行星和光柱、彗星光带。

### 输出与自动选图

- 草稿：`K:\Galactic Frontier\Drafts\_battle_bg\<星区>\bg_<星区>_s<seed>.png`。同目录还有 `_init_*.png`（构图草图）、`manifest.json`、`_scores.json` 和 `contact_sheet.jpg`。联系表上排是原图（虚线框是卡牌区），下排是运行时预览（模糊 + 60% 压暗），绿框是自动选中的图。草稿不会写进 `Assets/`。
- 打分（越高越好）扣分项：
  - 卡牌区（x 12–88%、y 20–85%）相对整图的边缘细节越多扣得越多；
  - 卡牌区亮度不在 0.14–0.38、整图亮度不在 0.12–0.42；
  - 卡牌区里有高亮点；
  - WD14 识别出人物、文字或徽记。
- `_picks_overview.jpg`：6 个星区的选中图并排，左原图右运行时预览。

### 安装进游戏

- 用 WebUI 附加功能的 R-ESRGAN 4x+ 放大到 1920x1080（WebUI 不在时或 `--upscaler Lanczos` 用 Lanczos）。禁止 4x-AnimeSharp（CC BY-NC-SA）。
- 写到 `Assets/Resources/Images/Backgrounds/Battle/bg_battle_<星区>.png`。先写 `.meta`：Sprite (2D and UI) / Single / 无 mipmap / max 2048 / 不透明 / 普通质量压缩；已有 `.meta` 时保留 GUID。新建的文件夹也会补上文件夹 `.meta`。
- 覆盖前备份到 `Drafts\_battle_bg\_install_backup\`。拒绝写 `Images/Placeholder/*` 和 `battleBackground.protected`（Background2）。
- 来源记录追加到 `Assets/Art/Backgrounds/SOURCES.md`：草稿路径、seed、模型/VAE/采样参数、提示词、许可。
- 编辑器开着时会刷新并回读导入设置；没开时 `.meta` 已写好，下次打开就按它导入。
- 读取这些背景的运行时代码（战斗背景配置表）由 UI 侧负责；本工具只出图和装图。
