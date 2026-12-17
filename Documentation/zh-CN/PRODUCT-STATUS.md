# 产品与文档状态（唯一权威）

> 更新日期：2026-12-10（新增 [31](31-longterm-economy-and-equipment.md) 长期经济与装备**已批准规格**；19 号文档按手绘修正 Magki / Ibalon 外观）  
> 上次更新：2026-11-21（试玩 P0/P1：字号与战斗 UI、实时胜率条、任务 V2 五分类；见 `sprints/2026-11-playtest-p0-p1.md`）  
> **本文是唯一**记录实现状态 / 验收完成度的地方。规则文档不写「已落地」。  
> 叙事权威：[03-worldbuilding.md](03-worldbuilding.md)（v1.3）。舰队/探索度：[21](21-fleet-factions-and-exploration.md)。航网探索：[20](20-stellar-map-and-navigation.md)。程序生成航网：[23](23-procedural-universe-generation.md)（M3 试点已落地）。首章前期 Wave A：[24](24-early-chapter-experience.md)（附录分镜；任务权威见 [25](25-mvp-quest-flow.md) / [30](30-p1-quest-rework.md)）。成长权威：[19](19-characters-and-progression.md)（代码能级费用以 `ProgressionCatalog` 为准）。

---

## 1. 如何使用

| 角色 | 阅读 |
| --- | --- |
| 新人 | [README](README.md) → 本文 → [03-worldbuilding](03-worldbuilding.md) |
| 实现 | 本文查状态 → 读 `11`–`23` 规则 → [10-mvp-development-plan](10-mvp-development-plan.md) |
| 改语义 | 升对应文档主版本 + 更新本文 +（若触 §20/§22）改 [02](02-core-product-design.md) |

**实现状态**：已实现 / 部分 / 未开始 / —（不适用）

---

## 2. MVP 总览

| 指标 | 值 |
| --- | --- |
| 相对 [02](02-core-product-design.md) §16.1 | **约 85%** |
| 核心循环 | 战斗→区域→采集/制造→NPC→成长，已打通 |
| 里程碑 | M0–M4 已达成；**M5 接近**（引导/星域/招募/36 人已通） |
| MVP 缺口 | 角色扩至 50（可选）、抽卡概率公示/十连折扣、装备深度与消耗品效果 |
| 后 MVP 缺口 | 舰队/探索度（21）、星图 M3+（20：信标跃迁/完整宇宙交互）、程序生成航网深化（23：热力图 UI；CLI 报告已有 `gf report_map`） |
| **P6 UX** | 指挥官循环 / 五级 IA / 缺口跳转 — 见 [22](22-ux-loop-and-ia.md)；**M6 未验收** |
| **试玩范围** | 2026-11-19 批准：P0（#1 #2 #3 #6 #7）与 P1（#4 #5 #8）连续推进；**P2（#9 阵营/NPC、#10 星域内层随机化）先不动**；2026-12-10 Yi 重新批准 P2，纳入 [31](31-longterm-economy-and-equipment.md) §11 路线图第 5–6 阶段 |

---

## 3. 文档对照表

