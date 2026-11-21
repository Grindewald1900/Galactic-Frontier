# MVP 任务流程总表

> 文档版本：v2.0  
> 文档类型：**内容契约（任务总表入口）**  
> 实现状态见 [PRODUCT-STATUS.md](PRODUCT-STATUS.md)。  
> 完整 V2 契约、75 条任务表与旧→新映射：[30-p1-quest-rework.md](30-p1-quest-rework.md)  
> 上级约束：[02-core-product-design.md](02-core-product-design.md) §16、[03-worldbuilding.md](03-worldbuilding.md)  
> 分系统细则：[17-sector-and-onboarding.md](17-sector-and-onboarding.md)、[24-early-chapter-experience.md](24-early-chapter-experience.md)（首章分镜）、[13-region-and-ship.md](13-region-and-ship.md) / [20-stellar-map-and-navigation.md](20-stellar-map-and-navigation.md)（远征阶段）  
> 更新日期：2026-11-21（V2 五分类；旧 CH/OB/EX/LP/SH 表保留为对照）

当前权威目录是 `Assets/Resources/Data/Quests.json`（75 条），运行时是 `QuestServiceV2`（`IQuestBoard`）。  
编号、类型、奖励、触发与完成条件以 [30](30-p1-quest-rework.md) 与 JSON 为准。叙事口吻以 `03` 为准。  
旧 `QuestCatalog.cs` 只服务于存档迁移与 `LegacyQuestBridge`，不再作为新任务的定义源。  
校验：V2 用 `QuestCatalogValidatorV2`（EditMode `QuestCatalogV2ValidatorTests`）；旧目录对照仍可用 `unity command gf validate_quests`。

---

## 1. 目标长度与任务量

| 指标 | 当前默认（V2） |
| --- | --- |
| 首圈体验 | **约 3 小时**有向目标（第 1–3 章）；中后期再 **约 4–6 小时**（第 4–6 章） |
| 内容容器 | 1 星域 `sector_frontier_vii` × 6 战斗节点（阶段合计 **43** 场）；第 4–6 章复用同星域汇合/工业，不开第二星域地图 |
| 任务定义 | **75** 条：主线 16 · 生产 12 · 采集 16 · 探索 19 · NPC 12（其中 P1-Ready 63、P1-Adapted 7、P2-Reserved 5）。63 条旧任务均有去向，见 [30](30-p1-quest-rework.md) §4 |
| 可见可领取 | 每个分类最多 **3** 条 Available 展示，其余排队；Active / Completable 不占此名额、始终可见 |
| 追踪器 | 玩家自选，最多 **3** 条；**没有**强制「当前主目标」。舰桥另有只读「当前主线」卡（第一条 Active 或 Completable 的 Main） |
| 首圈终点 | 边境锚点相关主线（旧 `CH-10`，现见 [30](30-p1-quest-rework.md) 主线骨架 M-xx）+ 教学门控链领取完毕 |
| 中后期终点 | 旧 `CH-22` / 现主线末段「第二前沿信号」（叙事收束，不传送第二星域） |

任务不是「一场战斗一条剧情」。战斗阶段由 `NodeCampaignCatalog` 承载；任务层只在**教学、叙事拐点、开挂机、修航标、舰船门、循环资源、中后期工业**上给可追踪目标。游离中后期遭遇（`enc_mid_static` 等）由主线任务卡 `launchEncounter` 出击。

### 1.1 第 1–3 章主线流程表（旧编号对照，内容仍有效）

| 章 | 时间 | 主线 | 教学意图 | 关键奖励 | 前置 |
| --- | --- | --- | --- | --- | --- |
| **1 起航** | 0–50 min | `CH-00` 序章首战 | 进入边境循环 | 信用 120 + 招募券 | — |
| | | `CH-01` 招募科尔 | 后排刺客位 | 信用 80 | CH-00 |
| | | `CH-02` 编队（勾选 OB-01） | 前排坦克 / 后排刺客 | 信用 100 | CH-01 |
| | | `CH-03` 外缘清理（勾选 OB-02） | 手动挑战才算主线 | 信用 150 + 废料 15 + **零件 3** | CH-02 |
| **2 工坊** | 50–90 min | `CH-04` 探测矿脉 | 探测开图 | 信用 80 | CH-03 |
| | | `CH-05` 无人矿场 | 破甲教学 | 信用 200 + 铁矿 20 + 废料 10 | CH-04 |
| | | `CH-06` 挂机采集（勾选 OB-03） | 采集是矿物主入口 | 信用 80 + 铁矿 8 + **零件 2** | CH-05 |
| | | `CH-07` 制造维修包（勾选 OB-04） | 原料→可消耗沉 | 信用 100 + 维修包 1 | CH-06 |
| **3 分叉** | 90–180 min | `CH-08` 选择航线 | **真分叉**：恢复矿脉 / 护航 / 裂隙任一中段航标 | 信用 120 + 能量芯 4 | CH-07 |
| | | `CH-09` 远征补给（勾选 OB-05） | 补给 + 星港闭合经济 | 信用 150 + 废料 20 + 合金板 2 | CH-08；完成需挂机待领 +（维修包≥3 或货舱≥1）+ **星港交易一次** |
| | | `CH-10` 边境锚点 | 综合验收（汇合后锁门） | 信用 400 + 招募券 2 | CH-09；触发需任一中段航标或对应 EX-R3 |

