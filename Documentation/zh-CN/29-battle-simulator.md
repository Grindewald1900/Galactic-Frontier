# 战斗模拟器与胜率校验

> 文档版本：v1.0  
> 代码：`BattleSimulator`、`EncounterBattleSim`；CLI：`gf simulate_battle`  
> 关联：`12-auto-battle.md`、`27-card-balance.md`、`28-enemy-design.md`

---

## 1. 工具

| 入口 | 作用 |
| --- | --- |
| EditMode `BattleSimulatorTests` | 确定性 / 批次 / 章节曲线带 |
| `unity command gf simulate_battle` | 空 `encounter-id` → 章节表；否则单遭遇 |
| Editor 菜单 Debug/Simulate Battle Curve | 同上 |
| 输出 | `Temp/gf-battle/*.csv` + `*.md` |

参数：`--fights`（默认 80）、`--seed`（默认 42）。

## 2. 推荐战力含义

- **敌方分** = `EnemyCatalog.RecommendedPower`（敌人 Score 之和；Boss 多阶段 HP 合计）。
- **玩家推荐战力** = 敌方分 × 档位系数 × 区域系数（`EncounterBattleSim.RecommendedPlayerPower`）。
- `NodeCampaignCatalog` 阶段 tip 使用**玩家推荐战力**。
- 模拟时玩家编队人数与敌方人数对齐（避免行动次数碾压）。

| 档 | 基础系数 | 目标胜率 |
| --- | ---: | ---: |
| Normal | 1.25 | ~85% |
| Elite | 1.22 | ~60% |
| Boss | 1.05 | ~40%（首次） |

区域系数：裂隙 1.10；锚点 1.00；深渊/护航 1.15；外缘/矿脉 1.00。

## 3. 章节曲线结果（seed=42，80 场）

| 遭遇 | 档 | 推荐战力 | 胜率 | 目标 | Δ | 均回合 | 伤害 P50 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| enc_outer_main | Normal | 469 | 85.0% | 85% | 0.0 | 12.1 | 169 |
| enc_outer_s5 | Elite | 976 | 58.8% | 60% | -1.3 | 14.6 | 370 |
| enc_outer_boss | Boss | 664 | 51.3% | 40% | 11.3 | 14.9 | 321 |
| enc_mining_main | Normal | 604 | 81.3% | 85% | -3.8 | 12.9 | 234 |
| enc_mining_s5 | Elite | 1130 | 58.8% | 60% | -1.3 | 14.5 | 454 |
| enc_mining_boss | Boss | 740 | 52.5% | 40% | 12.5 | 14.9 | 355 |
| enc_rift_main | Normal | 1136 | 75.0% | 85% | -10.0 | 14.0 | 414 |
| enc_rift_s7 | Elite | 1229 | 62.5% | 60% | 2.5 | 14.2 | 436 |
| enc_frontier_boss | Boss | 959 | 47.5% | 40% | 7.5 | 15.0 | 459 |

容差 ±22%。`Targets within ±22%: OK`。

## 4. 用法

```powershell
unity command gf simulate_battle -- --fights 80 --seed 42 --format json
unity command gf simulate_battle -- --encounter-id enc_outer_boss --fights 100 --format json
```
