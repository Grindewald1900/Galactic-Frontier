# Galactic Frontier · P1「#5 & #8 任务系统数据化与五大分类重做」落地设计稿

> 交付对象：Product Orchestrator → Token Manager（Domain / 数据 / 存档迁移）、UI设计师（界面 / 标签 / 追踪）
> 编写：Grok Bot（资深系统策划 + Unity 技术策划视角）　日期：2026-11-19（原稿）；2026-11-21 补实现状态并纳入仓库文档集
> 编号文档：[25-mvp-quest-flow.md](25-mvp-quest-flow.md) 为任务总表入口；实现状态见 [PRODUCT-STATUS.md](PRODUCT-STATUS.md)
> 配套文件：`Assets/Resources/Data/Quests.json`（与本稿 §3 同一数据源的 75 条任务目录，已入包）、原生成/校验脚本仅用于撰写本稿，未纳入仓库

## 0. 一页摘要

- **旧任务核实总数 63 条**：OB 5 · CH 23（CH-00～CH-22）· EX 18 · LP 13 · SH 4，全部硬编码在 `Quest/Domain/QuestCatalog.cs`。参考报告写的「约 40 个 `QuestFlags`」与源码不符，实际是 **30 个 bool**。
- **新任务共 75 条**：主线 16 · 生产 12 · 采集 16 · 探索 19 · NPC 12。其中 P1-Ready 63、P1-Adapted 7、P2-Reserved 5。63 条旧任务 100% 有去向：47 条 1:1（其中 13 条循环任务转为可重复任务），16 条两两合并为 8 条（OB+CH 2 组、EX R1+R2 6 组），另新增 20 条（P1 启用 15 条、P2 预留 5 条）。迁移不发奖励；合并任务的奖励逐条带来源标签，所以不会重复发放。
- **条件引擎**：推荐**自研「GF-Cond」**，语法取 NCalc 的子集（字符串表达式 → 递归下降解析 → 不可变 AST → 纯 C# 求值）。不引入 NCalc 7.4 运行时，原因有三：NCalc 7.4 的依赖闭包有 17 个 DLL，约 2.2 MB，其中含 `Microsoft.CSharp` 动态绑定器、`System.Text.Json` 8、`System.Memory` 等，与 Unity 自带程序集重叠，在 IL2CPP 上有风险；`JsonUtility` 也无法反序列化多态 AST。NCalc 可以只放在 Editor 测试程序集里，用来做语法对拍（可选）。
- **防卡死**有三层：
  1. 触发条件优先读**世界实时状态**（区域阶段、航标、节点状态、产线、模块），不靠「上一条已领奖」的链式依赖。只有界面解锁门（FeatureUnlock）和主线节奏保留 claim 依赖。
  2. 旧系统读的旧任务 ID（`FeatureUnlockCatalog.json`、`AvatarFrameCatalog`、`ProgressionService`、Tutorial、Recruit/Explore 特判）全部经 `LegacyQuestBridge` 回写，**做到零回归**。
  3. 迁移后立即全量重算。旧档里已满足条件的任务直接推进到 Available / Completable。
- **审计发现的关键缺陷**：旧主线在 **CH-16「静电清扫」现在就已卡死**。`enc_mid_static / enc_mid_overcharge / enc_mid_echo / enc_mid_signal` 不在任何 `NodeCampaignCatalog` 阶段里，玩家侧也没有任何 `LaunchEncounter` 入口，只有 Editor 调试工具能打。P1 用现有 API `BattleController.LaunchEncounter` 让任务卡直接出击来修复（M-13～M-16，标为 P1-Adapted）。

---


## 实现状态（截至 2026-11-21，分支 `design-review/p0-fixes` HEAD `6ee63f1`）

本稿是 P1「#5 / #8」的设计契约。下列条目已在当前分支落地，不以本表代替 [PRODUCT-STATUS.md](PRODUCT-STATUS.md)。

| 项 | 状态 | 主要证据 |
| --- | --- | --- |
| 目录数据化 | 已实现 | `Assets/Resources/Data/Quests.json`（`schemaVersion` 1，`catalogVersion` `2026.11-p1`，75 条：主线 16 / 生产 12 / 采集 16 / 探索 19 / NPC 12；P1-Ready 63、P1-Adapted 7、P2-Reserved 5） |
| GF-Cond 条件引擎 | 已实现 | `Quest/Domain/Cond/*`（词法 / 解析 / 求值 / 校验）；EditMode `QuestCondTests` |
| V2 服务与看板契约 | 已实现 | `QuestServiceV2` 实现 `IQuestBoard`；`QuestBoardRules` / `QuestBoardUiRules` / `FakeQuestBoard` |
| 存档迁移 | 已实现 | `QuestSaveMigrator`（`quest_v1` → `quest_v2`，幂等）；运行时写入 `quests_v2.json`，首次迁移时把旧 `quests.json` 备份为 `quests.json.v1.bak`；`LegacyQuestBridge` 回写旧 ID / 旗标 |
| 游离遭遇出击 | 已实现 | 任务卡 `action.type = launchEncounter`（M-13～M-16 等）；`QuestServiceV2.TryLaunchQuestEncounter`。Rule 5 已放宽（见提交 `3701316`） |
| 任务页 / 舰桥 / 追踪器 | 已实现 | `MissionsScreen`、`BridgeScreen`、`QuestTrackerDrawer` 绑定 `IQuestBoard`。已去掉一键领取与强制主目标。玩家最多追踪 **3** 条 |
| 分类标签可见性 | 已实现（任务页） / 部分（舰桥） | **任务页**按 §5.6 隐藏未解锁分类：生产 `feat_crafting`、NPC `feat_market`、探索 `feat_explore`、采集在 G-01 出现前隐藏。**舰桥**保留五个分类入口，未解锁时按 `QuestCategoryView.Visible` 显示为锁定（不可点、暗色）；该字段目前在 Board 规则里仍恒为 `true`，与任务页的 `feat_*` 判定尚未对齐 |
| 进度文案 | 已实现（超出本稿原文） | 进度行使用显示名，不再露出原始条件键；布尔行用 Lucide check / circle 图标（`ddd04ea` / `61054dd`） |
| 舰桥列表与舰队排版 | 已实现（超出本稿原文） | 分类入口改为页内展开列表（不跳转任务页）；舰队槽单行前排/后排布局（`98f42e0` / `6ee63f1`） |

**已批准的试玩范围（2026-11-19）：** P0（#1 字号与战斗大字、#2 脚部特效、#3 日志拉手、#6 去掉一键领取、#7 去掉强制主目标）与 P1（#4 实时胜率条、#5 / #8 任务数据化与五分类）连续推进；**P2（#9 阵营/NPC、#10 星域内层随机化）先不动**。

**已知待修（不在本稿原验收内，记入状态表）：** `jump_quest` 尚不识别 V2 任务 id；跳跃后探索仍可能锁定（疑似旧领取状态）；「Already tracking 3 quests…」toast 未走 `UiStrings`；M-01 高亮对比不足；字体子集缺「飞 / ◎ / 由」（P1 收束后批量补）。

---

## 1. 源码基线与现状审计

### 1.1 检视的仓库与基线

| 项 | 值 |
|---|---|
| 主基线仓库 | `仓库 `Assets/` 与 `Tools/`（当时的只读快照）`（box 上的项目快照，仅含 `Assets/` 与 `Tools/`） |
| 分支 | `master`（快照仓库的本地分支；真实工程的分支以 Token Manager 现场为准） |
| HEAD | `f0c4d8c18a740dc67a9b9adfe6ce1367b1661f24`「i1i2」，2026-11-17 23:17:36（UTC-5，美东时间） |
| 父提交 | `7a053b50e9d1febaab158f54b1e1dcb55fe03a8d`「base」，2026-11-17 23:09:38（UTC-5） |
| C# 文件数 | 419 |
| 数据 JSON 补充来源 | 快照里只有 `Resources/Data/Localization/UiStrings.json`。`FeatureUnlockCatalog.json`、`Dialogues.json`、`NpcShops.json`、`StarterSeed.json` 取自较旧快照 `/workspace/gf/src`（gitlog 最新一条 2026-10-22）。**Token Manager 开工前请在真实工程复核这 4 个 JSON。** |
| 设计文档 | `/workspace/gf/src/Documentation/zh-CN/25-mvp-quest-flow.md`（MVP 任务总表）等 |
| P0 状态 | 快照中 `MissionsScreen` 的 `ClaimTab`、`BridgeScreen` 的 `BoardClaimAll`（`BridgeScreen.cs:242`）和 `UiText.QuestPrimaryGoal`（`QuestTrackerDrawer.cs:81`）**仍然存在**，说明快照早于 P0。本方案假定 P0 合入后再落地。 |

### 1.2 现有任务盘点（逐条核实）

由 `tools/parse_old.py` 直接解析 `QuestCatalog.cs` 得出，与 `QuestModels.cs/QuestIds` 交叉核对。

| 旧类型 | 条数 | 显示 ID | questId 前缀 | 判定位置 | 节奏（QuestPacingRules） |
|---|---|---|---|---|---|
| Onboarding（OB） | 5 | OB-01～05 | `ob_` | `QuestRules.IsCompleteWhen` → flags | 线性，1 条 Active |
| Story（CH） | 23 | CH-00～22（chapterGroup 1–6） | `ch1_` / `ch4_` / `ch5_` / `ch6_` | flags + 世界状态 | 线性，1 条 Active |
| Expedition（EX） | 18 | EX-{outer,mining,rift,convoy,abyss,anchor}-R1..R3 | `ex_` | `QuestFlagRules.ExpeditionRingComplete`（R1 阶段≥GatherIdleMinStage=2，R2≥CombatIdleMinStage=3，R3 航标或全通） | **全局仅 1 条 Active** |
| Loop（LP） | 13 | LP-farm-×6、LP-gather-×5、LP-shop-restock、LP-craft-repair | `lp_` | `loops[].count ≥ loopTarget`（均为 3 或 1） | 最多 2 条 Active |
| Ship（SH） | 4 | SH-01～04 | `sh_` | `ShipService.MeetsGate(region.shipGate)` | 1 条 Active |
| **合计** | **63** | | | | |

完整的逐条名称、奖励与新去向见 §4.1 的穷举映射表。

旧任务的特殊效果全部是**隐式**的，靠其他系统读取「已领奖的旧 ID」或 flag 实现，旧任务本身没有 `unlockEffects` 字段：

- `linkedOnboardingStepId` 镜像：CH-02→`ob_formation`，CH-03→`ob_first_battle`，CH-06→`ob_gather`，CH-07→`ob_craft`，CH-09→`ob_npc_shop`。领奖时 `MirrorLinkedOnboarding` 置对应 flag；`FeatureUnlockService.BuildContext` 把 linked id 视同已领。
- 对白：`dialogueIdOnStart` / `dialogueIdOnClaim`。CH-00 是 `ch1_wake` / `ch1_prologue_clear`；CH-01 `ch1_mita_recruit`；CH-02 `ch1_asra_formation`；CH-04 `ch1_sernia_signal`；CH-05 `ch1_magki_armor`。

### 1.3 `quest_v1` 真实存档结构

- 文件：`<playerSavePath>/quests.json`（`DefaultProperty.QUEST_DATA`）。内容是 `JsonUtility.ToJson` 后再 `EncryptBase64`，写入方式为写临时文件 `.quests.json.tmp` 后 `File.Replace` 原子替换（`DataUtil.SaveData/AtomicReplace`）。`GameSaveService.ShouldDeferWrites` 为真时只 `MarkDirty`。
- 同步镜像（旧服务的只读视图）：`onboarding.json`（`OnboardingState`，只含 `ob_` 前缀）和 `chapter_quests.json`（`ChapterQuestState`，只含 **`ch1_`** 前缀，ch4/5/6 不会进入）。每次 `QuestService.Save` 都会重写这两个文件。

```jsonc
// QuestState（QuestModels.cs:51）
{
  "schema": "quest_v1",
  "claimedIds": ["ob_formation", "ch1_prologue", "ex_outer_r1"],
  "completedIds": ["..."],            // 与 claimedIds 同步写入，非循环
  "completedGuideIds": ["ob_guide_formation_nav"],
  "playedDialogueIds": ["ch1_wake"],
  "loops": [{ "questId": "lp_gather_outer", "count": 2 }],
  "activeLoopIds": ["lp_gather_outer"],
  "trackedIds": ["ch1_outer_cleanup"],   // 玩家手动追踪，上限 3（QuestTrackingRules.MaxTracked）
  "activeOnboardingId": "ob_first_battle", // 默认 "ob_formation"
  "activeStoryId": "ch1_outer_cleanup",   // 默认 "ch1_prologue"
  "routeChoice": "",                  // "mining"/"convoy"/"rift"
  "onboardingComplete": false,
  "chapterComplete": false,
  "chapterSkipped": false,
  "flags": { /* 30 个 bool，见 §4.4 */ },
  "count": 3                          // = claimedIds.Count
}
```

另外两条旧版加载路径必须在迁移器里保持兼容：

- **首次升级旧旧档**：`quests.json` 不存在时，`MigrateFromLegacy` 从 `onboarding.json` + `chapter_quests.json` 合成 v1。
- **跳章兜底**：`onboardingComplete && 没有任何 ch1_ 已领 && !chapterSkipped` 时，`SkipChapterForLegacySave` 会把**全部 Story 标记已领**（chapterSkipped=true）。

### 1.4 外部耦合点清单（直接读取旧任务 ID / QuestFlags / QuestService 的非任务代码）

`rg 'QuestIds\.|QuestService\.|QuestRules\.|QuestCatalog\.|\.flags\.'` 加上旧 ID 字符串字面量全局搜索的结果如下（`Editor/` 调试工具另列）：

| # | 位置 | 读取内容 | 用途 | 不处理的风险 | P1 处置 |
|---|---|---|---|---|---|
| 1 | `Data/FeatureUnlockCatalog.json` + `Unlock/FeatureUnlockService.cs:98-120` | `requiredStepId`：`ob_formation`（feat_explore / feat_characters / feat_cards）、`ob_first_battle`（feat_ship / feat_inventory）、`ch1_prologue`（feat_recruit）、`ob_gather`（feat_crafting）、`ob_craft`（feat_market）；并经 `QuestCatalog.Get(id).linkedOnboardingStepId` 做镜像 | 导航界面解锁 | **最高**：界面永久锁死 → 新档卡死 | `LegacyQuestBridge` 继续产出 `OnboardingState / ChapterQuestState.claimedStepIds`；`:116` 改调 `LegacyQuestBridge.LinkedOnboarding(id)`；JSON 不改 |
| 2 | `Cosmetics/Domain/AvatarFrameCatalog.cs:39` + `AvatarFrameService.cs:40-50` | `requiredStepId="ob_first_battle"`；`OnboardingService.IsChainComplete` | 头像框 FirstVictory / 开拓纹章 | 头像框不再解锁 | 桥接 `claimedStepIds`；`chainCompleted` = 5 个 ob_* 全在 `legacyClaimedIds` |
| 3 | `Progression/ProgressionService.cs:289-293` | `IsClaimed(ch1_open_the_lock / ch4_line_online / ch6_second_signal)` | `DeckUnlockTable` 卡组槽位 / 并行上限（chapter1/2/3） | 卡组槽位回退 | 改为 `LegacyQuestBridge.IsLegacyClaimed(id)`；领奖时额外调用 `RefreshDeckScaleUnlocks()` |
| 4 | `UI/Nexus/Tutorial/TutorialGuideCatalog.cs`、`TutorialGuideService.cs:121,132,144,273-277` | `ChapterQuestService.ActiveStep.stepId`（ch1_*）、`OnboardingService.ActiveStep`、`QuestService.State.flags`、`IsGuideComplete` | 新手引导锚点 | 引导不再出现或错位 | 桥接 `activeStoryId / activeOnboardingId` 推导规则（§2.6）；`completedGuideIds` 原样迁移 |
| 5 | `UI/Nexus/Screens/RecruitScreen.cs:67-81` | `ActiveStep == StepRecruitCole` | 招募页布局特判 | 布局退化（不卡死） | 同上桥接 |
| 6 | `UI/Nexus/Screens/ExploreScreen.cs:776` | `ActiveStep == StepScanSignal` | 探测引导特判 | 同上 | 同上 |
| 7 | `Dialogue/DialogueService.cs:14-40` | `QuestService.HasPlayedDialogue / MarkDialoguePlayed` | 对白只播一次 | 重复播对白 | `playedDialogueIds` 原样迁入 v2 |
| 8 | `UI/Nexus/BattleChrome.cs:93` | `QuestService.FormationBattleHint()` | CH-02 站位教学提示 | 教学失效 | 判定改为「M-03 处于 Active」 |
| 9 | `ChapterQuest/ChapterQuestService.cs`（门面）：`StartPrologueBattle`、`PrepareStarterFleet`、`TryBeginEntryFlow`、`ShouldShowStrategyCompare`、`NotifyOuterCleanupWon / NotifyMiningSpurWon / NotifyMiningSignalScanned` | 转发给 QuestService | 序章入口、策略对比弹窗 | 序章无法开始 | 门面保留，内部改调 v2 |
| 10 | `UI/Nexus/QuestTrackerDrawer.cs:54-207`、`CommanderGoalService.cs:59-167`、`BridgeScreen.cs:225-529`、`MissionsScreen.cs:18-430` | `GetTrackerViews / GetViews(QuestType) / TryClaim / QuestIds.ChPrologue` | 任务 UI | — | UI 重做（§5），统一改用 `IQuestBoard` |
| 11 | `World/ShipService.cs:133-135` | `QuestRules.ShipModuleLevelSum / MidModuleLevelTarget` → `NotifyMidModulesPushed` | CH-17 | World 层反向依赖 Quest 层 | 常量迁入 Domain；改为发 `QuestEvent.ShipModuleUpgraded` |
| 12 | `Unlock/FeatureUnlockService`、`AppShell.cs:133-147,395,522` | `ChapterQuestService.EnsureLoaded / TryBeginEntryFlow` | 启动流程 | 启动顺序错误 | 加载顺序：`QuestServiceV2.EnsureLoaded`（含迁移）先于 FeatureUnlock |
| 13 | `Utils/PlayerScopedServices.cs:28,51-52`、`DataUtil.cs:321` | `QuestService.Save / Clear` | 切号与存档 | 串档 | 改调 v2 |
| 14 | `Editor/GalacticFrontier/GfDebugSession.cs`（105 处）、`GfDebugTools.cs:184`（默认 `"ch1_recruit_cole"`）、`GfDebugScreens.cs` | 直接写 flags / claimedIds / 跳章 | 调试 | 编辑器编译错误 | 改为面向 v2 的 `DebugQuestApi`（Grant / ForceStatus / Migrate dry-run） |
| 15 | `Quest/Domain/QuestTrackingRules.cs`（MaxTracked=3、`ResolveMapBodyId` 读 QuestDef.bodyId / gatherNodeId / regionId）、`ExploreScreen.BuildSectorMap:300` → `BuildBodyMarker(tracked)` 画 ◎、`BridgeScreen.cs:248` / `MissionsScreen.cs:364` → `TryToggleTracked` | 追踪 ≤3 与星图标记（**现有能力**） | 追踪丢失 | v2 复用规则；`ResolveMapBodyId` 改读 `pinTarget`；旧 `trackedIds` 按映射迁移 |
| 16 | 事件生产者（13 个文件，见 §1.5） | `QuestService.Notify*` | 置 flag / 计数 | — | 签名保留，内部统一 `QuestEvents.Raise` |

结论：**真正会让存档卡死的耦合只有 #1、#3**；**会导致回归的有 #2、#4、#5、#6、#8**。全部由 `LegacyQuestBridge` 兜住，不需要改任何 JSON 数据。

### 1.5 当前代码已可用的触发事件 / 状态源（精确到类与方法）

**A. 现有事件钩子**（`QuestService.Notify*` 与调用点）

| 事件 | 调用点（文件:行） | 现在写入 | v2 用途 |
|---|---|---|---|
| `NotifyPrologueWon` | `BattleController.cs:965`（经 ChapterQuestService） | `flags.prologueWon` | M-01 |
| `NotifyRegionVictory(regionId)` | `BattleController.cs:997` | `firstBattleWon`；按区域写 `outerCleanupWon / miningSpurWon / frontierBossWon / abyssEdgeWon / riftBeaconRestored`；`routeChoice` | 主线、探索脏标记 |
| `NotifyEncounterVictory(encounterId)` | `BattleController.cs:998` | `midStaticCleared / midOverchargeCleared / midEchoCleared / secondSignalHeard` | M-13～16；新增 `stat.encounterWins` |
| `NotifyOuterCleanupWon / NotifyMiningSpurWon` | `BattleController.cs:1001/1003` | 同名 flag | 兼容 |
| `NotifyFarmVictory(regionId, cycles)` | `BattleController.cs:1038`、`BackgroundBattleHost.cs:477`、`IdleCombatTicker.cs:151`、`IdleSettlementService.cs:296` | 循环计数 | `qc.farm` / `stat.farm` |
| `NotifyGatherCycle(nodeId, cycles)` | `IdleCombatTicker.cs:200`、`IdleSettlementService.cs:274` | `gatherCycleSettled`、循环计数 | `qc.gather*` / `stat.gather` |
| `NotifyGatherProgress` | `ProductionService.cs:47`（TryStartGather 成功） | `gatherStartedOrLooted` | G-01 |
| `NotifyCraftedOnce(outputDefId)` | `ProductionService.cs:97`（**开工时**，非完工） | `craftedOnce`、`heldRepairKit` | P-01、`qc/stat.craft(output)` |
| `NotifyShopTraded` | `NpcShopService.cs:124`（TryBuy）、`:151`（TrySell） | `shopTradedOnce`（**不带 shopId**） | N-01/N-02、`qc.trades` |
| `NotifyEmergencyRecruit` | `GachaService.cs:121` | `emergencyRecruitDone` | M-02 |
| `NotifyColePlacedInBack` / `NotifyFormationReady` | `DeckService.cs:335` / `:342` | `coleFrontAdjusted / chapterFormationReady / formationReady` | M-03、M-01 |
| `FormationBattleHint` | `BattleChrome.cs:96` | `formationLessonSeen` | M-03 |
| `NotifyMiningSignalScanned` | `GridService.cs:205`（**仅 body_mining_spur**） | `miningSignalScanned` | M-05 |
| `NotifyPendingLootClaimed` | `IdleSettlementService.cs:127` | `pendingLootClaimed` | M-08 |
| `NotifyProductionLineBuilt` / `NotifyMidLineTierUpgraded` | `ProductionLineService.cs:140` / `:204` | 同名 flag | P-06/P-07 |
| `NotifyMidModulesPushed` | `ShipService.cs:135` | `midModulesPushed` | P-09 |
| `NotifyMidRationPrepped` | `ConsumableService.cs:41` | `midRationPrepped` | P-10 |
| `MarkDialoguePlayed` | `DialogueService.cs:35/40` | `playedDialogueIds` | `dialogue.played` |
| `CurrencyService.Changed`（C# event） | `Market/CurrencyService.cs:10` | — | `credits` 脏标记 |

**B. 可直接读取的实时状态**（求值器通过 `IQuestWorldQuery` 适配，EditMode 可 mock）