旁支（不抢主目标标题）：外缘/矿脉 `EX-*-R*` 在对应 CH 之后可推进；裂隙/护航远征挂在 `CH-07` 后；深渊 `dependsOnAny(矿脉 R3|裂隙 R3)`；锚点 `dependsOnAny(深渊 R3|护航 R3)`。`SH-*` 卡在区域门前；`LP-*` 侧栏循环。

| 阶段 | 玩家时间 | 主要任务 | 玩家应学会 |
| --- | --- | --- | --- |
| 第 1 章起航 | 0–50 min | `CH-00`…`CH-03`（OB-01/02 勾选） | 编队、招募、站位、首胜 |
| 第 2 章工坊 | 50–90 min | `CH-04`…`CH-07`（OB-03/04 勾选） | 探测、破甲、采集、制造 |
| 第 3 章分叉 | 90–180 min | `CH-08`…`CH-10`（OB-05 勾选）+ 中段远征 | 真分叉、补给、商店、锚点 Boss |
| 循环填充 | 全程可并行 | `LP-*` | 同一难度重复刷取，服务升级而非推主线 |

### 1.2 第 4–6 章大纲（midgame，旧编号对照）

仍在 **第七前沿** 内：不新开星域地图。目标是把「打开锁」之后的汇合、工业与稀有沉接成可读主脊骨；经济细则见 [15-economy.md](15-economy.md) §0.2。

#### 总览

| 章 | 主题 | 玩家时间 | 剧情目标 | 区域重心 | 关键 Boss / 遭遇 | 解锁内容 |
| --- | --- | --- | --- | --- | --- | --- |
| **4 汇合** | 航网稳定 | +2–3 h | 补齐第二条中段航线 → 推进深渊 → 港口产线开工 | 第二中段（矿/护/裂）→ **深渊** → 工坊 | 深渊冠冕 `enc_abyss_boss`；精英 `enc_abyss_s7` | 产线建造入口成为主线钉子；航网残片种子；`chapter1Clear`（卡组第 3 槽）以 **Claim CH-10** 为准 |
| **5 工业** | 设施加压 | +1–2 h | 产线升阶 → 静电清扫 → 舰装加压 → 出航口粮 | 工坊 / 舰船 / 残存航道 | `enc_mid_static` | 产线 T2+、静电场教学、模块陡峭成本、军粮出击准备 |
| **6 信号** | 第二前沿预告 | +1–1.5 h | 稀有囤积 → 过载编队 → 回声侦察 → 信号 Boss | 锚点残骸 / 工业残存 | `enc_mid_overcharge` / `enc_mid_echo` / `enc_mid_signal` | `chapter3Clear` 钩子（并行动作）；叙事收束，**不**传送第二星域 |

#### 第 4 章完整主线（`CH-11`…`CH-14`）

| 编号 | questId | 中文 / 英文 | 描述 | 区域 | 完成条件 | 依赖 | 关键奖励 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| CH-11 | `ch4_second_spur` | 另一条航线 / Second Spur | 在已选航线之外，再恢复一条中段航标（矿脉 / 护航 / 裂隙） | 中段三选一剩余 | 中段航标数 ≥ **2** | CH-10 | 信用 180；能量芯 ×6 |
| CH-12 | `ch4_abyss_edge` | 深渊边界 / Abyssal Edge | 进入深渊战役至少第 1 阶段 | 深渊 | 深渊 `highestClearedStage ≥ 1` | CH-11 | 信用 200；废料 ×25 |
| CH-13 | `ch4_abyss_beacon` | 高压航标 / Pressure Beacon | 恢复深渊航标（汇合完成） | 深渊 | 深渊航标已恢复 | CH-12 | 信用 280；合金板 ×4；`mat_nav_shard` ×2 |
| CH-14 | `ch4_line_online` | 港口产线 / Line Online | 建造任意一条自动化产线 | 工坊 | 任一 `ProductionLineInstance.built` | CH-13 | 信用 220；零件 ×10；维修包 ×2 |

与分叉/汇合一致：CH-11 强化「真分叉有代价」——只走一路打到锚点后，仍要补另一路才能稳航网；CH-12/13 对齐 `RegionCatalog` 的深渊 `prereqAny(矿脉|裂隙)`；CH-14 把流水线从侧栏变成主线沉。

#### 第 5 章完整主线（`CH-15`…`CH-18`）

| 编号 | questId | 中文 / 英文 | 描述 | 完成条件 | 依赖 | 关键奖励 |
| --- | --- | --- | --- | --- | --- | --- |
| CH-15 | `ch5_line_tier` | 产线升阶 / Line Tier Up | 任一已建产线升到 T2 | 任一产线 `tier ≥ 2` | CH-14 | 信用 250；残片 ×2；军粮 ×2 |
| CH-16 | `ch5_static_clear` | 静电清扫 / Static Sweep | 清剿静电场编队 | `flags.midStaticCleared`（通关 `enc_mid_static`） | CH-15 | 信用 280；废料 ×30；能量芯 ×4 |
| CH-17 | `ch5_module_push` | 舰装加压 / Module Push | 模块等级合计 ≥ 10 | `ShipModuleLevelSum ≥ 10` | CH-16 | 信用 300；废料 ×40；维修包 ×2 |
| CH-18 | `ch5_ration_prep` | 出航口粮 / Sortie Rations | 使用一份军粮叠出击准备 | `flags.midRationPrepped` | CH-17 | 信用 220；军粮 ×3；零件 ×6 |

