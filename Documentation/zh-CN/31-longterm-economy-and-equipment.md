# 31 · 长期留存、经济与装备设计（已批准规格 v1.0）

> 日期：2026-12-10　状态：**已批准规格 v1.0**（Yi 2026-12-10 对 12 个问题作出决定，见 §10；实现按 §11 路线图分阶段进行）  
> 规则文档拆分：实现各阶段时再把对应规则同步进 14/15/16/19/27/29。
> 回答 Yi 12-10 提出的第 1、5、6、8、10 条。第 2、3、4、7、9 条是实现类修改，另走 Token Manager。
> 本文所有「现状」都来自代码与数据（2026-12-10 工作区）；与 §10 决策冲突的旧表述已删除。技术约束：仅 uGUI，不引入大型框架，只用 MIT/BSD/Apache 许可的库。

---

## 0. 结论摘要

1. **成长没有决策点。** 经验全自动流入，而且能级突破实际被绕过：`ProgressionRules.ApplyCombatXp` 用的上限是 100 级，不是能级上限；`CardEntity.EnsureProgressionDefaults` 发现等级超过能级上限时会**自动**升能级。结果是「废料 + 信用」的突破成本形同虚设（F→S 总计 660 废料 + 1,220 信用，玩家可以一分不花）。
2. **经验曲线前快后断崖。** 挂机战斗每 45 秒给 18 点（每名上阵成员每小时 1,440 点）。Lv10 只要约 3.1 小时，Lv20 约 13 小时，Lv35 约 49 小时；但 Lv41→42 一级要 41,000 点，是上一级 6,000 点的 **6.8 倍**（公式在 40 级处跳档）。离线上限最高 24 小时、收益 100%，离线上限满 24 小时时，一次离线就能把新卡从 1 级拉到约 26 级。
3. **装备数值存在感太低。** 武器只加 4–5 点攻击（品质系数 0.85–1.25），而卡牌每升 1 级就 +5 攻击；到 Lv10，装备只占攻击的约 8%，Lv50 不到 2%。全游戏只有 8 件装备，不能升级。
4. **资源和物品太少，也没有区域差异。** 目前 30 个物品定义（9 原料/精炼、6 中间件、3 消耗品、8 装备、4 设施组件），13 个配方，3 条产线，6 个采集点，1 个星域。每个存档的资源分布完全一样，文档 23 §5.2 设计的「主优势 / 次优势 / 缺口」还没实现，所以没有交易动机。
5. **后期没有消耗口。** 75 个任务一共发 10,170 信用；信用的主要去处只有突破（1,220）、星港买货和舰船/产线升级，物资满了只能卖店。
6. **卡牌升级不涨属性（bug，正在另修）。** 修好后，Lv10 期望战力约为 Lv1 的 5 倍（27 号文档：Asra 251→1,295）。所以必须**先修 bug，再调曲线**，否则按坏数据调出来的节奏会全部失真。

**已批准的经验曲线**：XP_to_next(L) = 50 × L^1.4 × 1.032^L（取整到 10），同时**强制能级上限**（溢出经验按原设计储存）。按「每天约 10 小时有效挂机 + 高级区域经验倍率」估算：第 1 天约 Lv10–15，第 1 周约 Lv30，第 1 个月约 Lv50–55，满级约 8 个月。

---

## 1. 现状盘点（代码真相）

| 系统 | 现状 | 出处 |
| --- | --- | --- |
| 物品 | 30 个定义：原料 6（废料、铁矿、晶砂、菌毯、能量芯、生物纤维）+ 精炼 3（合金板、维修零件、航网残片）+ 中间件 6 + 消耗品 3（维修包、军粮、招募券）+ 装备 8 + 设施组件 4 | `ItemCatalog.cs` |
| 品质 | Q1–Q5（显示 F/D/C/B/S），装备加成 ×0.85–×1.25 | `EconomyEnums.cs`、`EquipmentCombatRules.cs` |
| 配方 / 产线 | 13 个配方，三条链（金属→复合装甲 / 能源→脉冲步枪、等离子刃 / 合成→合成斗篷）；3 条自动产线 | `RecipeCatalog.cs`、`ProductionLineCatalog.cs` |
| 采集 | 6 个节点，每个区域一种产物；周期 30 秒 | `GatherNodeCatalog.cs` |
| 世界 | 1 个星域（第七前沿）6 个区域 43 个阶段；`WorldConstants` 里已经预留 7 个星域 id（mining_belt / relic_reach / entropy_fault / trade_relay / inner_ring / astral_core） | `RegionCatalog.cs`、`WorldEnums.cs` |
| 商店 | 1 个 NPC 商店（星港商人）11 个货架，回收价 40%，固定价 | `NpcShops.json` |
| 玩家市场 | 只在 Online 模式规划（16 号文档有手续费 2%/1%、价格带 0.2–5× VWAP 的契约），Solo 没有 | 16 号文档 |
| 任务 | 75 个任务，奖励只有信用和物品（合计 10,170 信用；废料 340、能量芯 80、铁矿 67 …），不发经验 | `Quests.json` |
| 角色 | 40 名可抽角色（`CharacterName`，36 名有设定 + Batch3 4 名暂拟），稀有度 `CharacterTier` = E / D / C / B / A / S / SS；Luna 是主界面看板娘，不是卡 | `CharacterSkillController.cs`、`CardDataManager.cs` |
| 成长 | 三层经验：舰长（≤99）、战斗（≤100，受能级上限 F10/E20/D35/C50/B70/A90/S100）、职业（≤60）；能级突破消耗废料 + 信用 | `ProgressionRules.cs`、`ProgressionCatalog.cs` |
| 外观 | 只有头像框（`AvatarFrameCatalog`），没有角色时装 | `Cosmetics/Domain` |

---

## 2. 经验速度实测（第 10 条）

### 2.1 当前产出

| 来源 | 每次经验 | 速率 | 备注 |
| --- | ---: | ---: | --- |
| 挂机战斗（在线 / 离线） | 18 / 每 45 秒 | **1,440/小时/人** | 上阵成员每人全额（不是平分），倒下的成员 80%；不管胜负都给 |
| 主线挑战 | 80 / 场 | — | 43 个阶段全打完一共 3,440，约够升到 Lv9 |
| 危险采集（风险 ≥2） | 6 / 周期 | 约 720/小时 | |
| 离线时空闲卡 | 挂机经验的 10% | 约 144/小时 | 只在离线结算时给；在线时空闲卡拿不到 |
| 舰长经验 | 战斗 40、挂机 12/周期、采集 10/周期 | 挂机约 960/小时 | |
| 离线上限 | 基础 2 小时，舰船、货舱、舰长等级加成，最高 24 小时 | 收益系数恒为 100% | `OfflineRules.YieldRatio` 永远返回 1 |

### 2.2 当前曲线：升级所需时间（单支队伍持续挂机战斗）

| 目标等级 | 累计经验 | 挂机小时 | 只靠离线空闲 10% |
| ---: | ---: | ---: | ---: |
| 5 | 1,000 | 0.7 | 7 |
| 10 | 4,500 | 3.1 | 31 |
| 20 | 19,000 | 13.2 | 132 |
| 35 | 70,000 | 48.6 | 486 |
| 41 | 103,000 | 71.5 | — |
| 42 | 144,000 | 100.0（这一级就要 28.5 小时） | — |
| 50 | 508,000 | 353 | — |
| 70 | 1,698,000 | 1,179 | — |
| 100 | 4,233,000 | 2,940 | — |

### 2.3 判断

- **前 40 级太快**：每天 10 小时有效挂机，第 1 天 Lv13，第 2 天 Lv20，第 5 天 Lv35，第 7 天 Lv40。主线内容推荐战力最高约 480（锚点 R3），远低于 Lv10 单卡期望战力 1,250–1,640。属性 bug 修好以后，玩家会在第 1 天就把全部现有内容碾过去。
- **41 级断崖**：公式在 40 级以上从「200×(L−20)+2000」跳到「L×1000」，单级所需经验 ×6.8，体验上是突然卡死，不是平滑变慢。
- **能级上限没生效**：上限本来应该在 F10 / E20 / D35 处卡住，逼玩家去攒突破材料。现在等级会直接冲过去并自动升能级，突破这个资源出口完全失效。
- **离线太宽松**：24 小时、100% 收益，加上空闲卡也有 10%，「上线做决策」的价值很低。

**结论：需要重新设计。** 不只是把数字调慢，而是把「时间」换成「时间 + 决策 + 资源」。

### 2.4 新曲线（已批准）

公式：**XP_to_next(L) = round10(50 × L^1.4 × 1.032^L)**。平滑，没有跳档。能级上限强制生效，溢出经验存入 `storedCombatXp`，突破后再释放（这是代码注释里原本的设计）。

速率：挂机经验 = 18 × **区域经验倍率**（外缘 1.0 / 矿脉 1.3 / 护航 1.6 / 裂隙 2.0 / 深渊 2.5 / 锚点 3.0，新星域 3.5–6.0），让推图本身变成提速手段。离线经验 0–8 小时 100%，8 小时以后 50%（资源产出不变）。

节奏估算：第 1 天 6 小时有效，之后每天 10 小时；倍率随进度从 1.2 提到 1.8 / 2.5 / 3.5 / 5.0。

| 等级 | 能级上限 | 本级所需（新） | 累计（新） | 约第几天（新） | 本级所需（旧） | 累计（旧） |
| ---: | --- | ---: | ---: | ---: | ---: | ---: |
| 5 | F | 390 | 840 | 0.1 | 400 | 1,000 |
| 10 | F 上限 | 1,440 | 5,710 | 0.6 | 900 | 4,500 |
| 15 | E | 3,130 | 17,690 | 1.4 | 1,400 | 10,500 |
| 20 | E 上限 | 5,610 | 40,410 | 2.7 | 1,900 | 19,000 |
| 30 | D | 13,900 | 137,850 | 6.6 | 3,800 | 48,000 |
| 35 | D 上限 | 20,330 | 225,900 | 9.1 | 4,800 | 70,000 |
| 42 | C | 32,940 | 415,920 | 14.4 | **41,000** | 144,000 |
| 50 | C 上限 | 54,390 | 770,200 | 24.3 | 49,000 | 508,000 |
| 60 | B | 96,660 | 1,529,570 | 41 | 59,000 | 1,053,000 |
| 70 | B 上限 | 164,910 | 2,845,240 | 67 | 69,000 | 1,698,000 |
| 90 | A 上限 | 442,190 | 8,648,990 | 155 | 89,000 | 3,288,000 |
| 100 | S | 703,310 | 14,414,800 | 235 | 99,000 | 4,233,000 |