- 区域：`WorldRules.FindRuntime(WorldService.State, regionId).highestClearedStage / clearCount / cleared / bossDefeated`；`QuestRules.BeaconRestored`（= `WorldRules.IsRegionBeaconRestored`）、`QuestRules.CanChallenge`、`WorldService.IsGatherUnlocked / IsFarmUnlocked`；`NodeCampaignCatalog.Get(regionId).StageCount / GatherIdleMinStage / CombatIdleMinStage`。
- 星图：`GridService.GetState(bodyId)`（`GridNodeState`）、`GetEdgeTier(edgeId)`（`GridEdgeTier`）、`IsBodyOnMap(id)`（同时支持 POI）、`HasChart()`；`WorldService.State.explorationProgress / explorePoints`。
- 经济：`QuestRules.CountItem(defId)`（`ProductionService.GetLocalItems` → `InventoryRules.CountOf`）、`ItemEntity.equippedToCardId`、`CurrencyService.Credits`。
- 产线：`ProductionLineService.Lines[].built / tier / lineId`。
- 舰船：`ShipService.State.level`、`GetModuleLevel(modId)`、`QuestRules.ShipModuleLevelSum()`、`ShipService.MeetsGate(RegionCatalog.Get(r).shipGate)`。
- 编队与角色：`DeckService.GetDecks()[].unlocked / MemberCount`、`GetActiveCombatDeck().slotCardIds`（前排 0–1、后排 2–4）、`CardListManager.Instance.cardEntities[].characterName`。
- 功能解锁：`FeatureUnlockState.unlockedFeatureIds`。
- 玩家：`DataUtil.Instance.currentPlayer.level`。

**C. 缺失、需要 P1 补的「脏标记」钩子**：这些地方只发事件，不新增任何状态。

`GridService.TryProbe`（全体天体，目前只对矿脉回调）、`TryStabilize`、`TryBuyChart`、`OnArrived`、`OnRegionCleared`；`ShipService.TryUpgradeModule` 成功后；仓库变化（已有 `ProductionService.WarehouseChanged` 事件 `:22` 与 `InventoryItemManagerBase.NotifyLocalChanged` `:311`，订阅即可）；`NpcShopService` 交易（在现有调用上补 `shopId` 参数，P1 只记录、不用）。

### 1.6 当前工程真实存在的实体清单（全部从源码读取）

**区域 / 天体 / 阶段**（`RegionCatalog.BuildDefaults`、`SectorMapCatalog`、`NodeCampaignCatalog`）

| regionId | bodyId | 中文 | 前置（prereqAny） | 阵营标签 | 阶段数 | 采集点 | 主 / 挂机遭遇 | shipGate（Lv, range, energy, hull, entropy, cargo, scan, life） |
|---|---|---|---|---|---|---|---|---|
| `sec01_outer_belt` | `body_outer_haven` | 外缘带 / 外缘港 | — | FactionA | 6 | `node_outer_iron` | `enc_outer_main` / `enc_outer_farm` | 1,0,0,0,0,0,0,0 |
| `sec01_mining_spur` | `body_mining_spur` | 矿脉支线 | outer | FactionA | 6 | `node_spur_crystal`、`node_spur_fungal`（需采集 Lv5） | `enc_mining_main` / `enc_mining_farm` | 1,1,0,0,0,1,0,0 |
| `sec01_convoy_lane` | `body_convoy_lane` | 护航航道 | outer | FactionA | 7 | `node_convoy_bio` | `enc_convoy_main` / `enc_convoy_farm` | 2,2,1,2,0,2,1,1 |
| `sec01_quantum_rift` | `body_quantum_rift` | 量子裂隙 | outer | FactionB | 8 | `node_rift_energy` | `enc_rift_main` / `enc_rift_farm` | 2,2,2,1,2,1,1,1 |
| `sec01_abyssal_edge` | `body_abyssal_edge` | 深渊边界 | mining 或 rift | FactionB | 8 | `node_abyss_scrap`（采集 Lv10） | `enc_abyss_main` / `enc_abyss_farm` | 3,3,2,3,3,2,2,2 |
| `sec01_frontier_boss` | `body_frontier_anchor` | 边境锚点（boss 区） | abyss 或 convoy | FactionB | 8 | 无 | `enc_frontier_boss` / `enc_frontier_farm` | 4,4,4,4,4,3,3,3 |

- 序章：`regionId "ch1_prologue"` + `enc_prologue_sweep`（`ChapterQuestService.cs:22-23`）。
- 阶段遭遇：outer `enc_outer_main, _s2…_s5, _boss`；mining `enc_mining_main, _s2…_s5, _boss`；convoy `enc_convoy_main, _s2…_s6, _boss`；rift `enc_rift_main, _s2…_s7, _boss`；abyss `enc_abyss_main, _s2…_s7, _boss`；anchor `enc_frontier_s1…_s7, enc_frontier_boss`。
- **游离遭遇**（不在任何阶段里）：`enc_mid_patrol`、`enc_mid_static`、`enc_mid_overcharge`、`enc_mid_echo`、`enc_mid_signal`（`EncounterCatalog.cs:157-168`）。

**`GridNodeState`**（`WorldEnums.cs:57`）：`Unobserved=0 · Fogged=1 · Located=2 · Provisional=3 · Stable=4`；**`GridEdgeTier`**：`Unknown=0 · Provisional=1 · Stable=2`。说明：`GridVisibility` 是静态工具类，不是枚举。

**探索度**：`GridService.RecalcExplore`：`explorationProgress = clamp((regionPct*2 + gridPct*3)/5, 0, 100)`；`gridPct` 的算法是每个天体 Fogged 4 / Located 10 / Provisional 14 / Stable 18 分（满分 18），每条航道 Provisional 4 / Stable 8 分（满分 8）；POI 不计分。

**航道**（9 条，`SectorMapCatalog.cs:224-232`）：`lane_haven_mining`、`lane_haven_convoy`、`lane_mining_convoy`、`lane_mining_abyss`、`lane_convoy_rift`、`lane_rift_abyss`（rift）、`lane_rift_anchor`（rift）、`lane_abyss_anchor`、`lane_haven_rift`（rift）。

**POI**（8 个，`SectorMapCatalog.cs:240-247`，POI 连线 `poi_lane_*` 在 :252 起）：上图条件 = 锚定天体 Stable（`GridVisibility.IsPoiOnMap`）。

| poiId | 类型 | 锚定天体 | 现有交互（`ExploreScreen.cs` POI 侧栏约 :860-900，海图 :1164） | P1 可用条件 |
|---|---|---|---|---|
| `poi_trade_post` | Shop | body_outer_haven | 「打开市场」→ 同一个 `shop_starport` | onMap、`flag.shopTradedOnce`（无法区分 POI） |
| `poi_convoy_depot` | Shop | body_convoy_lane | 同上 | 同上 |
| `poi_wanderer` | Npc | body_convoy_lane | 「购买海图」→ `GridService.TryBuyChart`（60₵） | onMap、`chart.owned` ✅ |
| `poi_scrap_belt` | Belt | body_mining_spur | 「调查」→ 仅 Snackbar（桩） | 仅 onMap |
| `poi_mine_flare` | Event | body_mining_spur | 同上（桩） | 仅 onMap |
| `poi_signal_anomaly` | Event | body_quantum_rift | 同上（桩） | 仅 onMap |
| `poi_rift_gate` | Wormhole | body_quantum_rift | 「进入虫洞」→ 仅 Snackbar「标定中」（桩） | 仅 onMap |
| `poi_abyss_relic` | Relic | body_abyssal_edge | 「调查」→ 桩 | 仅 onMap |

> `NavigationService.TryCruiseToBody`（会调用 `GridService.OnArrived`，把节点提到 Provisional）**在 UI 中没有调用者**，所以「到达 POI」在 P1 不可观测。

**物品**（`ItemCatalog.cs`）

- 原料：`mat_scrap`、`mat_iron_ore`、`mat_crystal_sand`、`mat_fungal`、`mat_energy_cell`、`mat_biofiber`。
- 精炼：`mat_nav_shard`、`mat_alloy_plate`、`mat_repair_parts`。
- 中间件：`int_refined_ingot`、`int_charged_core`、`int_synth_mesh`、`int_armor_frame`、`int_reactor_coil`、`int_nano_thread`。
- 消耗：`con_repair_kit`、`con_field_ration`、`con_recruit_ticket`。
- 装备：`eq_pulse_rifle`、`eq_plasma_blade`、`eq_composite_armor`、`eq_shield_vest`、`eq_scope`、`eq_gather_drill`、`eq_energy_pack`、`eq_synth_cloak`。
- 工坊组件：`fac_armor`、`fac_reactor`、`fac_cargo`、`fac_synth`。
- 货币：信用点（`CurrencyService.Credits`）+ 绑定信用点（`CreditsBound`）。

**配方**（`RecipeCatalog.cs`，`requiredLineTier` 括号内；手工解锁需 `ShipModuleLevel(facility) ≥ tier-1`）

- metal / `mod_armor`：`rcp_smelt_ingot`(1)、`rcp_forge_frame`(2)、`rcp_make_composite`(3)、`rcp_stamp_alloy`(1)、`rcp_salvage_parts`(1)、`rcp_make_repair_kit`(1)。
- energy / `mod_reactor`：`rcp_charge_core`(1)、`rcp_wind_coil`(2)、`rcp_make_rifle`(3)、`rcp_make_plasma_blade`(2)。
- synth / `mod_synth`：`rcp_weave_mesh`(1)、`rcp_spin_thread`(2)、`rcp_make_cloak`(3)。
- **没有** `con_field_ration` 的配方。

**产线**（`ProductionLineCatalog.cs`，tierCap 3）：

- `line_metallurgy`：smelt / forge / composite / repair_kit；建造消耗 iron 10 + scrap 5。
- `line_energy`：charge / wind / rifle；建造消耗 crystal 10 + energy 5。
- `line_synthesis`：weave / spin / cloak；建造消耗 fungal 10 + biofiber 5。
- 升阶费用 = 建造费 × tier，T2 起另收 nav shard 税。

**物品来源**（`ItemAcquireCatalog.cs`）：

- `mat_alloy_plate`：配方 / mining 战斗 / 星港。
- `mat_repair_parts`：配方 / outer 战斗 / 星港。
- `mat_nav_shard`：深渊、锚点精英 + 任务。
- 战斗掉落装备：`eq_shield_vest`、`eq_energy_pack` 出自 rift，`eq_gather_drill` 出自 convoy，`eq_scope` 出自 frontier boss。
- 星港 `shop_starport` 共 11 个 offer：scrap / ticket / iron / crystal / fungal / alloy / energy / biofiber / repair_kit / repair_parts / ration。

**舰船模块**（`ShipModuleCatalog.cs`，12 个）：`mod_propulsion`、`mod_reactor`、`mod_armor`、`mod_entropy`、`mod_cargo`、`mod_scanner`、`mod_life_support`、`mod_synth`、`mod_automation`、`mod_command`、`mod_nav_mesh`、`mod_capacitor`。

**阵营**（`FactionTags.cs`）：只有 `FactionA`（边境卫队）、`FactionB`（裂隙商盟）两个**标签**，没有好感数值。

**角色**（`CharacterName` 枚举，`CharacterSkillController.cs:56`）：

- 开局赠送：`Asra`、`Magki`、`Sernia`（`ChapterQuestService.EnsureStarterCards`）。
- 首抽必得：`Cole`（`GachaService.cs:87-90`）。
- 其余 Ibalon… Flint 只能抽卡获得。

**对白**（`Dialogues.json`，21 条，**只有第 1 章**）：

- 说话人：弥塔（无卡牌，旁白 / 引导）、阿斯拉、瑟妮娅、玛吉、舰桥 AI。
- `demo_bridge_intro`、`ch1_wake`、`ch1_prologue_clear`、`ch1_mita_recruit`、`ch1_asra_formation`、`ch1_mita_strategy`、`ch1_sernia_signal`、`ch1_magki_armor`、`ch1_formation_see_battle`、`ch1_formation_move_cole`，另有 11 条 `ob_guide_*`。

### 1.7 参考报告（Canvas「5–8. 任务系统重做」）与代码逐项核对

| 报告中的说法 | 代码事实 | 结论 |
|---|---|---|
| 现有任务 63 = OB5·CH23·EX18·LP13·SH4 | 解析结果相同 | ✅ |
| 「约 40 个 `QuestFlags` bool」 | `QuestFlags` 实际 **30** 个字段 | ❌ 已更正 |
| `QuestRules` 437 行 | 437 行 | ✅ |
| 「CH-08 选择航线是假分叉」 | 区域层面是**真分叉**：Mining / Convoy / Rift 的 prereq 都只是 Outer（`RegionCatalog`），CH-08 也接受三选一的航标。但剧情链 CH-04/05 强制先打 Mining；`flags.riftBeaconRestored` 在**任意**裂隙胜利时就置位（命名错误）；`TryChooseRoute` 没有调用者（死代码） | ⚠️ 半真：P1 保留三选一，修正说明见 §6 |
| 合金板 / 维修零件缺采集点 | 确实没有采集点，但有 `rcp_stamp_alloy` / `rcp_salvage_parts`、战斗、星港三种来源 | ⚠️ 不是硬缺口。P1 用 P-04/P-05 教学；加采集点属内容改动，列入 P2 |
| M-03「扫描信号解锁护航与裂隙两条航线」 | 探测只把矿脉提到 Located；护航 / 裂隙的可见性来自 Outer 稳定后的相邻规则 | ❌ 改写为 M-05（只针对矿脉） |
| M-04「先走哪条决定对白和阵营好感」 | 没有好感系统，也没有分支对白 | P2 |
| P-01「持有废料≥10」、P-04「首次获得能量芯 / 生物纤维」 | `StarterSeed` 开局就持有全部采集产物（`QuestRules.cs:91` 注释），「持有数」类触发会开局即真 | ❌ 改用 `stat.*` 累计计数 |
| P-06「护航到 Located → 制作军粮」 | 军粮没有配方，只能从 `offer_ration` 购买 | ❌ 改为 P-10（使用军粮，与 CH-18 一致） |
| G-01「发现 poi_scrap_belt → 完成 2 个采集周期」 | 废料带没有采集点，「调查」是桩 | ❌ P1 不可做 |
| G-04「护航 / 深渊产出菌毯、能量芯」 | 菌毯在矿脉（node_spur_fungal），能量芯在裂隙（node_rift_energy） | ❌ 已按真实节点改写 |
| G-06「获得采集钻 → 装备后 3 周期」 | `eq_gather_drill` 由 convoy 战斗掉落，`equippedToCardId` 可读 | ✅ G-15 |
| E-01～E-04 POI 调查 / 虫洞跳隐藏节点 | 「调查」与虫洞都是 Snackbar 桩，也没有隐藏节点 | P2-Reserved（E-17～E-19） |
| E-05/E-06 养航线 / 星域测绘 | `GridEdgeTier`、`explorationProgress` 都存在 | ✅ E-15/E-14/E-16 |
| N-01「限时收购，奖励稀有配方」 | 流浪商人只卖海图；没有「配方解锁奖励」机制，也没有限时机制 | ❌ 改为 N-03 海图 |
| N-02「护送」 | 没有护送机制 | ❌ |
| N-04～06「角色在编 + 阵营好感」 | 角色、编队可读；好感不存在 | P1-Adapted（N-08～N-10） |
| 「SH-* 改为 NPC 工程委托」 | 可行，用现有说话人弥塔包装 | ✅ N-04～N-07 |
| NCalc（MIT）直接用 | 可用，但依赖闭包重（§2.3） | 只借鉴语法，不进运行时 |
| storylet（MIT）冷却 / 优先级 | 只借鉴规则，自写约 150 行 | ✅ §2.4 |

### 1.8 P1 与 P2 能力边界

| 能力 | P1（本稿可用） | P2（暂缓） |
|---|---|---|
| 区域阶段 / 航标 / 可挑战 / 采集与挂机解锁 | ✅ | — |
| 星图节点状态、航道等级、上图、海图、探索度 | ✅ | 星域内层随机化 / 种子化 |
| POI 上图 | ✅ | POI 调查、事件战、虫洞跳跃、到达判定 |
| 物品持有 / 装备 / 制造开工计数（按产出物） | ✅ | 按 recipeId / 完工计数（需加钩子参数，可选） |
| 产线建造 / 阶级、舰船模块 / 门槛 | ✅ | — |
| 星港交易 | ✅（不区分商店） | 按 POI / 阵营商店区分 |
| 遭遇战胜利（含游离 `enc_mid_*`，经任务卡出击） | ✅ P1-Adapted | 事件投放 |
| 角色拥有 / 在编 / 站位 | ✅ | 独立 NPC 模型与 `NpcCatalog` |
| 对白已播（只有第 1 章内容） | ✅ | Yarn Spinner、`<<offer_quest>>` |
| 阵营好感（7 阵营） | ❌ | ✅（N-11/N-12 预留） |
| 配方解锁奖励 / 限时委托 | ❌ | 可选 |

---

## 2. 架构与数据 Schema（交付 Token Manager）

### 2.1 程序集与文件布局

```
Assets/Resources/Data/Quests.json                 ← 任务数据（本稿 Quests.p1.json）
Assets/Resources/Data/Localization/UiStrings.json ← 新增 quest.<id>.title/summary 键（name/summary 为中文兜底）
Assets/Resources/Scripts/Quest/Domain/            ← 纯 C#（无 UnityEngine 依赖，可 EditMode）
    QuestDefV2.cs          DTO（JsonUtility 可序列化）
    QuestStateV2.cs        存档 DTO
    Cond/CondLexer.cs, CondParser.cs, CondNode.cs, CondEvaluator.cs, CondValidator.cs
    QuestBoardRules.cs     生命周期 / 队列 / 可重复 / 红点（纯函数）
    QuestSaveMigrator.cs   v1→v2（纯函数）
    LegacyQuestBridge.cs   旧 ID 视图（纯函数）
    IQuestWorldQuery.cs    世界状态读取接口（EditMode 用 FakeWorld）
Assets/Resources/Scripts/Quest/
    QuestServiceV2.cs      加载 / 存档 / 事件 / 发奖（Unity 侧，调用 Domain）
    QuestWorldQuery.cs     IQuestWorldQuery 的运行时实现（读 WorldService/GridService/…）
    QuestEvents.cs         事件总线 + 脏标记
```

`QuestCatalog.cs`（硬编码）在 P1 结束后删除。过渡期保留 `QuestIds` 常量类，供桥接与调试工具使用。

### 2.2 `Quests.json` 字段定义

由于 `JsonUtility` 的限制（不支持字典、多态和 null，缺省字段取默认值），全部采用**扁平类 + 列表 + 字符串表达式**。

```jsonc
{
  "schemaVersion": 1,
  "catalogVersion": "2026.11-p1",
  "quests": [ QuestDefV2, ... ]
}
```

| 字段 | 类型 | 必填 | 说明 / 校验 |
|---|---|---|---|
| `id` | string | ✅ | 全局唯一，`^[a-z][0-9]{2}_[a-z0-9_]+$`，**发布后永不改名**（存档主键） |
| `displayId` | string | ✅ | UI 展示编号 M-01 / P-01 / G-01 / E-01 / N-01 |
| `category` | string 枚举 | ✅ | `Main` / `Production` / `Gathering` / `Exploration` / `Npc` |
| `chapter` | int | ✅ | 主线章节，非主线填 0；用于 UI 分组与 `DeckUnlockTable` 映射 |
| `titleKey` / `summaryKey` | string | ✅ | `quest.<id>.title` / `quest.<id>.summary`，查 `UiStrings.json` |
| `name` / `summary` | string | ✅ | 中文兜底（本地化缺键时显示） |
| `trigger` | string（GF-Cond） | ✅ | 由 Hidden 进入 Available 的条件（「出现」）。`"true"` = 新档即出现 |
| `goal` | string（GF-Cond） | ✅ | 由 Active 进入 Completable 的条件。只允许读取 §2.3 字典里的变量 |
| `priority` | int | ✅ | 越大越靠前。主线 1000→850 递减，其余 100–600 |
| `autoAccept` | bool | — | true：Available 时自动转 Active（教学 / 门控链用），不占「每类 3 条 Available」名额 |
| `repeatable` | bool | — | true：领奖后按 `resetPolicy` 回到 Hidden 重新评估 |
| `cooldownSeconds` | int | — | 可重复任务领奖后冷却（P1 全部为 0，字段保留） |
| `resetPolicy` | string 枚举 | — | `never`（一次性）/ `onClaim`（领奖即重置任务内计数） |
| `maxClaims` | int | — | 一次性 = 1，可重复 = 0（不限） |
| `rewards[]` | `{kind, credits, itemDefId, quantity, quality, sourceLegacyId}` | ✅ | `kind`：`credits` / `item`。`itemDefId` 须存在于 `ItemCatalog`。`sourceLegacyId` 标记奖励来自哪条旧任务，迁移时用于防重复发放；新增奖励留空 |
| `turnIn[]` | `{itemDefId, quantity, minQuality}` | — | 领奖时扣除的物品（NPC 委托用）。领奖前再校验一次持有数 |
| `unlockEffects[]` | `{type, id}` | — | `legacyClaim`：写入 `legacyClaimedIds`（驱动旧系统）；`legacyGate`：写入 `legacyGateIds`（镜像 `linkedOnboardingStepId`）；`dialogue`：领奖后播放对白 |
| `dialogueOnAccept` / `dialogueOnClaim` | string | — | `Dialogues.json` 中的 id，已播则跳过（`playedDialogueIds`） |
| `action` | `{type, regionId, encounterId}` | — | 卡片主按钮行为。`""`：前往（按 pinTarget 跳星图）；`launchEncounter`：直接出击（M-13～16）；`startPrologue`：`ChapterQuestService.StartPrologueBattle`（M-01 序章未胜时） |
| `pinTarget` | `{kind, id}` | — | `kind`：`body` / `poi` / `region` / `""`；追踪时在星图标记 |
| `legacyIds[]` | string[] | ✅（迁移任务） | 对应旧 questId，迁移器与校验器使用 |
| `p1Status` | string 枚举 | ✅ | `P1-Ready` / `P1-Adapted` / `P2-Reserved` |
| `featureGate` | string | — | 非空时需 `QuestFeatureGates.IsOn(gate)` 为真才入池。P1 中 `poi_investigate`、`faction_affinity` 恒为 false |

**加载与校验规则**（`QuestCatalogValidator`，EditMode 必跑，运行时开发版也跑）：

1. id 唯一、类别合法、priority ≥ 0。
2. `trigger` / `goal` 能解析，变量与函数都在字典中，字面量 ID 存在于对应目录（region / body / poi / lane / item / recipe / line / module / encounter / character / dialogue / quest）。
3. `p1Status = P2-Reserved` 的条目必须有非空 `featureGate`，并且可以引用 P2 变量（`poi.investigated`、`faction.affinity`）。P1 加载器会直接跳过这类条目，不进池。
4. `quest.claimed('x')` 构成的依赖图必须无环（DAG），且 x 不能是 Reserved。
5. `action.type = launchEncounter` 时，encounterId 必须在 `EncounterCatalog` 中，并且 trigger 必须蕴含 `region.beacon(action.regionId)`，否则会误置 `frontierBossWon`（见 §6 风险 R7）。
6. 所有 `legacyIds` 都存在于旧目录（过渡期由 `QuestIds` 提供），且 63 条旧 ID 必须全部被覆盖。

#### 2.2.1 完整条目示例（摘自 Quests.p1.json）

**一次性主线（多合一，含 legacy 回写与对白）**

