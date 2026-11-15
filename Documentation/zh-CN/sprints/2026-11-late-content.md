# Sprint：late-content（第 5–6 章完整可玩）

> 分支：`design-review/p0-fixes`（未切分支、未 push）  
> 日期：2026-11-15 · Unity 6000.0.85f2 · `unity` CLI / `gf` · 未启 Unity MCP  
> 依据：`26-design-review.md`、`2026-11-midgame.md`、`25` / `15` / `28` / `27` / `29`

---

## 总览

| # | 主题 | Commit | 截图 / 产物 |
| --- | --- | --- | --- |
| 1 | Ch5–6 主线完整化 CH-15…22 | `c956f5b` | `01–05` quest / missions |
| 2 | 新敌人 + 机制 + 胜率校准 | `93ad7fc` | `01–04` battle；`10-battle-sim-chapter.*` |
| 3 | Batch3 卡牌 + 舰船模块 | `64aaced` | `27-card-balance.md` |
| 4 | 军粮经济沉 + 18h 模拟 | `0fc9622` | `economy-sim-18h.*` |
| 5 | VisualDiff + 冲刺小结 | `66bcb4e` | `late-content-vdiff/`；diff 报告 |

EditMode：**212 passed / 0 failed**。`gf validate_quests` PASS。章节战斗曲线 `Targets within ±22%: OK`。

VisualDiff（`Screenshots/diff/late-content-vdiff/report.json`）：`formation` / `explore` / `mainmenu` **pass**（无 chrome 退化）；`missions` / mid 战斗对 prologue 基线 **fail**（内容不同属预期，非布局回退）。

---

## 1. 第 5–6 章主线

**为什么：** midgame 只落了骨架（CH-15…18 各 2 条），遭遇未绑进任务完成条件。

**落地：** 扩展为每章 4 条完整链（总 Story 23 / Catalog 63）：

| 章 | 编号 | questId | 钉子 |
| --- | --- | --- | --- |
| 5 | CH-15…18 | `ch5_line_tier` → `ch5_static_clear` → `ch5_module_push` → `ch5_ration_prep` | 产线 T2、`enc_mid_static`、模块≥10、军粮出击准备 |
| 6 | CH-19…22 | `ch6_rare_stock` → `ch6_overcharge_clear` → `ch6_echo_scout` → `ch6_second_signal` | 残片≥5、`enc_mid_overcharge`、`enc_mid_echo`、`enc_mid_signal` |

文档 `25-mvp-quest-flow.md` §1.2 已改为「完整」；`gf-verify` / `jump_quest` 认 CH-15…22。

---

## 2. 敌人与机制

| 遭遇 | 档 | 机制 | 胜率（80 场 seed=42） | 目标带 |
| --- | --- | --- | ---: | --- |
| `enc_mid_patrol` | Normal | — | **85.0%** | 80–90% |
| `enc_mid_static` | Elite | `static_field` | **58.8%** | 60–70% |
| `enc_mid_overcharge` | Elite | **`overcharge`（新）** | **65.0%** | 60–70% |
| `enc_mid_echo` | Normal | **`echo_pulse`（新）** | **85.0%** | 80–90% |
| `enc_mid_signal` | Boss | `signal_jam` | **38.8%** | 35–45% |

头像：`gf-comfy` Illustrious → `enemy_mid_overcharge` / `echo` / `patrol`（SOURCES.md 自动追加）。遭遇仍为任务绑定残存战（未并入锚点战役阶段，以免抬高 CH-10 航标门槛）。

---

## 3. 玩家卡牌 / 模块

- Batch3：`Pax`（Warrior 眩晕）、`Ion`（Magician 冻结）、`Seraph`（Mechanician 灼烧）、`Flint`（Assassin 灼烧）；抽卡权重 **6**。
- 舰船：`mod_nav_mesh`（scan）、`mod_capacitor`（energy）。
- 数值表：`27-card-balance.md` + `CardBalanceRules.RosterKits()`。

---

## 4. 经济（18h → Ch6 结束）

权威：`Screenshots/late-content/economy-sim-18h.*`

| Hour | Ch | Iron | Scrap | Kits | Nav | Credits |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1 | 1 | 238 | 0 | 0 | 0 | 130 |
| 10 | 4 | 2194 | 0 | 0 | 4 | 30 |
| 18 | 6 | 3306 | 0 | 0 | 8 | 50 |

观察：废料/维修包持续打到 0；残片个位数（满足 CH-19≥5 且无商店通胀）；军粮在 Ch5–6 流入并消耗；铁矿仍偏高但有软卖。

---

## 5. 截图清单（`Screenshots/late-content/`）

| 文件 | 内容确认 |
| --- | --- |
| `01-quest-ch5_static_clear.png` | CH-16 静电清扫进行中 |
| `02-quest-ch5_ration_prep.png` | CH-18 出航口粮进行中 |
| `03-quest-ch6_overcharge_clear.png` | CH-20 过载编队进行中 |
| `04-quest-ch6_second_signal.png` | CH-22 第二前沿信号进行中 |
| `05-screen-missions.png` | 任务面板 |
| `01-battle-enc_mid_patrol.png` | 工坊巡逻 |
| `02-battle-enc_mid_overcharge.png` | 过载编队 |
| `03-battle-enc_mid_echo.png` | 回声侦察 |
| `04-battle-enc_mid_signal.png` | 信号 Boss |
| `10-battle-sim-chapter.md/.csv` | 胜率表 |
| `economy-sim-18h.md/.csv` | 经济曲线 |
| `late-content-vdiff/` | VisualDiff 回归 |

---

## 遗留

- 章节 UI 仍把 midgame 故事挂在「第一章」页签下（display 分组待 UI 冲刺）。
- `enc_mid_*` 未进 `NodeCampaignCatalog` 主战役（有意：避免抬高锚点航标门槛）。
- 铁矿 / 晶砂 / 真菌库存偏高；可再加深产线沉或采集软卖。
- 无关脏文件（`.meta` / `.plastic` / `.vscode`）未提交。

---

## Commit 列表（本阶段）

```
c956f5b Complete Ch5-6 story quests CH-15 through CH-22.
93ad7fc Add Ch5-6 residual enemies with overcharge and echo_pulse.
64aaced Add late-content roster Batch3 and midgame ship modules.
0fc9622 Keep field rations as a Ch5-6 economy sink through chapter 6.
66bcb4e Document late-content sprint and VisualDiff results.
02e0235 Fill late-content sprint commit hash for the summary row.
```