**目标节奏**

| 时间点 | 主力卡 | 体验目标 |
| --- | --- | --- |
| 第 1 天 | Lv10–15，第一次突破 F→E | 打通外缘、矿脉；第一件蓝装；解锁第 2 支队伍做采集 |
| 第 1 周 | Lv30 左右，D 级 | 第七前沿主线通关；第一个时装；开始第二星域；第一次 NPC 跨区交易 |
| 第 1 月 | Lv50–55，C→B 突破 | 3–4 个星域；第一把 ★3 武器；产线 T2；开始做「账户科研」长期消耗 |
| 3 个月以上 | Lv70–90 | A 级突破材料必须跨星域交易，市场成为主要玩法之一 |

**与属性 bug 的关系**：卡牌升级后属性不变化的 bug 另修；d863f8d 已提交修复（能级突破乘 `RankAttrMultiplier`，并补了 `CardUpgradeStatsTests`，含升级后属性变化的测试）。曲线和区域倍率在第 1 阶段用真实面板战力跑一遍 `EncounterBattleSim` 校准后锁数。建议加一个 EditMode 测试：升 1 级后面板攻击 / 生命必须变化，防止回归。

---

## 3. 玩法缺陷与长期留存（第 1 条）

### 3.1 当前循环的主要缺陷

| # | 缺陷 | 证据 | 影响 |
| --- | --- | --- | --- |
| 1 | 成长没有选择 | 经验平均流入；突破被绕过；空闲卡也自动涨经验 | 玩家不需要决定「培养谁」 |
| 2 | 派遣决策太浅 | 队伍只有挂机战斗 / 采集 / 制造三种行动，收益是固定的，没有机会成本 | 设好以后就不用再管 |
| 3 | 世界单一 | 1 个星域，每个存档完全相同 | 探索没有惊喜，也不需要交易 |
| 4 | 物品深度不足 | 30 个物品，装备不能升级，8 件装备只差几点数值 | 刷图没有目标 |
| 5 | 经济只有入口 | 信用和物资几乎只进不出 | 中期通胀，后期没事可做 |
| 6 | 内容消耗太快 | 43 个阶段 + 75 个任务，按当前经验速度约 1 周吃完 | 留存断崖 |
| 7 | 挂机暂停风险（需核实） | `farmWear` 每个周期 +1，到 10 暂停；代码里没找到重置的地方 | 在线挂机打 10 轮（约 7.5 分钟）以后可能会永久暂停 |

### 3.2 留存框架：三条成长线 × 三个节奏

| | 每天（5–15 分钟） | 每周 | 每月 / 赛季 |
| --- | --- | --- | --- |
| **角色线** | 收离线、选一个角色喂「战斗记录芯片」 | 能级突破（跨区材料） | S 级突破、时装收集 |
| **装备线** | 刷图掉装 / 图纸碎片 | 武器进阶（解锁新 NPC） | ★5 武器、套装共鸣 |
| **经济线** | 调整舰队派遣、领 NPC 委托 | 跨星域跑商、产线升级 | 账户科研、星域前哨建设 |

### 3.3 舰队派遣：让每支队伍都是一次取舍

现在 2 个卡组槽，最多 6 个。每支队伍同一时间只能做一件事：

| 行动 | 产出 | 消耗 / 风险 | 适合谁 |
| --- | --- | --- | --- |
| 挂机战斗 | 战斗经验（含武器经验）、废料、装备 / 图纸碎片掉落 | 耐久磨损、维修包 | 培养主力 |
| 地表采集（现有） | 本区原料，职业经验（采集） | 低 | 采集天赋高的角色（Magki 等） |
| **深层采矿（新）** | T2/T3 稀有矿、少量宝石；周期更长 | 需要钻具；风险 ≥2 时有遭遇战 | 战斗 + 采集都过得去的队伍 |
| 制造 / 产线（现有） | 中间件、装备 | 原料 | Asra（制造 ×1.25） |
| **跑商（新）** | 把 A 星域特产运到 B 星域按差价卖；商会声望 | 货舱容量、航行时间、被拦截（战斗） | Mira / Mia（后勤 ×1.30）、Cole（导航 ×1.30） |
| **勘探（新）** | 星域探索度、POI、秘境入口、图纸 | 扫描能量 | Sernia（扫描 ×1.35） |

培养资源的取舍：

- 挂机战斗之外额外产出 **战斗记录芯片**（`con_combat_log_s/m/l`，+500 / 3,000 / 20,000 经验），可以手动喂给任意角色。这把「平均分配的被动经验」变成「玩家决定把加速给谁」。
- **取消在线和离线时空闲卡的 10% 经验**，改为「后备训练」：需要占用一个卡组槽做「训练」行动，给后备成员 30% 经验。（决策 3 已批准）
- 突破材料按能级分档，每一档都要不同星域的特产，逼玩家在「先给谁突破」上做选择。

### 3.4 探索（对齐 20 / 21 / 23 号文档）

- 星域探索度 0–100%（21 号文档 §6）：分段解锁采集点、商人、秘境和图纸。超过 100% 进入事件池。
- 勘探行动产出「星图数据」，用来解锁新星域航线（替代现在一次性的 60 信用星图费）。
- 每个星域 3–5 个 POI：遗迹（图纸）、残骸（装备 / 时装）、异常（稀有资源）、商站（新 NPC）。

---

## 4. 星域特产与存档随机分布

### 4.1 七个星域的特产（使用已经预留的 id）

| 星域 id | 中文（暂拟） | 主题 | T1 特产 | T2–T3 稀有 | 主要敌对势力 |
| --- | --- | --- | --- | --- | --- |
| sector_frontier_vii | 第七前沿（已有） | 起点 | 铁矿、废料、晶砂、菌毯、能量芯、生物纤维 | 航网残片 | 混合 |
| sector_mining_belt | 矿带 | 重工业 | 钛矿、钴矿 | 重晶石、钨芯 | 矿业公会叛军 |
| sector_relic_reach | 遗迹带 | 断航前遗址 | 遗迹废件、古代电路 | 古代部件、航网符片 | 遗迹守卫机械 |
| sector_entropy_fault | 熵雾断层 | 高熵危险区 | 熵雾凝胶、相位尘 | 相位晶体、暗物质尘 | 异变体 |
| sector_trade_relay | 贸易中继 | 商盟枢纽 | 香料藻、合成蛋白 | 稀土、奢侈品（只能交易） | 海盗 |
| sector_inner_ring | 内环 | 恒星异常 | 等离子体、太阳盐 | 高密度能源、星核碎片 | 卫队叛军 |
| sector_astral_core | 星核 | 终局 | — | 奇点物质、航网核心碎片 | 航网残灵 |

### 4.2 每个存档的随机偏置（实现 23 号文档 §5.2）

新开存档时，用存档种子（`UniverseSeedUtil`）为第 2–7 个星域分别抽一个修正：

- 1 个**主优势**星域：特产 +40%
- 1 个**次优势**：+20%
- 1 个**缺口**：−25%
- 1 种**本档缺失**的 T3 稀有资源：本档只能低效合成（×0.3），或者交易获得

规则：主线必需的资源至少有三种获得方式（本地低效生产 / 探索特定星域 / 交易）；新手区（第七前沿）不随机，保证每个存档都能独立推进主线。

设计目的：每个玩家都有短板，「缺什么」各不相同，这样 NPC 跨区贸易和玩家市场才有需求。

---

## 5. 资源与物品扩展目录

### 5.1 分层

| 层 | `ResourceTier` | 数量（现有 → 规格） | 说明 |
| --- | --- | --- | --- |
| T1 原料 | Raw | 6 → 18 | 每个星域 2–3 种特产 |
| T2 精炼 | Refined | 5 → 14 | 每种原料一条精炼路线 |
| T3 组件 | Component | 3 → 12 | 武器 / 护甲 / 饰品 / 舰装共用 |
| T4 高阶材料（新） | 新增 Advanced | 0 → 8 | 进阶材料，跨星域合成 |
| T5 遗物（新） | 新增 Relic | 0 → 5 | 只能 Boss / 秘境 / 交易获得 |
| 消耗品 | Gear | 3 → 12 | 经验芯片、战斗增益、采集增益、离线延长 |
| 装备 | Equipment | 8 → 4 槽 × 每槽 6–8 系 × 7 稀有度 | 见第 8 节 |
| 图纸（新） | ItemCategory 新增 Blueprint | 0 → 每件可制造装备 1 张 | 学会后永久；S/SS 图纸限次数 |
| 时装（新） | ItemCategory 新增 Outfit | 0 → 42（第一季） | 见第 7 节 |
| 货币 / 代币 | — | 信用 → 信用 + 绑定信用 + 商会声望 | 16 号文档已预留 `credits_bound` |

### 5.2 新增物品清单（id 暂拟）