```json
{
  "id": "m01_runaway_return",
  "displayId": "M-01",
  "category": "Main",
  "chapter": 1,
  "titleKey": "quest.m01_runaway_return.title",
  "summaryKey": "quest.m01_runaway_return.summary",
  "name": "失控的返航",
  "summary": "击退清扫无人机、在外缘港停靠，并确认首支编队已就位。",
  "trigger": "true",
  "goal": "flag.prologueWon && (flag.formationReady || deck.hasMember)",
  "priority": 1000,
  "autoAccept": true,
  "repeatable": false,
  "cooldownSeconds": 0,
  "resetPolicy": "never",
  "maxClaims": 1,
  "rewards": [
    {
      "kind": "credits",
      "credits": 120,
      "itemDefId": "",
      "quantity": 0,
      "quality": 0,
      "sourceLegacyId": "ch1_prologue"
    },
    {
      "kind": "item",
      "credits": 0,
      "itemDefId": "con_recruit_ticket",
      "quantity": 1,
      "quality": 1,
      "sourceLegacyId": "ch1_prologue"
    },
    {
      "kind": "credits",
      "credits": 50,
      "itemDefId": "",
      "quantity": 0,
      "quality": 0,
      "sourceLegacyId": "ob_formation"
    }
  ],
  "turnIn": [],
  "unlockEffects": [
    {
      "type": "legacyClaim",
      "id": "ch1_prologue"
    },
    {
      "type": "legacyClaim",
      "id": "ob_formation"
    },
    {
      "type": "dialogue",
      "id": "ch1_prologue_clear"
    }
  ],
  "dialogueOnAccept": "ch1_wake",
  "dialogueOnClaim": "ch1_prologue_clear",
  "action": {
    "type": "",
    "regionId": "",
    "encounterId": ""
  },
  "pinTarget": {
    "kind": "body",
    "id": "body_outer_haven"
  },
  "legacyIds": [
    "ch1_prologue",
    "ob_formation"
  ],
  "p1Status": "P1-Ready",
  "featureGate": ""
}
```

**可重复采集（qc 任务内计数）**

```json
{
  "id": "g03_outer_iron",
  "displayId": "G-03",
  "category": "Gathering",
  "chapter": 0,
  "titleKey": "quest.g03_outer_iron.title",
  "summaryKey": "quest.g03_outer_iron.summary",
  "name": "外缘铁矿",
  "summary": "在 node_outer_iron 完成 3 个采集周期。",
  "trigger": "region.gatherUnlocked('sec01_outer_belt')",
  "goal": "qc.gather('node_outer_iron') >= 3",
  "priority": 500,
  "autoAccept": false,
  "repeatable": true,
  "cooldownSeconds": 0,
  "resetPolicy": "onClaim",
  "maxClaims": 0,
  "rewards": [
    {
      "kind": "item",
      "credits": 0,
      "itemDefId": "mat_iron_ore",
      "quantity": 9,
      "quality": 2,
      "sourceLegacyId": "lp_gather_outer"
    }
  ],
  "turnIn": [],
  "unlockEffects": [
    {
      "type": "legacyClaim",
      "id": "lp_gather_outer"
    }
  ],
  "dialogueOnAccept": "",
  "dialogueOnClaim": "",
  "action": {
    "type": "",
    "regionId": "",
    "encounterId": ""
  },
  "pinTarget": {
    "kind": "body",
    "id": "body_outer_haven"
  },
  "legacyIds": [
    "lp_gather_outer"
  ],
  "p1Status": "P1-Ready",
  "featureGate": ""
}
```

**P1-Adapted 遭遇出击**

```json
{
  "id": "m13_static_sweep",
  "displayId": "M-13",
  "category": "Main",
  "chapter": 5,
  "titleKey": "quest.m13_static_sweep.title",
  "summaryKey": "quest.m13_static_sweep.summary",
  "name": "静电清扫",
  "summary": "清剿残存的静电场编队（enc_mid_static）。",
  "trigger": "quest.claimed('p07_line_tier')",
  "goal": "flag.midStaticCleared",
  "priority": 880,
  "autoAccept": false,
  "repeatable": false,
  "cooldownSeconds": 0,
  "resetPolicy": "never",
  "maxClaims": 1,
  "rewards": [
    {
      "kind": "credits",
      "credits": 280,
      "itemDefId": "",
      "quantity": 0,
      "quality": 0,
      "sourceLegacyId": "ch5_static_clear"
    },
    {
      "kind": "item",
      "credits": 0,
      "itemDefId": "mat_scrap",
      "quantity": 30,
      "quality": 2,
      "sourceLegacyId": "ch5_static_clear"
    },
    {
      "kind": "item",
      "credits": 0,
      "itemDefId": "mat_energy_cell",
      "quantity": 4,
      "quality": 2,
      "sourceLegacyId": "ch5_static_clear"
    }
  ],
  "turnIn": [],
  "unlockEffects": [
    {
      "type": "legacyClaim",
      "id": "ch5_static_clear"
    }
  ],
  "dialogueOnAccept": "",
  "dialogueOnClaim": "",
  "action": {
    "type": "launchEncounter",
    "regionId": "sec01_frontier_boss",
    "encounterId": "enc_mid_static"
  },
  "pinTarget": {
    "kind": "body",
    "id": "body_frontier_anchor"
  },
  "legacyIds": [
    "ch5_static_clear"
  ],
  "p1Status": "P1-Adapted",
  "featureGate": ""
}
```


### 2.3 条件引擎：AST vs NCalc 选型

| 维度 | A. JSON 结构化 AST（`{op, args}` 树） | B. NCalc（NCalcSync 7.4.0，MIT） | **C. GF-Cond：字符串 DSL → 自研解析 → AST（推荐）** |
|---|---|---|---|
| 与 `JsonUtility` 的兼容性 | ❌ 不支持多态与递归引用，只能扁平化（`nodes[]` + 下标），难读难写 | ✅ 字符串 | ✅ 字符串 |
| 策划可读 / 可写 | 差 | 好 | 好（语法为 NCalc 子集） |
| 运行时依赖 | 无 | 依赖闭包 17 个 DLL，约 2.2 MB：`NCalcSync`、`Parlot`、`ExtendedNumerics.BigDecimal`、`Microsoft.CSharp`（dynamic 绑定器）、`System.Text.Json` 8、`System.Memory`、`System.Buffers`、`System.Collections.Immutable`、`Microsoft.Extensions.*`、`System.Runtime.CompilerServices.Unsafe` 等（已下载到 `/workspace/gf_p1_prep` 核实） | 无（约 600 行纯 C#） |
| IL2CPP / 裁剪 | 安全 | 风险：dynamic 绑定器和反射式函数调用需 `link.xml`；`System.Memory` / `Unsafe` 可能与 Unity 自带版本冲突 | 安全：无反射、无 `dynamic`、无 `Expression.Compile` |
| 求值性能 | 好 | 每次求值装箱，参数靠回调注入 | 好：加载期一次解析成 AST 并缓存，求值零分配（`double` / `bool` 栈） |
| 静态校验 | 好 | 弱（要执行才知道变量名错误） | 好：解析期校验变量、函数、参数个数和 ID |
| EditMode 单测 | ✅ | ✅ | ✅ |
| 协议 | — | MIT | 自有 |

**结论：采用 C。**语法刻意保持为 NCalc 的子集。如果以后要换成 NCalc，表达式无需改写。另外可在 Editor 测试程序集（`GalacticFrontier.Tests.Editor`，不进 Player 构建）引入 NCalc，对全部 75 条表达式做结果对拍。这一步可选，不阻塞上线。

> storylet 规则（优先级 / 冷却 / 资格）借鉴 MIT 开源 storylet-framework 的思路，自写，不引入其代码。

#### 2.3.1 语法（EBNF）

```
expr      := or
or        := and ( "||" and )*
and       := not ( "&&" not )*
not       := "!" not | cmp
cmp       := sum ( ( ">=" | "<=" | ">" | "<" | "==" | "!=" ) sum )?
sum       := term ( ("+" | "-") term )*
term      := atom ( ("*" | "/") atom )*
atom      := NUMBER | "true" | "false" | CONST | VAR | CALL | "(" expr ")"
CALL      := IDENT ( "." IDENT )* "(" [ arg ( "," arg )* ] ")"
VAR       := IDENT ( "." IDENT )*
arg       := STRING | expr
STRING    := "'" [^']* "'"
CONST     := Unobserved | Fogged | Located | Provisional | Stable | EdgeUnknown | EdgeProvisional | EdgeStable
```

- 类型：`bool` 与 `number`（double）。比较的结果是 bool。bool 不能参与算术运算，解析期报错。
- 不支持赋值、三元运算、字符串比较（字符串只作为函数参数）、正则和随机。
- 未知 ID 在**加载期**报错；运行期遇到未知（例如目录被删）一律返回 0 / false，并写一条 warning 日志，绝不抛异常。

#### 2.3.2 变量与函数字典（P1）

| 名称 | 返回 | 数据来源（现有代码） | 脏域 |
|---|---|---|---|
| `quest.claimed('id')` | bool | v2 `records[id].claimCount ≥ 1` | Quest |
| `quest.active('id')` | bool | v2 状态为 Active / Completable | Quest |
| `legacy.claimed('ob_*'/'ch*_*')` | bool | v2 `legacyClaimedIds`（兼容用，新任务不推荐） | Quest |
| `flag.<name>` | bool | v2 `flags.<name>`（30 个，见 §4.4） | 对应事件 |
| `feature.unlocked('feat_*')` | bool | `FeatureUnlockService.State.unlockedFeatureIds` | Feature |
| `feature.flag('gate')` | bool | `QuestFeatureGates`（P1 恒为 false，只供 Reserved 使用） | — |
| `idle.pendingCount` | number | `IdleSettlementService.PendingCount`（待领挂机战利品条数） | Idle |
| `credits` | number | `CurrencyService.Credits` | Currency |
| `player.level` | number | `DataUtil.Instance.currentPlayer.level` | Player |
| `item.count('defId')` | number | `QuestRules.CountItem` → `InventoryRules.CountOf(ProductionService.GetLocalItems())` | Inventory |
| `item.equipped('defId')` | number | 本地物品中 `defId` 相同且 `equippedToCardId` 非空的件数 | Inventory |
| `ship.level` | number | `ShipService.State.level` | Ship |
| `ship.module('mod_*')` | number | `ShipService.GetModuleLevel` | Ship |
| `ship.moduleSum` | number | `QuestRules.ShipModuleLevelSum()`（迁入 Domain） | Ship |
| `ship.meetsRegion('sec01_*')` | bool | `ShipService.MeetsGate(RegionCatalog.Get(id).shipGate).Ok` | Ship |
| `region.stage('sec01_*')` | number | `RegionRuntimeState.highestClearedStage` | World |
| `region.stageCount('sec01_*')` | number | `NodeCampaignCatalog.Get(id).StageCount` | — |
| `region.beacon('sec01_*')` | bool | `WorldRules.IsRegionBeaconRestored` | World |
| `region.canChallenge('sec01_*')` | bool | `QuestRules.CanChallenge`（前置 + 舰船门槛） | World, Ship |
| `region.gatherUnlocked(...)` / `region.farmUnlocked(...)` | bool | `WorldService.IsGatherUnlocked / IsFarmUnlocked` | World |
| `region.clearCount('sec01_*')` | number | `RegionRuntimeState.clearCount` | World |
| `body.state('body_*')` | number（与 CONST 比较） | `GridService.GetState` → `(int)GridNodeState` | Grid |
| `body.onMap('body_*'/'poi_*')` | bool | `GridService.IsBodyOnMap` | Grid |
| `bodies.atLeast(CONST)` | number | 6 个天体中 `state ≥ CONST` 的个数 | Grid |
| `lane.tier('lane_*')` | number | `GridService.GetEdgeTier` | Grid |
| `lanes.stableCount` | number | 9 条主航道中 Stable 的条数（不含 `poi_lane_*`） | Grid |
| `chart.owned` | bool | `GridService.HasChart()`（`chart_frontier_vii`） | Grid |
| `explore.progress` | number 0–100 | `WorldService.State.explorationProgress` | Grid, World |
| `line.built('line_*')` / `line.tier('line_*')` | bool / number | `ProductionLineService` 运行时状态 | Line |
| `line.anyBuilt` / `line.maxTier` / `line.builtCount` | bool / number | 同上聚合 | Line |
| `deck.hasMember` | bool | `QuestRules.HasFormationMember()` | Deck |
| `deck.unlockedCount` | number | `DeckService.GetDecks()` 中 `unlocked` 的个数 | Deck |
| `deck.hasCharacter('Name')` | bool | 任一已解锁卡组的 `slotCardIds` 中有该 `CharacterName` | Deck |
| `card.owns('Name')` | bool | `CardListManager.Instance.cardEntities[].characterName` | Card |
| `formation.asraFront` / `formation.coleBack` | bool | `QuestRules.AsraInFrontRow` / `ColeInBackRow` 的现有逻辑 | Deck |
| `dialogue.played('id')` | bool | v2 `playedDialogueIds` | Dialogue |
| `stat.gather(node 或 '*')` / `stat.farm(region 或 '*')` / `stat.craft(output 或 '*')` / `stat.trades()` / `stat.encounterWins('enc_*')` | number | v2 `stats[]` 终身累计（由现有 Notify 钩子累加） | 对应事件 |
| `qc.gather(node 或 '*')` / `qc.gatherIn('sec01_*')` / `qc.farm(region 或 '*')` / `qc.craft(output 或 '*')` / `qc.trades()` | number | v2 `records[id].counters[]`：**只在该任务 Active 时累加**，领奖后清零 | 对应事件 |
| `countTrue(b1, b2, …)` | number | 真值个数（「三选一」类条件用） | — |

**P2 变量**（P1 字典中不存在，只允许出现在 `P2-Reserved` 条目里）：`poi.investigated('poi_*')`、`faction.affinity('Faction*')`、`npc.met('id')`。

> 关于「持有数」的约定：`StarterSeed` 开局就持有全部采集产物，所以「首次获得」类目标一律用 `stat.*` / `qc.*`，只有真正的「囤货 / 上交」才用 `item.count`。

### 2.4 生命周期与 Storylet 队列

```
           trigger 真                 接取(手动/autoAccept)          goal 真                 领奖
 Hidden ───────────────▶ Available ─────────────────────▶ Active ───────────────▶ Completable ─────────▶ Claimed
   ▲                          │（超出每类 3 条 → 视图层 Queued，状态仍是 Available）            │
   └───────────── repeatable：领奖后 claimCount++、qc 清零、冷却结束后回到 Hidden，再按 trigger 评估 ◀──┘
```

- **单调性**：Hidden→Available 一旦发生就**不回退**（trigger 之后变假也保留），避免「任务闪现又消失」。Completable 不回退到 Active，例外是 goal 含 `item.count` 等可消耗条件的任务（`goalVolatile`，由校验器根据是否引用 `item.count` / `credits` 自动推断）。这类任务每次评估重新判定，领奖时再校验一次。
- **队列规则（每类）**：
  1. 候选：`status == Available && !autoAccept && !onMainSpine`（`onMainSpine` 见 §3.0）。
  2. 排序：`priority DESC` → `unlockSeq ASC`（进入 Available 的全局单调序号，存档持久化）→ `id ASC`（序数比较，`StringComparer.Ordinal`）。
  3. 前 3 条为「可见 Available」，其余为 Queued（显示「还有 N 项」）。
  4. Active 不限数量，也不占名额。Active 与 Completable 永远可见。
  5. 主线（Main）链式 trigger 保证同一时刻只有 1 条可接，规则相同。
- **可重复任务**：`resetPolicy = onClaim`。领奖时 `claimCount++`、`counters` 清零、`cooldownUntilUtc = now + cooldownSeconds`，状态回到 Hidden；下次评估时 trigger 为真即重新 Available（P1 冷却 0）。旧 LP 的「最多 2 条 Active」限制取消，改由每类 3 条可见上限控制节奏。
- **autoAccept**：M-01～M-08、G-01、G-02、P-01、P-02、N-01（新手 / 门控链）。不进入 Available 队列，直接 Active，保证 FeatureUnlock 链不需要玩家额外操作。
- **领奖原子性**（`TryClaim`）：goal 复核 → turnIn 扣除（失败则中止）→ 发奖（`RewardService` / `CurrencyService` / `ProductionService.TryAddLocal`，仓库满时进 pending loot）→ 写 `legacyClaimedIds` / `legacyGateIds` → 播对白 → 存档（一次 `Save`）→ `FeatureUnlockService.Evaluate()`、`AvatarFrameService.Evaluate()`、`ProgressionService.RefreshDeckScaleUnlocks()` → 触发重算。
- **红点**：`unseenIds[]` 持久化。任务进入 Available / Completable 时加入；打开对应分类标签时，把该类可见卡片移出。分类红点 = 该类存在 unseen 或 Completable。不弹窗。

### 2.5 事件驱动与脏标记

1. 现有 `Notify*` 方法签名不变（调用点零改动），内部改为：
   - 更新 v2 `flags`、`stats`；
   - 只对 Active 任务累加 `qc`；
   - 再调用 `QuestEvents.MarkDirty(domain)`。
2. 每个任务在加载期解析 AST 后，静态收集它读取的**脏域集合**（见 §2.3.2 最后一列），建立 `domain → questIds` 倒排索引。
3. `MarkDirty` 只把对应任务放入 `pending` 集合。实际求值合并到同一帧末尾一次执行（`QuestServiceV2.Tick` 由 `AppShell.Update` 驱动；**离线结算期间** `GameSaveService.ShouldDeferWrites` 为真时，只累计不存档）。
4. 以下时机执行**全量重算**：加载完成（含迁移后）、从后台恢复、打开任务页、Debug 指令。
5. 新增的脏标记点（只发事件，不新增状态）：
   - `GridService.TryProbe / TryStabilize / TryBuyChart / OnArrived / RecalcExplore` → Grid；
   - `ShipService` 模块升级 / 升级成功 → Ship；
   - `ProductionService.WarehouseChanged`、`InventoryItemManagerBase.NotifyLocalChanged` → Inventory；
   - `CurrencyService.Changed` → Currency；
   - `ProductionLineService` 建造 / 升阶 → Line；
   - `DeckService` 编队变更 → Deck；
   - `GachaService` 抽卡 → Card；
   - `FeatureUnlockService.Evaluate` 解锁变化 → Feature；
   - `WorldService.RegisterBattleVictory` → World。
6. 防抖：一帧内多次 `MarkDirty` 合并；一次 Tick 最多评估全部 75 条（实测量级为微秒）。

### 2.6 `QuestFlags` 解耦与兼容层 `LegacyQuestBridge`

| 旧读者 | 旧读取 | v2 提供 | 实现 |
|---|---|---|---|
| `FeatureUnlockService.BuildContext` | `OnboardingService.State.claimedStepIds` + `ChapterQuestService.State.claimedStepIds` + `linkedOnboardingStepId` | `LegacyQuestBridge.ToOnboarding(v2)` / `ToChapter(v2)` | `claimedStepIds = legacyClaimedIds ∪ legacyGateIds`，分别按 `ob_` / `ch1_` 前缀过滤；`:116` 改为 `LegacyQuestBridge.LinkedOnboarding(id)`（查 v2 目录中 legacyClaim 为 id 的任务的 legacyGate） |
| `AvatarFrameService` | 同上 + `IsChainComplete` | 同上 | `chainCompleted` = 5 个 `ob_*` 全部在 `legacyClaimedIds ∪ legacyGateIds` 中 |
| `ProgressionService.RefreshDeckScaleUnlocks` | `IsClaimed(ch1_open_the_lock / ch4_line_online / ch6_second_signal)` | `LegacyQuestBridge.IsLegacyClaimed(id)` | 对应 M-10 / P-07 / M-16 领奖时回写 |
| `TutorialGuideService`、`RecruitScreen`、`ExploreScreen` | `ChapterQuestService.ActiveStep.stepId`、`OnboardingService.ActiveStep` | `LegacyQuestBridge.ActiveStoryId(v2)` / `ActiveOnboardingId(v2)` | ActiveStory：按 priority 降序取第一个 `category=Main`、状态 ∈ {Available, Active, Completable}、且 `legacyIds` 含 `ch1_*` 的任务，返回其 ch1 legacy id。ActiveOnboarding：`ob_formation → ob_first_battle → ob_gather → ob_craft → ob_npc_shop` 中第一个不在 `legacyClaimedIds ∪ legacyGateIds` 里的 |
| `BattleChrome` | `FormationBattleHint` | 不变 | 判定改为「M-03 处于 Active 且 `!flags.formationLessonSeen`」 |
| `DialogueService` | `HasPlayedDialogue / MarkDialoguePlayed` | 不变 | 读写 v2 `playedDialogueIds` |
| `ShipService` | `QuestRules.ShipModuleLevelSum / MidModuleLevelTarget` | 消除反向依赖 | 常量迁入 `Quest/Domain/QuestTuning`；ShipService 只调 `QuestEvents.MarkDirty(Ship)` 与 `QuestService.NotifyMidModulesPushed`（门面保留） |
| 旧存档镜像 `onboarding.json` / `chapter_quests.json` | — | **停止写入** | v2 落地后由桥接内存视图代替。文件保留不删，供回滚使用（§4.6） |

**`QuestFlags` 的保留原则**：30 个字段全部保留在 v2 中（字段名不变，结构体原样复用）。原因有三：

1. 其中 17 个是**事件型**（只能在事件发生时记录，事后无法从状态推导）；
2. `QuestFlagRules` 的 EditMode 测试与 Debug 工具依赖它们；
3. 新任务可以把 `flag.*` 当作 OR 兜底。

新增条件一律优先读实时状态。逐个字段的处置见 §4.4。

---

## 3. 五大分类任务表（75 条）

> 读表说明
> - `trigger` / `goal` 列的上一行是 **GF-Cond 原文**（与 `Quests.p1.json` 逐字一致），下一行是中文解释。
> - 「奖励」列中 ⟨xxx⟩ 是 `sourceLegacyId`（继承自哪条旧任务），没有标签的是新增奖励。
> - 「回写 legacy」= `unlockEffects.legacyClaim`；「镜像门控」= `legacyGate`。
> - 〔自动接取〕= `autoAccept`。可重复任务每轮领奖后按 `onClaim` 重置。

### 3.0 主线骨架（唯一强制链，防卡死核对用）

```
M-01 → M-02 → M-03 → M-04 → M-05 → M-06 → G-02 → P-02 → M-07 → M-08 → M-09 → M-10 → M-11 → M-12
     → P-06 → P-07 → M-13 → P-09 → P-10 → G-16 → M-14 → M-15 → M-16
界面解锁门：M-01(ob_formation: 探索/角色/卡牌) · M-01(ch1_prologue: 招募) · M-04(ob_first_battle: 舰船/仓库)
            · G-01(ob_gather: 制造) → P-01(ob_craft: 市场) → N-01
```

逐个核对：

- 每一环的 goal 都只依赖**玩家在当前已解锁界面中可执行的操作**。
- 唯一原本不可达的 `enc_mid_*`（M-13～M-16）已改为任务卡直接出击。
- 跨类的 G-02 / P-02 / P-06 / P-07 / P-09 / P-10 / G-16 继承自旧 CH 链。为了保留「建线 / 升阶」教学顺序，它们仍是主线前置。为防止它们被「每类 3 条」队列压住，**主线前置链上的任务一律免队列**。判定方式：加载期推断 `onMainSpine` = 被任一 Main 任务的 `quest.claimed()` 直接引用，当前即 G-02、P-02、P-06、P-07、P-09、P-10、G-16。这些任务进入 Available 后立即可见，不计入 3 条名额（§2.4 队列规则第 1 条的候选中排除）。