| # | 文档 | 类型 | 实现 | 验收 | 说明 |
| ---: | --- | --- | --- | --- | --- |
| 02 | [core-product-design](02-core-product-design.md) | 产品 | — | — | MVP 约束 |
| 03 | [worldbuilding](03-worldbuilding.md) | 设定 | — | — | **叙事权威 v1.3** |
| 04–09 | 工程文档 | 工程 | — | — | 05 仍可能写旧章节服务；任务运行时以 `QuestServiceV2` / `IQuestBoard` 为准 |
| 10 | [mvp-development-plan](10-mvp-development-plan.md) | 计划 | — | — | 阶段任务；近期顺序见 §10 |
| 11 | [deck-and-occupation](11-deck-and-occupation.md) | 规则 | 已实现 | 完成 | 多卡组占用；开局 **2** 个解锁卡组槽 |
| 12 | [auto-battle](12-auto-battle.md) | 规则 | 部分 | 进行中 | 策略深度仍薄；装备最低战力加成已接线（P0）；战中 UI 见 §5 摘录（字号、脚部特效、日志拉手、胜率条） |
| 13 | [region-and-ship](13-region-and-ship.md) | 规则 | 已实现 | 进行中 | **六节点皆多阶段**（外缘 6 / 矿脉 6 / 裂隙 8 / 深渊 8 / 护航 7 / 锚点 8，合计 43） |
| 14 | [idle-and-offline](14-idle-and-offline.md) | 规则 | 部分 | 进行中 | 阶段 2 采集 / 阶段 3 战斗挂机；**有效时间内 yield=100%**；采集默认周期代码为 **30s** |
| 15 | [economy](15-economy.md) | 规则 | 部分 | 进行中 | 手动制造 + **流水线已实现**（`ProductionLineService` / `ProductionLinesScreen`；三条线 `line_metallurgy` / `line_energy` / `line_synthesis`）。文档 15 品类 id 仍可能与代码不一致 |
| 16 | [market-and-card-trade](16-market-and-card-trade.md) | 规则 | 部分 | 进行中 | Solo NPC；玩家市场 Online |
| 17 | [sector-and-onboarding](17-sector-and-onboarding.md) | 内容 | 部分 | 进行中 | 六区阶段遭遇已接；旧教学五步已映射进 V2 分类（见 [30](30-p1-quest-rework.md) §4） |
| 18 | [online-and-play-modes](18-online-and-play-modes.md) | 方向 | — | — | 位面/Hub；MVP 不做 |
| 19 | [characters-and-progression](19-characters-and-progression.md) | 内容 | 部分 | 进行中 | 三层 XP / 能级突破（代码：废料+信用）已通；文档 19 中 flux/任务门未实现 |
| 20 | [stellar-map-and-navigation](20-stellar-map-and-navigation.md) | 规则/方向 | 部分 | 进行中 | 六节点远征 + POI 侧点（§2.3）；宇宙层见 **23** |
| 21 | [fleet-factions-and-exploration](21-fleet-factions-and-exploration.md) | 规则 | 未开始 | — | 舰队/卡关/探索度设定已拍板；**P2 #9 暂缓** |
| 22 | [ux-loop-and-ia](22-ux-loop-and-ia.md) | 产品/UX | 部分 | 进行中 | P6 IA 已拍板；追踪器改为最多 3 条自选；舰桥页内任务列表；M6 验收待 PlayMode |
| 23 | [procedural-universe-generation](23-procedural-universe-generation.md) | 规则/方向 | 部分 | 进行中 | `UniverseGenerator` 试点 + `gf validate_map` / `report_map`；**P2 #10 星域内层随机化暂缓** |
| 24 | [early-chapter-experience](24-early-chapter-experience.md) | 内容/体验 | 部分 | 进行中 | **附录**：首章分镜与对白；旧 11 步剧情已映射到 V2 主线（见 [30](30-p1-quest-rework.md)） |
| 25 | [mvp-quest-flow](25-mvp-quest-flow.md) | 内容 | 部分 | 进行中 | **任务总表入口（v2）**：五分类 75 条；权威目录 `Quests.json` + 契约 [30](30-p1-quest-rework.md)；旧 CH/OB/EX/LP/SH 表保留为对照 |
| 26 | [design-review](26-design-review.md) | 诊断 | — | — | 2026-10 设计诊断（历史）；其后 P0 修复见 `sprints/2026-11-p0-fixes.md` |
| 27 | [card-balance](27-card-balance.md) | 规则 | 部分 | 进行中 | 战力预算与稀有度 |
| 28 | [enemy-design](28-enemy-design.md) | 内容 | 部分 | 进行中 | 精英/首领机制 |
| 29 | [battle-simulator](29-battle-simulator.md) | 工具/规则 | 部分 | 进行中 | 离线曲线模拟 + **战中胜率估计与底部胜率条** |
| 30 | [p1-quest-rework](30-p1-quest-rework.md) | 内容契约 | 部分 | 进行中 | P1 任务数据化与五分类重做（#5 / #8）完整契约 |
| 31 | [longterm-economy-and-equipment](31-longterm-economy-and-equipment.md) | 已批准规格 | 未开始 | — | 2026-12-10 Yi 拍板：新经验曲线、强制能级上限、训练行动、离线经验衰减、装备升级与进阶、时装、Luna 角色卡、星域特产与存档随机偏置；路线图 6 个阶段，均未实现 |