| id | 中文 | 层 | 来源 | 主要用途 |
| --- | --- | --- | --- | --- |
| mat_titanium_ore | 钛矿 | T1 | 矿带采集 | 钛合金 |
| mat_cobalt_ore | 钴矿 | T1 | 矿带深层采矿 | 电池芯、磁轨 |
| mat_relic_scrap | 遗迹废件 | T1 | 遗迹带挂机 | 古代电路 |
| mat_ancient_circuit | 古代电路 | T1 | 遗迹带勘探 | 航网符片 |
| mat_entropy_gel | 熵雾凝胶 | T1 | 断层采集 | 相位晶体 |
| mat_phase_dust | 相位尘 | T1 | 断层挂机 | 冰 / 相位武器 |
| mat_spice_algae | 香料藻 | T1 | 中继采集 | 军粮升级、奢侈品 |
| mat_synth_protein | 合成蛋白 | T1 | 中继产线 | 药剂、口粮 |
| mat_plasma | 等离子体 | T1 | 内环采集 | 等离子武器 |
| mat_solar_salt | 太阳盐 | T1 | 内环采集 | 高密度能源 |
| int_titanium_alloy | 钛合金 | T2 | 冶炼 | 护甲 T2 |
| int_cobalt_cell | 钴电池芯 | T2 | 能源线 | 武器 T2、舰装 |
| int_phase_crystal | 相位晶体 | T2/T3 | 断层精炼 | 冰系武器、进阶 |
| int_rare_earth | 稀土 | T2 | 中继（只能交易 / 低效合成） | 饰品、瞄具 |
| int_rail_coil | 磁轨线圈 | T3 | 钴芯 + 反应线圈 | 磁轨步枪 |
| int_phase_lens | 相位透镜 | T3 | 相位晶体 + 稀土 | 瞄具、法杖 |
| int_servo_joint | 伺服关节 | T3 | 钛合金 + 纳米丝 | 动力甲、机械臂 |
| int_bio_gel_pack | 生物凝胶包 | T3 | 合成蛋白 + 合成网 | 药剂、医疗饰品 |
| adv_tungsten_core | 钨芯 | T4 | 深层采矿稀有掉落 | 武器 ★3 进阶 |
| adv_mesh_sigil | 航网符片 | T4 | 古代电路 + 航网残片 | 武器 ★4、能级 A |
| adv_dark_dust | 暗物质尘 | T4 | 断层精英 | 武器 ★4 |
| adv_star_core | 星核碎片 | T4 | 内环 Boss | 能级 S |
| relic_singularity | 奇点物质 | T5 | 星核秘境 | 武器 ★5、SS 时装 |
| relic_grid_heart | 航网核心碎片 | T5 | 星核 Boss | 终局舰装 |
| con_combat_log_s/m/l | 战斗记录芯片 小/中/大 | 消耗品 | 挂机战斗掉落、任务、商店 | 手动给角色 +500 / 3,000 / 20,000 经验 |
| con_weapon_calib | 武器校准包 | 消耗品 | 拆解、商店 | 给武器 +1,000 经验 |
| con_gather_stim | 采集兴奋剂 | 消耗品 | 药剂师产线 | 采集周期 −20%，持续 1 小时 |
| con_offline_beacon | 离线信标 | 消耗品 | 周常 | 本次离线上限 +4 小时 |
| con_outfit_voucher | 裁缝券 | 代币 | 周常、活动 | 裁缝 NPC 购买时装 |
| frag_bp_* | 图纸碎片 | 碎片 | 挂机掉落 | 集齐 10 片合成图纸 |

### 5.3 占位图标规范（Placeholder）

- 路径：`Assets/Resources/Images/Placeholder/<iconKey>.png`，64×64（`PlaceholderIconRules.StandardSize`）。
- iconKey = 物品的 `icon` 字段，沿用现有前缀：`res_*`（原料 / 精炼 / 组件 / 高阶）、`eq_*`（装备，按「系」共用一张，例如 `eq_rifle`）、`fac_*`、`con_*`，新增 `bp_*`（图纸）、`adv_*`、`relic_*`、`outfit_<角色>`、`frag_*`；找不到时回退到 `item_generic`。
- 稀有度用叠加角标 `tier_E … tier_SS`（`TierBadgeKey` 已有），品质用边框色，不为每个稀有度单独画图标。
- 生成方式：做一个可复用的 Editor 工具，比如菜单「GF/Generate Placeholder Icons」。按物品类别给底色，层级用形状区分（T1 圆形 / T2 方形 / T3 六边形 / T4 菱形 / T5 星形），中间写 2 个字的缩写。这样新增物品时重跑即可。`ItemIconShareRules` 检查继续生效；装备按「系」共用图标的写进 `AllowedSharedIcons`。

---

## 6. 合成与升级路径（配方树）

### 6.1 武器主链（示例：步枪系）

```
铁矿 ×3 + 废料 → 精炼锭 ──┐
晶砂 ×3 + 能量芯 → 充能核心 ×2 + 废料 ×2 → 反应线圈 ──┬→ [图纸] 脉冲步枪 (E–B)
铁矿 ×2 + 废料 ×2 → 合金板 ────────────────────────┘
钴矿 → 钴电池芯 ×2 + 反应线圈 → 磁轨线圈 ──┬→ [图纸] 磁轨步枪 (C–A)
钛矿 → 钛合金 ×3 ──────────────────────────┘
相位晶体 + 稀土 → 相位透镜 + 磁轨线圈 + 钨芯 → [图纸·限 3 次] 相位狙击枪 (A–S)
```

### 6.2 各条链汇总

| 链 | T1 → T2 → T3 | 产出（装备） | 进阶材料 |
| --- | --- | --- | --- |
| 金属 / 护甲 | 铁矿 / 钛矿 → 精炼锭 / 钛合金 → 装甲框架 / 伺服关节 | 复合装甲 → 钛合金甲 → 动力甲 | 钨芯、航网符片 |
| 能源 / 射击武器 | 晶砂 / 钴矿 → 充能核心 / 钴电池芯 → 反应线圈 / 磁轨线圈 | 脉冲步枪 → 磁轨步枪 → 相位狙击枪 | 钨芯、暗物质尘 |
| 等离子 / 近战武器 | 能量芯 / 等离子体 → 充能核心 → 反应线圈 | 等离子刃 → 熔岩斩刀 → 星焰长刃 | 星核碎片 |
| 合成 / 斗篷与饰品 | 菌毯 / 生物纤维 / 合成蛋白 → 合成网 → 纳米丝 / 生物凝胶包 | 合成斗篷 → 医疗背包 → 自适应披风 | 航网符片 |
| 相位 / 法器 | 熵雾凝胶 / 相位尘 → 相位晶体 → 相位透镜 | 冰晶法杖 → 相位棱镜 | 暗物质尘、奇点物质 |
| 工具 | 铁矿 / 钴矿 → 合金板 → 伺服关节 | 采集钻 → 深层钻机 → 量子钻头 | 钨芯 |

规则：
1. 每升一个装备档位，配方就跨一个星域（T2 装备要第二星域的原料），这样交易就有刚性需求。
2. 合成品质沿用现有的品质公式（15 号文档 §4.5）：品质决定稀有度掷骰权重，不直接等于稀有度。
3. 拆解（`DismantleRules` 已有）：返还 40% 原料 + 「强化核心」，用来升级武器。

---

## 7. 交易体系

### 7.1 NPC 市场（Solo + Online 都有）

- **动态价格**：价格 = 基础价 × 星域系数 × clamp(1 + 0.5 × (目标库存 − 当前库存) / 目标库存, 0.6, 1.8)。玩家卖得越多价格越低，库存每小时向目标值回补 5%。
- **星域差价**：特产在产地按 0.7× 卖，在远端星域 1.3–1.6× 收，跑商因此有利可图。
- **回收**：基础回收价从固定 40% 改成动态 35–60%；每种物品每天有卖店上限（控制信用产出）。
- **商会声望**：分卫队、商盟、各星域商站，跑商和委托可以涨声望，声望解锁货架、折扣和进阶 NPC。
- **NPC 委托（Solo 版的「玩家市场」）**：每天 3 个、每周 1 个大委托。「求购 X × 数量」，溢价 20–50% 并附带声望 / 裁缝券 / 图纸碎片。这在离线单机下也能制造需求，又不需要伪造全服市场（16 号文档已经否决了 LocalMock）。

### 7.2 玩家市场（Online，沿用 16 号文档契约并补充）

| 项 | 16 号文档已有 | 补充设计 |
| --- | --- | --- |
| 手续费 | 卖方 2% / 买方 1% | 另加上架费 1%（不退），用来压低刷单 |
| 价格带 | 0.2–5× 24 小时 VWAP | 新物品没有历史价格时用 NPC 动态价作锚 |
| 交易所 | 单一订单簿 | **每个星域一个交易所**，跨星域交割要占货舱、花航行时间 |
| 买单 | 有 | 加「委托买单」：可以挂长期求购 |
| 可交易范围 | 资源、卡牌 | 加未使用的时装道具、未绑定的装备、图纸（S/SS 限次图纸）；已使用 / 已强化的物品绑定 |
| 新手保护 | 等级 <5 只能挂 5 单 | 保留 |

### 7.3 防通胀：消耗口清单

| 消耗口 | 消耗什么 | 节奏 |
| --- | --- | --- |
| 能级突破（强制生效） | 跨星域特产、T4 材料、信用 | 每 1–4 周 |
| 武器升级 / 进阶 | 强化核心、进阶材料、信用 | 持续 |
| 装备耐久 / 维修（已有） | 维修包 | 持续 |
| 产线 / 舰船升级（已有） | 大量 T1/T2 + 航网残片 | 每周 |
| **账户科研（新）** | 大量 T2/T3，长期成长树（全队 +% 属性、离线上限、派遣槽） | 无上限的后期出口 |
| **星域前哨建设（新）** | 大量 T1 + 信用，在星域建前哨提高采集或贸易 | 每月 |
| 时装购买 | 信用 + 裁缝券 | 每周轮换 |
| 交易税 / 上架费 | 信用 | 每笔交易 |
| 图纸限次 | S/SS 图纸用完就没了 | 持续需求 |

入口控制：任务信用固定；卖店有每天上限；离线 8 小时以后经验减半；精英 / Boss 的 T4/T5 掉落每天有上限。

---

## 8. 武器装备系统（第 8 条）

### 8.1 槽位与稀有度