### 3.1 主线（Main）· 16 条

| id | 分类 | 名称 | 简介 | trigger 触发条件 | goal 完成条件 | 优先级 | 是否可重复 | 奖励 | 对应旧ID | P1状态 |
|---|---|---|---|---|---|---|---|---|---|---|
| `m01_runaway_return`<br>M-01 | 主线 (Main) | 失控的返航 〔自动接取〕 | 击退清扫无人机、在外缘港停靠，并确认首支编队已就位。 | `true`<br>新存档即出现（自动接取） | `flag.prologueWon && (flag.formationReady \|\| deck.hasMember)`<br>序章战胜利，且任一已解锁卡组至少 1 人 | 1000 | 一次性 | 信用点 120 ⟨ch1_prologue⟩；`con_recruit_ticket`×1(Q1) ⟨ch1_prologue⟩；信用点 50 ⟨ob_formation⟩；回写 legacy：`ch1_prologue`, `ob_formation` | CH-00(`ch1_prologue`), OB-01(`ob_formation`) | P1-Ready |
| `m02_personnel_beacon`<br>M-02 | 主线 (Main) | 失效的人员信标 〔自动接取〕 | 使用紧急招募，首抽必得科尔，补齐后排刺客位。 | `quest.claimed('m01_runaway_return')`<br>M-01 已领奖 | `flag.emergencyRecruitDone \|\| card.owns('Cole')`<br>完成紧急招募或已拥有科尔 | 990 | 一次性 | 信用点 80 ⟨ch1_recruit_cole⟩；回写 legacy：`ch1_recruit_cole` | CH-01(`ch1_recruit_cole`) | P1-Ready |
| `m03_patchwork_fleet`<br>M-03 | 主线 (Main) | 拼凑出的舰队 〔自动接取〕 | 阿斯拉站前排打一场，再把科尔编到后排。 | `quest.claimed('m02_personnel_beacon')`<br>M-02 已领奖 | `flag.chapterFormationReady \|\| flag.coleFrontAdjusted`<br>完成站位教学（flag.coleFrontAdjusted 由 DeckService→NotifyColePlacedInBack 置位） | 980 | 一次性 | 信用点 100 ⟨ch1_formation⟩；回写 legacy：`ch1_formation`；镜像门控 `ob_formation` | CH-02(`ch1_formation`) | P1-Ready |
| `m04_outer_cleanup`<br>M-04 | 主线 (Main) | 外缘港清理令 〔自动接取〕 | 用调整后的编队赢下外缘带区域战（手动挑战，挂机不算）。 | `quest.claimed('m03_patchwork_fleet')`<br>M-03 已领奖 | `flag.firstBattleWon && (flag.outerCleanupWon \|\| region.beacon('sec01_outer_belt') \|\| region.stage('sec01_outer_belt') >= 1)`<br>首场区域战胜利且外缘带第 1 阶段已清 | 970 | 一次性 | 信用点 150 ⟨ch1_outer_cleanup⟩；`mat_scrap`×15 ⟨ch1_outer_cleanup⟩；`mat_repair_parts`×3 ⟨ch1_outer_cleanup⟩；`mat_scrap`×10 ⟨ob_first_battle⟩；回写 legacy：`ch1_outer_cleanup`, `ob_first_battle` | CH-03(`ch1_outer_cleanup`), OB-02(`ob_first_battle`) | P1-Ready |
| `m05_scan_signal`<br>M-05 | 主线 (Main) | 熵雾中的周期信号 〔自动接取〕 | 在星图探测矿脉支线信号，至少达到雾锁。 | `quest.claimed('m04_outer_cleanup')`<br>M-04 已领奖 | `flag.miningSignalScanned \|\| body.state('body_mining_spur') >= Fogged`<br>矿脉支线节点 ≥ Fogged(1) | 960 | 一次性 | 信用点 80 ⟨ch1_scan_signal⟩；回写 legacy：`ch1_scan_signal` | CH-04(`ch1_scan_signal`) | P1-Ready |
| `m06_mining_spur`<br>M-06 | 主线 (Main) | 无人矿场 〔自动接取〕 | 清剿矿脉支线第 1 阶段，发挥玛吉破甲优势。 | `quest.claimed('m05_scan_signal')`<br>M-05 已领奖 | `flag.miningSpurWon \|\| region.stage('sec01_mining_spur') >= 1`<br>矿脉支线最高通关阶段 ≥ 1 | 950 | 一次性 | 信用点 200 ⟨ch1_mining_spur⟩；`mat_iron_ore`×20 ⟨ch1_mining_spur⟩；`mat_scrap`×10 ⟨ch1_mining_spur⟩；回写 legacy：`ch1_mining_spur` | CH-05(`ch1_mining_spur`) | P1-Ready |
| `m07_pick_a_spur`<br>M-07 | 主线 (Main) | 选择航线 〔自动接取〕 | 任选矿脉 / 护航 / 裂隙之一恢复航标（真分叉，之后汇合）。 | `quest.claimed('p02_hull_leak')`<br>P-02「舰体仍在漏气」已领奖（原 CH-07 → CH-08 依赖） | `flag.riftBeaconRestored \|\| region.beacon('sec01_mining_spur') \|\| region.beacon('sec01_convoy_lane') \|\| region.beacon('sec01_quantum_rift')`<br>三条中段航线任一航标恢复（兼容旧 flag.riftBeaconRestored） | 940 | 一次性 | 信用点 120 ⟨ch1_two_routes⟩；`mat_energy_cell`×4 ⟨ch1_two_routes⟩；回写 legacy：`ch1_two_routes` | CH-08(`ch1_two_routes`) | P1-Ready |
| `m08_expedition_prep`<br>M-08 | 主线 (Main) | 为远征准备补给 〔自动接取〕 | 维修包≥3 或货舱 Lv.1，领取一次挂机待领，并在星港交易一次。 | `quest.claimed('m07_pick_a_spur')`<br>M-07 已领奖 | `(flag.pendingLootClaimed \|\| (idle.pendingCount == 0 && stat.farm('*') + stat.gather('*') >= 1)) && (item.count('con_repair_kit') >= 3 \|\| ship.module('mod_cargo') >= 1) && flag.shopTradedOnce`<br>领取过挂机待领奖励（当前没有待领奖励时，迁移 / 接取后任意完成 1 次挂机结算也算，防软锁）+ 补给（维修包≥3 或货舱模块≥1）+ 星港交易过（其余与 CH-09 一致） | 930 | 一次性 | 信用点 150 ⟨ch1_expedition_prep⟩；`mat_scrap`×20 ⟨ch1_expedition_prep⟩；`mat_alloy_plate`×2 ⟨ch1_expedition_prep⟩；回写 legacy：`ch1_expedition_prep`；镜像门控 `ob_npc_shop` | CH-09(`ch1_expedition_prep`) | P1-Ready |
| `m09_open_the_lock`<br>M-09 | 主线 (Main) | 你打开了一道锁 | 击败边境锚点 Boss，恢复航标。 | `quest.claimed('m08_expedition_prep') && countTrue(region.beacon('sec01_mining_spur'), region.beacon('sec01_convoy_lane'), region.beacon('sec01_quantum_rift')) >= 1`<br>M-08 已领奖且任一中段航标已恢复 | `flag.frontierBossWon \|\| region.beacon('sec01_frontier_boss')`<br>边境锚点 Boss 已击败 | 920 | 一次性 | 信用点 400 ⟨ch1_open_the_lock⟩；`con_recruit_ticket`×2(Q1) ⟨ch1_open_the_lock⟩；回写 legacy：`ch1_open_the_lock` | CH-10(`ch1_open_the_lock`) | P1-Ready |
| `m10_second_spur`<br>M-10 | 主线 (Main) | 另一条航线 | 在已选航线之外，再恢复一条中段航标。 | `quest.claimed('m09_open_the_lock')`<br>M-09 已领奖 | `countTrue(region.beacon('sec01_mining_spur'), region.beacon('sec01_convoy_lane'), region.beacon('sec01_quantum_rift')) >= 2`<br>中段航标恢复数 ≥ 2 | 910 | 一次性 | 信用点 180 ⟨ch4_second_spur⟩；`mat_energy_cell`×6 ⟨ch4_second_spur⟩；回写 legacy：`ch4_second_spur` | CH-11(`ch4_second_spur`) | P1-Ready |
| `m11_abyss_edge`<br>M-11 | 主线 (Main) | 深渊边界 | 清剿深渊边界第 1 阶段，进入汇合航道。 | `quest.claimed('m10_second_spur')`<br>M-10 已领奖 | `flag.abyssEdgeWon \|\| region.stage('sec01_abyssal_edge') >= 1`<br>深渊边界最高阶段 ≥ 1 | 900 | 一次性 | 信用点 200 ⟨ch4_abyss_edge⟩；`mat_scrap`×25 ⟨ch4_abyss_edge⟩；回写 legacy：`ch4_abyss_edge` | CH-12(`ch4_abyss_edge`) | P1-Ready |
| `m12_pressure_beacon`<br>M-12 | 主线 (Main) | 高压航标 | 恢复深渊航标，完成中段汇合。 | `quest.claimed('m11_abyss_edge')`<br>M-11 已领奖 | `region.beacon('sec01_abyssal_edge')`<br>深渊边界航标已恢复（旧版另认 EX-abyss-R3 已领，二者等价） | 890 | 一次性 | 信用点 280 ⟨ch4_abyss_beacon⟩；`mat_alloy_plate`×4 ⟨ch4_abyss_beacon⟩；`mat_nav_shard`×2 ⟨ch4_abyss_beacon⟩；回写 legacy：`ch4_abyss_beacon` | CH-13(`ch4_abyss_beacon`) | P1-Ready |
| `m13_static_sweep`<br>M-13 | 主线 (Main) | 静电清扫 | 清剿残存的静电场编队（enc_mid_static）。 | `quest.claimed('p07_line_tier')`<br>P-07「产线升阶」已领奖（原 CH-15 → CH-16） | `flag.midStaticCleared`<br>enc_mid_static 胜利（QuestService.NotifyEncounterVictory 置位） | 880 | 一次性 | 信用点 280 ⟨ch5_static_clear⟩；`mat_scrap`×30 ⟨ch5_static_clear⟩；`mat_energy_cell`×4 ⟨ch5_static_clear⟩；回写 legacy：`ch5_static_clear`；出击动作 launchEncounter(`sec01_frontier_boss`, `enc_mid_static`) | CH-16(`ch5_static_clear`) | P1-Adapted |
| `m14_overcharge_pack`<br>M-14 | 主线 (Main) | 过载编队 | 击败工业残存航道的过载编队（enc_mid_overcharge）。 | `quest.claimed('g16_rare_stockpile')`<br>G-16「稀有囤积」已领奖（原 CH-19 → CH-20） | `flag.midOverchargeCleared`<br>enc_mid_overcharge 胜利 | 870 | 一次性 | 信用点 320 ⟨ch6_overcharge_clear⟩；`mat_nav_shard`×2 ⟨ch6_overcharge_clear⟩；`mat_scrap`×25 ⟨ch6_overcharge_clear⟩；回写 legacy：`ch6_overcharge_clear`；出击动作 launchEncounter(`sec01_frontier_boss`, `enc_mid_overcharge`) | CH-20(`ch6_overcharge_clear`) | P1-Adapted |
| `m15_echo_scout`<br>M-15 | 主线 (Main) | 回声侦察 | 清剿尾随第二前沿脉冲的回声侦察编队（enc_mid_echo）。 | `quest.claimed('m14_overcharge_pack')`<br>M-14 已领奖 | `flag.midEchoCleared`<br>enc_mid_echo 胜利 | 860 | 一次性 | 信用点 360 ⟨ch6_echo_scout⟩；`mat_energy_cell`×8 ⟨ch6_echo_scout⟩；`con_field_ration`×2 ⟨ch6_echo_scout⟩；回写 legacy：`ch6_echo_scout`；出击动作 launchEncounter(`sec01_frontier_boss`, `enc_mid_echo`) | CH-21(`ch6_echo_scout`) | P1-Adapted |
| `m16_second_signal`<br>M-16 | 主线 (Main) | 第二前沿信号 | 通关 enc_mid_signal，听见第二前沿拦截——叙事收束。 | `quest.claimed('m15_echo_scout')`<br>M-15 已领奖 | `flag.secondSignalHeard`<br>enc_mid_signal 胜利 | 850 | 一次性 | 信用点 500 ⟨ch6_second_signal⟩；`con_recruit_ticket`×2(Q1) ⟨ch6_second_signal⟩；`mat_nav_shard`×3 ⟨ch6_second_signal⟩；回写 legacy：`ch6_second_signal`；出击动作 launchEncounter(`sec01_frontier_boss`, `enc_mid_signal`) | CH-22(`ch6_second_signal`) | P1-Adapted |

### 3.2 生产（Production）· 12 条

| id | 分类 | 名称 | 简介 | trigger 触发条件 | goal 完成条件 | 优先级 | 是否可重复 | 奖励 | 对应旧ID | P1状态 |
|---|---|---|---|---|---|---|---|---|---|---|
| `p01_first_craft`<br>P-01 | 生产 (Production) | 完成一次制造 〔自动接取〕 | 打开制造并成功开始一次配方（废料+零件做出维修包）。 | `feature.unlocked('feat_crafting')`<br>制造界面已解锁（feat_crafting，依赖 legacy ob_gather） | `flag.craftedOnce`<br>任意配方成功开工（ProductionService.TryStartRecipe→NotifyCraftedOnce） | 800 | 一次性 | `con_repair_kit`×1 ⟨ob_craft⟩；回写 legacy：`ob_craft` | OB-04(`ob_craft`) | P1-Ready |
| `p02_hull_leak`<br>P-02 | 生产 (Production) | 舰体仍在漏气 〔自动接取〕 | 制造 1 个维修包并留在仓库。 | `quest.claimed('g02_let_machines_work')`<br>G-02 已领奖（原 CH-06 → CH-07） | `flag.craftedOnce && (flag.heldRepairKit \|\| item.count('con_repair_kit') >= 1)`<br>制造过且持有维修包 | 790 | 一次性 | 信用点 100 ⟨ch1_hull_leak⟩；`con_repair_kit`×1 ⟨ch1_hull_leak⟩；回写 legacy：`ch1_hull_leak`；镜像门控 `ob_craft` | CH-07(`ch1_hull_leak`) | P1-Ready |
| `p03_stock_repair_kits`<br>P-03 | 生产 (Production) | 补齐维修包 | 再制造 1 个维修包（材料循环）。 | `quest.claimed('p01_first_craft')`<br>P-01 已领奖 | `qc.craft('con_repair_kit') >= 1`<br>接取后开工维修包 ×1 | 500 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | `mat_scrap`×6 ⟨lp_craft_repair⟩；回写 legacy：`lp_craft_repair` | LP-craft-repair(`lp_craft_repair`) | P1-Ready |
| `p04_stamp_alloy`<br>P-04 | 生产 (Production) | 冲压合金板 | 用铁矿+废料冲压一块合金板（rcp_stamp_alloy）。 | `quest.claimed('p01_first_craft')`<br>P-01 已领奖 | `stat.craft('mat_alloy_plate') >= 1`<br>累计开工产出 mat_alloy_plate 的配方 ≥1 | 720 | 一次性 | 信用点 40 | 新增 | P1-Ready |
| `p05_salvage_parts`<br>P-05 | 生产 (Production) | 拆解维修零件 | 把废料拆成维修零件（rcp_salvage_parts）。 | `quest.claimed('p01_first_craft')`<br>P-01 已领奖 | `stat.craft('mat_repair_parts') >= 1`<br>累计开工产出 mat_repair_parts 的配方 ≥1 | 710 | 一次性 | 信用点 30 | 新增 | P1-Ready |
| `p06_line_online`<br>P-06 | 生产 (Production) | 港口产线 | 在港口工坊建造任意一条自动化产线。 | `quest.claimed('m12_pressure_beacon')`<br>M-12 已领奖（原 CH-13 → CH-14） | `flag.productionLineBuilt \|\| line.anyBuilt`<br>line_metallurgy / line_energy / line_synthesis 任一 built | 780 | 一次性 | 信用点 220 ⟨ch4_line_online⟩；`mat_repair_parts`×10 ⟨ch4_line_online⟩；`con_repair_kit`×2 ⟨ch4_line_online⟩；回写 legacy：`ch4_line_online` | CH-14(`ch4_line_online`) | P1-Ready |
| `p07_line_tier`<br>P-07 | 生产 (Production) | 产线升阶 | 将任一已建产线升到 T2。 | `quest.claimed('p06_line_online')`<br>P-06 已领奖 | `flag.midLineTierUpgraded \|\| line.maxTier >= 2`<br>任一已建产线 tier ≥ 2 | 770 | 一次性 | 信用点 250 ⟨ch5_line_tier⟩；`mat_nav_shard`×2 ⟨ch5_line_tier⟩；`con_field_ration`×2 ⟨ch5_line_tier⟩；回写 legacy：`ch5_line_tier` | CH-15(`ch5_line_tier`) | P1-Ready |
| `p08_three_lines`<br>P-08 | 生产 (Production) | 三线齐备 | 冶金、反应堆、合成三条产线全部建成。 | `quest.claimed('p06_line_online')`<br>P-06 已领奖 | `line.builtCount >= 3`<br>三条产线 built 数 = 3 | 700 | 一次性 | 信用点 200 | 新增 | P1-Ready |
| `p09_module_push`<br>P-09 | 生产 (Production) | 舰装加压 | 舰船模块等级合计提升到至少 10。 | `quest.claimed('m13_static_sweep')`<br>M-13 已领奖（原 CH-16 → CH-17） | `flag.midModulesPushed \|\| ship.moduleSum >= 10`<br>ShipService 模块等级合计 ≥ 10（QuestRules.MidModuleLevelTarget） | 760 | 一次性 | 信用点 300 ⟨ch5_module_push⟩；`mat_scrap`×40 ⟨ch5_module_push⟩；`con_repair_kit`×2 ⟨ch5_module_push⟩；回写 legacy：`ch5_module_push` | CH-17(`ch5_module_push`) | P1-Ready |
| `p10_sortie_rations`<br>P-10 | 生产 (Production) | 出航口粮 | 从仓库使用一份军粮，为下一场战斗叠加出击准备 ATK。 | `quest.claimed('p09_module_push')`<br>P-09 已领奖 | `flag.midRationPrepped`<br>ConsumableService 使用 con_field_ration 成功 | 750 | 一次性 | 信用点 220 ⟨ch5_ration_prep⟩；`con_field_ration`×3 ⟨ch5_ration_prep⟩；`mat_repair_parts`×6 ⟨ch5_ration_prep⟩；回写 legacy：`ch5_ration_prep` | CH-18(`ch5_ration_prep`) | P1-Ready |
| `p11_three_chains`<br>P-11 | 生产 (Production) | 三链起步 | 各做一次精炼锭、充能核心、合成网。 | `quest.claimed('p04_stamp_alloy') && region.gatherUnlocked('sec01_mining_spur')`<br>P-04 已领奖且矿脉支线采集已开 | `stat.craft('int_refined_ingot') >= 1 && stat.craft('int_charged_core') >= 1 && stat.craft('int_synth_mesh') >= 1`<br>rcp_smelt_ingot / rcp_charge_core / rcp_weave_mesh 各开工 ≥1 | 690 | 一次性 | 信用点 150 | 新增 | P1-Ready |
| `p12_precision_gear`<br>P-12 | 生产 (Production) | 精工装备 | 手工打造一件脉冲步枪、合成斗篷或等离子刃。 | `ship.module('mod_reactor') >= 1 \|\| ship.module('mod_synth') >= 2`<br>能源核心 ≥1（等离子刃 T2）或合成织机 ≥2（斗篷 T3） | `stat.craft('eq_pulse_rifle') + stat.craft('eq_synth_cloak') + stat.craft('eq_plasma_blade') >= 1`<br>rcp_make_rifle / rcp_make_cloak / rcp_make_plasma_blade 任一开工 | 680 | 一次性 | 信用点 200 | 新增 | P1-Ready |

### 3.3 采集（Gathering）· 16 条

