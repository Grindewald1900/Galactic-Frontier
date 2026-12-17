# Sprint：主菜单 / 战斗 / 结算界面重做（2026-11）

> 分支：`design-review/p0-fixes`  
> 依据：[26-design-review.md](../26-design-review.md) 认知过载；上一轮 [2026-11-ui.md](./2026-11-ui.md) 的 `NexusTheme` / RoleButton 体系  
> Unity：6000.0.85f2（已开 Editor + Pipeline；验证用 `unity` CLI + `gf` / `Tools/gf-verify.ps1`）

---

## 总览

| # | 主题 | Commit | 说明 |
| --- | --- | --- | --- |
| 1 | 主菜单皮肤 | `066feef` | Nexus 按钮 + 星空占位 + `gf … mainmenu` |
| 2 | 战斗 HUD | `43cbace` | 敌我血条条、意图、能量就绪、受击脉冲 |
| 3 | 结算界面 | `eb46f2a` | 胜负/奖励/经验结构化 + Confirm CTA |
| 4 | 本小结 | `b4a8d07` | `Screenshots/screens/before\|after` |

验证：`unity recompile` → EditMode 全过（含 `UiChromeRulesTests`）→ `gf capture_screen` 主菜单/战斗/结算 → console 无本批新增 error。  
已知噪音：Localization Locale、历史 DebuffManager / GifImporter（与本批无关）。

---

## 1. 主菜单

**改动：**

- `MainMenuSkin`：旧白底黑字按钮改为 Nexus Role（新游戏 Primary 金、读取/设置 Secondary 青、退出 Danger 红）；中文标签走 `UiText`。
- 程序生成 `ui_starfield`（1920×1080）叠在场景背景上，并压暗旧 `MainMenu_0` 底板。
- `UiChromeRules`：菜单尺寸 / 按钮角色映射可测常量。
- `gf open_screen` / `capture_screen` 新增 `mainmenu`（别名 main/menu），**不需要**沙盒存档。

**为什么：** UI sprint 遗留「主菜单按钮仍是旧皮肤」；入口要与舰桥/任务页同一套金青红 token。

---

## 2. 战斗界面

**改动：**

- `BattleChrome`：顶部意图条（敌方大招就绪数）、底部敌我合计 HP 条 + 能量就绪数；逃离/返回改 RoleButton；卡牌血条绿/红、能量青。
- `Card.PulseHit`：LeanTween 轻量受击缩放（与已有 `CardEffectManager` 特效并存）。
- 日志抽屉上移下让，避免压住意图条/队伍条。

**为什么：** 自动战斗缺少「一眼可读」的敌我血量与意图；默认 1600×900 下条带不遮挡卡牌。

---

## 3. 结算界面

**改动：**

- `BattleReportSkin`：ReportPanel 表面/描边、标题按胜负绿/红、Confirm 改「继续/返回」Role CTA。
- `BuildReportSummary`：结果 / 奖励 / 经验（指挥官+战斗）/ 下一步分行。
- Debug `OpenBattleReport` 同步套用皮肤。

**为什么：** 旧面板标题「战斗结束」+ 大黄 CONFIRM，胜负与资源变化不突出。

---

## 数值表（可配置 / 可测）

| 常量 | 值 | 位置 |
| --- | ---: | --- |
| `MenuButtonWidth` / `Height` | 320 / 48 | `UiChromeRules` |
| `MenuPanelWidth` / `Height` | 360 / 280 | 同上 |
| `BattleLogWidth` | 340 | 同上 |
| `BattleTeamStripHeight` | 36 | 同上 |
| `BattleIntentHeight` | 28 | 同上 |
| `BattleHitPulseScale` / `Seconds` | 1.08 / 0.12 | 同上 |
| 结算经验回退展示 | `CommanderBattleXp` / `MainBattleCombatXp` | `ProgressionCatalog`（未实发时用目录值） |

---

## 截图清单

目录：`Screenshots/screens/before/` · `Screenshots/screens/after/`

| 界面 | 改前 | 改后 |
| --- | --- | --- |
| 主菜单 | `before/00-screen-mainmenu.png`（白底黑字 LOAD/NEW…） | `after/00-screen-mainmenu.png`（青/金/红中文按钮 + 星空） |
| 战斗 | `before/01-battle-enc_prologue_sweep.png` | `after/01-battle-enc_prologue_sweep.png`（底部队友/敌方血条、意图区） |
| 结算 | `before/02-screen-battle_report.png` | `after/02-screen-battle_report.png`（结果/经验结构化、「返回」CTA） |

肉眼确认：三组 before/after 文件大小均不同；改后主菜单四按钮分色中文；战斗底栏有绿/红合计血量；结算文案含「结果」「经验」且确认钮为 Nexus 色。

捕获命令：

```powershell
unity command gf capture_screen --screen-id mainmenu --width 1600 --height 900
unity command gf new_player
unity command gf capture_screen --screen-id battle --width 1600 --height 900 --encounter-id enc_prologue_sweep
unity command gf capture_screen --screen-id battle_report --width 1600 --height 900
```

---

## 遗留问题

1. 主菜单仍叠着旧 `MainMenu_0` 星空插画；`ui_starfield` 是半透明占位，最终美术可整张替换。
2. 意图条目前只报「大招就绪数量」，没有逐单位意图图标（自动战斗无独立意图 AI）。
3. 结算图表区仍是 XCharts 默认白底，未深度换肤。
4. 护盾若仅存在于模拟器近似，运行时卡牌 UI 尚未单独护盾条（血条合计已覆盖可读性）。
5. 控制台历史噪音未清。

---

## Commit 列表（本阶段）

```
066feef Restyle main menu with Nexus buttons and starfield placeholder.
43cbace Clarify battle HUD with team HP, intent, and hit pulse.
eb46f2a Restyle battle settlement with outcome, XP, and clear CTA.
b4a8d07 Document screens sprint with before/after screenshot checklist.
d513f6c Fill screens sprint commit hashes in the summary table.
```