#### 第 6 章完整主线（`CH-19`…`CH-22`）

| 编号 | questId | 中文 / 英文 | 描述 | 完成条件 | 依赖 | 关键奖励 |
| --- | --- | --- | --- | --- | --- | --- |
| CH-19 | `ch6_rare_stock` | 稀有囤积 / Rare Stockpile | 仓库航网残片 ≥ 5 | `mat_nav_shard ≥ 5` | CH-18 | 信用 350；合金板 ×6；维修包 ×2 |
| CH-20 | `ch6_overcharge_clear` | 过载编队 / Overcharge Pack | 击败过载编队 | `flags.midOverchargeCleared`（`enc_mid_overcharge`） | CH-19 | 信用 320；残片 ×2；废料 ×25 |
| CH-21 | `ch6_echo_scout` | 回声侦察 / Echo Scout | 清剿回声侦察编队 | `flags.midEchoCleared`（`enc_mid_echo`） | CH-20 | 信用 360；能量芯 ×8；军粮 ×2 |
| CH-22 | `ch6_second_signal` | 第二前沿信号 / Second Frontier Signal | 通关信号拦截 Boss | `flags.secondSignalHeard`（`enc_mid_signal`） | CH-21 | 信用 500；招募券 ×2；残片 ×3 |

完整任务必须：有前置依赖、有奖励、`validate_quests` 可达、不因 `chapterComplete` 卡死（`chapterComplete` 仅在**全部** Story Claim 后置位）。

#### 区域 / 分叉对照（第 3→4 章）

```text
外缘
  ├─ 矿脉 ─┐
  ├─ 护航 ──┼─→（护航可直达）锚点 ← CH-10
  └─ 裂隙 ─┴─→ 深渊 ← CH-12/13（汇合）
                 └─ 产线 ← CH-14
```

| 选择 | 第 3 章 | 第 4 章补课 |
| --- | --- | --- |
| 先裂隙 | CH-08 裂隙航标 → 深渊门 → 锚点 | CH-11 再修矿脉或护航 |
| 先护航 | CH-08 护航航标 → 可直达锚点 | CH-11 再修矿脉或裂隙；深渊仍建议补，否则 CH-12 受舰船门/前置卡住 |
| 先矿脉 | CH-08 矿脉航标 → 深渊门 → 锚点 | CH-11 再修护航或裂隙 |

---

## 2. 类型与编号

### 2.1 类型（V2）

| 类型码 | 名称 | 重复 | 说明 |
| --- | --- | --- | --- |
| `Main` | 主线 | 一次 | 唯一强制链；M-01～M-08 等可 `autoAccept`。显示编号 `M-nn`，内部 id 如 `m01_runaway` |
| `Production` | 生产 | 一次或可重复 | 制造 / 产线；分类标签依赖 `feat_crafting` |
| `Gathering` | 采集 | 一次或可重复 | 采集周期；G-01 出现前，任务页隐藏该分类 |
| `Exploration` | 探索 | 一次或可重复 | 远征环与兴趣点调查并入此类；标签依赖 `feat_explore` |
| `Npc` | NPC | 一次或可重复 | 委托 / 交易 / 角色相关；标签依赖 `feat_market` |

旧类型 `Onboarding` / `Story` / `Expedition` / `Loop` / `Ship` 已全部映射进上表（教学拆入各分类第一条，剧情留在主线，远征并入探索，循环改为可重复采集/生产，舰船门改为 NPC 或生产）。穷举映射见 [30](30-p1-quest-rework.md) §4.1。

### 2.2 编号规则

```text
M-nn    主线     m##_…
P-nn    生产     p##_…
G-nn    采集     g##_…
E-nn    探索     e##_…
N-nn    NPC      n##_…
```

旧编号（仍出现在下文对照表与 `legacyIds` 中）：

```text
OB-nn          教学          ob_*
CH-nn          剧情          ch1_* / ch*
EX-{node}-Rn   远征第 n 环   ex_{node}_r{n}
LP-{kind}-{node} 循环        lp_{kind}_{node}
SH-nn          舰船          sh_*
```

`node`：`outer` / `mining` / `rift` / `abyss` / `convoy` / `anchor`。

### 2.3 状态机（V2，一次型与可重复共用骨架）

`Hidden` → `Available`（trigger 为真）→ `Active`（玩家接取，或 `autoAccept`）→ `Completable`（goal 为真）→ `Claimed`。

- 完成条件必须可观测（GF-Cond 表达式读世界状态或计数），禁止「只点领取」。
- Claim 发奖；满仓进 Pending Loot（与 `14` 一致）。领奖前复核 goal，并处理 `turnIn`。
- Hidden→Available 一旦发生不回退（含可消耗条件的 `goalVolatile` 任务除外，见 [30](30-p1-quest-rework.md) §2.4）。
- 可重复任务领奖后 `claimCount++`、计数清零，状态回到 Hidden，再按 trigger 评估（P1 冷却为 0）。旧「最多 2 条循环 Active」限制取消。
- 每类可见 Available 最多 3 条，其余为队列提示「还有 N 项」。主线链式 trigger 保证同一时刻通常只有 1 条可接。

### 2.4 迁移与防双份奖励