| id | 分类 | 名称 | 简介 | trigger 触发条件 | goal 完成条件 | 优先级 | 是否可重复 | 奖励 | 对应旧ID | P1状态 |
|---|---|---|---|---|---|---|---|---|---|---|
| `g01_start_gathering`<br>G-01 | 采集 (Gathering) | 开始采集 〔自动接取〕 | 在星图开始一次采集行动。 | `flag.firstBattleWon`<br>已赢下首场区域战（自动接取） | `flag.gatherStartedOrLooted`<br>ProductionService.TryStartGather 成功（初始仓库自带产物不算） | 800 | 一次性 | `mat_iron_ore`×6 ⟨ob_gather⟩；回写 legacy：`ob_gather` | OB-03(`ob_gather`) | P1-Ready |
| `g02_let_machines_work`<br>G-02 | 采集 (Gathering) | 让机器替我们工作 〔自动接取〕 | 在已解锁采集的节点完成至少一个采集周期。 | `quest.claimed('m06_mining_spur') && (region.stage('sec01_outer_belt') >= 2 \|\| region.stage('sec01_mining_spur') >= 2)`<br>M-06 已领奖且外缘或矿脉阶段 ≥ 2（与 CH-06 一致） | `flag.gatherCycleSettled`<br>任意采集周期结算（NotifyGatherCycle） | 790 | 一次性 | 信用点 80 ⟨ch1_idle_gather⟩；`mat_iron_ore`×8 ⟨ch1_idle_gather⟩；`mat_repair_parts`×2 ⟨ch1_idle_gather⟩；回写 legacy：`ch1_idle_gather`；镜像门控 `ob_gather` | CH-06(`ch1_idle_gather`) | P1-Ready |
| `g03_outer_iron`<br>G-03 | 采集 (Gathering) | 外缘铁矿 | 在 node_outer_iron 完成 3 个采集周期。 | `region.gatherUnlocked('sec01_outer_belt')`<br>该区域挂机采集已开（WorldService.IsGatherUnlocked） | `qc.gather('node_outer_iron') >= 3`<br>接取后累计 3 个采集周期（含离线结算） | 500 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | `mat_iron_ore`×9 ⟨lp_gather_outer⟩；回写 legacy：`lp_gather_outer` | LP-gather-outer(`lp_gather_outer`) | P1-Ready |
| `g04_dual_gather_shift`<br>G-04 | 采集 (Gathering) | 双采值班 | 矿脉支线任一采集点（node_spur_crystal / node_spur_fungal）完成 3 个周期。 | `region.gatherUnlocked('sec01_mining_spur')`<br>该区域挂机采集已开（WorldService.IsGatherUnlocked） | `qc.gatherIn('sec01_mining_spur') >= 3`<br>接取后累计 3 个采集周期（含离线结算） | 500 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | `mat_crystal_sand`×9 ⟨lp_gather_mining⟩；回写 legacy：`lp_gather_mining` | LP-gather-mining(`lp_gather_mining`) | P1-Ready |
| `g05_fog_harvest`<br>G-05 | 采集 (Gathering) | 雾中取能 | 在 node_rift_energy 完成 3 个采集周期。 | `region.gatherUnlocked('sec01_quantum_rift')`<br>该区域挂机采集已开（WorldService.IsGatherUnlocked） | `qc.gather('node_rift_energy') >= 3`<br>接取后累计 3 个采集周期（含离线结算） | 500 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | `mat_energy_cell`×6 ⟨lp_gather_rift⟩；回写 legacy：`lp_gather_rift` | LP-gather-rift(`lp_gather_rift`) | P1-Ready |
| `g06_high_pressure_scrap`<br>G-06 | 采集 (Gathering) | 高压废料 | 在 node_abyss_scrap 完成 3 个采集周期。 | `region.gatherUnlocked('sec01_abyssal_edge')`<br>该区域挂机采集已开（WorldService.IsGatherUnlocked） | `qc.gather('node_abyss_scrap') >= 3`<br>接取后累计 3 个采集周期（含离线结算） | 500 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | `mat_scrap`×15 ⟨lp_gather_abyss⟩；回写 legacy：`lp_gather_abyss` | LP-gather-abyss(`lp_gather_abyss`) | P1-Ready |
| `g07_biofiber_run`<br>G-07 | 采集 (Gathering) | 生物纤维 | 在 node_convoy_bio 完成 3 个采集周期。 | `region.gatherUnlocked('sec01_convoy_lane')`<br>该区域挂机采集已开（WorldService.IsGatherUnlocked） | `qc.gather('node_convoy_bio') >= 3`<br>接取后累计 3 个采集周期（含离线结算） | 500 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | `mat_biofiber`×8 ⟨lp_gather_convoy⟩；回写 legacy：`lp_gather_convoy` | LP-gather-convoy(`lp_gather_convoy`) | P1-Ready |
| `g08_sweep_debris`<br>G-08 | 采集 (Gathering) | 清扫残骸 | 该区域挂机清扫胜利 3 次（在线 / 离线 / 观战结算均计）。 | `region.farmUnlocked('sec01_outer_belt')`<br>该区域战斗挂机已开（WorldService.IsFarmUnlocked） | `qc.farm('sec01_outer_belt') >= 3`<br>接取后 NotifyFarmVictory 累计 3 次 | 480 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | 信用点 30 ⟨lp_farm_outer⟩；`mat_scrap`×8 ⟨lp_farm_outer⟩；回写 legacy：`lp_farm_outer` | LP-farm-outer(`lp_farm_outer`) | P1-Ready |
| `g09_spur_sweep`<br>G-09 | 采集 (Gathering) | 矿脉清扫 | 该区域挂机清扫胜利 3 次（在线 / 离线 / 观战结算均计）。 | `region.farmUnlocked('sec01_mining_spur')`<br>该区域战斗挂机已开（WorldService.IsFarmUnlocked） | `qc.farm('sec01_mining_spur') >= 3`<br>接取后 NotifyFarmVictory 累计 3 次 | 480 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | 信用点 40 ⟨lp_farm_mining⟩；`mat_scrap`×10 ⟨lp_farm_mining⟩；回写 legacy：`lp_farm_mining` | LP-farm-mining(`lp_farm_mining`) | P1-Ready |
| `g10_rift_echoes`<br>G-10 | 采集 (Gathering) | 裂隙残响 | 该区域挂机清扫胜利 3 次（在线 / 离线 / 观战结算均计）。 | `region.farmUnlocked('sec01_quantum_rift')`<br>该区域战斗挂机已开（WorldService.IsFarmUnlocked） | `qc.farm('sec01_quantum_rift') >= 3`<br>接取后 NotifyFarmVictory 累计 3 次 | 480 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | 信用点 55 ⟨lp_farm_rift⟩；`mat_energy_cell`×4 ⟨lp_farm_rift⟩；回写 legacy：`lp_farm_rift` | LP-farm-rift(`lp_farm_rift`) | P1-Ready |
| `g11_abyssal_drift`<br>G-11 | 采集 (Gathering) | 深渊漂流 | 该区域挂机清扫胜利 3 次（在线 / 离线 / 观战结算均计）。 | `region.farmUnlocked('sec01_abyssal_edge')`<br>该区域战斗挂机已开（WorldService.IsFarmUnlocked） | `qc.farm('sec01_abyssal_edge') >= 3`<br>接取后 NotifyFarmVictory 累计 3 次 | 480 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | 信用点 70 ⟨lp_farm_abyss⟩；`mat_scrap`×14 ⟨lp_farm_abyss⟩；回写 legacy：`lp_farm_abyss` | LP-farm-abyss(`lp_farm_abyss`) | P1-Ready |
| `g12_convoy_sweep`<br>G-12 | 采集 (Gathering) | 护航清扫 | 该区域挂机清扫胜利 3 次（在线 / 离线 / 观战结算均计）。 | `region.farmUnlocked('sec01_convoy_lane')`<br>该区域战斗挂机已开（WorldService.IsFarmUnlocked） | `qc.farm('sec01_convoy_lane') >= 3`<br>接取后 NotifyFarmVictory 累计 3 次 | 480 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | 信用点 100 ⟨lp_farm_convoy⟩；回写 legacy：`lp_farm_convoy` | LP-farm-convoy(`lp_farm_convoy`) | P1-Ready |
| `g13_anchor_debris`<br>G-13 | 采集 (Gathering) | 锚点残骸带 | 该区域挂机清扫胜利 3 次（在线 / 离线 / 观战结算均计）。 | `region.farmUnlocked('sec01_frontier_boss')`<br>该区域战斗挂机已开（WorldService.IsFarmUnlocked） | `qc.farm('sec01_frontier_boss') >= 3`<br>接取后 NotifyFarmVictory 累计 3 次 | 480 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | 信用点 90 ⟨lp_farm_anchor⟩；`mat_scrap`×16 ⟨lp_farm_anchor⟩；回写 legacy：`lp_farm_anchor` | LP-farm-anchor(`lp_farm_anchor`) | P1-Ready |
| `g14_spur_dual_sample`<br>G-14 | 采集 (Gathering) | 矿刺双采 | 晶砂和菌毯两个采集点各完成 1 个周期（需采集职业 Lv5 带队）。 | `region.gatherUnlocked('sec01_mining_spur')`<br>矿脉支线采集已开 | `stat.gather('node_spur_crystal') >= 1 && stat.gather('node_spur_fungal') >= 1`<br>两个节点累计周期各 ≥1 | 600 | 一次性 | 信用点 80 | 新增 | P1-Ready |
| `g15_drill_test`<br>G-15 | 采集 (Gathering) | 采集钻试车 | 装备采集钻后完成 3 个采集周期。 | `item.count('eq_gather_drill') >= 1`<br>仓库获得 eq_gather_drill（护航航道战斗掉落） | `item.equipped('eq_gather_drill') >= 1 && qc.gather('*') >= 3`<br>采集钻已装备（ItemEntity.equippedToCardId 非空）且接取后任意节点 3 周期 | 590 | 一次性 | 信用点 100 | 新增 | P1-Ready |
| `g16_rare_stockpile`<br>G-16 | 采集 (Gathering) | 稀有囤积 | 仓库持有至少 5 个航网残片。 | `quest.claimed('p10_sortie_rations')`<br>P-10 已领奖（原 CH-18 → CH-19） | `flag.rareStocked \|\| item.count('mat_nav_shard') >= 5`<br>mat_nav_shard 持有 ≥ 5（来源：深渊/锚点精英、任务） | 780 | 一次性 | 信用点 350 ⟨ch6_rare_stock⟩；`mat_alloy_plate`×6 ⟨ch6_rare_stock⟩；`con_repair_kit`×2 ⟨ch6_rare_stock⟩；回写 legacy：`ch6_rare_stock` | CH-19(`ch6_rare_stock`) | P1-Ready |

### 3.4 探索（Exploration）· 19 条

| id | 分类 | 名称 | 简介 | trigger 触发条件 | goal 完成条件 | 优先级 | 是否可重复 | 奖励 | 对应旧ID | P1状态 |
|---|---|---|---|---|---|---|---|---|---|---|
| `e01_outer_foothold`<br>E-01 | 探索 (Exploration) | 外缘立足 | 残骸中的采集权 + 航道驻留：推进到该节点第 3 阶段，打开采集与战斗挂机。 | `quest.claimed('m04_outer_cleanup') \|\| region.stage('sec01_outer_belt') >= 1`<br>M-04 已领奖或外缘阶段 ≥1 | `region.stage('sec01_outer_belt') >= 3`<br>最高通关阶段 ≥ 3（= NodeCampaignCatalog.CombatIdleMinStage；GatherIdleMinStage=2 已被包含） | 650 | 一次性 | 信用点 40 ⟨ex_outer_r1⟩；`mat_iron_ore`×8 ⟨ex_outer_r1⟩；信用点 50 ⟨ex_outer_r2⟩；`mat_scrap`×12 ⟨ex_outer_r2⟩；回写 legacy：`ex_outer_r1`, `ex_outer_r2` | EX-outer-R1(`ex_outer_r1`), EX-outer-R2(`ex_outer_r2`) | P1-Ready |
| `e02_outer_beacon`<br>E-02 | 探索 (Exploration) | 修复外缘航标 | 修复外缘航标：通关全部阶段并恢复航标。 | `quest.claimed('e01_outer_foothold') \|\| region.beacon('sec01_outer_belt')`<br>E-01 已领奖或航标已恢复 | `region.beacon('sec01_outer_belt') \|\| region.stage('sec01_outer_belt') >= region.stageCount('sec01_outer_belt')`<br>航标恢复或通关全部阶段（与 QuestFlagRules.ExpeditionRingComplete ring3 一致） | 645 | 一次性 | 信用点 120 ⟨ex_outer_r3⟩；`con_recruit_ticket`×1(Q1) ⟨ex_outer_r3⟩；回写 legacy：`ex_outer_r3` | EX-outer-R3(`ex_outer_r3`) | P1-Ready |
| `e03_mining_foothold`<br>E-03 | 探索 (Exploration) | 矿脉立足 | 矿口采集权 + 矿道驻留：推进到该节点第 3 阶段，打开采集与战斗挂机。 | `region.canChallenge('sec01_mining_spur') \|\| region.stage('sec01_mining_spur') >= 1`<br>该区可挑战或已开战（区域前置 prereqRegionIds 由 WorldRules 判定） | `region.stage('sec01_mining_spur') >= 3`<br>最高通关阶段 ≥ 3（= NodeCampaignCatalog.CombatIdleMinStage；GatherIdleMinStage=2 已被包含） | 640 | 一次性 | 信用点 50 ⟨ex_mining_r1⟩；`mat_iron_ore`×10 ⟨ex_mining_r1⟩；信用点 60 ⟨ex_mining_r2⟩；`mat_scrap`×16 ⟨ex_mining_r2⟩；回写 legacy：`ex_mining_r1`, `ex_mining_r2` | EX-mining-R1(`ex_mining_r1`), EX-mining-R2(`ex_mining_r2`) | P1-Ready |
| `e04_mining_beacon`<br>E-04 | 探索 (Exploration) | 修复矿脉航标 | 修复矿脉航标：通关全部阶段并恢复航标。 | `quest.claimed('e03_mining_foothold') \|\| region.beacon('sec01_mining_spur')`<br>E-03 已领奖或航标已恢复 | `region.beacon('sec01_mining_spur') \|\| region.stage('sec01_mining_spur') >= region.stageCount('sec01_mining_spur')`<br>航标恢复或通关全部阶段（与 QuestFlagRules.ExpeditionRingComplete ring3 一致） | 635 | 一次性 | 信用点 160 ⟨ex_mining_r3⟩；`mat_energy_cell`×12 ⟨ex_mining_r3⟩；回写 legacy：`ex_mining_r3` | EX-mining-R3(`ex_mining_r3`) | P1-Ready |
| `e05_rift_foothold`<br>E-05 | 探索 (Exploration) | 裂隙立足 | 雾中采集权 + 裂隙驻留：推进到该节点第 3 阶段，打开采集与战斗挂机。 | `region.stage('sec01_quantum_rift') >= 1 \|\| (quest.claimed('p02_hull_leak') && region.canChallenge('sec01_quantum_rift'))`<br>已在该区开战，或 P-02 已领奖且该区可挑战（保留原「补漏教学后开分叉」节奏） | `region.stage('sec01_quantum_rift') >= 3`<br>最高通关阶段 ≥ 3（= NodeCampaignCatalog.CombatIdleMinStage；GatherIdleMinStage=2 已被包含） | 630 | 一次性 | 信用点 70 ⟨ex_rift_r1⟩；`mat_energy_cell`×6 ⟨ex_rift_r1⟩；信用点 80 ⟨ex_rift_r2⟩；`mat_energy_cell`×8 ⟨ex_rift_r2⟩；回写 legacy：`ex_rift_r1`, `ex_rift_r2` | EX-rift-R1(`ex_rift_r1`), EX-rift-R2(`ex_rift_r2`) | P1-Ready |
| `e06_rift_beacon`<br>E-06 | 探索 (Exploration) | 修复裂隙航标 | 修复裂隙航标：通关全部阶段并恢复航标。 | `quest.claimed('e05_rift_foothold') \|\| region.beacon('sec01_quantum_rift')`<br>E-05 已领奖或航标已恢复 | `region.beacon('sec01_quantum_rift') \|\| region.stage('sec01_quantum_rift') >= region.stageCount('sec01_quantum_rift')`<br>航标恢复或通关全部阶段（与 QuestFlagRules.ExpeditionRingComplete ring3 一致） | 625 | 一次性 | 信用点 200 ⟨ex_rift_r3⟩；`mat_energy_cell`×8 ⟨ex_rift_r3⟩；回写 legacy：`ex_rift_r3` | EX-rift-R3(`ex_rift_r3`) | P1-Ready |
| `e07_convoy_foothold`<br>E-07 | 探索 (Exploration) | 护航立足 | 航道采集权 + 护航驻留：推进到该节点第 3 阶段，打开采集与战斗挂机。 | `region.stage('sec01_convoy_lane') >= 1 \|\| (quest.claimed('p02_hull_leak') && region.canChallenge('sec01_convoy_lane'))`<br>已在该区开战，或 P-02 已领奖且该区可挑战（保留原「补漏教学后开分叉」节奏） | `region.stage('sec01_convoy_lane') >= 3`<br>最高通关阶段 ≥ 3（= NodeCampaignCatalog.CombatIdleMinStage；GatherIdleMinStage=2 已被包含） | 620 | 一次性 | 信用点 90 ⟨ex_convoy_r1⟩；`mat_biofiber`×8 ⟨ex_convoy_r1⟩；信用点 140 ⟨ex_convoy_r2⟩；回写 legacy：`ex_convoy_r1`, `ex_convoy_r2` | EX-convoy-R1(`ex_convoy_r1`), EX-convoy-R2(`ex_convoy_r2`) | P1-Ready |
| `e08_convoy_beacon`<br>E-08 | 探索 (Exploration) | 修复护航航标 | 修复护航航标：通关全部阶段并恢复航标。 | `quest.claimed('e07_convoy_foothold') \|\| region.beacon('sec01_convoy_lane')`<br>E-07 已领奖或航标已恢复 | `region.beacon('sec01_convoy_lane') \|\| region.stage('sec01_convoy_lane') >= region.stageCount('sec01_convoy_lane')`<br>航标恢复或通关全部阶段（与 QuestFlagRules.ExpeditionRingComplete ring3 一致） | 615 | 一次性 | 信用点 280 ⟨ex_convoy_r3⟩；`con_recruit_ticket`×1(Q1) ⟨ex_convoy_r3⟩；回写 legacy：`ex_convoy_r3` | EX-convoy-R3(`ex_convoy_r3`) | P1-Ready |
| `e09_abyss_foothold`<br>E-09 | 探索 (Exploration) | 深渊立足 | 边界废料权 + 深渊驻留：推进到该节点第 3 阶段，打开采集与战斗挂机。 | `region.canChallenge('sec01_abyssal_edge') \|\| region.stage('sec01_abyssal_edge') >= 1`<br>该区可挑战或已开战（区域前置 prereqRegionIds 由 WorldRules 判定） | `region.stage('sec01_abyssal_edge') >= 3`<br>最高通关阶段 ≥ 3（= NodeCampaignCatalog.CombatIdleMinStage；GatherIdleMinStage=2 已被包含） | 610 | 一次性 | 信用点 80 ⟨ex_abyss_r1⟩；`mat_scrap`×20 ⟨ex_abyss_r1⟩；信用点 90 ⟨ex_abyss_r2⟩；`con_repair_kit`×2 ⟨ex_abyss_r2⟩；回写 legacy：`ex_abyss_r1`, `ex_abyss_r2` | EX-abyss-R1(`ex_abyss_r1`), EX-abyss-R2(`ex_abyss_r2`) | P1-Ready |
| `e10_abyss_beacon`<br>E-10 | 探索 (Exploration) | 修复深渊航标 | 修复深渊航标：通关全部阶段并恢复航标。 | `quest.claimed('e09_abyss_foothold') \|\| region.beacon('sec01_abyssal_edge')`<br>E-09 已领奖或航标已恢复 | `region.beacon('sec01_abyssal_edge') \|\| region.stage('sec01_abyssal_edge') >= region.stageCount('sec01_abyssal_edge')`<br>航标恢复或通关全部阶段（与 QuestFlagRules.ExpeditionRingComplete ring3 一致） | 605 | 一次性 | 信用点 240 ⟨ex_abyss_r3⟩；`mat_scrap`×8 ⟨ex_abyss_r3⟩；回写 legacy：`ex_abyss_r3` | EX-abyss-R3(`ex_abyss_r3`) | P1-Ready |
| `e11_anchor_foothold`<br>E-11 | 探索 (Exploration) | 锚点立足 | 锚点外围 + 锚点驻留：推进到该节点第 3 阶段，打开采集与战斗挂机。 | `region.canChallenge('sec01_frontier_boss') \|\| region.stage('sec01_frontier_boss') >= 1`<br>该区可挑战或已开战（区域前置 prereqRegionIds 由 WorldRules 判定） | `region.stage('sec01_frontier_boss') >= 3`<br>最高通关阶段 ≥ 3（= NodeCampaignCatalog.CombatIdleMinStage；GatherIdleMinStage=2 已被包含） | 600 | 一次性 | 信用点 100 ⟨ex_anchor_r1⟩；`mat_scrap`×10 ⟨ex_anchor_r1⟩；`mat_iron_ore`×6 ⟨ex_anchor_r1⟩；`mat_energy_cell`×4 ⟨ex_anchor_r1⟩；信用点 120 ⟨ex_anchor_r2⟩；`con_repair_kit`×3 ⟨ex_anchor_r2⟩；回写 legacy：`ex_anchor_r1`, `ex_anchor_r2` | EX-anchor-R1(`ex_anchor_r1`), EX-anchor-R2(`ex_anchor_r2`) | P1-Ready |
| `e12_anchor_beacon`<br>E-12 | 探索 (Exploration) | 重启边境锚点 | 重启边境锚点：通关全部阶段并恢复航标。 | `quest.claimed('e11_anchor_foothold') \|\| region.beacon('sec01_frontier_boss')`<br>E-11 已领奖或航标已恢复 | `region.beacon('sec01_frontier_boss') \|\| region.stage('sec01_frontier_boss') >= region.stageCount('sec01_frontier_boss')`<br>航标恢复或通关全部阶段（与 QuestFlagRules.ExpeditionRingComplete ring3 一致） | 595 | 一次性 | 信用点 200 ⟨ex_anchor_r3⟩；`mat_scrap`×30 ⟨ex_anchor_r3⟩；回写 legacy：`ex_anchor_r3` | EX-anchor-R3(`ex_anchor_r3`) | P1-Ready |
| `e13_lock_signals`<br>E-13 | 探索 (Exploration) | 锁定信号 | 用探测把雾锁信号逐一锁定，让 4 个天体进入「已定位」。 | `quest.claimed('m05_scan_signal')`<br>M-05 已领奖 | `bodies.atLeast(Located) >= 4`<br>SectorMapCatalog.Bodies 中 GridNodeState ≥ Located(2) 的数量 ≥ 4 | 620 | 一次性 | 信用点 60 | 新增 | P1-Ready |
| `e14_chart_half`<br>E-14 | 探索 (Exploration) | 航网测绘 I | 星域探索度达到 50%。 | `body.state('body_outer_haven') >= Stable`<br>外缘港航标稳定 | `explore.progress >= 50`<br>PlayerWorldState.explorationProgress ≥ 50（= WorldConstants.HubChartExploreMin） | 610 | 一次性 | 信用点 120 | 新增 | P1-Ready |
| `e15_tend_lanes`<br>E-15 | 探索 (Exploration) | 养航线 | 让 4 条航道达到「稳定」。 | `lanes.stableCount >= 1`<br>已有至少 1 条稳定航道 | `lanes.stableCount >= 4`<br>SectorMapCatalog.Edges（9 条 lane_*）中 GridEdgeTier=Stable 的数量 ≥ 4 | 600 | 一次性 | 信用点 150 | 新增 | P1-Ready |
| `e16_full_survey`<br>E-16 | 探索 (Exploration) | 全域测绘 | 星域探索度达到 100%。 | `quest.claimed('e14_chart_half')`<br>E-14 已领奖 | `explore.progress >= 100`<br>explorationProgress = 100（6 个节点航标全部恢复时可达） | 590 | 一次性 | 信用点 300；`mat_nav_shard`×1 | 新增 | P1-Ready |
| `e17_drill_flare`<br>E-17 | 探索 (Exploration) | 钻机信号调查 | 调查钻机信号事件。 | `body.onMap('poi_mine_flare') && feature.flag('poi_investigate')`<br>POI 已上图 且 P2 功能开关 poi_investigate 开启 | `poi.investigated('poi_mine_flare')`<br>P2 新增：POI「调查」结果（现「调查」按钮仅弹 Snackbar，虫洞仅提示「标定中」） | 400 | 一次性 | — | 新增 | P2-Reserved |
| `e18_anomaly_wormhole`<br>E-18 | 探索 (Exploration) | 信号异常与虫洞 | 调查信号异常，标定不稳定虫洞。 | `body.onMap('poi_signal_anomaly') && body.onMap('poi_rift_gate') && feature.flag('poi_investigate')`<br>POI 已上图 且 P2 功能开关 poi_investigate 开启 | `poi.investigated('poi_signal_anomaly') && poi.investigated('poi_rift_gate')`<br>P2 新增：POI「调查」结果（现「调查」按钮仅弹 Snackbar，虫洞仅提示「标定中」） | 400 | 一次性 | — | 新增 | P2-Reserved |
| `e19_abyss_relic`<br>E-19 | 探索 (Exploration) | 深渊遗迹 | 调查深渊遗迹，获取蓝图或剧情碎片。 | `body.onMap('poi_abyss_relic') && feature.flag('poi_investigate')`<br>POI 已上图 且 P2 功能开关 poi_investigate 开启 | `poi.investigated('poi_abyss_relic')`<br>P2 新增：POI「调查」结果（现「调查」按钮仅弹 Snackbar，虫洞仅提示「标定中」） | 400 | 一次性 | — | 新增 | P2-Reserved |

### 3.5 NPC（Npc）· 12 条

