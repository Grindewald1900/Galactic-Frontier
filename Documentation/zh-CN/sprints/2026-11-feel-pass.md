# Sprint 小结：feel-pass（2026-11）

> 分支：`design-review/p0-fixes`（未切分支、未 push）  
> 日期：2026-11-15 · Unity 6000.0.85f2 · `unity` CLI / `gf` · 未启 Unity MCP  
> 依据：`26-design-review.md`（决策无反馈）+ tooling 阶段的 LitMotion / UIEffect / UIParticle

---

## 改了什么 / 为什么

把上一轮引入的动效/特效库推广成**统一反馈词汇**：攻击、暴击、护盾、Debuff、资源、升级、Boss、区域、任务完成各有颜色/时长/粒子密度，落到可配置资产，并接到战斗、星图、面板。

---

## 子项与 Commit

| # | 主题 | Commit | 说明 |
| --- | --- | --- | --- |
| 1 | 反馈词汇 + 主题资产 | `05316ea` | `UiFeedbackRules` / `GfUiFeedbackTheme` / `GfUiVisualTheme` + `feedback-vocabulary.md` |
| 2 | 战斗反馈 | `67cf5e4` | 出牌拖尾、命中/暴击/护盾、Debuff 图标、Boss 警告、胜负入场 |
| 3 | 星图 / 探索 | `8ac2235` | 节点解锁 pop、可选分支 pulse、跃迁淡出、战役点动画 |
| 4 | 面板 / 按钮 | `298acce` | 任务/编成/仓库/奖励/主菜单入场；列表交错；LitMotion 悬停按下 |
| 5 | 视觉主题接线 | `73043c7` | `NexusTheme.Visual` + 1600×900 / 1920×1080 可用区校验 |
| 6 | 本小结 + 截图/基线 | `cc05c3d` | `Screenshots/feel-pass/` + baseline 刷新 |

EditMode：**212 passed / 0 failed**（含 `UiFeedbackRulesTests` 8 项）。

---

## 数值表（反馈词汇）

| Kind | 颜色 | 时长 | Peak | 粒子密度 | 抖动 |
| --- | --- | --- | --- | --- | --- |
| NormalAttack | `#E2E8F0` | 0.28 | 1.06 | 0.35 | 8 |
| CriticalHit | `#F87171` | 0.42 | 1.22 | 0.85 | 16 |
| ShieldAbsorb | `#38BDF8` | 0.32 | 1.10 | 0.45 | 4 |
| DebuffApply | `#A78BFA` | 0.36 | 1.14 | 0.55 | 6 |
| ResourceGain | `#E8A832` | 0.55 | 1.08 | 0.70 | 0 |
| CardUpgrade | `#34D399` | 0.48 | 1.16 | 0.60 | 0 |
| BossWarning | `#F87171` | 0.90 | 1.05 | 0.40 | 12 |
| RegionUnlock | `#38BDF8` | 0.70 | 1.12 | 0.65 | 0 |
| QuestComplete | `#E8A832` | 0.60 | 1.10 | 0.75 | 0 |

面板节奏：List stagger 0.045s · Button press 0.94/0.06s · Hover 1.03/0.10s · Jump fade 0.35s。  
权威文档：`Documentation/zh-CN/ui/feedback-vocabulary.md`。  
资产：`Resources/Ui/GfUiFeedbackTheme` · `GfUiVisualTheme` · `GfUiMotionTheme`。

---

## 截图清单（`Screenshots/feel-pass/`）

| 文件 | 内容 |
| --- | --- |
| `01-battle-enc_prologue_sweep.png` | 序章战斗（灼烧 Debuff 图标可见） |
| `02-screen-formation.png` | 编成面板 |
| `03-screen-bridge.png` | 舰桥 + 扇区轮播（解锁灰度/解锁 pop） |
| `04-screen-missions.png` | 任务列表交错入场 |
| `05-screen-mainmenu.png` | 主菜单面板入场 |
| `06-battle-enc_outer_boss.png` | 外缘 Boss 出场 |
| `07-screen-battle_report.png` | 胜负结算面板 |

VisualDiff（对齐全基线）：battle / cards / missions / mainmenu **PASS**（diff &lt; 阈值）；已用本轮截图刷新 `Screenshots/baseline/` 对应文件。

---

## 遗留

- 新档沙盒下 `screen:explore` / `screen:inventory` 仍受功能解锁门（需 claim `ob_formation` / 首胜）；本轮未能稳定截到 explore 节点动画实机帧——代码已接线，解锁后 `gf-verify -Scenes screen:explore,screen:inventory -Label feel-pass -VisualDiff` 即可补。
- 运行时护盾吸收依赖 `DamageEntity.shieldAbsorbed`；战斗模拟器有盾扣减，实战伤害管线尚未普遍写入该字段——`PulseShieldAbsorb` API 已就绪，待伤害结算接线后自动闪青。
- 地图节点 BranchPulse 在 Rebuild 时每帧重建标记，长会话可能累积 loop handle；若卡顿可改为仅对 `selected`/`current` 节点脉冲。

---

## Commit 列表

```
05316ea Add feel-pass feedback vocabulary theme and documentation.
67cf5e4 Wire feel-pass battle feedback for hits, crits, shield, boss, and report.
8ac2235 Add feel-pass starmap and explore node motion.
298acce Unify panel enter, list stagger, and button hover for Nexus screens.
73043c7 Expose GfUiVisualTheme through NexusTheme and document resolution fit.
cc05c3d Document feel-pass sprint and refresh VisualDiff baselines.
```
