# 战斗模拟器与胜率校验

> 文档版本：v1.1（leftovers）  
> 代码：`BattleSimulator`、`EncounterBattleSim`；CLI：`gf simulate_battle`  
> 关联：`12-auto-battle.md`、`27-card-balance.md`、`28-enemy-design.md`

---

## 1. 工具

| 入口 | 作用 |
| --- | --- |
| EditMode `BattleSimulatorTests` | 确定性 / 批次 / 章节曲线带 / Boss 35–45% |
| `unity command gf simulate_battle` | 空 `encounter-id` → 章节表；否则单遭遇 |
| Editor 菜单 Debug/Simulate Battle Curve | 同上 |
| 输出 | `Temp/gf-battle/*.csv` + `*.md` |

参数：`--fights`（默认 80）、`--seed`（默认 42）。

---

## 2. 推荐战力含义

- **敌方分** = `EnemyCatalog.RecommendedPower`（敌人 Score 之和；Boss 多阶段 HP 合计）。
- **玩家推荐战力** = 敌方分 × 档位系数 × 区域系数（`EncounterBattleSim.RecommendedPlayerPower`）。
- `NodeCampaignCatalog` 阶段 tip 使用**玩家推荐战力**。
- 模拟时玩家编队人数与敌方人数对齐（避免行动次数碾压）。

| 档 | 基础系数 | 目标胜率 |
| --- | ---: | ---: |
| Normal | 1.25 | ~85% |
| Elite | 1.22 | ~60% |
| Boss | 0.99 | ~40%（首次，容差 35–45%） |

区域系数：裂隙 1.10；锚点 1.00；深渊/护航 1.15；外缘/矿脉 1.00。

---

## 3. 技能近似（灼烧 / 眩晕）

`BattleSimulator` 在玩家**大招**命中时近似常见角色技能（不影响普攻 CombatMath 主曲线）：

| 效果 | 规则 |
| --- | --- |
| 灼烧 | DoT = ATK × 0.12，持续 3 回合；刷新而非无限叠层 |
| 眩晕 | 25% 概率使目标跳过下一次行动 |

这不是完整技能协程，只用于胜率带校准。

---

## 4. 章节曲线结果（seed=42，80 场）

| 遭遇 | 档 | 推荐战力 | 胜率 | 目标 | Δ | 均回合 | 伤害 P50 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| enc_outer_main | Normal | 469 | 90.0% | 85% | 5.0 | 11.8 | 165 |
| enc_outer_s5 | Elite | 976 | 61.3% | 60% | 1.2 | 14.3 | 362 |
| enc_outer_boss | Boss | 626 | 41.3% | 40% | 1.2 | 15.2 | 296 |
| enc_mining_main | Normal | 604 | 83.8% | 85% | -1.3 | 12.8 | 232 |
| enc_mining_s5 | Elite | 1130 | 71.3% | 60% | 11.3 | 14.2 | 449 |
| enc_mining_boss | Boss | 716 | 35.0% | 40% | -5.0 | 15.3 | 335 |
| enc_rift_main | Normal | 1136 | 80.0% | 85% | -5.0 | 13.7 | 406 |
| enc_rift_s7 | Elite | 1229 | 71.3% | 60% | 11.3 | 13.7 | 431 |
| enc_frontier_boss | Boss | 904 | 35.0% | 40% | -5.0 | 15.3 | 419 |

容差：普通/精英 ±22%；Boss 首次目标带 **35–45%**。`Targets within ±22%: OK`。

矿核巨兽阶段 HP 微调至 210/158，使矿脉 Boss 落入 35–45%。

---

## 5. 用法

```powershell
unity command gf simulate_battle -- --fights 80 --seed 42 --format json
unity command gf simulate_battle -- --encounter-id enc_outer_boss --fights 100 --format json
```