| id | 分类 | 名称 | 简介 | trigger 触发条件 | goal 完成条件 | 优先级 | 是否可重复 | 奖励 | 对应旧ID | P1状态 |
|---|---|---|---|---|---|---|---|---|---|---|
| `n01_starport_trade`<br>N-01 | NPC (Npc) | 星港购或售 〔自动接取〕 | 在星港 NPC 商店（shop_starport）完成一次购买或出售。 | `feature.unlocked('feat_market')`<br>市场已解锁（feat_market，依赖 legacy ob_craft） | `flag.shopTradedOnce`<br>NpcShopService.TryBuy / TrySell 成功 | 800 | 一次性 | 信用点 100 ⟨ob_npc_shop⟩；回写 legacy：`ob_npc_shop` | OB-05(`ob_npc_shop`) | P1-Ready |
| `n02_starport_resupply`<br>N-02 | NPC (Npc) | 星港补给 | 在星港买卖一次。 | `quest.claimed('n01_starport_trade')`<br>N-01 已领奖 | `qc.trades() >= 1`<br>接取后成功交易 ×1 | 500 | 可重复：领奖后计数清零、冷却 0 秒立即重新求值入池；同模板同时仅 1 条 | 信用点 25 ⟨lp_shop_restock⟩；回写 legacy：`lp_shop_restock` | LP-shop-restock(`lp_shop_restock`) | P1-Ready |
| `n03_wanderer_chart`<br>N-03 | NPC (Npc) | 流浪商人的海图 | 在流浪商人处购入星域海图（60 信用点）。 | `body.onMap('poi_wanderer')`<br>poi_wanderer 已上图（锚定护航航道且其航标稳定） | `chart.owned`<br>GridService.HasChart()（chart_frontier_vii） | 650 | 一次性 | 信用点 40 | 新增 | P1-Ready |
| `n04_pin_the_range`<br>N-04 | NPC (Npc) | 弥塔工程委托 · 把航程钉住 | 满足 sec01_mining_spur 的舰船门槛（RegionConfig.shipGate）。 | `quest.claimed('m05_scan_signal') && body.onMap('body_mining_spur')`<br>M-05 已领奖且矿脉支线已上图 | `ship.meetsRegion('sec01_mining_spur')`<br>ShipService.MeetsGate(RegionCatalog.Get(region).shipGate).Ok | 620 | 一次性 | 信用点 40 ⟨sh_range_cargo⟩；回写 legacy：`sh_range_cargo` | SH-01(`sh_range_cargo`) | P1-Ready |
| `n05_hold_the_phase`<br>N-05 | NPC (Npc) | 弥塔工程委托 · 抗住相位干扰 | 满足 sec01_quantum_rift 的舰船门槛（RegionConfig.shipGate）。 | `quest.claimed('p02_hull_leak') && body.onMap('body_quantum_rift')`<br>P-02 已领奖且量子裂隙已上图 | `ship.meetsRegion('sec01_quantum_rift')`<br>ShipService.MeetsGate(RegionCatalog.Get(region).shipGate).Ok | 615 | 一次性 | 信用点 80 ⟨sh_rift_gate⟩；`mat_energy_cell`×4 ⟨sh_rift_gate⟩；回写 legacy：`sh_rift_gate` | SH-02(`sh_rift_gate`) | P1-Ready |
| `n06_brace_the_hull`<br>N-06 | NPC (Npc) | 弥塔工程委托 · 加固船体 | 满足 sec01_abyssal_edge 的舰船门槛（RegionConfig.shipGate）。 | `(region.beacon('sec01_mining_spur') \|\| region.beacon('sec01_quantum_rift')) && body.onMap('body_abyssal_edge')`<br>矿脉或裂隙航标恢复且深渊已上图 | `ship.meetsRegion('sec01_abyssal_edge')`<br>ShipService.MeetsGate(RegionCatalog.Get(region).shipGate).Ok | 610 | 一次性 | 信用点 100 ⟨sh_abyss_gate⟩；`con_repair_kit`×2 ⟨sh_abyss_gate⟩；回写 legacy：`sh_abyss_gate` | SH-03(`sh_abyss_gate`) | P1-Ready |
| `n07_full_spectrum`<br>N-07 | NPC (Npc) | 弥塔工程委托 · 全谱适航 | 满足 sec01_frontier_boss 的舰船门槛（RegionConfig.shipGate）。 | `(region.beacon('sec01_abyssal_edge') \|\| region.beacon('sec01_convoy_lane')) && body.onMap('body_frontier_anchor')`<br>深渊或护航航标恢复且锚点已上图 | `ship.meetsRegion('sec01_frontier_boss')`<br>ShipService.MeetsGate(RegionCatalog.Get(region).shipGate).Ok | 605 | 一次性 | 信用点 150 ⟨sh_anchor_gate⟩；回写 legacy：`sh_anchor_gate` | SH-04(`sh_anchor_gate`) | P1-Ready |
| `n08_asra_weld_mesh`<br>N-08 | NPC (Npc) | 阿斯拉：焊接航网 | 阿斯拉需要合金板加固前排护盾支架——接取后新冲压 4 块合金板并交付 4 块。 | `deck.hasCharacter('Asra') && region.beacon('sec01_mining_spur') && quest.claimed('p04_stamp_alloy')`<br>阿斯拉在当前战斗卡组 且 矿脉航标已恢复 且 P-04 已领奖 | `qc.craft('mat_alloy_plate') >= 4 && item.count('mat_alloy_plate') >= 4`<br>接取后新冲压 mat_alloy_plate ≥ 4 且 当前持有 ≥ 4（领奖时扣除 4，turnIn；避免吃掉 StarterSeed 开局自带的 4 块合金板） | 560 | 一次性 | 信用点 180；`mat_repair_parts`×4；交付扣除 `mat_alloy_plate`×4 | 新增 | P1-Adapted |
| `n09_sernia_echo`<br>N-09 | NPC (Npc) | 瑟妮娅：残响 | 瑟妮娅想近距离记录裂隙残响——带她稳定量子裂隙并把扫描阵列升到 2 级。 | `card.owns('Sernia') && region.stage('sec01_quantum_rift') >= 1`<br>拥有瑟妮娅 且 量子裂隙已开战 | `deck.hasCharacter('Sernia') && body.state('body_quantum_rift') >= Stable && ship.module('mod_scanner') >= 2`<br>瑟妮娅在编 + 裂隙节点 Stable + mod_scanner ≥ 2 | 550 | 一次性 | 信用点 180；`mat_energy_cell`×6 | 新增 | P1-Adapted |
| `n10_magki_armor`<br>N-10 | NPC (Npc) | 玛吉：异变护甲 | 玛吉想试穿复合装甲——手工打造一件 eq_composite_armor。 | `card.owns('Magki') && ship.module('mod_armor') >= 2`<br>拥有玛吉 且 装甲工坊 mod_armor ≥ 2（rcp_make_composite 手工解锁） | `stat.craft('eq_composite_armor') >= 1`<br>rcp_make_composite 开工 ≥1 | 540 | 一次性 | 信用点 200；`mat_alloy_plate`×3 | 新增 | P1-Adapted |
| `n11_guard_commission`<br>N-11 | NPC (Npc) | 边境卫队委托 | 阵营好感委托池（FactionA），P2 七阵营上线后启用。 | `feature.flag('faction_affinity') && faction.affinity('FactionA') >= 1`<br>P2：阵营好感系统 | `faction.affinity('FactionA') >= 10`<br>P2：好感阈值 | 300 | 一次性 | — | 新增 | P2-Reserved |
| `n12_syndicate_commission`<br>N-12 | NPC (Npc) | 裂隙商盟委托 | 阵营好感委托池（FactionB），P2 七阵营上线后启用。 | `feature.flag('faction_affinity') && faction.affinity('FactionB') >= 1`<br>P2：阵营好感系统 | `faction.affinity('FactionB') >= 10`<br>P2：好感阈值 | 300 | 一次性 | — | 新增 | P2-Reserved |

### 3.6 统计

| 分类 | 合计 | P1-Ready | P1-Adapted | P2-Reserved | 可重复 | 自动接取 |
|---|---|---|---|---|---|---|
| 主线 (Main) | 16 | 12 | 4 | 0 | 0 | 8 |
| 生产 (Production) | 12 | 12 | 0 | 0 | 1 | 2 |
| 采集 (Gathering) | 16 | 16 | 0 | 0 | 11 | 2 |
| 探索 (Exploration) | 19 | 16 | 0 | 3 | 0 | 0 |
| NPC (Npc) | 12 | 7 | 3 | 2 | 1 | 1 |
| **合计** | **75** | **63** | **7** | **5** | **13** | **13** |

### 3.7 P1-Adapted 与 P2-Reserved 说明

| id | 状态 | 理想设计（参考报告） | 现工程缺口（已核实） | P1 做法 | P2 升级条件 |
|---|---|---|---|---|---|
| `m13_static_sweep` M-13 | P1-Adapted | 中盘遭遇战推进剧情 | `enc_mid_static` 不在任何 `NodeCampaignCatalog` 阶段里，玩家无入口（旧 CH-16 已卡死） | `action.launchEncounter(sec01_frontier_boss, enc_mid_static)` → `ExploreScreen.CommitBattle` → `BattleController.LaunchEncounter`；trigger 链保证锚点航标已修复 | 星域内层随机化 / 事件投放后，改为「在 poi_* 或 body_* 遭遇」，删除 action |
| `m14_overcharge_pack` M-14 | P1-Adapted | 同上 | `enc_mid_overcharge` 同上 | 同 M-13 | 同上 |
| `m15_echo_scout` M-15 | P1-Adapted | 同上 | `enc_mid_echo` 同上 | 同 M-13 | 同上 |
| `m16_second_signal` M-16 | P1-Adapted | 章节高潮 | `enc_mid_signal` 同上 | 同 M-13；领奖回写 `ch6_second_signal` → `DeckUnlockTable` chapter3 | 接 Yarn 剧情过场 |
| `n08_asra_weld_mesh` N-08 | P1-Adapted | 边境卫队好感 ≥1 后阿斯拉的个人委托 | 没有好感数值；没有独立 NPC | 「阿斯拉在编 + 矿脉航标」作为触发，上交 `mat_alloy_plate`×4 | `faction.affinity('FactionA') >= 1 && npc.met('asra')`，领奖推进个人剧情 |
| `n09_sernia_echo` N-09 | P1-Adapted | 裂隙商盟好感 | 同上 | 拥有瑟妮娅 + 裂隙首胜 → 编队 + 裂隙节点 Stable + `mod_scanner` ≥2 | `faction.affinity('FactionB') >= 1` |
| `n10_magki_armor` N-10 | P1-Adapted | 奖励「稀有配方」 | 没有「配方解锁奖励」机制（配方由 `ShipModuleLevel ≥ tier-1` 解锁） | 拥有玛吉 + `mod_armor` ≥2 → 开工 `eq_composite_armor`（`rcp_make_composite` T3，需 `mod_armor` ≥2，与解锁规则一致） | 新增 `unlockEffects.recipe` |
| `e17_drill_flare` E-17 | P2-Reserved | 调查钻机信号 | 「调查」是 Snackbar 桩，无状态 | 不进池（`featureGate=poi_investigate`） | 新增 `PoiInteractionService` + `poi.investigated` |
| `e18_anomaly_wormhole` E-18 | P2-Reserved | 信号异常 + 虫洞跳隐藏节点 | 虫洞是桩；没有隐藏节点 | 不进池 | 星域内层随机化 |
| `e19_abyss_relic` E-19 | P2-Reserved | 深渊遗迹调查 | 桩 | 不进池 | 同 E-17 |
| `n11_guard_commission` N-11 | P2-Reserved | 7 阵营好感 | `FactionTags` 只有 FactionA / FactionB 两个标签 | 不进池（`featureGate=faction_affinity`） | 阵营系统 |
| `n12_syndicate_commission` N-12 | P2-Reserved | 同上 | 同上 | 不进池 | 同上 |

**防卡死保证**：

- Reserved 条目在 P1 加载器层直接剔除，不出现在任何列表、红点或计数中。
- 也不被任何 Ready / Adapted 条目的 `quest.claimed()` 引用，由校验器第 4 条保证（gen.py 已验证）。

### 3.8 经济核对

| 口径 | 信用点 | 物品合计 |
|---|---|---|
| 旧版一次性（OB+CH+EX+SH，55 条） | 7730 | `con_field_ration`×7<br>`con_recruit_ticket`×7<br>`con_repair_kit`×15<br>`mat_alloy_plate`×12<br>`mat_biofiber`×8<br>`mat_energy_cell`×64<br>`mat_iron_ore`×58<br>`mat_nav_shard`×9<br>`mat_repair_parts`×21<br>`mat_scrap`×271 |
| 新版一次性中「继承自旧任务」部分（按 ⟨legacy⟩ 标签逐条核对） | 7730 | `con_field_ration`×7<br>`con_recruit_ticket`×7<br>`con_repair_kit`×15<br>`mat_alloy_plate`×12<br>`mat_biofiber`×8<br>`mat_energy_cell`×64<br>`mat_iron_ore`×58<br>`mat_nav_shard`×9<br>`mat_repair_parts`×21<br>`mat_scrap`×271 |
| 新版一次性中「新增任务」部分（P1 启用，不含 P2-Reserved） | 2030 | `mat_alloy_plate`×3<br>`mat_energy_cell`×6<br>`mat_nav_shard`×1<br>`mat_repair_parts`×4 |
| 新版一次性合计 | 9760 | `con_field_ration`×7<br>`con_recruit_ticket`×7<br>`con_repair_kit`×15<br>`mat_alloy_plate`×15<br>`mat_biofiber`×8<br>`mat_energy_cell`×70<br>`mat_iron_ore`×58<br>`mat_nav_shard`×10<br>`mat_repair_parts`×25<br>`mat_scrap`×271 |
| 旧版可重复（LP，每轮 13 条各领一次） | 410 | `mat_biofiber`×8<br>`mat_crystal_sand`×9<br>`mat_energy_cell`×10<br>`mat_iron_ore`×9<br>`mat_scrap`×69 |
| 新版可重复（每轮 13 条各领一次） | 410 | `mat_biofiber`×8<br>`mat_crystal_sand`×9<br>`mat_energy_cell`×10<br>`mat_iron_ore`×9<br>`mat_scrap`×69 |
| 一次性信用点增幅 | +2030（+26.3%） | 新增物品见上，招募券 `con_recruit_ticket` 不增加 |

结论与调优建议：

1. **继承部分逐条守恒**：55 条一次性旧任务共 7,730 信用点 + 全部物品，按 `sourceLegacyId` 全部原样继承。13 条可重复任务的单轮奖励（410 信用点）完全不变。招募券总量（7）不变，抽卡经济不受影响。
2. **新增 15 条 P1 任务一次性多发 2,030 信用点（+26.3%）**，以及少量合金板 / 零件 / 能量芯 / 导航碎片。约 70% 集中在中后期（P-08、P-11、P-12、E-14～E-16、N-03、N-08～N-10）。对照的支出项：
   - 模块升级、产线建造与升阶（T2 起加收导航碎片）；
   - 海图 60₵；
   - 星港补给（`offer_ration` 等）。

   从量级看属于「中盘补血」，不会冲击前期节奏。如果数值策划希望总量持平，建议把新增任务的信用点统一乘 0.5（调整后约 +13%），物品不变。
3. N-08 上交合金板 ×4（星港价 22₵/块，合 88₵），奖励 180₵ + 维修零件 ×4（星港价 12₵/个），净值约 +140₵，形成「合金板」的消耗口，与 P-04「冲压合金板」形成闭环。

---

## 4. 旧→新映射与存档迁移（交付 Token Manager）

### 4.1 穷举映射表（63 / 63）

映射类型：**1:1**（47 条，其中 LP 13 条转为可重复任务）；**多合一**（16 条两两合并为 8 条）。没有被删除或丢弃的旧任务。

| # | 旧ID | questId | 原名称 | 旧类型 | 新任务 | 映射类型 | 进度 / 奖励迁移说明 |
|---|---|---|---|---|---|---|---|
| 1 | OB-01 | `ob_formation` | 编成首支队伍 | OB 教学 | `m01_runaway_return` M-01 失控的返航 | 多合一 | 与 CH-00 合并；本源奖励带 ⟨ob_formation⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 2 | OB-02 | `ob_first_battle` | 完成首场区域战 | OB 教学 | `m04_outer_cleanup` M-04 外缘港清理令 | 多合一 | 与 CH-03 合并；本源奖励带 ⟨ob_first_battle⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 3 | OB-03 | `ob_gather` | 开始采集 | OB 教学 | `g01_start_gathering` G-01 开始采集 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 4 | OB-04 | `ob_craft` | 完成一次制造 | OB 教学 | `p01_first_craft` P-01 完成一次制造 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 5 | OB-05 | `ob_npc_shop` | 星港购或售 | OB 教学 | `n01_starport_trade` N-01 星港购或售 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 6 | CH-00 | `ch1_prologue` | 失控的返航 | CH 剧情 | `m01_runaway_return` M-01 失控的返航 | 多合一 | 与 OB-01 合并；本源奖励带 ⟨ch1_prologue⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 7 | CH-01 | `ch1_recruit_cole` | 失效的人员信标 | CH 剧情 | `m02_personnel_beacon` M-02 失效的人员信标 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 8 | CH-02 | `ch1_formation` | 拼凑出的舰队 | CH 剧情 | `m03_patchwork_fleet` M-03 拼凑出的舰队 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 9 | CH-03 | `ch1_outer_cleanup` | 外缘港清理令 | CH 剧情 | `m04_outer_cleanup` M-04 外缘港清理令 | 多合一 | 与 OB-02 合并；本源奖励带 ⟨ch1_outer_cleanup⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 10 | CH-04 | `ch1_scan_signal` | 熵雾中的周期信号 | CH 剧情 | `m05_scan_signal` M-05 熵雾中的周期信号 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 11 | CH-05 | `ch1_mining_spur` | 无人矿场 | CH 剧情 | `m06_mining_spur` M-06 无人矿场 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 12 | CH-06 | `ch1_idle_gather` | 让机器替我们工作 | CH 剧情 | `g02_let_machines_work` G-02 让机器替我们工作 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 13 | CH-07 | `ch1_hull_leak` | 舰体仍在漏气 | CH 剧情 | `p02_hull_leak` P-02 舰体仍在漏气 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 14 | CH-08 | `ch1_two_routes` | 选择航线 | CH 剧情 | `m07_pick_a_spur` M-07 选择航线 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 15 | CH-09 | `ch1_expedition_prep` | 为远征准备补给 | CH 剧情 | `m08_expedition_prep` M-08 为远征准备补给 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 16 | CH-10 | `ch1_open_the_lock` | 你打开了一道锁 | CH 剧情 | `m09_open_the_lock` M-09 你打开了一道锁 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 17 | CH-11 | `ch4_second_spur` | 另一条航线 | CH 剧情 | `m10_second_spur` M-10 另一条航线 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 18 | CH-12 | `ch4_abyss_edge` | 深渊边界 | CH 剧情 | `m11_abyss_edge` M-11 深渊边界 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 19 | CH-13 | `ch4_abyss_beacon` | 高压航标 | CH 剧情 | `m12_pressure_beacon` M-12 高压航标 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 20 | CH-14 | `ch4_line_online` | 港口产线 | CH 剧情 | `p06_line_online` P-06 港口产线 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 21 | CH-15 | `ch5_line_tier` | 产线升阶 | CH 剧情 | `p07_line_tier` P-07 产线升阶 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 22 | CH-16 | `ch5_static_clear` | 静电清扫 | CH 剧情 | `m13_static_sweep` M-13 静电清扫 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 23 | CH-17 | `ch5_module_push` | 舰装加压 | CH 剧情 | `p09_module_push` P-09 舰装加压 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 24 | CH-18 | `ch5_ration_prep` | 出航口粮 | CH 剧情 | `p10_sortie_rations` P-10 出航口粮 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 25 | CH-19 | `ch6_rare_stock` | 稀有囤积 | CH 剧情 | `g16_rare_stockpile` G-16 稀有囤积 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 26 | CH-20 | `ch6_overcharge_clear` | 过载编队 | CH 剧情 | `m14_overcharge_pack` M-14 过载编队 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 27 | CH-21 | `ch6_echo_scout` | 回声侦察 | CH 剧情 | `m15_echo_scout` M-15 回声侦察 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 28 | CH-22 | `ch6_second_signal` | 第二前沿信号 | CH 剧情 | `m16_second_signal` M-16 第二前沿信号 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 29 | EX-outer-R1 | `ex_outer_r1` | 残骸中的采集权 | EX 远征 | `e01_outer_foothold` E-01 外缘立足 | 多合一 | 与 EX-outer-R2 合并；本源奖励带 ⟨ex_outer_r1⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 30 | EX-outer-R2 | `ex_outer_r2` | 航道驻留 | EX 远征 | `e01_outer_foothold` E-01 外缘立足 | 多合一 | 与 EX-outer-R1 合并；本源奖励带 ⟨ex_outer_r2⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 31 | EX-outer-R3 | `ex_outer_r3` | 修复外缘航标 | EX 远征 | `e02_outer_beacon` E-02 修复外缘航标 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 32 | EX-mining-R1 | `ex_mining_r1` | 矿口采集权 | EX 远征 | `e03_mining_foothold` E-03 矿脉立足 | 多合一 | 与 EX-mining-R2 合并；本源奖励带 ⟨ex_mining_r1⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 33 | EX-mining-R2 | `ex_mining_r2` | 矿道驻留 | EX 远征 | `e03_mining_foothold` E-03 矿脉立足 | 多合一 | 与 EX-mining-R1 合并；本源奖励带 ⟨ex_mining_r2⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 34 | EX-mining-R3 | `ex_mining_r3` | 修复矿脉航标 | EX 远征 | `e04_mining_beacon` E-04 修复矿脉航标 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 35 | EX-rift-R1 | `ex_rift_r1` | 雾中采集权 | EX 远征 | `e05_rift_foothold` E-05 裂隙立足 | 多合一 | 与 EX-rift-R2 合并；本源奖励带 ⟨ex_rift_r1⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 36 | EX-rift-R2 | `ex_rift_r2` | 裂隙驻留 | EX 远征 | `e05_rift_foothold` E-05 裂隙立足 | 多合一 | 与 EX-rift-R1 合并；本源奖励带 ⟨ex_rift_r2⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 37 | EX-rift-R3 | `ex_rift_r3` | 修复裂隙航标 | EX 远征 | `e06_rift_beacon` E-06 修复裂隙航标 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 38 | EX-convoy-R1 | `ex_convoy_r1` | 航道采集权 | EX 远征 | `e07_convoy_foothold` E-07 护航立足 | 多合一 | 与 EX-convoy-R2 合并；本源奖励带 ⟨ex_convoy_r1⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 39 | EX-convoy-R2 | `ex_convoy_r2` | 护航驻留 | EX 远征 | `e07_convoy_foothold` E-07 护航立足 | 多合一 | 与 EX-convoy-R1 合并；本源奖励带 ⟨ex_convoy_r2⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 40 | EX-convoy-R3 | `ex_convoy_r3` | 修复护航航标 | EX 远征 | `e08_convoy_beacon` E-08 修复护航航标 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 41 | EX-abyss-R1 | `ex_abyss_r1` | 边界废料权 | EX 远征 | `e09_abyss_foothold` E-09 深渊立足 | 多合一 | 与 EX-abyss-R2 合并；本源奖励带 ⟨ex_abyss_r1⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 42 | EX-abyss-R2 | `ex_abyss_r2` | 深渊驻留 | EX 远征 | `e09_abyss_foothold` E-09 深渊立足 | 多合一 | 与 EX-abyss-R1 合并；本源奖励带 ⟨ex_abyss_r2⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 43 | EX-abyss-R3 | `ex_abyss_r3` | 修复深渊航标 | EX 远征 | `e10_abyss_beacon` E-10 修复深渊航标 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 44 | EX-anchor-R1 | `ex_anchor_r1` | 锚点外围 | EX 远征 | `e11_anchor_foothold` E-11 锚点立足 | 多合一 | 与 EX-anchor-R2 合并；本源奖励带 ⟨ex_anchor_r1⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 45 | EX-anchor-R2 | `ex_anchor_r2` | 锚点驻留 | EX 远征 | `e11_anchor_foothold` E-11 锚点立足 | 多合一 | 与 EX-anchor-R1 合并；本源奖励带 ⟨ex_anchor_r2⟩ 标签，已领则合并任务只发其余来源的奖励 |
| 46 | EX-anchor-R3 | `ex_anchor_r3` | 重启边境锚点 | EX 远征 | `e12_anchor_beacon` E-12 重启边境锚点 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 47 | SH-01 | `sh_range_cargo` | 把航程钉住 | SH 舰船门 | `n04_pin_the_range` N-04 弥塔工程委托 · 把航程钉住 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 48 | SH-02 | `sh_rift_gate` | 抗住相位干扰 | SH 舰船门 | `n05_hold_the_phase` N-05 弥塔工程委托 · 抗住相位干扰 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 49 | SH-03 | `sh_abyss_gate` | 加固船体 | SH 舰船门 | `n06_brace_the_hull` N-06 弥塔工程委托 · 加固船体 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 50 | SH-04 | `sh_anchor_gate` | 全谱适航 | SH 舰船门 | `n07_full_spectrum` N-07 弥塔工程委托 · 全谱适航 | 1:1 | 已领→Claimed（不补发）；未领→全量重算决定 Available/Active/Completable；奖励不变 |
| 51 | LP-farm-outer | `lp_farm_outer` | 清扫残骸 | LP 循环 | `g08_sweep_debris` G-08 清扫残骸 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 52 | LP-gather-outer | `lp_gather_outer` | 外缘铁矿 | LP 循环 | `g03_outer_iron` G-03 外缘铁矿 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 53 | LP-farm-mining | `lp_farm_mining` | 矿脉清扫 | LP 循环 | `g09_spur_sweep` G-09 矿脉清扫 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 54 | LP-gather-mining | `lp_gather_mining` | 双采值班 | LP 循环 | `g04_dual_gather_shift` G-04 双采值班 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 55 | LP-farm-rift | `lp_farm_rift` | 裂隙残响 | LP 循环 | `g10_rift_echoes` G-10 裂隙残响 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 56 | LP-gather-rift | `lp_gather_rift` | 雾中取能 | LP 循环 | `g05_fog_harvest` G-05 雾中取能 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 57 | LP-farm-abyss | `lp_farm_abyss` | 深渊漂流 | LP 循环 | `g11_abyssal_drift` G-11 深渊漂流 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 58 | LP-gather-abyss | `lp_gather_abyss` | 高压废料 | LP 循环 | `g06_high_pressure_scrap` G-06 高压废料 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 59 | LP-farm-convoy | `lp_farm_convoy` | 护航清扫 | LP 循环 | `g12_convoy_sweep` G-12 护航清扫 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 60 | LP-gather-convoy | `lp_gather_convoy` | 生物纤维 | LP 循环 | `g07_biofiber_run` G-07 生物纤维 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 61 | LP-farm-anchor | `lp_farm_anchor` | 锚点残骸带 | LP 循环 | `g13_anchor_debris` G-13 锚点残骸带 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 62 | LP-shop-restock | `lp_shop_restock` | 星港补给 | LP 循环 | `n02_starport_resupply` N-02 星港补给 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |
| 63 | LP-craft-repair | `lp_craft_repair` | 补齐维修包 | LP 循环 | `p03_stock_repair_kits` P-03 补齐维修包 | 转可重复 | loops[].count → 新记录 counters（qc）；在 activeLoopIds 或 count>0 → Active；奖励不变 |