- 槽位：沿用 `EquipSlot` 的武器 / 护甲 / 饰品 / 工具（工具只影响采集 / 采矿，不进战斗）。时装是单独的外观槽，不占装备槽。
- 稀有度：**复用 `CharacterTier` 的 E / D / C / B / A / S / SS**，和角色卡同一套颜色与角标。品质 Q1–Q5 只作为制造的品质系数保留。
- 职业亲和：武器分系（步枪 / 刃 / 法器 / 药剂发射器 / 重锤 / 机械臂），职业对口的系额外 +10% 武器属性（刺客→刃，术士→法器 …）。

### 8.2 获取途径

| 途径 | 规则 |
| --- | --- |
| 掉落 | 挂机战斗每个周期 1.5% 掉装备（E–C）、5% 掉图纸碎片；精英 B–A；Boss 首通保底 A，之后有概率 S |
| 任务 | 主线关键节点给固定装备（每章 1 件，B 起步）；周常给图纸 |
| NPC 商店 | 星港商人卖 E–D 成品；进阶解锁的专精 NPC 卖 C–A 图纸和进阶材料 |
| 工业制造 | **必须有图纸**；图纸来自碎片合成、任务、NPC、交易；用制造品质掷稀有度 |

### 8.3 升级：和卡牌一样被动获取经验

- 装备的卡牌获得战斗经验 X 时（已经乘过上阵分成 / 倒下 80%），**武器得到 X × 1.0，护甲和饰品得到 X × 0.6**。主动战斗和挂机都一样，走同一个 `ProgressionService.ApplyCombat` 入口。
- 武器经验曲线 = 卡牌曲线 × 0.5（同一公式）。
- 等级上限由进阶星级决定：★0 10 / ★1 20 / ★2 35 / ★3 50 / ★4 70 / ★5 90（和能级上限对齐）。满了以后经验储存，进阶后释放。
- 加速：消耗 `con_weapon_calib` 或拆解得到的强化核心。

### 8.4 进阶：特定材料 + 货币，并解锁 NPC

| 进阶 | 材料（以步枪系为例） | 信用 | 解锁的 NPC（暂拟） | NPC 提供 |
| --- | --- | ---: | --- | --- |
| ★0→★1 | 反应线圈 ×2、合金板 ×5 | 300 | 星港武器匠「铆钉」 | E–C 图纸、校准包 |
| ★1→★2 | 钴电池芯 ×4、钛合金 ×4 | 1,200 | 矿带改装师「钴爪」 | 磁轨系图纸 |
| ★2→★3 | 磁轨线圈 ×2、钨芯 ×1 | 4,000 | 遗迹铭刻师「符刻者」 | 航网符片兑换 |
| ★3→★4 | 航网符片 ×2、暗物质尘 ×2 | 12,000 | 断层相位工匠 | A 级图纸（限次） |
| ★4→★5 | 星核碎片 ×2、奇点物质 ×1 | 40,000 | 星核大师匠 | S 级图纸、套装共鸣 |

每个 NPC 只要有任意一件武器首次达到对应星级就永久解锁（账户级），同时开一条专属任务线。

### 8.5 属性公式

```
装备属性 = 基础值[系, 槽]
         × 稀有度系数[E 1.00, D 1.15, C 1.30, B 1.50, A 1.75, S 2.05, SS 2.40]
         × 品质系数 (0.75 + 0.1 × Q)           // 沿用 QualityScale，Q1 0.85 … Q5 1.25
         × (1 + 0.05 × (等级 − 1))
         × (1 + 0.12 × 星级)
         × (职业对口 ? 1.10 : 1.00)
```

参考基础值（E、Lv1、★0、Q2）：武器攻击 6；护甲防御 6、生命 40；饰品命中 / 闪避 / 暴击 0.02；工具采集周期 −8%。

**平衡目标**：装备总贡献 ≈ 卡牌面板的 15%（第 1 周）→ 25%（第 1 月）→ 30–35%（后期）。示例：Lv50 卡牌基础攻击 255；一把 A 稀有度、Q3、Lv50、★3、职业对口的武器 ≈ 6 × 1.75 × 1.05 × 3.45 × 1.36 × 1.10 ≈ 57 攻击，约占 22%。

### 8.6 数据结构

```json
// ItemDef 扩展（静态定义）
{
  "itemDefId": "eq_rail_rifle",
  "category": "Equipment",
  "equipSlot": "Weapon",
  "weaponClass": "rifle",
  "archetypeAffinity": ["Assassin", "Mechanician"],
  "baseStats": { "attack": 6, "accuracy": 0.01 },
  "rarityRange": ["TierC", "TierA"],
  "blueprintId": "bp_rail_rifle",
  "ascensionTableId": "asc_rifle",
  "baseMaxDurability": 100,
  "icon": "eq_rifle"
}
// 装备实例（存档，InventoryStack 扩展）
{
  "instanceId": "eqi_8f2c…",
  "itemDefId": "eq_rail_rifle",
  "rarity": "TierB",
  "quality": 3,
  "level": 18, "xp": 1240.0, "storedXp": 0.0,
  "ascension": 1,
  "durability": 82,
  "affixes": [ { "stat": "critical", "value": 0.02 } ],
  "bound": true,
  "equippedToCardId": "card_…"
}
// 进阶表
{ "ascensionTableId": "asc_rifle", "steps": [
  { "to": 1, "levelCap": 20, "items": [["int_reactor_coil", 2], ["mat_alloy_plate", 5]], "credits": 300, "unlockNpcId": "npc_rivet" }
]}
```

### 8.7 接入战斗模拟器

- `EquipmentCombatRules.ForCard`：从「按 defId 写死数值」改为读 `baseStats` + 上面的公式；`Bonuses` 增加 hp / critical / criticalDamage / speed / energyRate / damageReduction。
- `CombatPowerRules.Score` 用加上装备后的面板计算（27 号文档的统一战力公式不变）。
- `EncounterBattleSim.RecommendedPlayerPower` 加一张「各章节期望装备预算」表（第 1 章按 0 件装备校准，第 3 章按 B、★1 校准 …），胜率条（`WinRateBarRules`）自然会跟着变。
- `gf simulate_economy` 加装备掉落、进阶消耗和 NPC 动态价格，用来检查 30 天的资源进出。
- 新增 EditMode 测试：公式边界、进阶上限、经验分成、只有武器能拿 100% 经验。

---

## 9. 角色套装（第 5、6 条）

### 9.1 作为物品

- 新增 `ItemCategory.Outfit`。每个时装是一个道具 `outfit_<角色>_<季>`，**使用后**才在该角色上解锁（写入 `PlayerCosmeticState.unlockedOutfits`，参考 `AvatarFrameRules.IsUnlocked` 的做法）。
- 来源：任务（主线 / 角色支线）、星港裁缝 NPC（每周轮换，信用 + 裁缝券）、活动。未使用的道具可以在玩家市场交易，使用后绑定。
- 重复使用：同一个时装第二次使用时转成「时装星级 +1」（最多 +3，每级加成 +25%），或者分解成裁缝券。
- 稀有度：**复用 `CharacterTier`**（E–SS）。

### 9.2 加成规则

| 稀有度 | 专属加成（只对本角色生效） | 附加效果 |
| --- | --- | --- |
| E / D / C | 主属性 +1% / +2% / +3% | — |
| B | +4% | — |
| A | +6% | 小被动（例如首回合暴击 +5%） |
| S | +8% | 和技能主题有关的被动（燃烧 / 冰冻 / 眩晕强化） |
| SS | +10% | 被动 + 战斗立绘特效 |

另有账户级的「衣橱图鉴」：每解锁 1 个时装，全队生命 +0.1%（上限 +5%），作为长期收集目标。

数据结构：

```json
{
  "outfitId": "outfit_asra_s1",
  "itemDefId": "outfit_asra_s1",
  "characterName": "Asra",
  "rarity": "TierS",
  "nameZh": "焊火夜班·船坞工装",
  "bonus": [ { "stat": "attackPct", "value": 0.08 }, { "stat": "burnDamagePct", "value": 0.05 } ],
  "portraitKey": "Asra_outfit_s1",
  "promptRef": "Tools/gf-sdwebui/characters.json#outfit_asra_s1",
  "sources": ["quest:m_ch_end", "shop:npc_tailor"]
}
```

### 9.3 生成约定（保证后续一致）

- **不覆盖任何手绘立绘**：Asra、Sernia、Magki、Ibalon、Luna 的手绘图和 Tier*_Default 背景都不动。时装立绘另存为 `<PortraitKey>_outfit_<季>`；`config.card.protected` 名单保持不变。
- 配方：沿用 gf-sdwebui 的 `turnaround` profile（CharTurner 0.5 + OpenPose 正面在第 1 格、DPM++ 2M Karras、25 步、CFG 7、768×320 → Hires ×2、Clip skip 2）。负面词 = 全局负面词 + `negativeExtra` + 男性附加负面词（男性角色）+ `military uniform,dark blue jacket,`（压掉默认阵营制服）。
- 种子：按 outfit id 的 CRC32 固定（工具在没写 `seeds` 时本来就是这样派生的），重跑可复现。
- 写进 `characters.json` 时用 `"group": "outfit"`，id 就是 outfit id，`prompt` 字段写下面附录 A 里的完整正向提示词，这样所有参数都在仓库里留档。
- 模型：工具现在默认 AWPainting_V1.1fp16 + vae-ft-mse；Yi 的手绘原图多数用 animevae.pt；生成结束后要按 Yi 的规定把绘世切回 chosen-mix.ckpt + animevae.pt（`--restore-checkpoint`）。**决定（决策 9）**：时装出图和手绘一样，VAE 用 animevae.pt；每次生成结束后把绘世切回 chosen-mix.ckpt + animevae.pt。
- **设定与手绘冲突**：Magki（19 号文档写的是男性打手，手绘是红发、龙角、恶魔翼的女性）和 Ibalon（文档写的是吵闹的男性老兵，手绘是带黑猫的紫发猫耳小女孩）。提示词**以手绘外观为准**；**决定（决策 10）**：文档按手绘改，19 号文档已同步更新。