| 规则 | 行为 |
| --- | --- |
| 旧档升级 | `QuestSaveMigrator` 把 `quest_v1` 迁到 `quest_v2`（幂等）；首次把 `quests.json` 备份为 `quests.json.v1.bak` |
| 合并任务 | 两两合并的旧任务，奖励条目带 `sourceLegacyId`，迁移本身不发奖，避免重复发放 |
| 外部旧 ID | `LegacyQuestBridge` 回写 FeatureUnlock / 头像框 / 成长等仍在读取的旧任务 ID 与旗标 |
| 对照表中的「镜像教学」 | 已收进 V2 主线/分类门控与 `unlockEffects`；下文旧表仍按当时写法保留，便于对照 |

---

以下 §3–§9 保留 **v1 旧编号与内容对照**（流程、奖励口径、章节节奏）。实现与奖励数值以 `Quests.json` 和 [30](30-p1-quest-rework.md) §3 为准；主线骨架以 [30](30-p1-quest-rework.md) §3.0 为准。

## 3. 总依赖（主脊骨，旧编号）

```text
CH-00 序章
  → CH-01 招募科尔
    → CH-02 编队（镜像 OB-01）
      → CH-03 外缘清理（镜像 OB-02）
        → CH-04 扫描矿脉
          → CH-05 无人矿场
            → CH-06 挂机采集（镜像 OB-03）
              → CH-07 制造维修（镜像 OB-04）
                → OB-05 星港（可与 CH-07 并行，仅依赖 OB-04）
                → CH-08 选择航线（真分叉：矿/护/裂任一航标）
                  → CH-09 远征补给
                    → CH-10 边境锚点
                      → CH-11 另一条航线
                        → CH-12 深渊边界
                          → CH-13 高压航标
                            → CH-14 港口产线
                              → CH-15 产线升阶
                                → CH-16 静电清扫
                                  → CH-17 舰装加压
                                    → CH-18 出航口粮
                                      → CH-19 稀有囤积
                                        → CH-20 过载编队
                                          → CH-21 回声侦察
                                            → CH-22 第二前沿信号

外缘 EX-R1..R3 在 CH-03 之后可推进（不阻塞矿脉剧情）
矿脉 EX-R1..R3 在 CH-05 之后可推进
裂隙 / 护航 EX-R1 在 CH-07 后可并行（真分叉）
深渊 EX-R1：dependsOnAny(矿脉 R3 | 裂隙 R3)
锚点 EX-R1：dependsOnAny(深渊 R3 | 护航 R3)
SH-01..04 插在对应区域门之前（见 §7）
LP-* 在对应节点 R2（挂机解锁）之后可接
```

硬门（区域进入）以 `RegionCatalog` 为准：**外缘后矿脉 / 护航 / 裂隙并行**；深渊汇合；锚点汇合。见 `13` §4.3。

---

## 4. 系统教学 `onboarding_v1`（5）

链 id：`onboarding_v1`。同时最多 1 个 Active。实现：`OnboardingCatalog` / `OnboardingService`。  
**状态：已落地。**

| 编号 | stepId | 类型 | 中文 / 英文 | 描述 | 目标屏 | 触发 | 完成条件 | 依赖 | 奖励 | 状态 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| OB-01 | `ob_formation` | Onboarding | 编成首支队伍 / Form a Deck | 向任意已解锁卡组放入至少 1 名角色 | Formation | 新档；链启动 | 任一解锁卡组 `MemberCount >= 1` | — | 信用点 +50 | 已落地 |
| OB-02 | `ob_first_battle` | Onboarding | 完成首场区域战 / First Battle | 从探索发起**挑战**并获胜 | Explore | Claim OB-01 | 任意区域挑战胜利 1 次；**挂机 AutoCombat 不算** | OB-01 | `mat_scrap` ×10 Q2 | 已落地 |
| OB-03 | `ob_gather` | Onboarding | 开始采集 / Start Gathering | 派出卡组采集，或拿到采集产物 | Explore | Claim OB-02 | 曾启动 `Gather` **或**仓库含任意采集产出 ≥1 | OB-02 | `mat_iron_ore` ×6 Q2 | 已落地 |
| OB-04 | `ob_craft` | Onboarding | 完成一次制造 / Craft Once | 工坊成功开始一次配方 | Crafting | Claim OB-03 | `craftedOnce`（Debug 改数量不算） | OB-03 | `con_repair_kit` ×1 Q2 | 已落地 |
| OB-05 | `ob_npc_shop` | Onboarding | 星港购或售 / Visit Starport | NPC 商店完成一次买或卖 | Market | Claim OB-04 | `shopTradedOnce`；纯打开商店不算 | OB-04 | 信用点 +100 | 已落地 |

链完成后：Missions 显示「新手航线完成」。其后**必须**继续给具体目标（远征环 / 循环 / 剧情），禁止只留「继续探索」。

---

## 5. 剧情主链 `chapter_v1`（19）

链 id：`chapter_v1`。实现：`QuestCatalog`（CH-00…CH-10 首圈；CH-11…CH-14 第 4 章；CH-15…CH-18 第 5 章；CH-19…CH-22 第 6 章）。

### 5.1 Wave A（已落地）

