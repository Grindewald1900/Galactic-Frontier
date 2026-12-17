# Galactic Frontier：CLI Debug 与验证脚本

> 面向已打开的 Unity Editor（Pipeline 已连接）。用 `unity` CLI，**不要**靠 Unity MCP。

## 前置

1. 项目已用 Unity 6000.0.x 打开，`unity status --until-ready --project-path <项目>` 为 `ready`。
2. 已安装 `com.unity.pipeline`；GF 调试命令组为 `gf`。
3. CLI：`C:\Users\Yee\AppData\Local\Unity\bin\unity.exe`（或 PATH 上的 `unity`）。

## 命令组 `unity command gf …`

实现：`Assets/Editor/GalacticFrontier/GfDebugCli.cs`，复用 `GfDebugSession` / `GfDebugScreens`。MCP 入口（`GfDebugTools.cs`）不变。

| 命令 | 作用 | 主要参数 |
| --- | --- | --- |
| `gf query_quest` | 读当前主线/功能解锁 | （无） |
| `gf new_player` | 沙盒新档并进 MainScene | （无） |
| `gf jump_quest` | 跳到目录任务（先领前置） | `--quest-id` |
| `gf jump_battle` | 进真实战斗 | `--encounter-id` `[--region-id]` |
| `gf set_deck_slot` | 写战斗卡组槽 | `--slot-index` `[--card-id]` |
| `gf grant_resource` | 发仓库物品/信用点 | `[--item-id]` `[--quantity]` `[--credits]` |
| `gf set_stage` | 推进区域阶段 | `--region-id` `--stage-index` |
| `gf open_screen` | 打开真实页面 | `--screen-id` |
| `gf capture_screen` | 打开页面并截 Game 视图 | `--screen-id` `[--width]` `[--height]` `[--encounter-id]` `[--region-id]` |
| `gf validate_quests` | 校验任务目录（物品/区域/天体/采集/遭遇引用、依赖无环、剧情可达） | （无） |
| `gf validate_economy` | 校验经济源/沉与获取提示、配方 I/O | （无） |
| `gf validate_locales` | 校验 Localization 已配置 `en`/`zh-CN` 且项目 Locale 可选（消除 No Locale） | （无） |
| `gf validate_icons` | 报告 ItemCatalog 共用同一图标键的物品（应为空） | （无） |
| `gf simulate_economy` | 模拟前 N 小时资源曲线，写 CSV/Markdown 到 Temp/gf-economy | `[--hours]` |
| `gf simulate_battle` | 批量战斗模拟：空 encounter 跑章节曲线（含 Ch5–6 `enc_mid_static` / `enc_mid_signal`）；否则单遭遇。写 Temp/gf-battle | `[--encounter-id]` `[--fights]` `[--seed]` |
| `gf validate_map` | 校验宇宙生成 + 第七前沿星图设计（POI/战役阶段/环带种类/种子） | `[--seed]` |
| `gf report_map` | 写出地图 Markdown + 宇宙层/星域层 PNG 到 Temp/gf-map | `[--seed]` `[--size]` |

帮助与发现：

```powershell
unity commands --grep "gf "
unity command gf jump_quest --help
unity command gf capture_screen -- --screen-id missions --width 1600 --height 900 --format json
```

返回 JSON：`{ success, message, data }`。写档只落在 `Temp/gf-debug-saves`；截图在 `Temp/gf-ui-shots`。

`screen-id` 常用：`bridge`、`explore`、`formation`、`missions`、`ship`、`inventory`、`crafting`、`battle`、`battle_report`、`mainmenu` 等（与 `gf_open_screen` 相同）。

**`mainmenu`：** 加载 `MainMenuScene`，**不需要**沙盒存档；别名 `main` / `menu` / `main_menu`。

**`battle` 截图：** 若当前已在 `BattleScene` 且 Battle Chrome 可见，则**直接截当前战斗**，不再强制序章遭遇。未在战斗中时，可用 `--encounter-id`（可选 `--region-id`）指定遭遇；省略则进序章 `enc_prologue_sweep`。

## 验证脚本 `Tools/gf-verify.ps1`

一次跑完：recompile → EditMode 测试 → Play Mode（`set_auto_tick` + run-in-background）→ 等 `frameCount` 增长 → `gf new_player` → 按场景跳转/截图到 `Screenshots/<Label>/` → 抓 console error → 退出 Play Mode。

```powershell
cd "J:\Unity3d\Projects\Galactic Frontier"
.\Tools\gf-verify.ps1 -Scenes @(
  "quest:CH-05",
  "quest:CH-02,screen:formation",
  "quest:CH-08",
  "quest:CH-09",
  "battle:enc_prologue_sweep",
  "screen:missions"
) -Label p0-v2
```

场景语法：