---

## 4. MVP §16.1 快照

| 必含项 | 状态 |
| --- | --- |
| 全自动战斗 / 5 人多卡组占用 | 已实现 |
| 区域+舰船门 / 挂机采集制造 | 已实现 |
| 离线 cap+yield / 品质 / 耐久 | 部分（cap 已通；**有效时间内 yield=100%**） |
| NPC 商店 / 6 区首领 / 新手五步 | 已实现（新手五步已并入 V2 分类，不再作为独立 OB 目录） |
| 36 角色+抽卡 | 部分（约 36/50；原生卡册与分解已通） |
| 玩家市场 | Online only |
| 舰队 / 流水线 / 探索度 | 部分（**流水线已有 UI 与结算**；探索度随航网部分接线；舰队未开始） |

---

## 5. 近期实现摘录（相对代码核对）

> 供审计用；不以本表代替 §3。证据以仓库代码为准。分支 `design-review/p0-fixes`，HEAD `6ee63f1`（2026-11-21）。

| 主题 | 状态 | 主要证据 |
| --- | --- | --- |
| Explore 两层缩放地图 | 部分（M2） | `ExploreMapRig` 连续缩放+拖拽 |
| 物品双语说明 + 获取提示 | 已实现 | `ItemDef.descriptionEn/Zh`；`ItemAcquireCatalog`；`ItemTooltip` |
| 舰船模块升级 UI | 已实现 | `ModuleUpgradePopup`；`ShipService` 走仓库扣费 |
| 加载遮罩 / 奖励弹窗 / 采集仓 | 已实现 | `LoadingOverlay`；`RewardPopup`；Gather Bank |
| Characters / Cards 原生页 | 已实现 | `CharactersScreen` / `CardsScreen` |
| 卡牌分解 | 已实现 | `DismantleRules` + `CardDismantleService` |
| 功能逐步解锁 + 导航 grey out | 已实现 | `FeatureUnlockService` + `FeatureUnlockCatalog.json` |
| 自动化流水线 | **已实现** | `ProductionLineCatalog` / `ProductionLineService` / `ProductionLinesScreen` |
| 舰队 / 探索度 | 部分 | 探索度条已接；舰队规则仍在 [21](21-fleet-factions-and-exploration.md) |
| 节点远征章节 | **已实现（六节点）** | `NodeCampaignCatalog`：43 阶段 |
| 三层自动成长（19） | 部分 | `ProgressionService`；能级突破为废料+信用 |
| 全局 UI 字号（试玩 P0 #1） | 已实现 | `UiFontScale` / `UiFontScaleRules`：默认 **1.25**，设置页 100/125/140%，`PlayerPrefs gf_ui_font_scale`，实时代入并自动适应；Noto Sans SC Medium/Bold 静态 TMP 图集；「战斗开始」横幅用得意黑 + Orbitron |
| 战斗脚部特效（试玩 P0 #2） | 已实现 | 状态特效落在卡牌脚部锚点并带地面光环；伤害/状态 VFX 按类型映射（`BattleVfxRules`），不再随机 |
| 战斗日志拉手（试玩 P0 #3） | 已实现 | 顶栏日志按钮改为抽屉右缘竖向拉手（箭头随滑动旋转，竖排「日志」，未读红点）；战斗倍速为顶栏 **1X/2X** 分段钮（S 快捷键） |
| 战报页 | 已实现 | 深色人均分解 + 分段属性页（`e3c32f7`） |
| 实时胜率条（试玩 P1 #4） | 已实现 | 底部条替换原队伍总血条：绿/红对向填充，两端百分比，决出后 VICTORY/DEFEAT 标；兰彻斯特先验（零 DPS 两边均为 0.5）+ 蒙特卡洛续算（默认 128 场）+ Beta(1,1) 与 0.6/0.4 平滑；摆动 ≥15% 中线闪光；`BattleWinRateEstimator` / `WinRateBarRules` / `BattleWinRateTracker` |
| 任务 V2（试玩 P0 #6 #7 + P1 #5 #8） | 部分 | 见下方专表 |
| P0 设计诊断修复（2026-11） | 进行中 | `mat_iron_ore` 奖励；科尔后排教学；CH-08 裂隙航标；CH-09 补给目标；装备进入战斗计算；旧目录单源（当时）。其后任务已迁到 V2 |