| 编号 | stepId | 类型 | 中文 / 英文 | 描述 | 目标屏 | 触发 | 完成条件 | 依赖 | 镜像教学 | 奖励 | 对话 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| CH-00 | `ch1_prologue` | Story | 失控的返航 / Runaway Return | 击退清扫无人机，外缘港临时停靠 | Battle | 新档首次进 Nexus | `flags.prologueWon`（`enc_prologue_sweep`） | — | — | 信用点 +120；`con_recruit_ticket` ×1 | `ch1_wake` / `ch1_prologue_clear` |
| CH-01 | `ch1_recruit_cole` | Story | 失效的人员信标 / Failed Personnel Beacon | 紧急招募；首次必得科尔 | Recruit | Claim CH-00 | 拥有 Cole **或** `emergencyRecruitDone` | CH-00 | — | 信用点 +80 | `ch1_mita_recruit` |
| CH-02 | `ch1_formation` | Story | 拼凑出的舰队 / Patchwork Fleet | 阿斯拉前排、科尔后排、战术 ≠ Balanced | Formation | Claim CH-01 | `formationReady` 或 `MeetsFormationLayout` | CH-01 | `ob_formation` | 信用点 +100 | `ch1_asra_formation` |
| CH-03 | `ch1_outer_cleanup` | Story | 外缘港清理令 / Outer Haven Cleanup | 赢得外缘带**挑战**（非挂机） | Explore | Claim CH-02 | `outerCleanupWon` 或 `sec01_outer_belt` 至少 1 阶段已清 | CH-02 | `ob_first_battle` | 信用点 +150；`mat_scrap` ×15；`mat_repair_parts` ×3 Q2 | 战后 `StrategyComparePopup` |
| CH-04 | `ch1_scan_signal` | Story | 熵雾中的周期信号 / Periodic Signal | 探测矿脉支线至至少 Fogged/Located | Explore | Claim CH-03 | `miningSignalScanned` 或 `body_mining_spur` ≥ Fogged | CH-03 | — | 信用点 +80 | `ch1_sernia_signal` |
| CH-05 | `ch1_mining_spur` | Story | 无人矿场 / Abandoned Mine | 清剿矿脉支线至少第 1 阶段 | Explore | Claim CH-04 | `miningSpurWon` 或矿脉 `highestClearedStage >= 1` | CH-04 | — | 信用点 +200；`mat_iron_ore` ×20；`mat_scrap` ×10 Q2 | `ch1_magki_armor` |

序章遭遇 `enc_prologue_sweep` 不写入常规区域 clear。科尔保底：`gacha.json` → `starterColeGranted`。

### 5.2 Wave B / C（已接 `QuestCatalog`；下文保留契约说明）

| 编号 | stepId | 类型 | 中文 / 英文 | 描述 | 目标屏 | 触发 | 完成条件 | 依赖 | 镜像教学 | 奖励 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| CH-06 | `ch1_idle_gather` | Story | 让机器替我们工作 / Let Machines Work | 在已解锁采集的节点挂机至少一个完整周期 | Explore | Claim CH-05 且外缘或矿脉阶段 ≥2 | 采集结算成功 ≥1；建议引导 15s / 2min 节奏 | CH-05 | `ob_gather` | 信用点 +80；`mat_iron_ore` ×8；`mat_repair_parts` ×2 Q2 |
| CH-07 | `ch1_hull_leak` | Story | 舰体仍在漏气 / Hull Still Leaking | 制造 1 个维修包并理解材料缺口 | Crafting | Claim CH-06 | `craftedOnce` 且仓库曾持有 `con_repair_kit` | CH-06 | `ob_craft` | 信用点 +100；`con_repair_kit` ×1 Q2 |
| CH-08 | `ch1_two_routes` | Story | 选择航线 / Pick a Spur | 恢复任一中段航标：矿脉 / 护航 / 裂隙 | Explore | Claim CH-07 | 任一中段航标已恢复 | CH-07 | — | 信用点 +120；`mat_energy_cell` ×4 Q2 |
| CH-09 | `ch1_expedition_prep` | Story | 为远征准备补给 / Prep the Push | 库存维修包 ≥3 或货舱升到 1 级，领取一次挂机待领，并星港交易一次 | Crafting / Ship / Market | Claim CH-08 | `pendingLootClaimed` 且（`con_repair_kit` ≥3 **或** `mod_cargo` ≥1）且 `shopTradedOnce` | CH-08 | `ob_npc_shop` | 信用点 +150；`mat_scrap` ×20；`mat_alloy_plate` ×2 Q2 |
| CH-10 | `ch1_open_the_lock` | Story | 你打开了一道锁 / You Opened a Lock | 击败边境锚点 Boss，恢复航标 | Explore | 中段航标或对应 EX-R3 已完成 | `sec01_frontier_boss` 末阶段胜利 / 航标恢复 | CH-09 | — | 信用点 +400；`con_recruit_ticket` ×2 |

`CH-08` 是**真分叉**（与 `RegionCatalog` / 远征 `dependsOnAny` 一致）。`routeChoice` 记录玩家实际恢复的中段，供追踪器优先显示；不能绕过舰船门。第 4–6 章契约见 §1.2。

---

## 6. 多环远征 `EX-*`（18）

每战斗节点 **3 环**，难度随 `NodeCampaignCatalog` 推荐战力递增。  
环与阶段绑定（1-based `highestClearedStage`）：

| 环 | 完成条件 | 通常对应阶段 | 解锁玩法 |
| --- | --- | --- | --- |
| R1 | `highestClearedStage >= GatherIdleMinStage`（多阶段节点 = 2） | 第 2 阶段 | 采集挂机 |
| R2 | `highestClearedStage >= CombatIdleMinStage`（= 3） | 第 3 阶段 | 战斗挂机 |
| R3 | 航标恢复 / 末阶段 Boss 胜利 | 末阶段（6–8） | 满效率驻留；相邻节点可 Located |