| 规格 | 含义 |
| --- | --- |
| `quest:CH-08` / `quest:ch1_two_routes` | 跳任务后截任务页（missions） |
| `quest:CH-11`…`CH-22` / `ch4_*`…`ch6_*` | 中后期主线（`gf-verify` 别名表已含；`jump_quest` 也认 displayId） |
| `battle:enc_id` 或 `battle:enc_id,region_id` | 跳战斗后截 battle |
| `screen:formation` | 直接截指定页面 |

常用开关：`-SkipTests`、`-SkipRecompile`、`-KeepPlaying`、`-VisualDiff`、`-Width`/`-Height`、`-ProjectPath`。

`-VisualDiff`：截图后调用 `Tools/gf-visual-diff`（pixelmatch，ISC），对比 `Screenshots/baseline/`，写出 `Screenshots/diff/<Label>/report.md`。先在 `Tools/gf-visual-diff` 执行一次 `npm install`。

配合 `-VisualDiff` 的两个开关（细节见 `Tools/gf-visual-diff/README.md`）：

| 参数 | 作用 |
| --- | --- |
| `-BaselineSet <name>`（可多个） | 把 `Screenshots/baseline/<name>/*.png` 叠加在根基线之上：同名 PNG 覆盖根目录的那张，用于随进度变化的页面（如 `midgame/missions.png`）。传给 compare 的是 `--baseline-set`。 |
| `-FailOnDiff` | 传 `--fail-on-diff`：任何 FAIL、尺寸不一致或一张都没比到，都会把汇总 `ok` 置为 false，脚本退出码 1。汇总 JSON 的 `visualDiff` 记录 `compared/passed/failed/failures`。 |

```powershell
.\Tools\gf-verify.ps1 -Scenes quest:CH-16,battle:enc_mid_static,screen:missions -Label midgame `
  -VisualDiff -BaselineSet midgame -FailOnDiff
```

基线配对顺序：subject（`quest-<id>` / `battle-<encounter>`）→ 同名 → 画面名；遮罩先找 `masks/<baseline-stem>.json` 再找 `masks/<screen>.json`（可 `"extends": "battle"`）。

**改 UI 后必须跑截图比对**（布局 / 主题 / 卡牌 chrome / 主菜单），流程：

```powershell
.\Tools\gf-verify.ps1 -Scenes @(
  "battle:enc_prologue_sweep",
  "screen:formation",
  "screen:explore",
  "screen:missions",
  "screen:mainmenu",
  "screen:battle_report"
) -Label ui-check -VisualDiff
```

基线说明见 `Screenshots/baseline/README.md` 与 `Tools/gf-visual-diff/README.md`。

汇总写在 `Screenshots/<Label>/gf-verify-summary.json`。

## UI 主题资产（feel-pass）

菜单：`Galactic Frontier/UI/Ensure Feedback Theme Asset`、`Ensure Visual Theme Asset`、`Ensure Motion Theme Asset`。  
Resources：`Ui/GfUiFeedbackTheme`、`Ui/GfUiVisualTheme`、`Ui/GfUiMotionTheme`。词汇表见 `Documentation/zh-CN/ui/feedback-vocabulary.md`。

## 地图报告 `Tools/gf-map-report.ps1`

```powershell
.\Tools\gf-map-report.ps1 -Seed 42 -Label map-levels
```

调用 `gf validate_map` + `gf report_map`，可选把 PNG/Markdown 复制到 `Screenshots/<Label>/`。

## 三视图草稿 `Tools/gf-sdwebui`

绘世 WebUI（需 `--api`）批量出角色三视图草稿，复刻 Asra/Sernia 手绘配方（AWPainting + CharTurner + OpenPose）。输出到 `K:\Galactic Frontier\Drafts\<id>\`（带 infotext 的 PNG + contact_sheet.jpg + manifest.json），不写 Assets/。

```powershell
.\Tools\gf-sdwebui\run.ps1 check --wait 600
.\Tools\gf-sdwebui\run.ps1 gen cole nyx --seeds 4
.\Tools\gf-sdwebui\run.ps1 gen --group enemy --seeds 2 --unload-after
```

卡牌立绘：`cutout`（统一取景 + 头像 `_bust`；机械按 mech 模式取单个主体）→ `picks` → `install`（英雄透明 `<Key>_01`；敌人透明 `<key>_01` + 烘焙 `<key>` 兜底；头像装到 `Resources/Images/Cards/Busts/`）→ `frames`（检查头部是否落在 GfPortraitCrop 半身区）。

详见 [gf-sdwebui.md](gf-sdwebui.md)。

## Cursor 约定

项目 skill：`.cursor/skills/gf-cli-debug/SKILL.md`。做 GF 沙盒验证 / P0 截图时先读该 skill，用本页命令与脚本，勿启动 MCP 或新 Editor。
