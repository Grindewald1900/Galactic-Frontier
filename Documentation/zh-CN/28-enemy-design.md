# 敌方卡牌 / 遭遇设计

> 文档版本：v1.2（midgame）  
> 文档类型：**规则 / 内容表**  
> 代码权威：`EnemyCatalog`、`EnemyTierRules`、`EncounterCatalog`、`NodeCampaignCatalog`  
> 关联：`12-auto-battle.md`、`13-region-and-ship.md`、`20-stellar-map-and-navigation.md`、`27-card-balance.md`

---

## 1. 分档原则

| 档 | `BattleStageType` | 设计要点 |
| --- | --- | --- |
| 普通 | `Normal` | 区域主题小机制（后排突袭、货舱穿刺、熵雾命中…），数值跟等级曲线 |
| 精英 | `Elite` | **机制差异为主**，禁止「全属性 ×1.3」；每区一种招牌机制 |
| Boss | `Boss` | 多阶段换形态（攻防角色切换）或重曲线；`isBoss` + `MechBossPhases` |

战力仍用 `CombatPowerRules` / `EnemyCatalog.Score`，与玩家卡同一尺度。推荐战力 = 遭遇内解析后敌人战力之和。

## 2. 区域 × 精英机制对照

| 区域 | 精英遭遇 | 机制 key | 玩法差异 | 代表单位 |
| --- | --- | --- | --- | --- |
| 外缘港 | `enc_outer_s5` | `command_aura` | 高防指挥核心 + 后排突袭 | `outer_elite_command` |
| 矿脉 | `enc_mining_s5` | `shield_pack` | 钻艇护盾承伤，标测者骚扰 | `mining_elite_barge` |
| 裂隙 | `enc_rift_s7` | `phase_shift` | 高先手 / 闪避，整板压迫 | `rift_elite_warden` |
| 深渊 | `enc_abyss_s7` | `leech` | 厚血噬能合唱 | `abyss_elite_shepherd` |
| 护航 | `enc_convoy_s6` | `mark_target` | 高命中/暴击集火 | `convoy_elite_cruiser` |
| 锚点 | `enc_frontier_s7` | `entropy_veil` | 命中拉扯 + 抬防 | `frontier_elite_veil` |
| 中后期·工业 | `enc_mid_static` | `static_field` | 降速抬防，工业压制 | `mid_static_pylon` |
| 中后期·过载 | `enc_mid_overcharge` | `overcharge` | 攻升防降，过载输出 | `mid_overcharge_core` |
| 中后期·信号 | `enc_mid_signal`（Boss） | `signal_jam` | 命中拉扯 + 加快出手；多阶段 | `mid_signal_core` |

普通档区域风味（节选）：

| 机制 | 出现 | 效果摘要 |
| --- | --- | --- |
| `rear_strike` | 外缘高速艇 / 后排突袭者 | SPD↑、偏 Raider |
| `hold_pierce` | 外缘残骸搜索 | ATK/命中↑ |
| `fog_accuracy` | 外缘熵雾伏击 | 命中↓、暴击↑ |
| `phase_shift` | 裂隙普通 | SPD/闪避微幅 |
| `leech` | 深渊普通 | HP 微幅 |
| `echo_pulse` | 中后期回声侦察 `enc_mid_echo` | SPD↑、命中微幅，同步压迫 |
| （无） | 工坊巡逻 `enc_mid_patrol` | 普通曲线开场 |

## 3. Boss 多阶段

| Boss | 阶段 0 | 阶段 1 |
| --- | --- | --- |
| 外缘劫掠旗舰 `outer_flagship` | Guard/Magki 护盾 | Raider/Sernia 核心突袭 |
| 矿核巨兽 `mining_leviathan` | Guard 甲壳 | Striker 过载灼烧 |
| 锚点核心 `frontier_anchor_core` | Guard 外壳 | Raider 涌动 |
| 信号核心 `mid_signal_core` | Guard 信标回声 | Raider 第二前沿脉冲 |

裂隙 / 深渊 / 护航 Boss 仍可走曲线 + `isBoss` 强化；后续可补独立多阶段档。

## 4. 与主线 / 难度曲线

- 远征 R1≈可采集阶段、R2≈可挂机、R3≈Boss/航标（见 `25` / `NodeCampaignCatalog`）。
- 第 1 章外缘：教站位与后排威胁（普通）→ 精英指挥光环 → 旗舰换形。
- 第 2 章矿脉：护盾承伤精英 → 巨兽换形。
- 第 3 章裂隙→锚点：相位 / 熵幕 / 锚点 Boss。
- 第 5 章工业：工坊巡逻 `enc_mid_patrol`（普通）→ 静电场精英 `enc_mid_static`（`CH-16`）。
- 第 6 章信号：过载精英 `enc_mid_overcharge`（`CH-20`，新机制）→ 回声侦察 `enc_mid_echo`（`CH-21`，新机制）→ 信号 Boss `enc_mid_signal`（`CH-22`，通关置 `secondSignalHeard`）。

胜率目标（推荐战力编队，见战斗模拟器文档）：普通 80–90%、精英 60–70%、Boss 首次 35–45%。

## 5. 敌方卡面 placeholder

`EncounterPartyBuilder` 按角色写入 `portraitKey`（`EnemyCatalog.PortraitKeyFor`）：

| 角色 | 资源名（`Images/Cards/Characters/`） |
| --- | --- |
| Guard / Tank | `enemy_guard` |
| Hunter / Assassin | `enemy_hunter` |
| Raider / Striker | `enemy_raider` |
| Support / Caster | `enemy_support` |
| Boss 遭遇 | `enemy_boss` |

生成：`Galactic Frontier → UI → Generate Item Placeholder Icons`。

## 6. 验收

- EditMode：`EnemyCatalogTests`、`EnemyTierRulesTests`、`EnemyPortraitTests`
- 改机制时同步更新本表与 `EnemyTierRules` 常量
