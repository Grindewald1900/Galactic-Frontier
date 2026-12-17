# Sprint：midgame（第 4–6 章主线 + 中后期经济）

> 分支：`design-review/p0-fixes`（未切分支、未 push）  
> 日期：2026-11-15 · Unity 6000.0.85f2 · `unity` CLI / `gf` · 未启 Unity MCP  
> 依据：`26-design-review.md`、`25-mvp-quest-flow.md`、`15-economy.md`、`28-enemy-design.md`

---

## 总览

| # | 主题 | Commit | 截图 / 产物 |
| --- | --- | --- | --- |
| 1 | Ch4–6 大纲入文档 | `a2436b7` | `25` / `15` / PRODUCT-STATUS |
| 2 | Catalog CH-11…18 | `a3ea342` | `validate_quests`；任务面板 CH-11/14 |
| 3 | 中后期经济沉 + 18h 模拟 | `f96056b` | `economy-sim-18h.csv/.md` |
| 4 | 中后期遭遇 + 胜率校准 | `a18e95e` | `10-battle-sim-chapter.md`；`enc_mid_*` |
| 5 | 截图验收 + 冲刺小结 | `a3c51f9` | `01`…`13` 下表 |

EditMode：**188 passed / 0 failed**。`gf validate_quests` / 章节战斗曲线 `Targets within ±22%: OK`。

---

## 1. 第 4–6 章大纲

**为什么：** 诊断报告指出 Ch3 后缺主线与中后期经济骨架。

**落地：** `Documentation/zh-CN/25-mvp-quest-flow.md` §1.2、`15-economy.md` §0.2。

| 章 | 剧情目标 | 区域 | 关键 Boss / 遭遇 | 解锁 |
| --- | --- | --- | --- | --- |
| 4 汇合 | 补第二航线 → 深渊汇合 → 产线上线 | 中段分叉剩余 / 深渊 / 工坊 | 深渊战役 | 产线主沉、残片种子 |
| 5 工业 | 产线 T2 + 舰装加压 | 工坊 / 舰船 | `enc_mid_static`（旁支） | 陡峭模块成本、残片税 |
| 6 信号 | 稀有囤积 → 第二前沿信号 | 锚点残骸 / 叙事 | `enc_mid_signal` | 叙事收束，不开第二星域 |

---

## 2. 任务 Catalog

- 新增故事线 **CH-11…CH-18**（59 条总定义）；前置线性依赖；奖励含信用 / 残片 / 招募券等。
- 与真分叉一致：CH-11 要求中段航标 ≥2；CH-12/13 对齐深渊 `prereqAny`；CH-14 绑定产线建造。
- CH-18：`flags.secondSignalHeard` **或** 通关 `enc_mid_signal`（`QuestService.NotifyEncounterVictory`）。
- `gf-verify` / `jump_quest` 认 `CH-11`…`CH-18` displayId。

---

## 3. 中后期经济

**实现：** `MidgameEconomyRules`；舰船 Lv≥4 残片税；产线升级附加残片；`simulate_economy --hours 18`。

**18h 摘要（seed 样本，权威见 `Screenshots/midgame/economy-sim-18h.*`）：**

| Hour | Ch | Iron | Scrap | Parts | Nav | Credits |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 1 | 238 | 0 | 8 | 0 | 130 |
| 10 | 4 | 2194 | 0 | 97 | 4 | 30 |
| 18 | 6 | 3306 | 0 | 209 | 8 | 50 |

观察：废料/维修包被沉打到 ~0；残片稳定个位数，无商店通胀。

---

## 4. 敌人 / 遭遇

| 遭遇 | 档 | 机制 | 胜率（80 场 seed=42） | 目标 |
| --- | --- | --- | ---: | ---: |
| `enc_mid_static` | Elite | `static_field` | **58.8%** | 60% |
| `enc_mid_signal` | Boss | `signal_jam` + 多阶段 | **38.8%** | 40% |

区域系数：`mid_` 1.05；`mid_signal` 1.035。文档 `28` / `29` 已同步。章节曲线扩到 **11** 行。

---

## 5. 截图清单（`Screenshots/midgame/`）

| 文件 | 内容确认 |
| --- | --- |
| `01-quest-ch4_second_spur.png` | CH-11 进行中 |
| `02-screen-missions.png` / `05-screen-missions.png` | 任务面板 |
| `03-screen-explore.png` / `13-screen-explore.png` | 星图 |
| `04-quest-ch4_line_online.png` | CH-14 进行中（CH-11…13 已完成） |
| `08-quest-ch6_second_signal.png` | CH-18 进行中（骨架链通） |
| `11-battle-enc_mid_static.png` | 静电场编队实战 |
| `12-battle-enc_mid_signal.png` | 第二前沿信号拦截实战 |
| `10-battle-sim-chapter.md/.csv` | 胜率表 |
| `economy-sim-18h.md/.csv` | 经济曲线 |

`jump_battle` 链式跳转：已在 BattleScene 时先停甲板再 `LaunchEncounter`（可连打 mid 遭遇）。

---

## 遗留

- Ch5–6 任务仍是**骨架**（完成条件可调，遭遇未绑进 `NodeCampaignCatalog` 主战役）。
- 章节 UI 仍把 midgame 故事挂在「第一章」页签下（display 分组待 UI 冲刺）。
- `enc_mid_*` 未进星图节点阶段；仅 Catalog + debug jump。
- 铁矿库存偏高（有软卖上限）；可再压采集或加深产线沉。
- 无关脏文件（`.meta` / `.plastic` / `.vscode`）未提交。

---

## Commit 列表（本阶段）

```
a2436b7 Document midgame chapters 4-6 outline and economy sinks.
a3ea342 Add midgame story quests CH-11 through CH-18.
f96056b Tune midgame economy sinks through chapter 6.
a18e95e Add midgame residual encounters and calibrate win rates.
a3c51f9 Verify midgame Ch4 screenshots and document the sprint.
```
