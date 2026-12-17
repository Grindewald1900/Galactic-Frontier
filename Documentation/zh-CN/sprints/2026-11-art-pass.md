# Sprint 小结：art-pass（2026-11）

## 改了什么 / 为什么

用本机 ComfyUI（`Tools/gf-comfy`）批量产出风格一致的占位美术并接入运行时：图标去共用、敌人按阵营/角色立绘、卡面按 archetype 插画、星域背景底板；同步补齐 rembg、`z_image_turbo` 工作流与模型默认选型文档。

## 子项与 Commit

| 子项 | Commit | 说明 |
| --- | --- | --- |
| 1 gf-comfy 遗留 | `062ecad` | rembg 重跑上一轮 10 头像+8 图标；新增 Z-Image Turbo API 模板；对比后默认 icon/bg=`z_image`、portrait/card-art=`illustrious`；许可证登记 |
| 2 物品图标 | `07b6d81` | 32 枚独立 z_image 图标；去掉 Steel/Reactor/Synth 共用键；`validate_icons` 清零；art-pass Domain 规则与 EditMode 测试一并落地 |
| 3 敌人头像 | `2fbffe5` | 19 张 Illustrious+rembg 阵营/角色立绘，写入 `Cards/Characters`；`EnemyPortraitRules` 路由 |
| 4 卡面插画 | `ce3e9d1` | attack/defense/skill/tech 四张竖构图；`CardArtRules` → `Card` / `NexusCardVisual` |
| 5 星域背景 | `542f076` | outer/mining/convoy/rift/abyss/anchor 六张 z_image 背景；Explore/BattleChrome 接入 |
| 6 截图与小结 | `3c7d3d9` | VisualDiff 四屏、基线更新、本小结 |

## 模型默认（对照后）

| 类型 | 引擎 | 权重 | 许可 |
| --- | --- | --- | --- |
| icon / background | z_image | `z_image_turbo_bf16` + `qwen_3_4b` + `ae` | Apache-2.0 |
| portrait / card-art | illustrious | `Illustrious-XL-v1.1` | 模型卡（仅占位草稿） |

详见 `Documentation/zh-CN/art/style-guide.md` §6.1、`Documentation/zh-CN/tools/third-party-licenses.md`。

## 数值 / 映射表

| 规则 | 位置 |
| --- | --- |
| 图标准入化（含 Steel→`res_scrap` 等，不再多键塌缩到同一图） | `PlaceholderIconRules` |
| 敌人阵营×角色立绘键 | `EnemyPortraitRules` / `EnemyCatalog.PortraitKeyFor` |
| 卡面 archetype→`card_*` | `CardArtRules` |
| 区域/遭遇→`bg_*` | `RegionBackgroundRules` |

产线图标：`Steel`/`Reactor`/`Synth` → `fac_armor`/`fac_reactor`/`fac_synth`。

## 截图清单

| 文件 | 内容 |
| --- | --- |
| `Screenshots/art-pass/01-battle-enc_prologue_sweep.png` | 战斗（敌人立绘 + 区域底板尝试） |
| `Screenshots/art-pass/02-screen-inventory.png` | 仓库（独立 AI 图标） |
| `Screenshots/art-pass/03-screen-formation.png` | 编成/卡组 |
| `Screenshots/art-pass/04-screen-explore.png` | 星图 |
| `Screenshots/art-pass/after-*.png` | 同上副本，便于前后对比 |
| `Screenshots/baseline/{battle,screen-*}.png` | 已用本轮截图刷新基线 |
| `Screenshots/diff/art-pass/` | VisualDiff 报告 |

生成溯源：`Assets/Art/Placeholder/SOURCES.md`（模型、工作流、种子、提示词）。

## 测试

EditMode：**204 passed / 0 failed**（含 `ArtPassRulesTests`、`PlaceholderIconsTests`、`EnemyPortraitTests`）。  
`gf validate_icons`：OK（30 items / 30 unique）。

## 遗留

- 战斗场景仍以 3D 舱内镜头为主；`BattleChrome` 区域底板为半透明叠加，观感弱于独立 2D 背景——后续可把主相机清色或换 URP 背景图。
- 序章 Sweep Drone（Striker→`enemy_raider`）在部分截图仍偏暗；需再看 rembg 边缘与 Sprite 导入尺寸是否压暗。
- 星图 `MapBackdrop` 上仍叠程序星点，AI 背景对比度被稀释。
- `gf-verify.ps1` 已对缺失 `frameCount` 做空保护；Play Mode 状态字段若再变需跟 CLI 同步。
- Illustrious 权重许可仅作内部占位；发行前须替换或复核模型卡。
- 批量出图后务必 `gf_comfy.py --free`（本机 32GB）。