### 5.1 任务 V2

| 项 | 状态 | 主要证据 |
| --- | --- | --- |
| 目录 | 已实现 | 唯一目录 `Assets/Resources/Data/Quests.json`（75 条，五分类）。契约与映射见 [30](30-p1-quest-rework.md)；总表入口 [25](25-mvp-quest-flow.md) |
| 运行时 | 已实现 | `QuestServiceV2` 实现 `IQuestBoard`；GF-Cond；`QuestCatalogValidatorV2`；校验 `unity command gf validate_quests` 仍可用于旧目录对照 |
| 存档 | 已实现 | `quests_v2.json`（schema `quest_v2`）；首次迁移备份 `quests.json.v1.bak`；`LegacyQuestBridge` 回写旧任务 ID / 旗标，供 FeatureUnlock 等读取 |
| 领取与追踪 | 已实现 | 已删除一键领取与强制「当前主目标」。玩家最多追踪 **3** 条；每类「可领取」可见上限 3，其余排队 |
| 任务页标签 | 已实现 | 未解锁分类**隐藏**：生产 `feat_crafting`、NPC `feat_market`、探索 `feat_explore`、采集在 G-01 出现前隐藏 |
| 舰桥 | 部分 | 五个分类入口 + 页内任务列表 + 「当前主线」只读卡；舰队槽改为单行前排/后排。锁定样式已有，但 `QuestCategoryView.Visible` 目前在 Board 规则里仍恒为 true，与任务页 `feat_*` 尚未对齐 |
| 进度行 | 已实现 | 本地化显示名；布尔行 Lucide check / circle，不再露出原始条件键 |
| 游离遭遇 | 已实现 | M-13～M-16 等任务卡可 `launchEncounter`（修复旧 CH-16 静电清扫无入口） |

### 5.2 待修（已记录，尚未改代码）

| 项 | 说明 |
| --- | --- |
| `jump_quest` 不识别 V2 id | 例如 `m13_static_sweep` 报 `Unknown quest id`；调试跳转需同时接受 V2 id 并补齐前置，使战斗任务出现在板上 |
| 跳跃后探索仍锁定 | 提示「请先领取「编成首支队伍」」；可能误读旧领取状态，需核实是否为真实缺陷 |
| 追踪已满 toast | 「Already tracking 3 quests. Untrack one first.」未走 `UiStrings` |
| M-01 高亮对比 | 高亮卡偏黄，对比不足 |
| 字体子集 | 缺「飞 / ◎ / 由」及部分新任务字符串；约定 P1 收束后批量补图集 |

P2（#9 阵营/NPC 与 Yarn、#10 星域内层种子化）按 2026-11-19 决议暂缓；**2026-12-10 Yi 重新批准**，排入 [31](31-longterm-economy-and-equipment.md) §11 第 5 阶段。

---

## 6. 维护规则

1. 实现进度**只改本文**。  
2. 世界观变更 → 升 [03-worldbuilding](03-worldbuilding.md) 主版本。  
3. 完整索引 → [README.md](README.md)。  
4. 路线图与 Cursor 任务切片 → [10-mvp-development-plan](10-mvp-development-plan.md)（§2 历史表不逐条同步）。  
5. 改任务奖励/依赖/条件 → 只改 `Assets/Resources/Data/Quests.json`（及必要的 GF-Cond / 校验），并同步 [25](25-mvp-quest-flow.md) 与 [30](30-p1-quest-rework.md)；禁止在 `ChapterQuestCatalog` / `OnboardingCatalog` / 旧 `QuestCatalog.cs` 再维护一份权威奖励表。旧目录仅供迁移与 `LegacyQuestBridge`。