**触发：** 该 `regionId` 可挑战（可见且舰船门通过，或已在推进中）且上一环已 Claim（R1 无环前置）。  
**依赖（节点间）：** 矿脉 R1 依赖外缘至少可挑战；其后按区域前置。舰船门见 §7。

奖励为任务 Claim 包；阶段首次掉落仍走 `RewardCatalog` 战斗结算，**不要**把整区 FirstClear 提前发进 R1。

| 编号 | questId | 节点 | 环 | 中文 | 描述 | 完成条件 | 依赖 | 奖励（Claim） | 推荐战力带 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| EX-outer-R1 | `ex_outer_r1` | 外缘港 | 1 | 残骸中的采集权 | 打到可采集 | 外缘阶段 ≥2 | CH-03 或外缘可挑战 | 信用点 +40；`mat_iron_ore` ×8 Q2 | 80–90 |
| EX-outer-R2 | `ex_outer_r2` | 外缘港 | 2 | 航道驻留 | 解锁战斗挂机 | 外缘阶段 ≥3 | R1 | 信用点 +50；`mat_scrap` ×12 Q2 | 100 |
| EX-outer-R3 | `ex_outer_r3` | 外缘港 | 3 | 修复外缘航标 | 击败劫掠旗舰 | 外缘末阶段 / 航标恢复 | R2 | 信用点 +120；`con_recruit_ticket` ×1 | 160 |
| EX-mining-R1 | `ex_mining_r1` | 矿脉支线 | 1 | 矿口采集权 | 打到可采集 | 矿脉阶段 ≥2 | CH-05 或矿脉可挑战 | 信用点 +50；`mat_iron_ore` ×10 Q2 | 120–135 |
| EX-mining-R2 | `ex_mining_r2` | 矿脉支线 | 2 | 矿道驻留 | 解锁战斗挂机 | 矿脉阶段 ≥3 | R1 | 信用点 +60；`mat_scrap` ×16 Q2 | 150 |
| EX-mining-R3 | `ex_mining_r3` | 矿脉支线 | 3 | 修复矿脉航标 | 击败矿核巨兽 | 矿脉航标恢复 | R2 | 信用点 +160；能源/矿类材料 ×12 Q2 | 230 |
| EX-rift-R1 | `ex_rift_r1` | 量子裂隙 | 1 | 雾中采集权 | 打到可采集 | 裂隙阶段 ≥2 | 矿脉航标恢复 + 舰船门（裂隙） | 信用点 +70；`mat_energy_cell` ×6 Q2 | 200–220 |
| EX-rift-R2 | `ex_rift_r2` | 量子裂隙 | 2 | 裂隙驻留 | 解锁战斗挂机 | 裂隙阶段 ≥3 | R1 | 信用点 +80；`mat_energy_cell` ×8 Q2 | 245 |
| EX-rift-R3 | `ex_rift_r3` | 量子裂隙 | 3 | 修复裂隙航标 | 击败裂隙之心 | 裂隙航标恢复 | R2 | 信用点 +200；扫描/相位材料 ×8 Q2 | 390 |
| EX-abyss-R1 | `ex_abyss_r1` | 深渊边界 | 1 | 边界废料权 | 打到可采集 | 深渊阶段 ≥2 | 裂隙航标恢复 + 舰船门 | 信用点 +80；`mat_scrap` ×20 Q2 | 260–285 |
| EX-abyss-R2 | `ex_abyss_r2` | 深渊边界 | 2 | 深渊驻留 | 解锁战斗挂机 | 深渊阶段 ≥3 | R1 | 信用点 +90；`con_repair_kit` ×2 Q2 | 310 |
| EX-abyss-R3 | `ex_abyss_r3` | 深渊边界 | 3 | 修复深渊航标 | 击败深渊冠冕 | 深渊航标恢复 | R2 | 信用点 +240；穿甲/抗熵材料 ×8 Q2 | 480 |
| EX-convoy-R1 | `ex_convoy_r1` | 护航航道 | 1 | 航道采集权 | 打到可采集 | 护航阶段 ≥2 | 外缘航标恢复 + 护航舰船门 | 信用点 +90；`mat_biofiber` ×8 Q2 | 170–185 |
| EX-convoy-R2 | `ex_convoy_r2` | 护航航道 | 2 | 护航驻留 | 解锁战斗挂机 | 护航阶段 ≥3 | R1 | 信用点 +100；信用点额外 +40 | 200 |
| EX-convoy-R3 | `ex_convoy_r3` | 护航航道 | 3 | 修复护航航标 | 击败私掠旗舰 | 护航航标恢复 | R2 | 信用点 +280；`con_recruit_ticket` ×1 | 280 |
| EX-anchor-R1 | `ex_anchor_r1` | 边境锚点 | 1 | 锚点外围 | 打开复合开场 | 锚点阶段 ≥2 | 护航航标恢复 + 舰船门 | 信用点 +100；混合材料包 | 400–425 |
| EX-anchor-R2 | `ex_anchor_r2` | 边境锚点 | 2 | 锚点驻留 | 解锁战斗挂机 | 锚点阶段 ≥3 | R1 | 信用点 +120；`con_repair_kit` ×3 Q2 | 455 |
| EX-anchor-R3 | `ex_anchor_r3` | 边境锚点 | 3 | 重启边境锚点 | 击败边境主权舰 | 锚点航标恢复 | R2 | 与 CH-10 镜像：若 CH-10 未 Claim，本环 Ready 时剧情亦可 Ready；**只发远征包**（信用点 +200 + 废料 ×30 Q2），首领大奖走 CH-10 | 650 |