完整提示词表见附录 A（42 套，第一季每名角色 1 套）。

---

### 9.4 Luna · 露娜 角色卡（决策 11：做成可抽到的角色卡）

外观基准：手绘 `Luna.png` / `Luna2.png`——Q 版小女孩，深紫色短发，猫耳，呆毛，紫色眼睛，黑色连帽卫衣。手绘不覆盖；卡牌立绘直接复用手绘图。

| 项 | 设计 |
| --- | --- |
| CharacterName | `Luna`（新增枚举值） |
| 职业 / 阵营 | 刺客（Assassin）/ 边境卫队（星港向导） |
| 技能模板 | BurnStrike（与刺客 Cole 同一战斗逻辑；刺客索敌偏后排） |
| 定位 | 后排高速骚扰；身材小、动作快 |
| 一句话 | 星港里到处跑的猫耳向导，看起来像小孩，认路比导航仪还准。 |
| 背景（暂拟） | 露娜是星港里的向导，总穿着一件大得过分的猫耳卫衣，带着一本画满航线的小本子。断航以后她在星港的管线和货舱之间长大，谁要找路都会先问她。开拓舰长到来后，她自告奋勇上船带路。 |
| 角色权重 | `weight = 6`（与 Batch3 稀有池相同，不抬高前期抽卡期望） |
| 稀有度 | 与其他角色相同，按 `possibleTiers` 权重抽 E–SS：SS 10 / S 100 / A 500 / B 1000 / C 2000 / D 5000（同 Magki 表） |
| 属性 | 全体共用等级表 × 刺客乘子（HP 0.90 / ATK 1.15 / DEF 0.85 / SPD 1.20）；期望战力与 Cole 相同：Lv1/E 250，Lv5/B 677，Lv10/A 1,254 |
| 普攻 | 星尾爪击 / Star-tail Claw：后排两段伤害 + 燃烧 |
| 大招 | 猫耳闪燃 / Cat-ear Flare：随机最多 5 个目标一段特攻 + 燃烧 |
| 被动 | 竖耳警戒 / Pricked Ears：（预留）闪避小幅提升；当前模板被动为空实现 |
| 时装 | `outfit_luna_s1`「星港看板·猫耳卫衣」A 级：速度 +6%；首回合闪避 +5% |

---

## 10. 决策记录（2026-12-10，Yi 已拍板）

> 本文状态由「提案，待审阅」改为**已批准规格 v1.0**。实现按第 11 节路线图分阶段进行；数值在第 1 阶段用真实面板校准后锁定。

| # | 问题 | 决定 |
| ---: | --- | --- |
| 1 | 经验曲线 | **采用**新曲线 50 × L^1.4 × 1.032^L 和目标节奏（第 1 天 Lv10–15 / 第 1 周约 Lv30 / 第 1 月 Lv50–55 / 满级约 8 个月） |
| 2 | 能级上限 | **强制生效**；**不考虑老存档**，不做超上限存档的迁移 |
| 3 | 空闲卡经验 | **可以**：取消空闲卡 10% 经验，改为占用卡组槽的「训练」行动 |
| 4 | 离线 | **可以**：离线 8 小时以后经验减半（资源不减） |
| 5 | 存档随机偏置 | **可以**：每个存档随机主优势 / 次优势 / 缺口 / 缺失稀有资源 |
| 6 | Solo 交易 | **可以**：Solo 用 NPC 委托 + 动态价格 + 跑商；玩家市场只在 Online 做 |
| 7 | 装备经验 | **护甲和饰品也能升级**，拿 60% 经验；武器 100% |
| 8 | 时装加成 | **带属性加成**：本角色专属加成 + 账户衣橱图鉴加成 |
| 9 | 时装出图 | **和手绘一样用 animevae.pt**（checkpoint 沿用 gf-sdwebui turnaround 的 AWPainting_V1.1fp16）；每次生成结束后切回 chosen-mix.ckpt + animevae.pt |
| 10 | 设定冲突 | **文档按手绘改**：Magki、Ibalon 按手绘外观（女性）更新 19 号文档等 |
| 11 | Luna | **做成可抽到的角色卡**；卡牌设计见 §9.4，时装见附录 A |
| 12 | P2 范围 | **重新批准**原 P2（#9 阵营/NPC、#10 星域内层随机化），纳入路线图第 5–6 阶段 |

---

## 11. 分阶段实现路线图（可直接交给实现者，一次一个阶段）

通用要求（每个阶段都适用）：
- 仅 uGUI；不引入大型框架；只用 MIT/BSD/Apache 许可的库。
- 不关闭 Unity；Git 不推送、不切分支、不提交无关的 .meta / .plastic / .vscode 文件。
- 每个阶段结束时：`unity command script recompile` 无编译错误；`unity command test run --mode editor` 全部通过（原有测试不得变红）；只提交本阶段相关文件，用英文提交信息；回报一次（状态、提交号、验证结果、阻塞项）。
- 新文案走 `UiStrings`；新物品图标先用占位图（§5.3 规范）。
- 存档：新字段一律给默认值，旧存档能正常加载即可；**不做**超能级上限存档的迁移（决策 2）。

| 阶段 | 主题 | 依赖 |
| --- | --- | --- |
| 1 | 成长基础：新经验曲线、能级上限、训练行动、离线经验衰减 | 升级属性 bug（另修，已在 d863f8d 提交修复与测试） |
| 2 | 装备 v2（★0–★2）与图纸 | 1 |
| 3 | 时装物品、加成、Luna 角色卡 | 2 |
| 4 | 经济 v2：NPC 动态价、委托、跑商、经验芯片、占位图标工具 | 2 |
| 5 | 原 P2 回归 + 星域扩展：阵营/NPC、星域内层随机化、存档随机偏置、矿带与遗迹带、★3 | 3、4 |
| 6 | 后期与 Online：账户科研、星域前哨、★4–★5、Online 星域交易所 | 5 |

### 阶段 1 · 成长基础

**依赖**：卡牌升级后属性不变化的 bug 由另一位实现者处理；d863f8d 已提交 `CardUpgradeStatsTests`（含 `CombatLevelUp_RaisesAtkDefHpAndPower`、能级突破涨属性）。本阶段开始前先确认这些测试通过；若未通过，先报告阻塞，不自行改属性逻辑。

| 编号 | 工作项 | 验收标准 | 测试（EditMode） |
| --- | --- | --- | --- |
| 1.1 | 新经验曲线：`ProgressionRules.CombatExpToNext` 改为 round10(50 × L^1.4 × 1.032^L) | 曲线单调递增，41 级附近没有跳档；表中数值与 §2.4 一致（Lv10 累计 5,710，Lv50 累计 770,200，允许 ±1%） | `XpCurve_Monotonic_NoJumpAt41`、`XpCurve_CumulativeMatchesSpec` |
| 1.2 | 强制能级上限：`ApplyCombatXp` 的上限改为 `CombatCap(rank)`；到达上限后经验进入 `storedCombatXp`；删除 `EnsureProgressionDefaults` 里「等级超过能级上限就自动升能级」的逻辑；突破后 `DumpStoredCombatXp` 释放储存经验 | F 级卡最多 Lv10；继续战斗只增加储存经验；突破到 E 后储存经验按新曲线结算；职业经验同样受 `SkillCap(rank)` 限制 | `RankCap_StopsAtCombatCap`、`RankCap_StoresOverflow`、`Ascend_ReleasesStoredXp` |
| 1.3 | 区域经验倍率：挂机 / 主线战斗经验 × 区域倍率（外缘 1.0、矿脉 1.3、护航 1.6、裂隙 2.0、深渊 2.5、锚点 3.0） | 同一支队伍在锚点挂机 1 小时的经验 ≈ 外缘的 3 倍 | `RegionXpMultiplier_AppliesToFarmAndMain` |
| 1.4 | 取消空闲卡经验：移除离线结算里的 `GrantIdleCombat` 10% 经验（在线时空闲卡本来就没有经验） | 不在任何队伍里的卡，离线前后战斗经验不变 | `IdleCards_GetNoXp` |
| 1.5 | 训练行动：新增卡组行动 `Train`（占用一个已解锁卡组槽），把玩家选定的后备成员编入训练位，获得同时段挂机经验的 30%；训练位上限 = 该队伍编制人数 | 训练中的卡经验 = 挂机成员的 30%；同一张卡不能同时上阵和训练；停止训练后不再获得经验；UI 用 uGUI，文案走 UiStrings | `Train_Gives30Percent`、`Train_CardCannotBeInTwoDecks`、`Train_OfflineSettles` |
| 1.6 | 离线经验衰减：离线 0–8 小时经验 100%，超过 8 小时的部分 50%；资源产出不变；只作用于战斗 / 训练经验 | 离线 8 小时经验 = 8 × 在线每小时；离线 16 小时 = 12 × 在线每小时；离线 16 小时资源 = 16 × 每小时资源 | `OfflineXp_FullUntil8h`、`OfflineXp_HalfAfter8h`、`OfflineResources_Unaffected` |
| 1.7 | 核实挂机暂停：`farmWear` 每周期 +1，到 10 暂停，代码中未找到重置处 | 确认在线挂机是否会在约 10 个周期后永久暂停；若是，修复（例如领取收益或维修后重置）并写测试；若不是，在回报中说明重置路径 | `FarmWear_ResetsAfterService`（若需修复） |
| 1.8 | 校准：用修好的属性，跑 `EncounterBattleSim` 对比各区域推荐战力与目标节奏下的面板战力 | 输出一张「天数 → 主力等级 → 面板战力 → 对应区域推荐战力」表，写入回报；若第 1 天就能碾过第 3 章，只报告，不擅自改数 | — |

### 阶段 2 · 装备 v2（★0–★2）与图纸

