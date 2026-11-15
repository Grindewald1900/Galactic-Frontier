# Sprint 小结：tooling（2026-11）

## 改了什么 / 为什么

把自动化接到视觉表现与美术生产：可商用开源库（MIT/ISC/Apache）做动效、特效、Canvas 粒子、截图回归、Comfy 出图；规则写入 skill / `.cursor/rules`，避免再靠 MCP。

## 子项与 Commit

| 子项 | Commit | 说明 |
| --- | --- | --- |
| 0 EditMode 复核 | （验证） | Editor PID 69912 时 EditMode **193 → 200** 全过（后含 motion/effect 测试） |
| 1 LitMotion | `86a4029` | `GfUiMotion` + theme；战斗悬停/受击/伤害字/面板入场 |
| 2 UIEffect | `a735164` | 稀有度发光 / 灰度 / 选中描边；Mask 采样上限 |
| 3 UIParticle | `01d5ade` | `vfx_play_trail_hit` / `vfx_resource_gain` prefab |
| 4 Visual diff | `349fdfc` | `Tools/gf-visual-diff` + `gf-verify -VisualDiff` + baseline |
| 5 Comfy | `8b3fc97` | `Tools/gf-comfy` + style-guide；在线生成 10 头像 + 8 图标试样并替换占位 |
| 6 Agent 规则 | `f6d77cb` | `.cursor/rules/gf-unity-ugui.mdc` + skill + 本小结 |

## 许可证表

见 `Documentation/zh-CN/tools/third-party-licenses.md`。

## 数值 / 主题表（动效）

| Token | 默认 |
| --- | --- |
| Hover lift | 18px / 0.14s / scale 1.06 |
| Play flight | 0.28s / arc 48px |
| Hit shake | 0.18s / strength 10 |
| Hit pulse | scale 1.08 / 0.12s |
| Damage pop | 0.55s / rise 36px |
| Panel enter | 0.22s / offset Y 24 |
| UIEffect max sampling (masked) | 0.35 |

资产：`Resources/Ui/GfUiMotionTheme.asset`。

## 截图清单

| 文件 | 内容 |
| --- | --- |
| `Screenshots/tooling/01-battle-enc_prologue_sweep.png` | 战斗（动效/特效接线后） |
| `Screenshots/tooling/02-quest-ch1_formation.png` | 任务跳转 |
| `Screenshots/tooling/03-screen-formation.png` | 编成 |
| `Screenshots/baseline/*.png` | 六屏基线（1600×900） |
| `Screenshots/diff/tooling-baseline/report.md` | 自比对 PASS |

## 遗留

- Unity Editor 在出图替换阶段断开（`editors running` 为空）；未能再截「新头像/图标」进战斗与仓库。重开编辑器后请跑：
  `.\Tools\gf-verify.ps1 -Scenes battle:enc_prologue_sweep,screen:inventory -Label tooling -VisualDiff`
- `explore` 对新号锁定至编成任务；基线 explore 暂用 polish 截图。
- rembg 已装入 `Tools/gf-comfy/.venv`（`rembg[cpu]==2.0.69`）；首轮生成时尚未装上，图标/头像未抠底——需要时可重跑 `gf_comfy.py`。
- Comfy 当前 API 列出的 checkpoint 主要为 Illustrious XL；`z_image_turbo` 在 diffusion_models，需另图工作流才能直接用。
