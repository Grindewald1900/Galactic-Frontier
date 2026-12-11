# 占位图标生成工具（gf-icons）

可重跑的占位物品图标生成器，实现 31 号文档 §5.3 的约定。

- 脚本：`Tools/gf-icons/gf_icons.py`（Python 3 + Pillow，HPND 许可证；无其他依赖）
- 物品清单：`Tools/gf-icons/items.json`（也支持 CSV，列同 JSON 字段）
- 输出：`Assets/Resources/Images/Placeholder/<iconKey>.png`，64×64 透明底

## 用法

```powershell
python Tools/gf-icons/gf_icons.py                      # 生成清单里尚不存在的图标
python Tools/gf-icons/gf_icons.py --list-missing       # 只列出缺失的图标
python Tools/gf-icons/gf_icons.py --only outfit_,bp_   # 只生成指定前缀
python Tools/gf-icons/gf_icons.py --force              # 覆盖已有（受保护名称仍然跳过）
python Tools/gf-icons/gf_icons.py --contact sheet.png  # 同时输出总览图
python Tools/gf-icons/gf_icons.py --items my.csv --out some/dir --size 128 --font C:/Windows/Fonts/msyh.ttc
```

新增物品：在 `items.json` 里加一行，再运行脚本即可，然后让 Unity 刷新（会生成 .meta）。

## 清单字段

| 字段 | 说明 |
| --- | --- |
| key | iconKey，也是 PNG 文件名（沿用 res_ / eq_ / fac_ / con_ / bp_ / adv_ / relic_ / outfit_<角色> / frag_ 前缀） |
| label | 图标中间 1–2 个字的缩写（中文需要 CJK 字体，脚本会自动找微软雅黑 / Noto CJK） |
| category | raw、refined、component、advanced、relic、consumable、chip、fragment、equipment、blueprint、outfit、generic：决定底色和左上角小符号 |
| tier | 1–5：形状（T1 圆 / T2 方 / T3 六边形 / T4 菱形 / T5 星）和底部圆点数量 |
| rarity | 可选，E / D / C / B / A / S / SS：边框颜色（复用角色稀有度）；没有稀有度的物品用灰蓝边框 |
| zh | 中文名，仅作备注 |

## 规则

- 永不覆盖已有 PNG，除非加 `--force`；即使加了也不会写入受保护名称：`Tier*_Default`、Asra / Sernia / Magki / Ibalon / Luna 手绘、`tier_*` 角标、`bg_*`、`enemy_*`、`quest_*`、`ui_*`。
- 装备按「系」共用图标（`eq_rifle`、`eq_blade` ……），共用的 key 需要写进 `ItemIconShareRules.AllowedSharedIcons`（代码侧，另行处理）。
- 稀有度角标仍用现有 `tier_E … tier_SS`；本工具的边框颜色只是辅助。
- 现有的 Editor 菜单 `Galactic Frontier/UI/Generate Item Placeholder Icons` 只覆盖 31 号文档之前的旧物品，本工具负责新增物品；两者互不影响。
- 当前清单共 102 个：10 种 T1 原料、4 种精炼、4 种组件、4 种高阶、4 种遗物、战斗记录芯片 ×3、消耗品 ×4、图纸碎片 ×6、装备系 ×9、图纸 ×12、时装 ×42。旧物品（res_* / eq_* / fac_*）已有图标，不需要补。