| 编号 | 工作项 | 验收标准 | 测试 |
| --- | --- | --- | --- |
| 2.1 | 数据结构：ItemDef 扩展（weaponClass、archetypeAffinity、baseStats、rarityRange、blueprintId、ascensionTableId）；装备实例（instanceId、rarity、level、xp、storedXp、ascension、bound）；新增 `ItemCategory.Blueprint` | 旧存档装备读取后 rarity 默认 E、level 1、ascension 0，数值不下降 | `EquipInstance_LegacyDefaults` |
| 2.2 | 装备稀有度复用 `CharacterTier`（E–SS），UI 用现有 tier 颜色与角标 | 装备卡片显示 E–SS 角标，与角色卡一致 | `EquipRarity_UsesCharacterTier` |
| 2.3 | 属性公式按 §8.5 实现，`EquipmentCombatRules.ForCard` 改为数据驱动；Bonuses 增加生命、暴击、暴伤、速度、能量、减伤 | 现有 8 件装备在 E / Lv1 / ★0 下的加成与旧值接近（±20%），不出现断崖 | `EquipStats_FormulaBoundaries`、`EquipStats_LegacyGearParity` |
| 2.4 | 装备被动经验：卡牌获得战斗经验 X 时，武器 +X × 1.0，护甲和饰品 +X × 0.6；主动与挂机一致；工具不获得战斗经验 | 同一场战斗中武器经验 = 卡牌经验，护甲 = 60%；装备到达星级上限后经验储存 | `EquipXp_WeaponFull_ArmorAccessory60`、`EquipXp_StoredAtCap` |
| 2.5 | 图纸：制造装备必须先学会图纸；图纸碎片 ×10 合成图纸；掉落、任务、NPC 三种来源至少各 1 条 | 没有图纸时制造按钮不可用并提示；学会后永久可用 | `Blueprint_RequiredForCraft`、`Blueprint_FragmentCombine` |
| 2.6 | 进阶 ★0→★1、★1→★2：扣材料 + 信用，提高等级上限，首次达成解锁对应 NPC（铆钉、钴爪） | 材料不足时不扣任何东西；解锁的 NPC 出现在商店 / 任务列表 | `Ascend_ConsumesAndRaisesCap`、`Ascend_UnlocksNpcOnce` |
| 2.7 | 掉落：挂机每周期 1.5% 装备、5% 图纸碎片；精英 / Boss 按 §8.2 | 固定种子下掉落可复现 | `Drop_DeterministicBySeed` |
| 2.8 | 战斗模拟器：`CombatPowerRules.Score` 使用含装备面板；`EncounterBattleSim` 加各章节期望装备预算；胜率条随装备变化 | 装备 ★2 后同一遭遇胜率上升 | `Sim_EquipmentRaisesWinRate` |

### 阶段 3 · 时装与 Luna 角色卡

| 编号 | 工作项 | 验收标准 | 测试 |
| --- | --- | --- | --- |
| 3.1 | `ItemCategory.Outfit` 道具 `outfit_<角色>_<季>`，使用后解锁该角色的时装；重复使用 → 时装星级 +1（最多 +3）或分解成裁缝券 | 未使用时角色不能穿；使用后可在角色页切换 | `Outfit_UseUnlocks`、`Outfit_DuplicateRaisesStar` |
| 3.2 | 加成：本角色专属加成按稀有度（§9.2）；账户衣橱图鉴每个时装全队生命 +0.1%，上限 5% | 穿上 S 时装后本角色主属性 +8%；其他角色只吃图鉴加成 | `Outfit_CharacterBonus`、`Outfit_CollectionBonusCap` |
| 3.3 | 来源：任务奖励、星港裁缝 NPC（每周轮换） | 任务奖励弹窗和详情页能显示时装道具 | `Outfit_Sources` |
| 3.4 | Luna 角色卡：新增 `CharacterName.Luna`，按 §9.4 的职业、模板、稀有度权重、技能实现；抽卡池加入 Luna | Luna 可抽到、可编队、战斗技能生效；手绘 Luna.png / Luna2.png 不被覆盖 | `Luna_InGachaPool`、`Luna_SkillsApplyTemplate`、`ProtectedArt_Unchanged` |
| 3.5 | 美术：按附录 A 用 AWPainting_V1.1fp16 + animevae.pt 出第一批（Asra、Magki、Sernia、Ibalon、Luna、Cole），另存为 `<PortraitKey>_outfit_s1`，不覆盖手绘和 Tier*_Default；结束后切回 chosen-mix.ckpt + animevae.pt | 受保护文件哈希不变；绘世最终模型为 chosen-mix.ckpt + animevae.pt | — |

### 阶段 4 · 经济 v2

| 编号 | 工作项 | 验收标准 | 测试 |
| --- | --- | --- | --- |
| 4.1 | NPC 动态价格（§7.1 公式），库存每小时回补 5% | 连续卖出同一种物品，单价逐步下降但不低于 0.6× | `NpcPrice_FallsWithSupply`、`NpcPrice_Restocks` |
| 4.2 | 商会声望与每日卖店上限 | 达到上限后当天不能再卖给 NPC | `SellCap_PerDay` |
| 4.3 | NPC 委托：每天 3 个、每周 1 个大委托 | 每日 UTC 刷新；交付后发信用 + 声望 + 奖励 | `Commission_DailyRefresh` |
| 4.4 | 跑商行动：A 星域买特产，运到 B 星域卖 | 货舱容量限制；被拦截时进入战斗 | `TradeRun_CargoLimit` |
| 4.5 | 战斗记录芯片（小 / 中 / 大）和武器校准包 | 使用后给指定角色 / 装备加经验，受各自上限约束 | `XpChip_AppliesToChosenCard` |
| 4.6 | 新派遣行动：深层采矿、勘探（跑商见 4.4） | 每支队伍同一时间只有一个行动 | `Dispatch_OneActionPerDeck` |
| 4.7 | 占位图标生成工具（Editor 菜单，可重跑） | 新物品都有占位图标，`ItemIconShareRules` 无意外共用 | `Icons_NoUnexpectedShare` |

### 阶段 5 · 原 P2 回归 + 星域扩展

| 编号 | 工作项 | 验收标准 | 测试 |
| --- | --- | --- | --- |
| 5.1 | 原 P2 #9：阵营 / NPC（21 号文档） | 按 21 号文档验收清单 | 对应 EditMode 测试 |
| 5.2 | 原 P2 #10：星域内层随机化（23 号文档） | `gf validate_map` 通过 | `Universe_SeedDeterministic` |
| 5.3 | 存档随机偏置（§4.2）：主优势 +40%、次优势 +20%、缺口 −25%、1 种缺失 T3 | 同一存档每次加载结果一致；第七前沿不随机；主线所需资源至少三种获取方式 | `Bias_DeterministicPerSave`、`Bias_StarterSectorUnchanged`、`Bias_MainlineObtainable` |
| 5.4 | 矿带、遗迹带两个新星域及其特产、采集点、敌人 | 能航行、采集、挂机 | `Sector_NewSectorsReachable` |
| 5.5 | 新原料 / 配方树（§5–6），装备 ★2→★3 进阶与铭刻师 NPC | 按配方树可做出 T2 装备 | `Recipe_T2ChainCraftable` |

### 阶段 6 · 后期与 Online

| 编号 | 工作项 | 验收标准 | 测试 |
| --- | --- | --- | --- |
| 6.1 | 账户科研、星域前哨（消耗口） | 可重复投入，收益递减 | `Research_DiminishingReturns` |
| 6.2 | 进阶 ★4–★5 与对应 NPC | 同 2.6 | 同 2.6 |
| 6.3 | Online 玩家市场：每个星域一个交易所，跨星域交割 | 沿用 16 号文档契约 + §7.2；Solo 隐藏 | `Market_SoloHidden` |

---

## 附录 A：第一季时装提示词（42 套）

正向提示词按 `turnaround` profile 拼好，可以直接贴进 WebUI 或写进 `characters.json` 的 `prompt` 字段。负向提示词按性别分两套：

- 女性 / 无性别：

```text
NSFW,blurry,low quality,lowres,worstquality,watermark,bad hands,missing fingers,fused fingers,extra legs,bad feet,(fat:1.2),mecha,giant robot,skull,background objects,scenery,gradient background,dark background,military uniform,dark blue jacket,
```

- 男性（额外加 maleNegative）：

```text
NSFW,blurry,low quality,lowres,worstquality,watermark,bad hands,missing fingers,fused fingers,extra legs,bad feet,(fat:1.2),mecha,giant robot,skull,background objects,scenery,gradient background,dark background,(1girl:1.3),(female:1.3),breasts,long eyelashes,feminine,makeup,lipstick,military uniform,dark blue jacket,
```

### A.1 总表