阶段中文名以 `NodeCampaignCatalog` 为准（外缘 6 / 矿脉 6 / 护航 7 / 裂隙 8 / 深渊 8 / 锚点 8）。R1–R2 不要求打完中间所有阶段，但推荐战力按当前 Next Stage。

---

## 7. 舰船门 `SH-*`（4）

层层递增。触发：下一区域已在星图可见（邻接已恢复航标），但 `ShipGaps` 非空。完成：对应模块等级满足 `RegionCatalog` 门（`13` §5.1）。

| 编号 | questId | 中文 | 描述 | 触发 | 完成条件 | 依赖 | 奖励 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| SH-01 | `sh_range_cargo` | 把航程钉住 | 升级航程与货舱，进入矿脉 | 矿脉可见且门失败 | Range≥1 且 Cargo≥1 | CH-04 或外缘航标 | 信用点 +40 |
| SH-02 | `sh_rift_gate` | 抗住相位干扰 | 为量子裂隙补齐能源/熵/扫描等门 | 裂隙可见且门失败 | 满足裂隙 Gate 全项 | 矿脉航标 | 信用点 +80；`mat_energy_cell` ×4 Q2 |
| SH-03 | `sh_abyss_gate` | 加固船体 | 为深渊补齐船体/熵/货舱 | 深渊可见且门失败 | 满足深渊 Gate | 裂隙航标 | 信用点 +100；`con_repair_kit` ×2 Q2 |
| SH-04 | `sh_anchor_gate` | 全谱适航 | 锚点全部门槛 | 锚点可见且门失败 | 满足锚点 Gate（Lv/Range/Energy/Hull/Entropy/Cargo/Scan/Life） | 护航航标 | 信用点 +150 |

舰船升级材料来自循环任务与远征，不在 SH 包里发够升满的量。门失败时 Explore 弹窗跳转舰船舱（现有 `NexusDialog`）与 SH Active 并存。

---

## 8. 循环任务 `LP-*`（13 条模板，可重复）

**规则：** 同一模板、同一节点内难度一致（次数、推荐战力、失败不升级）。换节点只换 `regionId` / 产出物。  
**触发：** 该节点 R2 已 Claim（战斗挂机已开）；采集类循环在 R1 Claim 后即可。  
**完成：** 计数达到 N 后 Ready；Claim 发奖并**清零计数**，模板可再 Active。  
**并发：** 全局最多 2 条 Loop Active；同 `kind`+`node` 不能叠两份。

N 默认：**战斗挂机 3 周期**、**采集 3 周期**、**商店 1 次买卖**、**维修包 1 次制造**。不随重复次数增加 N（难度一致）。

| 编号 | questId | kind | 节点 | 中文 | 完成条件 | 奖励（每次 Claim） |
| --- | --- | --- | --- | --- | --- | --- |
| LP-farm-outer | `lp_farm_outer` | farm | 外缘 | 清扫残骸 | 该节点 AutoCombat 胜利 ×3 | 信用点 +30；`mat_scrap` ×8 Q2 |
| LP-gather-outer | `lp_gather_outer` | gather | 外缘 | 外缘铁矿 | `node_outer_iron` 结算 ×3 | `mat_iron_ore` ×9 Q2 |
| LP-farm-mining | `lp_farm_mining` | farm | 矿脉 | 矿脉清扫 | AutoCombat 胜利 ×3 | 信用点 +40；`mat_scrap` ×10 Q2 |
| LP-gather-mining | `lp_gather_mining` | gather | 矿脉 | 双采值班 | 矿脉任一采集节点结算 ×3 | 该节点产出 ×9 Q2 |
| LP-farm-rift | `lp_farm_rift` | farm | 裂隙 | 裂隙残响 | AutoCombat 胜利 ×3 | 信用点 +55；`mat_energy_cell` ×4 Q2 |
| LP-gather-rift | `lp_gather_rift` | gather | 裂隙 | 雾中取能 | `node_rift_energy` 结算 ×3 | `mat_energy_cell` ×6 Q2 |
| LP-farm-abyss | `lp_farm_abyss` | farm | 深渊 | 深渊漂流 | AutoCombat 胜利 ×3 | 信用点 +70；`mat_scrap` ×14 Q2 |
| LP-gather-abyss | `lp_gather_abyss` | gather | 深渊 | 高压废料 | `node_abyss_scrap` 结算 ×3 | `mat_scrap` ×15 Q2 |
| LP-farm-convoy | `lp_farm_convoy` | farm | 护航 | 护航清扫 | AutoCombat 胜利 ×3 | 信用点 +80；信用点额外 +20 |
| LP-gather-convoy | `lp_gather_convoy` | gather | 护航 | 生物纤维 | `node_convoy_bio` 结算 ×3 | `mat_biofiber` ×8 Q2 |
| LP-farm-anchor | `lp_farm_anchor` | farm | 锚点 | 锚点残骸带 | Boss 战后 AutoCombat 胜利 ×3 | 信用点 +90；`mat_scrap` ×16 Q2 |
| LP-shop | `lp_shop_restock` | shop | — | 星港补给 | NPC `TryBuy` 或 `TrySell` 成功 ×1 | 信用点 +25 |
| LP-craft-repair | `lp_craft_repair` | craft | — | 补齐维修包 | 成功制造 `con_repair_kit` ×1 | `mat_scrap` ×6 Q2（材料循环，不发成品） |