### 4.2 存档 JSON：v1 与 v2 对比

文件策略：**v2 写入新文件 `quests_v2.json`**（同样走 `EncryptBase64` + 原子替换）。`quests.json`、`onboarding.json`、`chapter_quests.json` 在迁移后**冻结、不再写入、不删除**，首次迁移时另存 `.v1.bak`。

**v1 示例（中盘分叉存档）**：

```json
{
  "schema": "quest_v1",
  "claimedIds": ["ob_formation","ob_first_battle","ob_gather","ob_craft","ob_npc_shop",
                 "ch1_prologue","ch1_recruit_cole","ch1_formation","ch1_outer_cleanup","ch1_scan_signal",
                 "ch1_mining_spur","ch1_idle_gather","ch1_hull_leak","ch1_two_routes",
                 "ex_outer_r1","ex_outer_r2","ex_outer_r3","ex_mining_r1","sh_range_cargo"],
  "completedIds": ["…同 claimedIds…"],
  "completedGuideIds": ["ob_guide_formation_nav","ob_guide_battle_nav"],
  "playedDialogueIds": ["ch1_wake","ch1_prologue_clear","ch1_mita_recruit","ch1_asra_formation","ch1_sernia_signal","ch1_magki_armor"],
  "loops": [{"questId":"lp_gather_outer","count":2},{"questId":"lp_farm_mining","count":1},{"questId":"lp_shop_restock","count":1}],
  "activeLoopIds": ["lp_gather_outer","lp_farm_mining"],
  "trackedIds": ["ch1_expedition_prep","lp_gather_outer"],
  "activeOnboardingId": "",
  "activeStoryId": "ch1_expedition_prep",
  "routeChoice": "mining",
  "onboardingComplete": true,
  "chapterComplete": false,
  "chapterSkipped": false,
  "flags": {"formationReady":true,"firstBattleWon":true,"gatherStartedOrLooted":true,"craftedOnce":true,"shopTradedOnce":true,
            "prologueWon":true,"emergencyRecruitDone":true,"chapterFormationReady":true,"formationLessonSeen":true,"coleFrontAdjusted":true,
            "outerCleanupWon":true,"miningSignalScanned":true,"miningSpurWon":true,"strategyCompareShown":true,"gatherCycleSettled":true,
            "heldRepairKit":true,"routeChoiceMade":true,"riftBeaconRestored":false,"pendingLootClaimed":false,"frontierBossWon":false,
            "abyssEdgeWon":false,"productionLineBuilt":false,"midLineTierUpgraded":false,"midStaticCleared":false,"midModulesPushed":false,
            "midRationPrepped":false,"rareStocked":false,"midOverchargeCleared":false,"midEchoCleared":false,"secondSignalHeard":false},
  "count": 19
}
```

**v2 结构与迁移结果（同一存档，节选）**：

```jsonc
{
  "schema": "quest_v2",
  "catalogVersion": "2026.11-p1",
  "migratedFrom": "quest_v1",
  "migrationHash": "sha1(v1 规范化 JSON)",   // 幂等校验与问题排查用
  "nextSeq": 31,                               // unlockSeq 发号器
  "records": [
    {"id":"m01_runaway_return","status":4,"claimCount":1,"unlockSeq":1,"cooldownUntilUtc":0,"counters":[],"grantedLegacyIds":["ch1_prologue","ob_formation"]},
    {"id":"m07_pick_a_spur","status":4,"claimCount":1,"unlockSeq":9,"cooldownUntilUtc":0,"counters":[],"grantedLegacyIds":["ch1_two_routes"]},
    {"id":"m08_expedition_prep","status":2,"claimCount":0,"unlockSeq":10,"cooldownUntilUtc":0,"counters":[],"grantedLegacyIds":[]},
    {"id":"e01_outer_foothold","status":4,"claimCount":1,"unlockSeq":11,"counters":[],"grantedLegacyIds":["ex_outer_r1","ex_outer_r2"]},
    {"id":"e03_mining_foothold","status":2,"claimCount":0,"unlockSeq":13,"counters":[],"grantedLegacyIds":["ex_mining_r1"]},
    {"id":"g03_outer_iron","status":2,"claimCount":0,"unlockSeq":20,"counters":[{"key":"gather:node_outer_iron","value":2}],"grantedLegacyIds":[]},
    {"id":"g09_spur_sweep","status":2,"claimCount":0,"unlockSeq":21,"counters":[{"key":"farm:sec01_mining_spur","value":1}],"grantedLegacyIds":[]},
    {"id":"n02_starport_resupply","status":2,"claimCount":0,"unlockSeq":22,"counters":[{"key":"trades:*","value":1}],"grantedLegacyIds":[]},
    {"id":"n04_pin_the_range","status":4,"claimCount":1,"unlockSeq":23,"counters":[],"grantedLegacyIds":["sh_range_cargo"]}
    // …其余任务均有记录；未出现过的为 status 0（Hidden）
  ],
  "legacyClaimedIds": ["ob_formation","ob_first_battle","ob_gather","ob_craft","ob_npc_shop","ch1_prologue","ch1_recruit_cole",
                       "ch1_formation","ch1_outer_cleanup","ch1_scan_signal","ch1_mining_spur","ch1_idle_gather","ch1_hull_leak",
                       "ch1_two_routes","ex_outer_r1","ex_outer_r2","ex_outer_r3","ex_mining_r1","sh_range_cargo"],
  "legacyGateIds": ["ob_formation","ob_first_battle","ob_gather","ob_craft"],
  "flags": { "…30 个字段原样复制…": true },
  "stats": [],                                  // 终身计数从迁移后开始累计
  "playedDialogueIds": ["…原样…"],
  "completedGuideIds": ["…原样…"],
  "trackedIds": ["m08_expedition_prep","g03_outer_iron"],   // 旧 trackedIds 按映射迁移（去重、≤3、仅 Active/Completable）
  "unseenIds": [],                              // 迁移不产生红点轰炸；重算后新出现的才进 unseen
  "routeChoice": "mining",                      // 只读保留（Debug / 统计）
  "chapterSkipped": false
}
```

`status` 编码：`0 Hidden · 1 Available · 2 Active · 3 Completable · 4 Claimed`（整数枚举，JsonUtility 友好）。

上例中旧 ID 与新状态的对应：

| 旧 | 新 | 规则 |
|---|---|---|
| `ch1_expedition_prep`（activeStoryId，未领） | M-08 Active | 旧 Active → 新 Active |
| `ex_mining_r1` 已领、`ex_mining_r2` 未领 | E-03 Active，`grantedLegacyIds=[ex_mining_r1]` | 部分合并：领奖时只发 ⟨ex_mining_r2⟩ 的奖励 |
| `lp_shop_restock` count 1（不在 activeLoopIds） | N-02 Active，`trades:*=1` | count > 0 视为在做；重算后 Completable |

### 4.3 `QuestSaveMigrator`（纯 C#，确定性，幂等）

```csharp
// Quest/Domain/QuestSaveMigrator.cs —— 无 UnityEngine、无 IO、无时间、无随机
public static class QuestSaveMigrator
{
    public static QuestStateV2 Migrate(QuestStateV1 v1, QuestCatalogV2 catalog)
    {
        v1 = Normalize(v1);                       // null→空列表；ID 去重；按 Ordinal 排序
        var claimed = new HashSet<string>(v1.claimedIds, StringComparer.Ordinal);
        if (v1.chapterSkipped) claimed.UnionWith(LegacyIds.AllStory);       // 23 条 CH
        if (v1.onboardingComplete) claimed.UnionWith(LegacyIds.AllOnboarding); // 5 条 OB
        var active = new HashSet<string>(StringComparer.Ordinal) { v1.activeStoryId, v1.activeOnboardingId };
        active.UnionWith(v1.activeLoopIds);

        var v2 = QuestStateV2.Empty(catalog.version);
        foreach (var q in catalog.QuestsInFileOrder)          // 固定顺序 → 确定性
        {
            if (q.p1Status == P2Reserved) continue;           // 不建记录
            var rec = new QuestRecord { id = q.id };
            var src = q.legacyIds;                            // 新任务为空
            var got = src.Where(claimed.Contains).ToList();

            if (q.repeatable && src.Count == 1 && src[0].StartsWith("lp_"))
            {
                int c = LoopCount(v1, src[0]);                // 旧 loops[].count（领奖时已清零）
                if (c > 0) rec.SetCounter(LoopCounterKey(q), Math.Min(c, LoopTarget(q)));
                rec.status = (active.Contains(src[0]) || c > 0) ? Active : Hidden;
            }
            else if (src.Count > 0 && got.Count == src.Count)
            { rec.status = Claimed; rec.claimCount = 1; rec.grantedLegacyIds = got; }   // 不补发
            else if (got.Count > 0)
            { rec.status = Active; rec.grantedLegacyIds = got; }                        // 部分合并
            else if (src.Any(active.Contains))
            { rec.status = Active; }
            else rec.status = Hidden;

            if (rec.status != Hidden) rec.unlockSeq = ++v2.nextSeq;
            v2.records.Add(rec);
        }
        v2.legacyClaimedIds = claimed.Where(LegacyIds.IsKnown).OrderBy(x => x, Ordinal).ToList();
        v2.legacyGateIds    = claimed.Select(LegacyIds.LinkedGate).Where(g => g != null)
                                     .Distinct().OrderBy(x => x, Ordinal).ToList();
        v2.flags = v1.flags.Clone();                          // 30 字段 1:1
        v2.playedDialogueIds = v1.playedDialogueIds.ToList();
        v2.completedGuideIds = v1.completedGuideIds.ToList();
        v2.routeChoice = v1.routeChoice; v2.chapterSkipped = v1.chapterSkipped;
        v2.trackedIds = MapTracked(v1.trackedIds, catalog, v2);   // 旧→新、去重、≤3、仅可追踪状态
        if (v2.trackedIds.Count == 0) v2.trackedIds = FirstActiveMain(v2, catalog); // 0 或 1 条
        v2.migrationHash = Sha1(CanonicalJson(v1));
        return v2;
    }
}
```

**状态判定规则表**

| 旧状态（对新任务 q 的全部来源 L） | 新状态 | 奖励处理 |
|---|---|---|
| L 为空（新增任务） | Hidden | 正常（重算决定是否出现） |
| L 全部在 claimed 中 | **Claimed**（claimCount=1） | 不补发，`grantedLegacyIds=L` |
| L 部分在 claimed 中（仅合并任务） | **Active** | 领奖时跳过 `sourceLegacyId ∈ grantedLegacyIds` 的奖励条目 |
| L 都未领，但某个 l 是 activeStoryId / activeOnboardingId / activeLoopIds | Active | 正常 |
| L 都未领且不活跃 | Hidden | 正常；重算可能直接变 Available / Completable |
| LP 循环（repeatable） | count>0 或 active → Active，计数 = min(count, target)；否则 Hidden | 旧版领奖后已清零，不存在「已领未重置」的情况 |
| `chapterSkipped=true` | 23 条 CH 视为已领 → 对应 M / P / G 任务 Claimed | 不补发 |
| `onboardingComplete=true` | 5 条 OB 视为已领 | 不补发 |

**合并冲突的处理原则**：

1. 合并任务的 goal 只由**单调条件**组成（阶段数、航标、flag，只增不减），所以「部分已领」的玩家不会因为合并而倒退。例如 E-03 = R1（阶段≥2）∧ R2（阶段≥3）。已领 R1 的玩家进入 Active，阶段≥3 即可 Completable。
2. 奖励按来源标签做差集，**保证「旧已领 + 新领取」的奖励总和恰好等于原来两条任务之和**。gen.py 已对全部 8 组合并做了守恒校验。
3. M-01 / M-04 的 OB + CH 合并：OB 链在旧版总是先于（或与）对应 CH 完成。不论出现「只领 OB」还是「只领 CH」的反常存档，都按第 2 条处理。M-04 若只领了 `ob_first_battle`，则 Active，只发 ⟨ch1_outer_cleanup⟩ 那部分。

**确定性与幂等**：

- `Migrate` 是纯函数（相同的 v1 与目录必然得到逐字节相同的输出）：按目录文件顺序遍历，集合按 Ordinal 排序，不读时间、不读随机数、不读世界状态。
- 加载流程：
  1. `quests_v2.json` 存在 → 直接加载，**永不再次迁移**；
  2. 否则若 `quests.json` 存在 → 迁移；
  3. 否则若 `onboarding.json` / `chapter_quests.json` 存在 → 先走旧版 `MigrateFromLegacy` 合成 v1（逻辑原样搬进 Domain），再迁移；
  4. 都不存在 → 新档。
- 对同一 v1 迁移两次结果相同；对 v2 再次调用 `MigrateOrLoad` 时 no-op。

### 4.4 `QuestFlags` 逐项处置（30 个，参考报告中的「约 40」已更正）

类型说明：

- **E**：事件型，只能在事件发生时记录；
- **S**：可由现有状态推导；
- **U**：UI 或教学过程标记；
- **D**：死字段或语义错误。

| # | 字段 | 现置位点 | 类型 | v2 处置 | 迁移后回填（重算时单调 OR，只置 true） |
|---|---|---|---|---|---|
| 1 | `formationReady` | `DeckService.cs:342` / `HasFormationMember` | S | 保留；M-01 goal OR `deck.hasMember` | `deck.hasMember` |
| 2 | `firstBattleWon` | `NotifyRegionVictory` / `NotifyOuterCleanupWon` | E（可近似推导） | 保留；M-04、G-01 | 任一 `region.stage ≥ 1` |
| 3 | `gatherStartedOrLooted` | `ProductionService.cs:47`、`NotifyGatherCycle` | E | 保留；G-01 | — |
| 4 | `craftedOnce` | `ProductionService.cs:97` | E | 保留；P-01 | — |
| 5 | `shopTradedOnce` | `NpcShopService.cs:124/151` | E | 保留；N-01 | — |
| 6 | `prologueWon` | `BattleController.cs:965` | E | 保留；M-01 | 若 `ch1_prologue` 在 legacyClaimed 中 → true |
| 7 | `emergencyRecruitDone` | `GachaService.cs:121` | E/S | 保留；M-02 OR `card.owns('Cole')` | `card.owns('Cole')` |
| 8 | `chapterFormationReady` | `NotifyColePlacedInBack` / Evaluate | E | 保留；M-03 | — |
| 9 | `formationLessonSeen` | `BattleChrome.cs:96` | U | 保留（教学提示一次性） | — |
| 10 | `coleFrontAdjusted` | `DeckService.cs:335` | E | 保留；M-03 | — |
| 11 | `outerCleanupWon` | `BattleController.cs:1001` | S | 保留，仅兼容；新条件用 `region.stage` | `region.stage(outer) ≥ 1` |
| 12 | `miningSignalScanned` | `GridService.cs:205` | S | 保留；M-05 OR `body.state(mining) ≥ Fogged` | 同左 |
| 13 | `miningSpurWon` | `BattleController.cs:1003` | S | 保留，仅兼容 | `region.stage(mining) ≥ 1` |
| 14 | `strategyCompareShown` | `ChapterQuestService.MarkStrategyCompareShown` | U | 保留（弹窗只出一次） | — |
| 15 | `gatherCycleSettled` | `NotifyGatherCycle` | E | 保留；G-02 | — |
| 16 | `heldRepairKit` | `NotifyCraftedOnce(con_repair_kit)` / Evaluate | E（粘性） | 保留；P-02 | `item.count(con_repair_kit) ≥ 1` |
| 17 | `routeChoiceMade` | `NotifyRegionVictory`；`TryChooseRoute` 无调用者 | D | 保留不读；`routeChoice` 只用于统计 | — |
| 18 | `riftBeaconRestored` | **任意**裂隙胜利（`QuestService.NotifyRegionVictory`） | D（命名错误） | 保留，只在 M-07 中做兼容 OR；新条件用 `region.beacon(rift)` | — |
| 19 | `pendingLootClaimed` | `IdleSettlementService.cs:127` | E | 保留；M-08（OR 兜底，见 R9） | — |
| 20 | `frontierBossWon` | 锚点区域任意胜利 | S | 保留，仅兼容；新条件用 `region.beacon(anchor)` | `region.beacon(sec01_frontier_boss)` |
| 21 | `abyssEdgeWon` | 深渊任意胜利 | S | 同上 | `region.stage(abyss) ≥ 1` |
| 22 | `productionLineBuilt` | `ProductionLineService.cs:140` | S | 保留；P-06 OR `line.anyBuilt` | `line.anyBuilt` |
| 23 | `midLineTierUpgraded` | `ProductionLineService.cs:204` | S | 保留；P-07 OR `line.maxTier ≥ 2` | `line.maxTier ≥ 2` |
| 24 | `midStaticCleared` | `NotifyEncounterVictory(enc_mid_static)` | E | 保留；M-13 | — |
| 25 | `midModulesPushed` | `ShipService.cs:135` | S | 保留；P-09 OR `ship.moduleSum ≥` 目标 | `ship.moduleSum ≥ MidModuleLevelTarget` |
| 26 | `midRationPrepped` | `ConsumableService.cs:41` | E | 保留；P-10 | — |
| 27 | `rareStocked` | `QuestService.cs:624` 方法**无外部调用者** | D | 保留；G-16 OR `item.count(mat_nav_shard) ≥ 5` | — |
| 28 | `midOverchargeCleared` | `NotifyEncounterVictory` | E | 保留；M-14 | — |
| 29 | `midEchoCleared` | 同上 | E | 保留；M-15 | — |
| 30 | `secondSignalHeard` | 同上 | E | 保留；M-16 | — |

合计：E 16 · S 9 · U 2 · D 3（第 2、7 项为 E/S 混合，按 E 计）。

### 4.5 迁移后的全量重算

`QuestServiceV2.EnsureLoaded()` 的顺序：

1. 读取或迁移；
2. `BackfillFlags(world)`（§4.4 最后一列，只把 false 置 true）；
3. 按目录顺序对每条非 Claimed 任务：Hidden 且 trigger 真 → Available（`unlockSeq = ++nextSeq`）；`autoAccept` → Active；Active 且 goal 真 → Completable；
4. **重算永不自动领奖**，也不发奖励、不播对白（`dialogueOnAccept` 只在「迁移后首次由玩家接取」时播，已播的跳过）；
5. 存档 `quests_v2.json`；
6. `FeatureUnlockService.Evaluate()`、`AvatarFrameService.Evaluate()`、`ProgressionService.RefreshDeckScaleUnlocks()`，对旧档应是 no-op（结果不变）。

验收要求：同一存档迁移前后，`unlockedFeatureIds`、头像框和卡组槽位**完全一致**（测试 T12）。

### 4.6 备份与回滚

| 场景 | 处理 |
|---|---|
| 首次迁移 | 读取前，若 `quests.v1.bak` 不存在，就复制 `quests.json` → `quests.v1.bak`（`onboarding.json`、`chapter_quests.json` 同理），**只备份一次**，之后不覆盖 |
| 写 v2 | 写 `.quests_v2.json.tmp` → 读回解码 → 与内存做 `CanonicalJson` 比对 → `File.Replace` 原子替换。任何一步失败：不落盘，保留内存态，下次 Save 重试；v1 文件始终不动 |
| v2 损坏（解码失败） | 改名为 `quests_v2.corrupt.<n>.json` 隔离 → 从 `quests.json`（冻结的 v1）重新迁移 → 重算。迁移后的任务进度会丢失，但世界、仓库与货币不受影响，已领奖励不重复发（Claimed 判定来自 v1 已领） |
| 客户端回滚到旧版本 | 旧版本读取冻结的 `quests.json`，进度回到迁移那一刻。风险：迁移后领过的任务在旧版本中可再领一次。缓解措施：Debug 菜单提供 `QuestSaveMigrator.ExportV1(v2)`（`legacyClaimedIds` → claimedIds，flags 原样，计数 → loops），需要时由客服 / 测试手动导出 |
| 线上开关 | P1.0 保留 `QuestFeatureGates.UseV2`（默认 true）。关闭时仍走旧 `QuestService`，读写 v1。P1.1 删除旧路径与开关 |
| `ShouldDeferWrites` | 离线结算期间与 v1 一致，只 `MarkDirty`，结算后统一写 |
| 切换账号 | `PlayerScopedServices` 清理时同时清理 v2 内存态。路径按 `playerSavePath` 隔离，无需额外处理 |