| outfit id | 角色 | 阵营 / 职业 | 时装名 | 概念 | 稀有度 | 来源 | 加成 | 外观基准 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `outfit_asra_s1` | 阿斯拉 Asra（手绘） | 边境卫队 / 机械师 | 焊火夜班·船坞工装 | 断航夜困在船坞时的维护站工装，焊枪改喷火器 | S | 主线 M-章末 + 星港裁缝（限购 1） | 攻击 +8%；燃烧伤害 +5% | 手绘 01-Asra（asra_repro infotext） |
| `outfit_magki_s1` | 玛吉 Magki（手绘） | 裂隙商盟 / 异变体 | 龙裔契约·矿坑重拳 | 矿脉契约劳工 + 熵雾异化，商盟打手的重装拳套 | S | 矿脉支线故事任务 | 生命 +8%；眩晕命中 +3% | 手绘 02-Magki（image (58).png infotext） |
| `outfit_sernia_s1` | 瑟妮娅 Sernia（手绘） | 裂隙商盟 / 术士 | 相位白夜·占卜礼服 | 量子裂隙边缘的商盟占卜者，冰晶术式长袍 | S | 量子裂隙故事任务 | 攻击 +8%；冰冻持续 +0.3 回合 | 手绘 03-Sernia（image (58).png infotext） |
| `outfit_ibalon_s1` | 伊巴隆 Ibalon（手绘） | 边境卫队 / 战士 | 猫与舰桥·卫队见习服 | 带着黑猫的卫队小见习兵，舰桥值勤服 | S | 舰桥日常任务链 + 星港裁缝 | 防御 +8%；受击能量 +5% | 手绘 04-Ibalon（Ibalon (1).png infotext + 立绘目视） |
| `outfit_luna_s1` | 露娜 Luna（手绘） | 边境卫队 / 刺客（可抽角色卡，§9.4） | 星港看板·猫耳卫衣 | 星港向导的猫耳卫衣 | A | 签到/活动 + 星港裁缝 | 速度 +6%；首回合闪避 +5% | 00-Sprite（image (1).png infotext + Luna.png 目视） |
| `outfit_cole_s1` | 科尔 Cole | 边境卫队 / 刺客 | 航道幽影·侦察斗篷 | 第七前沿飞行员兼侦察刺客，夜航斗篷 | A | 教学招募任务 | 速度 +6%；首回合暴击 +5% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_vex_s1` | 维克斯 Vex | 边境卫队 / 机械师 | 引信爆破·拆解工装 | 废料场爆破技工，雷管背心 | B | 外缘带支线 | 攻击 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_nyx_s1` | 尼克斯 Nyx | 裂隙商盟 / 刺客 | 影信使·夜行服 | 裂隙走私线影子信使 | B | 裂隙商店 | 速度 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_rynn_s1` | 瑞恩 Rynn | 边境卫队 / 药剂师 | 战地药师·白衣 | 前哨医务舱药剂师 | B | 星港裁缝 | 生命 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_kael_s1` | 凯尔 Kael | 边境卫队 / 战士 | 盾锤老兵·礼装甲 | 护航航道老兵的阅兵礼装甲 | A | 护航航道故事任务 | 防御 +6%；生命 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_groth_s1` | 格罗斯 Groth | 裂隙商盟 / 异变体 | 锈骨锁链·残骸甲 | 深渊打捞出的半机械体 | B | 深渊边界掉落/任务 | 生命 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_lyra_s1` | 莱拉 Lyra | 边境卫队 / 术士 | 航标观测·冬季礼装 | 开拓局相位观测员冬装 | B | 星港裁缝 | 攻击 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_orin_s1` | 奥林 Orin | 裂隙商盟 / 术士 | 冷锋气象员·风衣 | 前航网气象员 | B | 商盟商店 | 攻击 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_dax_s1` | 达克斯 Dax | 边境卫队 / 机械师 | 学徒焊工·连体服 | 见习机械师 | C | 外缘带支线 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_mira_s1` | 米拉 Mira | 边境卫队 / 战士 | 前哨军官·刺刀制服 | 卫队军官 | C | 卫队商店 | 防御 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_solen_s1` | 索伦 Solen | 边境卫队 / 术士 | 冷核技师·防护服 | 相位冷却技师 | C | 星港裁缝 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_brann_s1` | 布兰 Brann | 边境卫队 / 异变体 | 晶岩矿工·重装 | 异变矿工 | C | 矿脉支线 | 生命 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_tess_s1` | 苔丝 Tess | 边境卫队 / 药剂师 | 实验室火花·白大褂 | 爱实验的药剂师 | C | 星港裁缝 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_juno_s1` | 朱诺 Juno | 边境卫队 / 刺客 | 侦察灼痕·迷彩 | 卫队侦察兵 | C | 卫队商店 | 速度 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_pike_s1` | 派克 Pike | 边境卫队 / 战士 | 枪骑突击·轻甲 | 卫队枪兵 | C | 护航航道 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_wren_s1` | 瑞雯 Wren | 边境卫队 / 术士 | 信号员·全息工作服 | 卫队通讯术士 | C | 卫队商店 | 速度 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_hale_s1` | 黑尔 Hale | 边境卫队 / 机械师 | 推进器飞行服 | 喷气机械师 | C | 星港裁缝 | 速度 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_lumen_s1` | 卢门 Lumen | 边境卫队 / 机械师 | 灯塔工程师·反光服 | 信标工程师 | C | 卫队商店 | 命中 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_ash_s1` | 艾什 Ash | 边境卫队 / 刺客 | 余烬孤影·破斗篷 | 卫队孤儿刺客 | C | 外缘带支线 | 暴击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_zara_s1` | 扎拉 Zara | 裂隙商盟 / 刺客 | 账簿与火·商盟礼服 | 商盟账房刺客 | B | 商盟商店 | 暴击 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_keth_s1` | 凯斯 Keth | 裂隙商盟 / 异变体 | 晶脊打手·绷带装 | 商盟异变打手 | C | 商盟商店 | 生命 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_voss_s1` | 沃斯 Voss | 裂隙商盟 / 术士 | 冰海水手·船长外套 | 商盟冰系术士 | C | 商盟商店 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_nira_s1` | 妮拉 Nira | 裂隙商盟 / 药剂师 | 毒香面纱·舞者装 | 商盟药剂师 | C | 商盟商店 | 暴击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_quill_s1` | 奎尔 Quill | 裂隙商盟 / 战士 | 逃兵佣兵·羽饰外套 | 商盟佣兵 | C | 商盟商店 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_draven_s1` | 德雷文 Draven | 裂隙商盟 / 机械师 | 拾荒切割·焊工服 | 商盟拾荒机械师 | C | 深渊边界 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_sable_s1` | 赛博 Sable | 裂隙商盟 / 刺客 | 夜燃面具·斗篷 | 商盟纵火刺客 | C | 商盟商店 | 暴击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_yara_s1` | 雅拉 Yara | 裂隙商盟 / 术士 | 星卜师·星纹长袍 | 商盟占星术士 | B | 商盟商店 | 攻击 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_thorn_s1` | 索恩 Thorn | 裂隙商盟 / 异变体 | 菌棘骑士·苔藓甲 | 菌毯异变骑士 | C | 矿脉支线 | 防御 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_cinder_s1` | 辛德 Cinder | 裂隙商盟 / 药剂师 | 熔岩调剂·围裙 | 商盟火系药剂师 | C | 商盟商店 | 攻击 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_rook_s1` | 鲁克 Rook | 裂隙商盟 / 战士 | 车卫保镖·塔盾甲 | 商盟保镖 | B | 商盟商店 | 防御 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_faye_s1` | 菲伊 Faye | 裂隙商盟 / 术士 | 冰霜医者·外科服 | 商盟冰系医生 | C | 商盟商店 | 生命 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_korin_s1` | 科林 Korin | 裂隙商盟 / 异变体 | 仓库钩手·外骨骼 | 商盟仓库守卫 | C | 商盟商店 | 防御 +3% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_vega_s1` | 维加 Vega | 裂隙商盟 / 术士 | 领航星图·航海服 | 商盟领航员 | B | 商盟商店 | 速度 +4% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_pax_s1` | 帕克斯 Pax | 边境卫队 / 战士 | 维和动力甲 | 卫队维和兵（暂拟） | A | 中后期卫队商店 | 防御 +6% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_ion_s1` | 艾恩 Ion | 裂隙商盟 / 术士 | 离子场·实验服 | 商盟术士（暂拟） | A | 中后期商盟商店 | 攻击 +6% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_seraph_s1` | 瑟拉芙 Seraph | 边境卫队 / 机械师 | 机械天使·礼装 | 卫队机械师（暂拟） | A | 中后期活动 | 攻击 +6% | characters.json 基础标签（去掉阵营制服词） |
| `outfit_flint_s1` | 弗林特 Flint | 裂隙商盟 / 刺客 | 火石浪人·皮夹克 | 商盟刺客（暂拟） | A | 中后期商盟商店 | 暴击 +6% | characters.json 基础标签（去掉阵营制服词） |

### A.2 完整正向提示词（种子 = CRC32(outfit id)）

**outfit_asra_s1** · 阿斯拉 · 焊火夜班·船坞工装 · seed 2909564675

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,white hair,very long hair,slender face,pointy_ears,blue eyes,fair_skin,disdain,hacker,orange and black mechanic jumpsuit,welding goggles on head,heat-resistant gloves,tool harness,flamethrower backpack,soot stains,glowing ember sparks,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_magki_s1** · 玛吉 · 龙裔契约·矿坑重拳 · seed 2187719741

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,fair_skin,curvy,slender face,hime cut,red hair,mole_under_eye,dragon_horns,devil_eyes,sharp_teeth,red_nails,demon_wings,red and black heavy brawler armor,(oversized mechanical gauntlets:1.5),(large demon_wings:1.4),(bat wings:1.2),chain belt,torn contract papers,mining helmet hanging on belt,glowing cracks on skin,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_sernia_s1** · 瑟妮娅 · 相位白夜·占卜礼服 · seed 3183046144

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,magician,fair_skin,slender face,(brown hair:1.5),(medium hair:1.2),(brown eyes:1.2),elf ears,brown eyes,lipstick,grin,(tiffany blue:1.3) and white layered robe,frost crystal ornaments,phase stabilizer vials on belt,floating ice runes,translucent veil,fur collar,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_ibalon_s1** · 伊巴隆 · 猫与舰桥·卫队见习服 · seed 1112501592

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,(child:1.5),(chibi:1.2),(toddler:1.2),white_skin,thin,round face,(short purple hair:1.4),(purple hair:1.3),(cat_ears:1.3),(black cat companion:1.4),(black cat:1.3),oversized frontier guard parka,white and black cadet uniform,thigh strap,knee pads,armband,headset,black cat companion,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_luna_s1** · 露娜 · 星港看板·猫耳卫衣 · seed 3220346717

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,chibi,toddler,round face,dark purple hair,cat ears,ahoge,purple eyes,oversized purple and black hoodie with star print,cat ear hood,mini backpack,star hairpin,striped thighhighs,sneakers,
<lora:fairy tale girl_20230711162639:0.5>,<lora:charturnbetalora:0.5>,
```

