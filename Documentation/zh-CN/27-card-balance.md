# 卡牌数值平衡

> 文档版本：v1.0  
> 文档类型：**规则 / 数值表**  
> 代码权威：`CombatPowerRules`、`CardBalanceRules`、`BaseAttributes.json`  
> 关联：`12-auto-battle.md`、`19-characters-and-progression.md`、`26-design-review.md` §3

---

## 1. 统一战力公式

与敌方推荐战力共用同一套分数（`CombatPowerRules.Score`）：

```text
战力 = HP + 5·ATK + 5·DEF
     + Accuracy + Dodge + Critical + CriticalDamage
     + DamageReduction + EnergyRate + Speed
```

裸 Lv1（无专精）：HP100 / ATK10 / DEF10 / SPD30 → **242**。

等级曲线（`BaseAttributes.json` / `CardBalanceRules`）：每级 **+50 HP、+5 ATK、+5 DEF**；命中/闪避/暴击等次级属性保持平台值。

## 2. 战力预算分配

| 轴 | 规则 |
| --- | --- |
| 等级 | 共享曲线，决定总预算 |
| 职业（Archetype） | 在预算内重分配 HP/ATK/DEF/SPD（乘子见下表） |
| 稀有度（Tier E…SS） | 专精预算 `TierExpertiseBudget`；角色套装专精用**确定性中点**（不再 `Random`） |
| 技能 | 标签差异（破甲 / 眩晕 / 冻结 / 后排突袭），不直接加战力分 |

### 2.1 职业乘子

| 职业 | HP | ATK | DEF | SPD | 定位 |
| --- | ---: | ---: | ---: | ---: | --- |
| Assassin | 0.90 | 1.15 | 0.85 | 1.20 | 后排爆发 |
| Magician | 0.92 | 1.20 | 0.88 | 1.00 | 法伤 / 控制 |
| Mechanician | 1.00 | 0.95 | 1.00 | 0.95 | 破甲辅助 |
| Monster | 1.20 | 0.90 | 1.25 | 0.90 | 前排坦克 |
| Warrior | 1.15 | 0.95 | 1.20 | 0.92 | 前排眩晕 |
| Potioneer | 1.05 | 0.90 | 0.95 | 1.05 | 灼烧辅助 |

同等级同稀有度下，输出/辅助职业期望战力彼此落在 **±12%**；坦克职业（Monster/Warrior）因 HP/DEF 倾斜可到 **+15–25%**（EditMode：`CardBalanceRulesTests`）。

### 2.2 抽卡稀有度权重

`GetCardTier` **按权重总和掷骰**，不再截断到 10000（修复诊断报告 §3.5：E 被腰斩、A+ 被放大）。

## 3. 玩家卡牌数值表（期望战力）

下列为**无随机专精**的期望面板战力（角色套装中点 + 职业乘子 + 稀有度预算）。实际抽出卡会在此基础上再叠 1 条随机专精。完整表由 `CardBalanceRules.BuildMarkdownTable()` 生成。

