# Sprint：cards-enemies（卡牌数值 + 敌方设计 + 战斗模拟）

> 分支：`design-review/p0-fixes`（未切分支、未 push）  
> 依据：[26-design-review.md](../26-design-review.md) 数值曲线 / 战斗手感；[27](../27-card-balance.md) / [28](../28-enemy-design.md) / [29](../29-battle-simulator.md)  
> Unity：6000.0.85f2 + `unity` CLI（不用 Unity MCP）

---

## 总览

| # | 主题 | Commit | 截图 / 产物 |
| --- | --- | --- | --- |
| 1 | 卡牌统一战力公式 + 职业预算 + 稀有度/专精修正 | `375cec7` | 数值表见 `27-card-balance.md` |
| 2 | 敌方 Normal/Elite/Boss 机制分档 | `7c9ec26` | `28-enemy-design.md` |
| 3 | 战斗模拟器 + 章节胜率带 | `9269a61` | `Screenshots/cards-enemies/battle-sim-chapter.*` |
| 4 | 截图 + 本小结 + `gf-verify` StrictMode 修复 | （见下方列表末条） | `Screenshots/cards-enemies/01–07` |

每项：`unity recompile` → EditMode 全过 → 相关 `gf` / 截图 → console 无新 error。

---

## 1. 卡牌数值

**为什么：** 诊断报告指出战力尺度混乱、套装专精随机、抽卡权重截断到 10000。

**改了什么：**

- `CombatPowerRules`：玩家/敌人共用 Score。
- `CardBalanceRules`：等级曲线 + 职业乘子 + 稀有度预算；`BuildMarkdownTable()` 生成卡牌表。
- 角色套装专精改为 `ExpertiseMidpoint` 确定性中点。
- `GetCardTier` 使用完整权重和（不再截断 10000）。
- 文档：`27-card-balance.md`；同步 `19`。

**数值要点：** Lv1 裸卡战力 **242**；期望表见文档 §3（Asra Lv1/E≈251 … Magki≈303）。

---

## 2. 敌方设计

**为什么：** 精英/Boss 不能只是数值放大。

**改了什么：**

- `EnemyTierRules`：区域机制（指挥光环、钻艇护盾、相位、噬能、标记集火、熵幕等）。
- 外缘以外精英/锚点 Boss 改为 authored profile；`EncounterCatalog` 标 `Elite`/`Boss`。
- 文档：`28-enemy-design.md`。

---

## 3. 战斗模拟器

**为什么：** 需要可复现工具验证「推荐战力」胜率带。

**改了什么：**

- `BattleSimulator`（纯规则）+ `EncounterBattleSim`（遭遇/章节曲线）。
- CLI：`gf simulate_battle`；菜单 Debug/Simulate Battle Curve。
- 阶段 tip 改为**玩家推荐战力**（敌方分 × 档位/区域系数）。
- 文档：`29-battle-simulator.md`；结果表（seed=42，80 场）落在容差 ±22% 内。

| 档 | 目标 | 外缘样本 |
| --- | ---: | ---: |
| Normal | ~85% | 85.0% |
| Elite | ~60% | 58.8% |
| Boss | ~40% | 51.3% |

---

## 4. 截图清单

| 文件 | 内容 |
| --- | --- |
| `01-cards-list.png` | 卡牌列表（Asra/Magki/Sernia） |
| `02-card-detail.png` | 卡牌详情（Sernia：ATK/HP/DEF/POW=242） |
| `03-formation.png` | 编队页 |
| `04-battle-outer-main.png` | 外缘巡逻 3v2（Lane Raider/Scout） |
| `05-battle-outer-elite.png` | 精英封锁（Elite Command / Blockade / Rear Raider） |
| `06-battle-outer-boss.png` | 劫掠旗舰·Shield Hull |
| `07-battle-mining-boss.png` | 矿核巨兽战 |
| `battle-sim-chapter.csv/.md` | 章节胜率模拟报告 |

解锁卡牌页：`gf jump_quest --quest-id ob_first_battle`（会 Claim `ob_formation`）。  
战斗截图：`jump_battle` 后用 `script eval --file Temp/gf-capture-live.cs` 抓当前 Game 视图（勿用 `capture_screen battle`，其会重进序章遭遇）。

---

## 遗留问题

1. 敌方卡面多为 `ENEMY PLACEHOLDER`，需后续替换美术（`Assets/Art/Placeholder/`）。
2. 模拟器未建模完整技能协程（灼烧/眩晕等），胜率带是攻防/先手近似。
3. `gf capture_screen battle` 仍写死序章入口，建议后续改成「若已在 BattleScene 则只截图」。
4. Boss 首次目标 40% 在外缘实测约 50%，仍在容差内；若要更贴 40% 可微降 Boss 系数。
5. 敌方 placeholder 上挂灼烧时 `DebuffManager.UpdateDebuffUI` 会 NRE（既有问题，截图过程复现）；不影响模拟器。

---

## Commit 列表

以 `git log` 为准（本文件提交后末条哈希会落在该 commit 自身）：

```
375cec7 Unify card combat power budgets and fix rarity/expertise outliers.
7c9ec26 Give elites and bosses distinct region mechanisms, not flat stat scales.
9269a61 Add headless battle simulator and calibrate chapter win-rate bands.
…… Document cards-enemies sprint shots and harden gf-verify path parsing.
```