**outfit_cole_s1** · 科尔 · 航道幽影·侦察斗篷 · seed 508887678

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,short black hair,grey eyes,scarf over mouth,hooded cloak,twin daggers,assassin,serious,dark grey stealth flight suit,hooded cloak with reflective trim,pilot goggles,scarf over mouth,twin daggers,holster harness,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_vex_s1** · 维克斯 · 引信爆破·拆解工装 · seed 357893776

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,young man,messy orange hair,goggles on head,soot on face,work gloves,tool belt,grenade,grin,blast vest,demolition charges,orange hi-vis stripes,goggles on head,work gloves,detonator,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_nyx_s1** · 尼克斯 · 影信使·夜行服 · seed 1606483173

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,short black hair,purple eyes,black bodysuit,hood,knife,courier bag,expressionless,black stealth bodysuit,hooded short cape,courier satchel,knife holsters,purple glowing seams,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_rynn_s1** · 瑞恩 · 战地药师·白衣 · seed 2813501667

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,long green hair,braid,green eyes,medic,white lab coat,armband,potion bottles,gentle smile,white field medic coat,red cross armband,potion belt,incendiary flasks,braided hair ribbon,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_kael_s1** · 凯尔 · 盾锤老兵·礼装甲 · seed 1739063442

```text
masterpiece,best quality,1boy,male focus,mature male,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,mature male,middle-aged,short brown hair,stubble,scar on face,square jaw,muscular,heavy armor,large shield,war hammer,veteran,calm,polished dark blue parade armor,cape,medals,tower shield,war hammer,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_groth_s1** · 格罗斯 · 锈骨锁链·残骸甲 · seed 4090268669

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,muscular male,mutant,cyborg,mechanical arm,exposed bones,chains,torn clothes,glowing eyes,rusted salvage armor plates,heavy chains,exposed cables,glowing core in chest,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_lyra_s1** · 莱拉 · 航标观测·冬季礼装 · seed 1830825381

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,long silver hair,ice blue eyes,officer uniform,cape,holding staff,ice crystals,observer,calm,white and silver officer greatcoat,fur trim,observation monocle,beacon staff,ice crystals,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_orin_s1** · 奥林 · 冷锋气象员·风衣 · seed 2036101438

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,mature male,grey hair,slicked back hair,stubble,square jaw,thin face,blue eyes,trench coat,weather instruments,snowflakes,sly smile,long weatherproof trench coat,barometer pendant,weather vane staff,snowflakes,scarf,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_dax_s1** · 达克斯 · 学徒焊工·连体服 · seed 2932540352

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,teenager,short red hair,apprentice,mechanic jumpsuit,flamethrower,welding mask on head,oversized mechanic jumpsuit,welding mask on head,flamethrower,patches,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_mira_s1** · 米拉 · 前哨军官·刺刀制服 · seed 3363906698

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,blonde hair,ponytail,green eyes,armor,bayonet,officer,stern,officer coat with epaulettes,bayonet rifle,beret,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_solen_s1** · 索伦 · 冷核技师·防护服 · seed 4081834594

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,young man,white short hair,cyan eyes,technician uniform,frost aura,energy core,white technician hazard suit,frost aura,energy core backpack,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_brann_s1** · 布兰 · 晶岩矿工·重装 · seed 2384278550

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,muscular male,miner,mutant,rock skin,crystal growths,pickaxe,hard hat,reinforced miner armor,crystal growths,headlamp helmet,pickaxe,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_tess_s1** · 苔丝 · 实验室火花·白大褂 · seed 2322959176

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,short pink hair,lab coat,safety goggles,test tubes,flask,fire,curious,short lab coat,safety goggles,test tube bandolier,small flames,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_juno_s1** · 朱诺 · 侦察灼痕·迷彩 · seed 1023268180

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,short dark hair,red eyes,scout,headset,camouflage cloak,knife,burning,camouflage cloak,scout headset,burning knife,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_pike_s1** · 派克 · 枪骑突击·轻甲 · seed 739949344

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult male,short blue hair,square jaw,thick eyebrows,muscular,spear,light armor,lancer,determined,light lancer armor,long spear,plume helmet,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_wren_s1** · 瑞雯 · 信号员·全息工作服 · seed 3902623382

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,bob cut,light brown hair,headphones,scanner visor,frost,holographic screen,communications jumpsuit,large headphones,holographic screens,frost,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_hale_s1** · 黑尔 · 推进器飞行服 · seed 643315700

```text
masterpiece,best quality,1boy,male focus,mature male,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,buzz cut,beard,jet engine,flight suit,thrusters,exhaust flames,flight suit,jet thruster backpack,exhaust flames,pilot helmet,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_lumen_s1** · 卢门 · 灯塔工程师·反光服 · seed 1579346368

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,short yellow hair,amber eyes,engineer,lens,glowing beacon,lantern,reflective engineer coat,beacon lantern,lens monocle,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_ash_s1** · 艾什 · 余烬孤影·破斗篷 · seed 3024027918

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,ashen grey hair,red eyes,orphan,tattered cloak,ember,dagger,expressionless,tattered ash grey cloak,ember particles,bandaged arms,dagger,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_zara_s1** · 扎拉 · 账簿与火·商盟礼服 · seed 2259354791

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,dark skin,long black hair,gold earrings,ledger,burning blade,smirk,black and gold syndicate dress coat,ledger book,gold jewelry,burning blade,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_keth_s1** · 凯斯 · 晶脊打手·绷带装 · seed 786131937

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,muscular male,crystals on spine,mutant,thug,bandages,glowing crystals,bandaged torso,glowing crystals on spine,spiked shoulder guard,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_voss_s1** · 沃斯 · 冰海水手·船长外套 · seed 3161569543

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult male,white hair,short hair,sharp jaw,stubble,tall,pale skin,sailor coat,frost magic,icicles,navy captain coat,tricorne hat,icicles,frost magic,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_nira_s1** · 妮拉 · 毒香面纱·舞者装 · seed 4184423959

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,long purple hair,perfume bottle,veil,smoke,poison,seductive smile,veiled dancer outfit,perfume bottles,poison smoke,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_quill_s1** · 奎尔 · 逃兵佣兵·羽饰外套 · seed 2232690134

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,feather ornament,deserter,torn military uniform,sword,mercenary,torn officer coat,feather ornament,mercenary sword,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_draven_s1** · 德雷文 · 拾荒切割·焊工服 · seed 658932344

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult,dark hair,mechanical eye,cutting torch,scrap metal,salvager,salvager overalls,cutting torch,scrap metal pauldron,mechanical eye,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_sable_s1** · 赛博 · 夜燃面具·斗篷 · seed 1131357503

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,long black hair,black cape,mask,night,fuel canisters,dagger,black masquerade mask,long black cape,fuel canisters,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_yara_s1** · 雅拉 · 星卜师·星纹长袍 · seed 3074629178

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,long white hair,star ornaments,fortune teller,crystal ball,ice,mysterious smile,star-patterned robe,crystal ball,star ornaments,ice,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_thorn_s1** · 索恩 · 菌棘骑士·苔藓甲 · seed 1753076937

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,knight,armor covered in fungus,thorns,vines,mushrooms,mutant,fungus covered knight armor,thorny vines,mushrooms,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_cinder_s1** · 辛德 · 熔岩调剂·围裙 · seed 3228563858

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,short red hair,freckles,embers,lava,vials,laughing,heat-proof apron,lava vials,ember freckles,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_rook_s1** · 鲁克 · 车卫保镖·塔盾甲 · seed 2021890279

```text
masterpiece,best quality,1boy,male focus,mature male,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,mature male,bald,beard,muscular male,thick neck,square jaw,heavy armor,tower shield,chess piece emblem,bodyguard,heavy black bodyguard armor,tower shield,chess rook emblem,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_faye_s1** · 菲伊 · 冰霜医者·外科服 · seed 3731313755

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,long light blue hair,gentle smile,doctor,white coat,frost,bandages,surgical white coat,frost gloves,medical bag,bandages,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_korin_s1** · 科林 · 仓库钩手·外骨骼 · seed 2688122390

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,large male,cyborg,cargo hook,mechanical legs,warehouse guard,cargo exoskeleton,cargo hook arm,hazard stripes,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_vega_s1** · 维加 · 领航星图·航海服 · seed 1922708535

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,long dark blue hair,star map,navigator,ice crystals,astrolabe,navigator coat,astrolabe,star map scroll,ice crystals,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_pax_s1** · 帕克斯 · 维和动力甲 · seed 915161933

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,adult male,short blonde hair,crew cut,square jaw,muscular,thick neck,power armor,shield,peacekeeper,white peacekeeper power armor,riot shield,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_ion_s1** · 艾恩 · 离子场·实验服 · seed 3625428540

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,short white hair,electric blue eyes,ion field,frost,floating crystals,ion field generator harness,glowing blue circuitry dress,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_seraph_s1** · 瑟拉芙 · 机械天使·礼装 · seed 1545037484

```text
masterpiece,best quality,1girl,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,(long golden hair:1.2),(mechanical wings:1.3),halo,engineer,flame thrusters,white and gold ceremonial engineer armor,mechanical wings,halo,frontier guard insignia,
<lora:charturnbetalora:0.5>,
```

**outfit_flint_s1** · 弗林特 · 火石浪人·皮夹克 · seed 3997296873

```text
masterpiece,best quality,1boy,male focus,simple background,(white background:1.5),multiple views,
game cg,ban,faux_traditional_media,science fiction,young man,spiky brown hair,flint and steel,sparks,leather jacket,knives,worn leather jacket,flint and steel,spark particles,knives,rift syndicate insignia,
<lora:charturnbetalora:0.5>,
```


### A.3 参数（turnaround profile）

Sampler DPM++ 2M / Karras，25 步，CFG 7，768×320，Hires ×2（R-ESRGAN 4x+，重绘 0.6），Clip skip 2，ControlNet control_v11p_sd15_openpose_fp16（poses/front_first.png，权重 1.0）。Luna 另加 `<lora:fairy tale girl_20230711162639:0.5>`（来自 00-Sprite 原图）。
