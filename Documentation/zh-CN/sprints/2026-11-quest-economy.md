# Sprint：quest-economy（主线第 1–3 章 + 经济闭环）

> 分支：`design-review/p0-fixes`（未切分支、未 push）  
> 依据：[26-design-review.md](../26-design-review.md) P1 主线可读性 / 经济一遍过  
> Unity：6000.0.85f2 + `unity` CLI（不用 Unity MCP）

---

## 总览

| # | 主题 | Commit | 截图 |
| --- | --- | --- | --- |
| 1 | 主线第 1–3 章流程 + 校验器 + 单主目标追踪 | `180b9f2` | `Screenshots/quest-economy/01–06`（任务面板） |
| 2 | 资源分层 / 源沉 / 价格 / 模拟器 | `167e935` | `07` 背包、`08` 制造；`economy-sim-6h.*` |
| 3 | 沙盒新玩家复核 + 本小结 | `b923e62` | `Screenshots/quest-economy/sandbox/` |

每项：`unity recompile` → EditMode 全过 → `gf-verify` / `gf validate_*` → console 无新 error。

---

## 1. 主线第 1–3 章

**为什么：** 诊断报告指出 OB/CH/EX 抢注意力、CH-09 与商店脱节、制造缺零件种子。

**改了什么：**

- `QuestDef` 增加 `chapterGroup`、`teachingIntent*`；CH-00…10 与 OB 打上 1/2/3 章标签与教学句。
- 奖励：CH-03/06 种子 `mat_repair_parts`；CH-05 加废料；CH-08 能量芯；CH-09 合金板并 **链接 OB-05**，完成条件加 `shopTradedOnce`。
- 追踪器只强调「当前主目标」；OB 折成勾选；远征显示区域进度条。
- `QuestCatalogValidator` + `gf validate_quests` / Editor 菜单。
- 文档 25：§1.1 主线流程表（权威）。

**数值要点：** 零件种子 CH-03×3 + CH-06×2，保证 CH-07 自制维修包可达。

---

## 2. 经济闭环

**为什么：** 合金板/零件无稳定自制入口；战剂/纳米膏假商店；维修包商店相对自制优势不够清晰。

**改了什么：**

- `ResourceTier`：Raw → Refined → Component → Gear。
- 新配方：`rcp_stamp_alloy`、`rcp_salvage_parts`、`rcp_make_plasma_blade`。
- 删除 `con_stim` / `con_nano_paste`。
- 采集周期拍板 **30s**（第 1–3 章）。
- 星港价：维修包 **35**；零件 8；合金 18；铁矿 6 等（见 `EconomyBudgetRules` / `NpcShopCatalog`）。
- `EconomyIntegrityValidator`、`EconomySimulator`、`EconomyBudgetRules`；CLI：`validate_economy`、`simulate_economy`。
- 文档 15 §0 分层 + 前 3 章小时预算表。

**前 3 章小时预算（摘要）：**

| 章 | 铁矿/h | 废料/h | 晶砂/h | 菌毯/h | 能量/h | 零件产能/h | 包产能/h | 包沉/h |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 240 | ~24 | 0 | 0 | 0 | 180 | 80 | 2 |
| 2 | 240 | ~30 | 240 | 240 | 0 | 180 | 80 | 3 |
| 3 | 240 | ~36 | 240 | 240 | 120 | 180 | 80 | 4 |

6h 模拟样本：`Screenshots/quest-economy/economy-sim-6h.csv`。

---

## 3. 沙盒截图清单

| 文件 | 内容 |
| --- | --- |
| `01-quest-ch1_outer_cleanup.png` | CH-03 进行中（任务面板） |
| `05-quest-ch1_expedition_prep.png` / missions | 章末任务列表推进 |
| `07-screen-inventory.png` | 背包含废料/铁矿/零件/合金/维修包 |
| `08-screen-crafting.png` | 制造列表含合金板、维修零件、维修包 |
| `sandbox/*` | 新玩家复核：missions / inventory / crafting |
| `economy-sim-6h.csv` / `.md` | 模拟报告 |

---

## 遗留问题

1. 设施 `mod_*` 与舰船模块命名碰撞（P1 #6）未改，避免大范围重命名。
2. 军粮仍是软沉（卖店），未做战斗回复效果。
3. 采集 30s 仅锁第 1–3 章语义；后期若要拉长需内容侧分期，不要静默改常量。
4. 启动期已知 NRE（`CardListManager` / `MainScrollController`）仍在，与本阶段无关。
5. `gf-verify` 同 Label 会按序号覆盖同名文件；本轮用 `07`/`08` 与 `sandbox/` 子目录避免冲掉任务面板图。

---

## 工具登记

- `gf validate_quests` / `validate_economy` / `simulate_economy`
- 菜单：`Tools/Galactic Frontier/Debug/Validate *`、`Simulate Economy (6h)`
- 文档：`Documentation/zh-CN/tools/gf-cli-debug.md`、skill `gf-cli-debug`
