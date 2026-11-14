# Sprint：地图与关卡设计优化（map-levels）

> 分支：`design-review/p0-fixes`  
> 依据：[26-design-review.md](../26-design-review.md)、[20-stellar-map-and-navigation.md](../20-stellar-map-and-navigation.md)、[23-procedural-universe-generation.md](../23-procedural-universe-generation.md)  
> Unity：6000.0.85f2（已开 Editor；`unity` CLI / `gf`；未用 Unity MCP）

---

## 总览

| # | 主题 | Commit | 说明 |
| --- | --- | --- | --- |
| 1 | 有意义选择 + 空节点配额 | `9a9ba19` | POI 分布、宇宙种类配额、`MapDesignValidator` |
| 2 | 校验 / 可视化工具 | `135fa39` | `gf validate_map` / `report_map`、PNG+MD |
| 3 | 文档 + UI 截图 | 见下方 commit 列表最新一条 | 文档 20/23/STATUS + `Screenshots/map-levels/` |

---

## 1. 改了什么 / 为什么

**问题：** 宇宙层生成里 Normal 填料过多（约六成），星域星图 POI 只有商店/NPC/事件/虫洞且集中在外缘与裂隙，矿脉/深渊缺少资源带与遗迹侧点；玩家在「线性开战硬门」之外几乎感觉不到有意义选择。

**做法（控制范围）：**

- **不开真分叉区域前置**（P0 已否决假分叉；真分叉要改 `RegionCatalog` + EX 依赖，另开专项）。
- **星图侧点**：第八个 POI 覆盖 Shop×2 / Belt / Event×2 / Npc / Wormhole / Relic，分别挂外缘、矿脉、护航、裂隙、深渊。
- **宇宙生成**：`UniverseGenOptions` 增加 `min*` 配额与 `maxNormalRatio=0.40`；`UniverseValidator` 校验种类混合。
- **战役阶段表**：保持现有 6/6/8/8/7/8，写入文档 §2.3 与 `MapDesignValidator` 阶段带。

---

## 2. 数值 / 结构表

### 宇宙层（默认 `targetSectorCount=18`，pinned 2）

| 种类 | 最低配额 | 说明 |
| --- | ---: | --- |
| FactionCore | 2 | 势力核心 |
| Resource | 3 | 资源带 |
| Relic | 2 | 遗迹 |
| EntropyHazard | 2 | 熵雾高危 |
| Special | 2 | 中继/贸易特化 |
| Normal | ≤40% 生成节点 | 填料上限 |

种子可重复：`UniverseGenerator.Generate(seed)` + 既有 EditMode 测试。

### 第七前沿区域战役

| 区域 | 场次 | 精英 | Boss |
| --- | ---: | ---: | ---: |
| 外缘 | 6 | 1 | 1 |
| 矿脉 | 6 | 1 | 1 |
| 裂隙 | 8 | 1 | 1 |
| 深渊 | 8 | 1 | 1 |
| 护航 | 7 | 1 | 1 |
| 锚点 | 8 | 2 | 1 |

推荐战力仍由 `EncounterBattleSim` 校准（见 cards-enemies sprint）。

---

## 3. 工具

| 入口 | 输出 |
| --- | --- |
| `unity command gf validate_map --seed 42` | 设计合约 PASS/FAIL |
| `unity command gf report_map --seed 42 --size 900` | `Temp/gf-map/*.md` + universe/sector PNG |
| `Tools/gf-map-report.ps1 -Seed 42 -Label map-levels` | 可选拷到 `Screenshots/<Label>/` |

登记：`Documentation/zh-CN/tools/gf-cli-debug.md`、`.cursor/skills/gf-cli-debug/SKILL.md`、文档 23 §13。

---

## 4. 截图清单（`Screenshots/map-levels/`）

| 文件 | 内容 |
| --- | --- |
| `01-starmap-spawn.png` | 新档星图：仅外缘港 + 关卡面板 |
| `02-starmap-after-outer-beacon.png` | 外缘航标后：贸易站 + 矿脉/护航/裂隙轮廓 |
| `03-starmap-mining-pois.png` | 矿脉通关后：资源侧点与更广航网 |
| `04-level-select-outer-mid.png` | 外缘攻略中段 3/6，关卡选择 CTA |
| `05-bridge-region-progress.png` | 舰桥邻近区域 + 主线对应 |
| `map-universe-s42.png` | 种子 42 宇宙层概览 PNG |
| `map-sector-s42.png` | 第七前沿域内图 PNG |
| `map-overview-s42.md` | 同种子 Markdown 报告 |

验证：EditMode 全过；Play Mode 截图彼此不同；console 无本阶段新增 error（既有启动 NRE 噪声见 P0 遗留）。

---

## 5. 遗留问题

1. **区域硬门仍线性**——空间边可先探到护航/裂隙，开战仍走矿脉→裂隙→深渊→护航；真双线需专项改 catalog。
2. **宇宙层坐标仍偏中枢簇拥**——出生点与核心 pinned，生成节点多挤在中心附近；后续可加扇区/径向采样。
3. **POI 多为展示/挂靠**——商店/事件玩法深度仍薄；Belt/Relic 尚未接独立玩法表。
4. **舰桥「邻近区域」锁态文案**与星图揭示不完全同步（舰船门 vs 航标），体验上仍可能困惑。

---

## 6. Commit 列表

```text
9a9ba19 Enrich map choices and curb empty Normal sectors.
135fa39 Add map validate/report CLI with Markdown and PNG overviews.
（最新） Document map-levels design sync and UI screenshots.
```