| 角色 | 职业 | 稀有度 | 技能标签 | Lv1/E 战力 | Lv5/B 战力 | Lv10/A 战力 | 成长要点 |
| --- | --- | --- | --- | ---: | ---: | ---: | --- |
| Asra | Mechanician | E–SS | 前排破甲连击 | 251 | 695 | 1295 | HP×1.00 ATK×0.95 DEF×1.00 SPD×0.95 |
| Magki | Monster | E–SS | 前排眩晕坦克 | 303 | 873 | 1642 | HP×1.20 ATK×0.90 DEF×1.25 SPD×0.90 |
| Sernia | Magician | E–SS | 范围冻结 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Cole | Assassin | E–SS | 后排刺客 | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |
| Ibalon | Warrior | E–SS | 前排眩晕 | 298 | 853 | 1604 | HP×1.15 ATK×0.95 DEF×1.20 SPD×0.92 |
| Vex | Mechanician | E–SS | 灼烧打击 | 251 | 695 | 1295 | HP×1.00 ATK×0.95 DEF×1.00 SPD×0.95 |
| Kael | Warrior | E–SS | 前排眩晕 | 298 | 853 | 1604 | HP×1.15 ATK×0.95 DEF×1.20 SPD×0.92 |
| Lyra | Magician | E–SS | 范围冻结 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Groth | Monster | E–SS | 前排眩晕 | 303 | 873 | 1642 | HP×1.20 ATK×0.90 DEF×1.25 SPD×0.90 |
| Nyx | Assassin | E–SS | 灼烧突袭 | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |
| Orin | Magician | E–SS | 范围冻结 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Rynn | Potioneer | E–SS | 灼烧辅助 | 254 | 699 | 1301 | HP×1.05 ATK×0.90 DEF×0.95 SPD×1.05 |
| Dax | Warrior | E–SS | 模板技能 | 298 | 853 | 1604 | HP×1.15 ATK×0.95 DEF×1.20 SPD×0.92 |
| Mira | Magician | E–SS | 模板技能 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Solen | Mechanician | E–SS | 模板技能 | 251 | 695 | 1295 | HP×1.00 ATK×0.95 DEF×1.00 SPD×0.95 |
| Brann | Monster | E–SS | 模板技能 | 303 | 873 | 1642 | HP×1.20 ATK×0.90 DEF×1.25 SPD×0.90 |
| Tess | Assassin | E–SS | 模板技能 | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |
| Juno | Potioneer | E–SS | 模板技能 | 254 | 699 | 1301 | HP×1.05 ATK×0.90 DEF×0.95 SPD×1.05 |
| Pike | Warrior | E–SS | 模板技能 | 298 | 853 | 1604 | HP×1.15 ATK×0.95 DEF×1.20 SPD×0.92 |
| Wren | Magician | E–SS | 模板技能 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Hale | Mechanician | E–SS | 模板技能 | 251 | 695 | 1295 | HP×1.00 ATK×0.95 DEF×1.00 SPD×0.95 |
| Zara | Assassin | E–SS | 模板技能 | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |
| Keth | Monster | E–SS | 模板技能 | 303 | 873 | 1642 | HP×1.20 ATK×0.90 DEF×1.25 SPD×0.90 |
| Voss | Warrior | E–SS | 模板技能 | 298 | 853 | 1604 | HP×1.15 ATK×0.95 DEF×1.20 SPD×0.92 |
| Nira | Magician | E–SS | 模板技能 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Quill | Potioneer | E–SS | 模板技能 | 254 | 699 | 1301 | HP×1.05 ATK×0.90 DEF×0.95 SPD×1.05 |
| Draven | Assassin | E–SS | 模板技能 | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |
| Sable | Mechanician | E–SS | 模板技能 | 251 | 695 | 1295 | HP×1.00 ATK×0.95 DEF×1.00 SPD×0.95 |
| Yara | Magician | E–SS | 模板技能 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Thorn | Monster | E–SS | 模板技能 | 303 | 873 | 1642 | HP×1.20 ATK×0.90 DEF×1.25 SPD×0.90 |
| Cinder | Assassin | E–SS | 模板技能 | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |
| Rook | Warrior | E–SS | 模板技能 | 298 | 853 | 1604 | HP×1.15 ATK×0.95 DEF×1.20 SPD×0.92 |
| Faye | Potioneer | E–SS | 模板技能 | 254 | 699 | 1301 | HP×1.05 ATK×0.90 DEF×0.95 SPD×1.05 |
| Lumen | Magician | E–SS | 模板技能 | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Ash | Mechanician | E–SS | 模板技能 | 251 | 695 | 1295 | HP×1.00 ATK×0.95 DEF×1.00 SPD×0.95 |
| Korin | Monster | E–SS | 模板技能 | 303 | 873 | 1642 | HP×1.20 ATK×0.90 DEF×1.25 SPD×0.90 |
| Vega | Assassin | E–SS | 模板技能 | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |
| Pax | Warrior | E–SS | 前排眩晕（Batch3 稀有池） | 298 | 853 | 1604 | HP×1.15 ATK×0.95 DEF×1.20 SPD×0.92 |
| Ion | Magician | E–SS | 范围冻结（Batch3） | 254 | 711 | 1329 | HP×0.92 ATK×1.20 DEF×0.88 SPD×1.00 |
| Seraph | Mechanician | E–SS | 灼烧打击（Batch3） | 251 | 695 | 1295 | HP×1.00 ATK×0.95 DEF×1.00 SPD×0.95 |
| Flint | Assassin | E–SS | 灼烧突袭（Batch3） | 250 | 677 | 1254 | HP×0.90 ATK×1.15 DEF×0.85 SPD×1.20 |

Batch3（`Pax`/`Ion`/`Seraph`/`Flint`）抽卡权重 **6**（低于 Batch2 默认 10），扩中后期构筑多样性且不抬前期抽卡期望。舰船模块新增 `mod_nav_mesh`（航网阵列 / scan）与 `mod_capacitor`（电容组 / energy）服务第 5–6 章加压。

## 4. 异常卡修正

| 问题 | 修正 |
| --- | --- |
| 角色套装专精每次 `Random.Range` | 改为 `ExpertiseMidpoint` 确定性中点 |
| 抽卡权重截断 10000 | 改为使用完整权重和 |
| 战力公式与敌方 Score 分叉 | 统一走 `CombatPowerRules` |

## 5. 验收

- EditMode：`CardBalanceRulesTests`、`EnemyCatalogTests`（推荐战力尺度）
- 文档与代码一致：改乘子 / 曲线时同步更新本节与 `CardBalanceRules`
