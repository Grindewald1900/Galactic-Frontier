# 战斗模拟器与胜率校验

> 文档版本：v1.4（2026-11-21：补战中胜率估计与底部胜率条）  
> 代码：`BattleSimulator`、`EncounterBattleSim`、`BattleWinRateEstimator`、`BattleWinRateTracker`、`WinRateBarRules`；CLI：`gf simulate_battle`  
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


---

## 6. 战中胜率估计（P1 #4）

> 文档版本补充：v1.4（2026-11-21）。离线曲线工具（§1–§5）未改；本节描述战斗进行中的估计器与底部胜率条。

代码：`BattleWinRateEstimator`、`BattleWinRateTracker`、`WinRateBarRules`。EditMode：`BattleWinRateCalibrationTests`、`WinRateBarRulesTests`。

### 6.1 算法

每次行动结算后，把场上存活单位（当前 HP、能量、持续状态等）交给估计器：

1. **即时先验**（蒙特卡洛尚未出数时先显示）：兰彻斯特强度比。对存活单位，`S = ΣHP × ΣATK`，  
   `p₀ = 1 / (1 + (S敌 / S我)^1.5)`（指数 `LanchesterExponent = 1.5`）。  
   边角：敌方 HP 全 0 → 1；我方 HP 全 0 → 0；**双方攻击均为 0 → 0.5**（避免零伤害对打被算成必败）；仅我方 0 攻击 → 0；仅敌方 0 攻击 → 1。
2. **从当前状态续算**：默认 `N = 128` 场，种子由战斗种派生。超时仍判负，故只有胜 / 负，左右相加为 100%。
3. **合成与平滑**：`Combine` 用 Beta(1,1) 后验均值 `(W+1)/(N+2)`，再做指数平滑  
   `p显示 = 0.6 × p旧 + 0.4 × p新`。进行中夹在 1%–99%；决出后为 100% 或 0%。单次变化 ≥ 15% 且已有样本时记为摆动（`IsSwing`）。先验跳到批次结果的抖动不算摆动。

开战前可用既有 `EncounterBattleSim` 整场预测作参考；战中条以估计器快照为准。

### 6.2 底部胜率条

替换原「我方 / 敌方」两条队伍总血条，放在战斗底部状态栏：

| 表现 | 规则（`WinRateBarRules`） |
| --- | --- |
| 填充 | 左绿（`#34D399`）为我方占比，右红（`#F87171`）为敌方；分割线在交界，决出后分割线消失、单色铺满 |
| 数字 | 两端百分比；尚无数据为 `--`；先验阶段数字前加 `~`，填充透明度 0.55 |
| 标签 | 先验显示「估计」类标记；决出后在我方侧显示 VICTORY 或 DEFEAT |
| 动画 | LitMotion 约 0.3 秒过渡；摆动 ≥15% 时中线闪光 |
| 布局 | 按全局字号、日志开合与 4:3 / 16:9 计算左右内边距，条宽不小于 240 |

无数据时条面保持 50/50，避免刚开场闪出 0%。
