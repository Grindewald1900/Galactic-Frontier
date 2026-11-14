# 产品与文档状态（唯一权威）

> 更新日期：2026-11-12（对照代码至 2026-10-22 主提交 + `design-review/p0-fixes`）  
> **本文是唯一**记录实现状态 / 验收完成度的地方。规则文档不写「已落地」。  
> 叙事权威：[03-worldbuilding.md](03-worldbuilding.md)（v1.3）。舰队/探索度：[21](21-fleet-factions-and-exploration.md)。航网探索：[20](20-stellar-map-and-navigation.md)。程序生成航网：[23](23-procedural-universe-generation.md)（M3 试点已落地）。首章前期 Wave A：[24](24-early-chapter-experience.md)（附录分镜；任务权威见 [25](25-mvp-quest-flow.md)）。成长权威：[19](19-characters-and-progression.md)（代码能级费用以 `ProgressionCatalog` 为准）。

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

---

## 3. 文档对照表

| # | 文档 | 类型 | 实现 | 验收 | 说明 |
| ---: | --- | --- | --- | --- | --- |
| 02 | [core-product-design](02-core-product-design.md) | 产品 | — | — | MVP 约束 |
| 03 | [worldbuilding](03-worldbuilding.md) | 设定 | — | — | **叙事权威 v1.3** |
| 04–09 | 工程文档 | 工程 | — | — | 05 仍可能写旧章节服务；任务权威以 `QuestService` 为准 |
| 10 | [mvp-development-plan](10-mvp-development-plan.md) | 计划 | — | — | 阶段任务；近期顺序见 §10 |
| 11 | [deck-and-occupation](11-deck-and-occupation.md) | 规则 | 已实现 | 完成 | 多卡组占用；开局 **2** 个解锁卡组槽 |
| 12 | [auto-battle](12-auto-battle.md) | 规则 | 部分 | 进行中 | 策略深度仍薄；装备最低战力加成已接线（P0） |
| 13 | [region-and-ship](13-region-and-ship.md) | 规则 | 已实现 | 进行中 | **六节点皆多阶段**（外缘 6 / 矿脉 6 / 裂隙 8 / 深渊 8 / 护航 7 / 锚点 8，合计 43） |
| 14 | [idle-and-offline](14-idle-and-offline.md) | 规则 | 部分 | 进行中 | 阶段 2 采集 / 阶段 3 战斗挂机；**有效时间内 yield=100%**；采集默认周期代码为 **30s** |
| 15 | [economy](15-economy.md) | 规则 | 部分 | 进行中 | 手动制造 + **流水线已实现**（`ProductionLineService` / `ProductionLinesScreen`；三条线 `line_metallurgy` / `line_energy` / `line_synthesis`）。文档 15 品类 id 仍可能与代码不一致 |
| 16 | [market-and-card-trade](16-market-and-card-trade.md) | 规则 | 部分 | 进行中 | Solo NPC；玩家市场 Online |
| 17 | [sector-and-onboarding](17-sector-and-onboarding.md) | 内容 | 部分 | 进行中 | 六区阶段遭遇已接；教学五步经 `QuestCatalog` |
| 18 | [online-and-play-modes](18-online-and-play-modes.md) | 方向 | — | — | 位面/Hub；MVP 不做 |
| 19 | [characters-and-progression](19-characters-and-progression.md) | 内容 | 部分 | 进行中 | 三层 XP / 能级突破（代码：废料+信用）已通；文档 19 中 flux/任务门未实现 |
| 20 | [stellar-map-and-navigation](20-stellar-map-and-navigation.md) | 规则/方向 | 部分 | 进行中 | 六节点远征 + POI 侧点（§2.3）；宇宙层见 **23** |
| 21 | [fleet-factions-and-exploration](21-fleet-factions-and-exploration.md) | 规则 | 未开始 | — | 舰队/卡关/探索度设定已拍板 |
| 22 | [ux-loop-and-ia](22-ux-loop-and-ia.md) | 产品/UX | 部分 | 进行中 | P6 IA 已拍板；M6 验收待 PlayMode |
| 23 | [procedural-universe-generation](23-procedural-universe-generation.md) | 规则/方向 | 部分 | 进行中 | `UniverseGenerator` 试点 + `gf validate_map` / `report_map` |
| 24 | [early-chapter-experience](24-early-chapter-experience.md) | 内容/体验 | 部分 | 进行中 | **附录**：首章分镜与对白；11 步剧情已全部在 `QuestCatalog` |
| 25 | [mvp-quest-flow](25-mvp-quest-flow.md) | 内容 | 已实现 | 进行中 | **任务圣经**：51 条定义在 `QuestCatalog.cs`；`quests.json` 是**玩家存档**不是目录；`ChapterQuestCatalog` / `OnboardingCatalog` 仅为兼容投影 |

---

## 4. MVP §16.1 快照

| 必含项 | 状态 |
| --- | --- |
| 全自动战斗 / 5 人多卡组占用 | 已实现 |
| 区域+舰船门 / 挂机采集制造 | 已实现 |
| 离线 cap+yield / 品质 / 耐久 | 部分（cap 已通；**有效时间内 yield=100%**） |
| NPC 商店 / 6 区首领 / 新手五步 | 已实现 |
| 36 角色+抽卡 | 部分（约 36/50；原生卡册与分解已通） |
| 玩家市场 | Online only |
| 舰队 / 流水线 / 探索度 | 部分（**流水线已有 UI 与结算**；探索度随航网部分接线；舰队未开始） |

---

## 5. 近期实现摘录（相对代码核对）

> 供审计用；不以本表代替 §3。证据以仓库代码为准。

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
| 首章剧情链 | 已实现 | `QuestCatalog` 11 步 Story；`ChapterQuestService` 为外观/迁移 |
| MVP 任务总表（25） | 已实现 | **唯一目录** `QuestCatalog.cs`（51）；存档 `quests.json`；远征/舰船/循环均已接线 |
| P0 设计诊断修复（2026-11） | 进行中 | `mat_iron_ore` 奖励；科尔后排教学；CH-08 裂隙航标；CH-09 补给目标；装备进入战斗计算；目录单源 |

---

## 6. 维护规则

1. 实现进度**只改本文**。  
2. 世界观变更 → 升 [03-worldbuilding](03-worldbuilding.md) 主版本。  
3. 完整索引 → [README.md](README.md)。  
4. 路线图与 Cursor 任务切片 → [10-mvp-development-plan](10-mvp-development-plan.md)（§2 历史表不逐条同步）。  
5. 改任务奖励/依赖 → 只改 `QuestCatalog.cs`，并同步 [25](25-mvp-quest-flow.md)；禁止在 `ChapterQuestCatalog` / `OnboardingCatalog` 再抄一份奖励表。
