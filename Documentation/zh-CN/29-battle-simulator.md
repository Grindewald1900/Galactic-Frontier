# 战斗模拟器与胜率校验

> 文档版本：v1.3（midgame）  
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
| Normal | 1.30 | ~85% |
| Elite | 1.28 | ~60% |
| Boss | 1.16 | ~40%（首次，容差 35–45%） |

区域系数：见 §3。

---

## 3. 技能近似（灼烧 / 眩晕 / 护盾）

`BattleSimulator` 在**大招**时近似常见效果（不影响普攻 CombatMath 主曲线）。玩家侧偏强（Asra/Magki 代理），敌方角色味保留但力度压低，避免 Guard 盾+晕颠覆战力预算。

| 效果 | 规则 |
| --- | --- |
| 灼烧 | 玩家 DoT = ATK × 0.12，持续 3 回合；敌方 Striker/Hunter/Raider = ATK × 0.07 |
| 眩晕 | 玩家 22% 跳过目标下一次行动；敌方 Guard 10% |
| 护盾 | 玩家大招自给吸收盾 ≈ MaxHP × 0.075；敌方 Guard 大招 = MaxHP × 0.10；受伤先扣盾 |

这不是完整技能协程，只用于胜率带校准。

区域系数：裂隙 1.10；锚点 1.00；深渊 1.15；**护航 1.05**（贸易早分叉）；外缘/矿脉 1.00；**中后期精英 `mid_` 1.05**；**信号 Boss `mid_signal` 1.035**。

---

## 4. 章节曲线结果（seed=42，80 场，late-content）

| 遭遇 | 档 | 推荐战力 | 胜率 | 目标 | Δ | 均回合 | 伤害 P50 |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| enc_outer_main | Normal | 487 | 86.3% | 85% | 1.2 | 12.4 | 181 |
| enc_outer_s5 | Elite | 1024 | 55.0% | 60% | -5.0 | 14.7 | 397 |
| enc_outer_boss | Boss | 733 | 41.3% | 40% | 1.2 | 15.1 | 352 |
| enc_mining_main | Normal | 628 | 83.8% | 85% | -1.3 | 13.5 | 257 |
| enc_mining_s5 | Elite | 1185 | 68.8% | 60% | 8.7 | 14.3 | 496 |
| enc_mining_boss | Boss | 839 | 37.5% | 40% | -2.5 | 15.2 | 399 |
| enc_rift_main | Normal | 1181 | 85.0% | 85% | 0.0 | 13.4 | 437 |
| enc_rift_s7 | Elite | 1290 | 71.3% | 60% | 11.3 | 13.9 | 470 |
| enc_frontier_boss | Boss | 1059 | 37.5% | 40% | -2.5 | 15.2 | 499 |
| enc_mid_patrol | Normal | 1348 | 85.0% | 85% | 0.0 | 12.6 | 481 |
| enc_mid_static | Elite | 1571 | 58.8% | 60% | -1.3 | 14.5 | 635 |
| enc_mid_overcharge | Elite | 1514 | 65.0% | 60% | 5.0 | 14.4 | 566 |
| enc_mid_echo | Normal | 1449 | 85.0% | 85% | 0.0 | 13.0 | 542 |
| enc_mid_signal | Boss | 2081 | 38.8% | 40% | -1.3 | 15.5 | 976 |

容差：普通/精英 ±22%；Boss 首次目标带 **35–45%**。`Targets within ±22%: OK`。权威副本：`Screenshots/late-content/10-battle-sim-chapter.*`。

---

## 5. 用法

```powershell
unity command gf simulate_battle -- --fights 80 --seed 42 --format json
unity command gf simulate_battle -- --encounter-id enc_mid_patrol --fights 80 --format json
unity command gf simulate_battle -- --encounter-id enc_mid_overcharge --fights 80 --format json
unity command gf simulate_battle -- --encounter-id enc_mid_echo --fights 80 --format json
unity command gf simulate_battle -- --encounter-id enc_mid_signal --fights 80 --format json
```
