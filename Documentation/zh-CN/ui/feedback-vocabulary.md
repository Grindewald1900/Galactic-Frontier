# UI 反馈词汇表（feel-pass）

> 统一战斗 / 星图 / 面板的视觉反馈语言。参数权威：`UiFeedbackRules` + `Resources/Ui/GfUiFeedbackTheme.asset`；基础悬停/出牌/受击仍在 `GfUiMotionTheme`。

## 事件 → 参数

| 事件 | Kind | 颜色 | 时长 (s) | Peak Scale | 粒子密度 | 抖动 | 节奏备注 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 普通攻击 | `NormalAttack` | `#E2E8F0` 白 | 0.28 | 1.06 | 0.35 | 8 | 出牌飞行 + 轻拖尾 + 命中爆点 |
| 暴击 | `CriticalHit` | `#F87171` 红 | 0.42 | 1.22 | 0.85 | 16 | 放大伤害字 + 更强 shake/pulse |
| 护盾吸收 | `ShieldAbsorb` | `#38BDF8` 青 | 0.32 | 1.10 | 0.45 | 4 | 青色闪罩，弱抖动 |
| Debuff 施加 | `DebuffApply` | `#A78BFA` 紫 | 0.36 | 1.14 | 0.55 | 6 | 状态图标弹出 + 边缘紫闪 |
| 资源获取 | `ResourceGain` | `#E8A832` 金 | 0.55 | 1.08 | 0.70 | 0 | 奖励行 → 顶栏资源飞入 |
| 卡牌升级 | `CardUpgrade` | `#34D399` 绿 | 0.48 | 1.16 | 0.60 | 0 | 卡框绿闪 + 轻微放大 |
| Boss 警告 | `BossWarning` | `#F87171` 红 | 0.90 | 1.05 | 0.40 | 12 | 全屏红边脉冲 + 标题横幅 |
| 区域解锁 | `RegionUnlock` | `#38BDF8` 青 | 0.70 | 1.12 | 0.65 | 0 | 节点绽放 + 连线点亮 |
| 任务完成 | `QuestComplete` | `#E8A832` 金 | 0.60 | 1.10 | 0.75 | 0 | 奖励弹窗入场 + 列表交错 |

## 面板 / 控件节奏（共享）

| Token | 默认 | 落点 |
| --- | --- | --- |
| List stagger | 0.045 s / item | `GfUiFeedbackTheme.ListStaggerSeconds` |
| List item enter | 0.18 s / offset Y 16 | `ListItemEnterSeconds` |
| Button press | scale 0.94 / 0.06 s | `ButtonPress*` |
| Button hover | scale 1.03 / 0.10 s | `ButtonHover*` |
| Jump fade | 0.35 s | `JumpFadeSeconds` |
| Node unlock | 0.40 s | `NodeUnlockSeconds` |
| Branch pulse | 0.80 s loop | `BranchPulseSeconds` |
| Outcome banner | 0.55 s | `OutcomeBannerSeconds` |
| Resource fly | 0.50 s | `ResourceFlySeconds` |

## 资产路径

| 资产 | Resources 路径 |
| --- | --- |
| 动效时序 | `Ui/GfUiMotionTheme` |
| 反馈词汇 | `Ui/GfUiFeedbackTheme` |
| 视觉主题（色/字号/圆角/间距/描边/阴影） | `Ui/GfUiVisualTheme` |

API：`GfUiFeedback.Play(kind, …)` / `GfUiMotion.*` / `GfUiVfx.*` / `GfUiEffect.*`。

校验：`UiFeedbackRules.DefaultsAreValid()` + EditMode `UiFeedbackRulesTests`。

## 视觉主题与分辨率

`GfUiVisualTheme` 集中颜色、字号、间距、圆角（8）、描边（1.5）、阴影偏移。  
`NexusTheme.Visual` / `NexusTheme.LayoutFitsReferenceResolutions()` 校验 **1600×900** 与 **1920×1080** 可用内容区（减导航 + 顶栏 + page pad）不小于 960×520。