`LP-shop` 触发：OB-05 已 Claim。`LP-craft-repair` 触发：OB-04 已 Claim。锚点无采集循环（与 `17` Boss 区无采集一致）。

循环任务**不是**日常重置日历；MVP 无日界。玩家可一直刷到材料够升舰船/进阶。

---

## 9. 数量核对

权威目录：**仅** `Assets/Resources/Scripts/Quest/Domain/QuestCatalog.cs`（`QuestCatalog.Build()`）。  
`ChapterQuestCatalog` / `OnboardingCatalog` 是兼容投影，**不得**再维护第二份奖励表。  
`quests.json` 是玩家存档，不是任务目录。

| 类型 | 条数 | 落地（代码） |
| --- | ---: | --- |
| Onboarding | 5 | 5（`QuestType.Onboarding` + `QuestRules`） |
| Story | 11 + 12 | `CH-00`…`CH-10`；midgame `CH-11`…`CH-22`（第 4–6 完整） |
| Expedition | 18 | 18（阶段/航标完成条件已接线） |
| Ship | 4 | 4（舰船门检已接线） |
| Loop | 13 | 13（可重复计数 + Claim） |
| **合计** | **59** | Catalog 目标 **59**（实现见 midgame 冲刺） |

与玩法内容对齐：43 个战斗阶段由远征环 + 剧情拐点覆盖，不需要 43 条独立剧情。循环任务把挂机时间变成可追踪目标，撑满首圈与中后期刷取。

---

## 10. 追踪器、任务页与舰桥

数据源统一为 `IQuestBoard`（`QuestServiceV2`）。已去掉任务页 / 舰桥的「一键领取」，也去掉强制主目标。

| 表面 | 行为 |
| --- | --- |
| 任务追踪器 | 右侧抽屉最多 **3** 行，来自 `GetTracked()`。玩家在任务卡上「追踪 / 取消追踪」；已满时拒绝并提示（当前英文硬编码，见状态表待修） |
| 任务页 | 五分类标签，固定顺序：主线 · 生产 · 采集 · 探索 · NPC。未解锁分类**隐藏**（生产 `feat_crafting`、NPC `feat_market`、探索 `feat_explore`、采集在 G-01 出现前隐藏）。分类内顺序：可领 → 进行中 → 前 3 条可接 → 「还有 N 项」→ 已领 |
| 任务卡按钮 | 可接 →「接取」；进行中 →「前往」或「出击 / 开始序章」（`launchEncounter` / `startPrologue`）；可领 →「领取」。追踪钮在接取前为「接取后可追踪」 |
| 进度行 | 数值显示「当前 / N」（当前取 `min(lhs, N)`）；布尔行用 Lucide check / circle 与本地化显示名，不露出原始条件键 |
| 舰桥 | 五个分类入口（红点、「可领 n」）+ 页内展开列表（不跳转任务页）+ 只读「当前主线」卡。舰队槽为单行前排/后排布局。入口锁定样式读 `QuestCategoryView.Visible`（与任务页 `feat_*` 尚未完全对齐，见状态表） |
| 星图 | 追踪任务按 `QuestPin`（body / poi / region）打标；同一节点多条追踪只画一个标记 |

已 Claim 的一次型任务不再显示「前往」。可重复任务领奖后回到 Hidden，trigger 再满足时重新可接。

---

## 11. 实现备注

| 项 | 说明 |
| --- | --- |
| 目录单源 | 定义与奖励只写 `Assets/Resources/Data/Quests.json`；契约见 [30](30-p1-quest-rework.md)。旧 `QuestCatalog.cs` / 章节/教学 Catalog 仅投影或供迁移 |
| 存档 | 运行时 `quests_v2.json`（schema `quest_v2`）；首次迁移备份 `quests.json.v1.bak`。更早的 `onboarding.json` / `chapter_quests.json` 仍可由迁移器读取 |
| 条件引擎 | 自研 GF-Cond（`Quest/Domain/Cond`），不引入 NCalc 运行时 |
| 远征环 | 完成条件读区域阶段与航标等世界状态；勿把 43 阶段逐条写成主线。探索类承接原 EX 环 |
| 可重复 | 计数在 V2 `QuestRecord` 中；领奖后清零并回到 Hidden；采集/挂机结算处 bump |
| 出击 | `action.type = launchEncounter` 的任务卡直接进入指定遭遇（修复旧 CH-16 等游离 `enc_mid_*` 无入口） |
| 非目标（P2） | 日周常日历、阵营声望、独立 NPC 模型、Yarn 对白、星域内层随机化、Online 市场任务、第二星域传送（主线末段仅叙事信号）。2026-11-19 决议：P2 先不动 |

---

## 12. 修订规则

1. 在 V2 中增删任务 id / 改 trigger 或 goal / 改主线骨架 → 升本文 **主版本**，并同步 [30](30-p1-quest-rework.md) 与 `Quests.json`；若波及首章分镜或星域教学，改 `17` 或 `24` 对应段落。  
2. 只改默认数量或文案 → 次版本。  
3. 区域阶段名、推荐战力以 `NodeCampaignCatalog` 与 `17` 为准；任务层只引用阶段索引或遭遇 id。  
4. 实现状态只写 [PRODUCT-STATUS.md](PRODUCT-STATUS.md)，本文与 [30](30-p1-quest-rework.md) 保持契约。
