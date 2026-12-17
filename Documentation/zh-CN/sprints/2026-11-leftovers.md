# Sprint：leftovers（遗留五项）

> 分支：`design-review/p0-fixes`（未切分支、未 push）  
> 日期：2026-11-14 · Unity 6000.0.85f2 · `unity` CLI / `gf` · 未启 Unity MCP

---

## 总览

| # | 主题 | Commit | 截图 / 产物 |
| --- | --- | --- | --- |
| 1 | 灼烧 NRE | `f39e3c3` | `Screenshots/leftovers/01-burn-debuff.png` |
| 2 | 任务页滚动 | `1ccbe37` | `02-missions-ch09-top.png` / `02-missions-ch09-bottom.png` |
| 3 | Boss 胜率 ~40% | `56440ed` | `03-battle-sim-chapter.md/.csv` |
| 4 | `capture_screen battle` 就地截 | `22fd946` | `04-capture-inplace-outer.png` |
| 5 | 区域真分叉 | `09f9dd6` | `05-explore-branch.png` / `05-map-sector-branch.png` |

---

## 1. 灼烧空引用

**根因：** `DebuffManager.UpdateDebuffUI` 用 `DebuffType.ToString()`（`Damage`/`Controll`）去加载 Status 图，没有对应资源；再对可能为 null 的 `sprite.name` 取值 → NRE。敌我双方共用同一路径。

**修复：** `StatusIconRules`（Domain）按 `DamageType` / `ControllType` / 属性映射解析图标键；`DebuffManager`/`BuffManager` 空引用防护；EditMode `StatusIconResolverTests`。

**验证：** 战斗中挂灼烧/眩晕，console 自验证起点无新 NRE；截图见敌方与日志「灼烧」。

---

## 2. 任务页滚动条

`MissionsScreen` 列表改为 `ScrollRect` + 金色竖滚动条（滚轮可用）；`BridgeScreen` 任务板同步加滚动条。默认 1600×900 下可滚到 CH-09 整行。

---

## 3. Boss 胜率

| 档 | 系数 | 目标 |
| --- | ---: | ---: |
| Normal | 1.25 | ~85% |
| Elite | 1.22 | ~60% |
| Boss | 0.99 | ~40%（35–45%） |

模拟器对玩家**大招**近似灼烧（ATK×0.12 / 3 回合刷新）与眩晕（25% 跳过行动）。矿核巨兽阶段 HP → 210/158。

seed=42 / 80 场：Boss 外缘 41.3%、矿脉 35.0%、锚点 35.0%；普通/精英仍在 ±22% 带内。详见 `29-battle-simulator.md`。

---

## 4. 截图命令

`gf capture_screen --screen-id battle`：已在 `BattleScene` 且 Battle Chrome 可见 → **就地截图**；否则 `--encounter-id`（可选 `--region-id`），默认序章。文档与 `gf-cli-debug` skill 已更新。

---

## 5. 区域分叉

**Catalog：** 外缘后 **矿脉 / 护航 / 裂隙** 并行；深渊 `prereqAny(矿脉|裂隙)`；锚点 `prereqAny(深渊|护航)`。

**任务：** CH-08「选择航线」；裂隙/护航远征挂在船体维修后；深渊/锚点远征与舰船门用 `dependsOnAny`。

**校验：** `gf validate_quests` / `gf validate_map` PASS；星图截图可见外缘港分出护航与矿脉。

---

## 截图清单

| 文件 | 内容 |
| --- | --- |
| `01-burn-debuff.png` | 战斗中灼烧图标 + 日志 |
| `02-missions-ch09-top.png` | 任务列表顶部 + 滚动条 |
| `02-missions-ch09-bottom.png` | 滚到底 CH-09 完整可见 |
| `03-battle-sim-chapter.*` | 章节胜率表 |
| `04-capture-inplace-outer.png` | 就地截外缘巡逻战（非序章） |
| `05-explore-branch.png` | 星图分叉（外缘→矿脉/护航） |
| `05-map-sector-branch.png` | `report_map` 星域层 |

---

## 遗留问题

1. 敌方卡面仍多为 PLACEHOLDER。  
2. 模拟器技能仅为大招近似，非完整技能协程。  
3. 护航舰船门槛仍偏高，分叉后「护航优先」路线需后续再调体验。  
4. Localization「No Locale」等既有 console 噪声未清。  
5. 未 push。

---

## Commit 列表

```
f39e3c3 Fix DebuffManager NRE by resolving status icons from effect type, not category.
1ccbe37 Add ScrollRect and scrollbar to the missions quest list.
56440ed Tune Boss recommended-power ratio to a 35–45% first-clear win band.
22fd946 Allow gf capture_screen battle to shoot the live fight in place.
09f9dd6 Replace linear region prereqs with a real mid-game fork and merge.
…… Document leftovers sprint (this commit).
```