### 4.7 EditMode 测试矩阵（`QuestSaveMigratorTests`，纯 C#）

| # | 用例 | 输入 v1（要点） | 期望 v2 | 断言 |
|---|---|---|---|---|
| T1 | 新存档 | 无任何文件（等价于 v1 默认值：`activeOnboardingId=ob_formation`、`activeStoryId=ch1_prologue`） | 全部 Hidden；重算后 M-01 Active（autoAccept），其余 Hidden | 无 legacy；`trackedIds=[m01]`；不写 bak |
| T2 | 序章中 | `activeStoryId=ch1_prologue`，`activeOnboardingId=ob_formation`，claimed 空 | M-01 Active，`grantedLegacyIds` 空 | 领 M-01 发 120₵ + 券 + 50₵（全部来源） |
| T3 | 第一章中 | claimed：OB-01、OB-02、CH-00～CH-03；`activeStoryId=ch1_scan_signal` | M-01～M-04 Claimed；M-05 Active；`legacyGateIds ⊇ {ob_formation, ob_first_battle}` | 桥接后 `feat_explore/characters/cards/ship/inventory/recruit` 解锁与 v1 相同 |
| T4 | 中后期分叉 | §4.2 示例 | 见 §4.2 表 | E-03 领奖只发 ⟨ex_mining_r2⟩ 那部分；G-03 计数=2 |
| T5 | 终局满进度 | 55 条一次性全部已领；loops 若干 | 47 条一次性新任务中继承的全部 Claimed；新增任务 Hidden → 重算按条件出现；LP → G/P/N 可重复任务带计数 | 任何旧奖励不补发；`DeckUnlockTable` chapter1/2/3 均生效 |
| T6 | 部分合并 | claimed：`ch1_prologue`（无 `ob_formation`）；`ob_first_battle`（无 `ch1_outer_cleanup`）；`ex_outer_r1`（无 r2） | M-01、M-04、E-01 均 Active，`grantedLegacyIds` 正确 | 领奖只发缺失来源；奖励总和守恒 |
| T7 | 幂等重跑 | 任意 v1 迁移两次；v2 再次 `MigrateOrLoad` | 两次输出 `CanonicalJson` 逐字节相同；v2 不被改写 | bak 只生成一次 |
| T8 | 旧版跳章档 | `onboardingComplete=true`、无 ch1_、`chapterSkipped=true` | 23 条 CH 对应任务 Claimed | 不补发；旧 `SkipChapterForLegacySave` 语义保持 |
| T9 | CH-16 卡死档 | claimed 到 CH-15，`activeStoryId=ch5_static_clear` | M-13 Active，卡片 action=launchEncounter | 出击胜利后 `midStaticCleared` 置位 → Completable（PlayMode 冒烟用例） |
| T10 | 只有更旧的镜像 | 无 `quests.json`，只有 `onboarding.json` + `chapter_quests.json` | 走 `MigrateFromLegacy` → v1 → v2 | 与 v1 直迁结果一致 |
| T11 | 损坏 / 空 v1 | `quests.json` 解码失败 / `{}` | 视为新档；bak 仍保留原文件 | 不抛异常 |
| T12 | 解锁等价 | 抽取 T2～T8 的 v1 | `FeatureUnlockRules.Evaluate(bridge ctx)` 与 v1 ctx 结果集合相等；`AvatarFrame` 相同 | 回归防护 |
| T13 | 目录覆盖 | 目录 + `QuestIds` | 63 个旧 ID 都恰好出现在某个任务的 `legacyIds` 中，且只出现一次 | 映射完整性 |
| T14 | 回填单调 | v1 中 `firstBattleWon=false`，FakeWorld 中 outer 阶段=2 | 回填为 true；反向（true → false）从不发生 | — |

---

## 5. UI 规范（交付 UI设计师）

> 前提：P0 已移除 `ClaimTab`、`BoardClaimAll` 和 `QuestPrimaryGoal`。UI 继续使用 uGUI，沿用 `NexusUiFactory` / `NexusTheme`。所有界面只依赖 §6.2 的 `IQuestBoard` 视图契约，可以先用 `FakeQuestBoard` 并行开发。

### 5.1 任务页（`MissionsScreen` 重做）

**标签顺序（固定）**：`主线` · `生产` · `采集` · `探索` · `NPC`。对应 `Main / Production / Gathering / Exploration / Npc`，替换现有 `QuestType` 标签（`MissionsScreen.cs:29/85-93/294`）。

- 默认选中：有 Completable 的第一个分类；都没有时选「主线」。记住上次选中的标签（会话内）。
- 标签上的**红点**：该分类存在 unseen 或 Completable 时显示，不显示数字。进入标签即清除该类可见卡片的 unseen；Completable 未领时红点保留。**不弹窗、不 Toast 轰炸**，唯一例外是领奖结果的 Snackbar。
- 有 Reserved（P2）任务时也**不显示**任何占位。

**列表结构（每个标签内，从上到下）**：

1. **可领取**（Completable）：金色描边，主按钮「领取」。
2. **进行中**（Active）：主按钮「前往」或「出击」。
3. **可接取**（Available 的前 3 条）：主按钮「接取」。
4. 队列提示条：「还有 N 项委托待解锁 · 完成或接取上方任务后顺延」。灰字，不可点；N = Queued 数，N=0 时不显示。
5. **已完成**（Claimed，默认折叠）：「已完成 (n)」，展开后只读。可重复任务不进这里，而是在卡片上显示「第 k 次」。

主线页顶部额外显示章节条（`chapter` 1–6），沿用 `showChapters` 逻辑。

### 5.2 任务卡状态机

| 状态 | 视觉 | 主按钮 | 次按钮 | 进度区 |
|---|---|---|---|---|
| Available | 默认描边；左上「新」角标（unseen 时） | 接取 | 追踪（不可用，置灰并提示「接取后可追踪」） | 显示目标描述，不显示进度条 |
| Active | 青色描边 | `action.type` 为空 → **前往**（按 pinTarget 跳星图 / 对应页面）；`launchEncounter` → **出击**（直接进战斗，二次确认弹层沿用 `ExploreScreen.CommitBattle`）；`startPrologue` → **开始序章** | 追踪 / 取消追踪 | 自动进度（§5.4） |
| Completable | 金色描边 + 呼吸光 | **领取**（单个，没有一键全领） | 追踪 | 进度条满 |
| Claimed | 低饱和；勾 | — | — | — |
| Queued（视图态） | 不渲染卡片，只计入提示条 | — | — | — |

- **领取流程**：`TryClaim` → 成功后播放奖励飞入（沿用现有 Snackbar + 物品图标），若有 `dialogueOnClaim` 则对白在奖励之后播放 → 列表刷新（下一条主线自动出现时滑入，带「新」角标）。
- `turnIn` 不足时，领取按钮置灰，旁注「需上交 合金板 ×4（持有 2）」。
- **可重复任务**：卡片右上角显示「可重复 · 第 k 次」；领奖后卡片原地重置为 Hidden / Available，带 0.3s 淡入。

### 5.3 追踪（≤3）与星图标记

- 上限 3，沿用现有 `QuestTrackingRules.MaxTracked=3` 与 `TrackFullMessage`。满 3 时点「追踪」，弹出 Snackbar「已追踪 3 个任务，请先取消一个」。
- 可追踪状态：Active / Completable。领奖或状态回退时自动移除（`PruneTracked`）。
- **追踪抽屉**（`QuestTrackerDrawer` 重做，移除 PrimaryGoal）：最多 3 行，每行包含分类色条 + 名称 + 进度 + 「前往 / 出击 / 领取」。没有追踪时显示「在任务页点 ☆ 追踪最多 3 个任务」。
- **星图标记**：`ExploreScreen.BuildSectorMap` 已有 `trackedBodyIds` → `BuildBodyMarker(tracked)` 画 ◎（`ExploreScreen.cs:300-315,464`）。v2 中 `ResolveMapBodyId` 改读 `pinTarget`：
  - `kind=body` / `poi` → 直接用 id；
  - `kind=region` → `SectorMapCatalog.FindByRegion(id).bodyId`。
  - 目标不在图上（`!GridService.IsBodyOnMap`）时，不在星图画标记，抽屉里显示「目标未上图 · 先探测相邻节点」。
  - 每个节点同时有多个追踪时，只画一个 ◎，按点击顺序弹出该节点的追踪列表。
- 分类色（建议，取现有 `NexusTheme`）：主线 Gold、生产 Cyan、采集 Green、探索 Purple、NPC 粉 / 橙（需新增一个 token）。

### 5.4 进度展示（无需额外配置字段）

`CondEvaluator.Progress(goal)` 遍历 goal AST 的顶层 `&&` 分支：

- 形如 `<数值表达式> >= N` 的分支，显示「当前 / N」（当前值取 `min(lhs, N)`）；
- bool 分支显示 ✓ / ○；
- 顶层是 `||` 时，只显示最接近完成的一支；
- 文案沿用 `summary`（`goalZh` 只是生成表格用的中文注释，不进 JSON），不新增本地化键（P1）。

示例：G-03「外缘铁矿」显示「采集周期 2 / 3」；M-07「选择航线」显示「修复任一支线航标 ○」。

### 5.5 舰桥（`BridgeScreen`）

- 原「任务板 + 一键领取」改为 **5 个分类入口**：图标 + 名称 + 红点 + 「可领 n」。点击跳转对应标签。
- 「当前主线」卡（只读）：显示第一条 Active 或 Completable 的 Main 任务，带主按钮。

### 5.6 交互细节与验收

- 所有按钮可用性只读 `QuestCardView.CanAccept / CanClaim / CanTrack`，UI 不自行判定条件。
- 打开任务页 → `IQuestBoard.RefreshAll()`（全量重算，<1ms）。
- 红点持久化：杀进程重进后，未看过的仍有红点。
- 新存档 30 分钟内（M-01→M-08）的验收：任何时刻每个可见分类都有可操作卡片，或分类整体不可见。`feat_*` 未解锁的分类标签**隐藏**：生产 → `feat_crafting`，NPC → `feat_market`，采集 → G-01 出现前隐藏，探索 → `feat_explore`。

---

## 6. 开发拆解、接口契约与风险

### 6.1 任务拆分（可并行）

| # | 工作包 | 负责 | 依赖 | 产物 / 验收 | 估时 |
|---|---|---|---|---|---|
| D1 | DTO 与契约（§6.2）冻结 | Token Manager | — | `QuestDefV2`、`QuestStateV2`、`IQuestBoard`、`IQuestWorldQuery` 合入；UI 侧 `FakeQuestBoard` | 0.5d |
| D2 | GF-Cond：词法、解析、AST、求值、校验 + 单测 | Token Manager | D1 | 75 条表达式全部解析；≥40 个求值单测（含边界、类型错误、未知 ID） | 2d |
| D3 | `Quests.json` 落地（取自 `Quests.p1.json`）+ `QuestCatalogValidator` v2 + `UiStrings` 键 | Token Manager | D2 | §2.2 的 6 条校验规则全绿 | 1d |
| D4 | `QuestBoardRules`：生命周期、队列、可重复、红点、追踪（纯函数）+ 单测 | Token Manager | D1 | 队列排序、≤3、onMainSpine 免队列、可重复冷却 | 1.5d |
| D5 | `QuestWorldQuery` 运行时适配 + 脏域倒排索引 + 新增脏标记点（§2.5） | Token Manager | D2 | 每类变量至少一个 PlayMode 冒烟测试 | 1.5d |
| D6 | `QuestServiceV2`（加载、存档、TryAccept、TryClaim、Notify 门面转发） | Token Manager | D3 D4 D5 | 现有 `QuestService.Notify*` 签名不变 | 2d |
| D7 | `LegacyQuestBridge` + 改造 6 处读者（§2.6） | Token Manager | D6 | T12 解锁等价测试通过 | 1d |
| D8 | `QuestSaveMigrator` + 备份回滚 + T1～T14 | Token Manager | D1 D3 | 14 个用例全绿；真实存档样本 3 份 dry-run | 2d |
| D9 | `action.launchEncounter` 接 `ExploreScreen.CommitBattle` | Token Manager | D6 | M-13～M-16 实机可打，胜利后置 flag | 0.5d |
| U1 | 任务页 5 标签 + 卡片状态机 + 队列提示（基于 Fake） | UI设计师 | D1 | §5.1、§5.2 | 2d |
| U2 | 追踪抽屉 + 星图 pinTarget 标记 | UI设计师 | D1 | §5.3 | 1d |
| U3 | 舰桥入口 + 红点 | UI设计师 | D1 | §5.5 | 0.5d |
| I1 | 接线、删除旧 `QuestCatalog` / `QuestType` 标签与调试工具迁移（`GfDebugSession` 105 处） | Token Manager | 全部 | 编辑器、Player 构建通过；EditMode 全绿 | 1.5d |

关键路径：D1 → D2 → D3 → D6 → D7 → I1，约 8 个工作日。UI 包（U1～U3）与 D2～D8 并行。

### 6.2 接口契约（D1 冻结后各方并行）

```csharp
namespace Assets.Resources.Scripts.Quest.Domain
{
    public enum QuestCategory { Main, Production, Gathering, Exploration, Npc }
    public enum QuestLifecycle { Hidden = 0, Available = 1, Active = 2, Completable = 3, Claimed = 4 }
    public enum QuestP1Status { Ready, Adapted, Reserved }

    [Serializable] public class QuestRewardV2 { public string kind; public int credits; public string itemDefId; public int quantity; public int quality; public string sourceLegacyId; }
    [Serializable] public class QuestTurnIn  { public string itemDefId; public int quantity; public int minQuality; }
    [Serializable] public class QuestEffect  { public string type; public string id; }          // legacyClaim | legacyGate | dialogue
    [Serializable] public class QuestAction  { public string type; public string regionId; public string encounterId; }
    [Serializable] public class QuestPin     { public string kind; public string id; }          // body | poi | region | ""
    [Serializable] public class QuestDefV2   { /* §2.2 全部字段 */ }

    [Serializable] public class QuestCounter { public string key; public int value; }           // "gather:node_outer_iron"
    [Serializable] public class QuestRecord  { public string id; public int status; public int claimCount; public int unlockSeq;
                                               public long cooldownUntilUtc; public List<QuestCounter> counters; public List<string> grantedLegacyIds; }
    [Serializable] public class QuestStateV2 { public string schema = "quest_v2"; public string catalogVersion; public string migratedFrom; public string migrationHash;
                                               public int nextSeq; public List<QuestRecord> records; public List<string> legacyClaimedIds; public List<string> legacyGateIds;
                                               public QuestFlags flags; public List<QuestCounter> stats; public List<string> playedDialogueIds;
                                               public List<string> completedGuideIds; public List<string> trackedIds; public List<string> unseenIds;
                                               public string routeChoice; public bool chapterSkipped; }

    public interface IQuestWorldQuery   // 运行时由 QuestWorldQuery 实现；EditMode 用 FakeWorld
    {
        bool QuestClaimed(string id); double Credits { get; } double PlayerLevel { get; } double IdlePendingCount { get; }
        double ItemCount(string defId); double ItemEquipped(string defId);
        double ShipLevel { get; } double ModuleLevel(string moduleId); double ModuleSum { get; } bool ShipMeetsRegion(string regionId);
        double RegionStage(string r); double RegionStageCount(string r); bool RegionBeacon(string r); bool RegionCanChallenge(string r);
        bool GatherUnlocked(string r); bool FarmUnlocked(string r); double RegionClearCount(string r);
        double BodyState(string bodyId); bool OnMap(string id); double LaneTier(string laneId); double LanesStable { get; }
        double BodiesAtLeast(int state); bool ChartOwned { get; } double ExploreProgress { get; }
        bool LineBuilt(string lineId); double LineTier(string lineId); double LinesBuilt { get; } double LineMaxTier { get; }
        bool DeckHasMember { get; } double DecksUnlocked { get; } bool DeckHasCharacter(string name); bool OwnsCharacter(string name);
        bool AsraFront { get; } bool ColeBack { get; } bool FeatureUnlocked(string featId);
    }

    public sealed class QuestCardView
    {
        public string Id, DisplayId, Title, Summary; public QuestCategory Category; public QuestLifecycle Lifecycle;
        public bool IsNew, IsTracked, CanAccept, CanClaim, CanTrack, Repeatable; public int ClaimCount;
        public IReadOnlyList<QuestProgressLine> Progress; public IReadOnlyList<QuestRewardV2> Rewards;
        public IReadOnlyList<QuestTurnIn> TurnIn; public QuestAction Action; public QuestPin Pin; public bool PinOnMap;
    }
    public sealed class QuestProgressLine { public string Label; public double Current, Target; public bool IsBool, Done; }
    public sealed class QuestCategoryView { public QuestCategory Category; public bool Visible, RedDot; public int Completable, Queued;
                                            public IReadOnlyList<QuestCardView> Cards; /* 已按 §5.1 排好 */ public IReadOnlyList<QuestCardView> Claimed; }

    public interface IQuestBoard
    {
        event Action Changed;
        QuestCategoryView GetCategory(QuestCategory c);
        IReadOnlyList<QuestCardView> GetTracked();          // ≤3
        QuestCardView GetMainHeadline();                     // 舰桥「当前主线」
        QuestCommandResult TryAccept(string id);
        QuestCommandResult TryClaim(string id);              // 单个；没有 ClaimAll
        QuestCommandResult SetTracked(string id, bool on);
        void MarkCategorySeen(QuestCategory c);
        void RefreshAll();
    }
}
```

> `QuestFlags`（30 字段）原样复用 v1 的类，以保证 JsonUtility 字段兼容与旧测试兼容。

### 6.3 风险清单

| # | 风险 | 等级 | 证据 | 对策 |
|---|---|---|---|---|
| R1 | **旧主线 CH-16 起已卡死**：`enc_mid_*` 无玩家入口 | 高（现网 bug） | `EncounterCatalog.cs:157-168`；`NodeCampaignCatalog` 中无引用；只有 `GfDebugTools` 能打 | M-13～M-16 用 `action.launchEncounter`（P1-Adapted）；PlayMode 冒烟 T9；P2 改为事件投放 |
| R2 | 界面解锁依赖旧步骤 ID（`FeatureUnlockCatalog.json` / 头像框 / `DeckUnlockTable`） | 高 | §1.4 #1～#3 | `LegacyQuestBridge` + T12 解锁等价测试；`legacyClaim` / `legacyGate` 由校验器保证覆盖 5 个 `ob_*` 与 3 个 DeckUnlock ID |
| R3 | 快照缺数据 JSON：`FeatureUnlockCatalog.json` 等取自 2026-10-22 的旧快照 | 中 | §1.1 | 开工前在真实工程跑 `tools/validate_doc.py` 的 ID 校验部分（可指向真实 `Resources/Data`） |
| R4 | P0 尚未进入快照（ClaimTab / BoardClaimAll / QuestPrimaryGoal 仍在） | 中 | `BridgeScreen.cs:242`、`QuestTrackerDrawer.cs:81` | 在 P0 合入后的分支上开工；U1～U3 以「这些已删除」为前提 |
| R5 | `QuestFlags` 是 30 个而非约 40 个；参考报告多处示例与代码不符（§1.7） | 低 | `QuestModels.cs` | 本稿已全部按源码更正 |
| R6 | `flags.riftBeaconRestored` 在任意裂隙胜利时置位（命名错误）；`QuestFlagRules` 与 `QuestRules` 对 CH-08 / CH-09 判定不一致 | 中 | `QuestService.NotifyRegionVictory`；`QuestFlagRules.cs:35` vs `QuestRules.cs:112` | 新条件读 `region.beacon`；flag 只用作兼容 OR；P1.1 删除 `QuestFlagRules` 的 CH 分支 |
| R7 | `launchEncounter` 在锚点区域胜利会走 `NotifyRegionVictory(sec01_frontier_boss)` → 置 `frontierBossWon`，`RewardService` 发区域重复奖励，且 `RegisterVictory` 计 clear 不推进阶段 | 中 | `BattleController.cs:997` | 校验器强制 trigger 蕴含 `region.beacon(action.regionId)`（锚点已打通，flag 本来就该为真）；重复奖励计入经济表（每场 1 次，可接受），也可加 `suppressRegionReward` 参数（可选） |
| R8 | `NotifyCraftedOnce` 在**开工**时触发；`NotifyShopTraded` 不带 shopId；`StarterSeed` 持有全部采集产物 | 中 | `ProductionService.cs:97`；`NpcShopService.cs:124/151`；`QuestRules.cs:91` | 计数语义定为「开工数」；POI 商店任务列入 P2；「首次获得」类一律用 `stat` / `qc` |
| R9 | M-08（旧 CH-09）要求 `pendingLootClaimed`，没有待领战利品时会软锁 | 中 | `IdleSettlementService.cs:104` 无待领直接 Fail | goal 加 `idle.pendingCount == 0 && 挂机结算 ≥1` 兜底（已写入数据） |
| R10 | `ShipService` → `QuestRules` 反向依赖（World 依赖 Quest） | 低 | `ShipService.cs:133-135` | 常量迁入 Domain，ShipService 只发事件 |
| R11 | 主线跨类前置（G-02 / P-02 / P-06 / P-07 / P-09 / P-10 / G-16）若被队列压住会卡主线 | 中 | §3.0 | `onMainSpine` 免队列；校验器检查 |
| R12 | 一次性信用点 +26.3% | 低 | §3.8 | 数值策划可统一 ×0.5 |
| R13 | 回滚到旧客户端会导致迁移后领过的任务可被重复领取 | 低 | §4.6 | 保留 v1 冻结文件 + `ExportV1` 调试导出 + `UseV2` 开关一个版本 |
| R14 | `GfDebugSession` 105 处引用旧 API | 中（编辑器编译） | §1.4 #14 | I1 统一迁移到 `DebugQuestApi` |
| R15 | 对白只有第 1 章；M-09 之后没有剧情对白 | 低 | `Dialogues.json` 21 条 | P1 用 summary 文案；P2 引入 Yarn Spinner（MIT） |
| R16 | `TryCruiseToBody` 没有 UI 调用者；POI 调查 / 虫洞是桩 | 低 | §1.6 | 相关任务全部 P2-Reserved，已从池中剔除 |
| R17 | `TryChooseRoute` / `NotifyRareStocked` 是死代码 | 低 | 全局无调用者 | 保留不读，P1.1 清理 |

### 6.4 附：脚本与产物

| 文件 | 说明 |
|---|---|
| `Assets/Resources/Data/Quests.json` | 75 条任务数据（schemaVersion 1 / catalogVersion 2026.11-p1） |
| `（撰写时使用的生成脚本，未纳入仓库）parse_old.py` → `old_quests.json` | 从 `QuestCatalog.cs` 解析 63 条旧任务 |
| `（撰写时使用的生成脚本，未纳入仓库）quests_data.py` | 新任务表的唯一数据源 |
| `（撰写时使用的生成脚本，未纳入仓库）gen.py` | 生成 JSON 与表格；校验引用、DAG、奖励守恒 |
| `（撰写时使用的生成脚本，未纳入仓库）build_doc.py` | 拼装本文档 |
| `（撰写时使用的生成脚本，未纳入仓库）validate_doc.py` | 校验本文档：63 个旧 ID 覆盖；文中全部实体 ID 存在于源码；DSL 函数在字典中 |
