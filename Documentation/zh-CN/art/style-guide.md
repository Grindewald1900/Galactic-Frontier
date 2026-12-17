# 《Galactic Frontier / 群星边境》美术风格与 AI 生成规范

> 文档类型：美术管线规范（`Tools/gf-comfy` Prompt 模板与验收依据）  
> 视觉令牌权威：`Assets/Resources/Scripts/UI/Nexus/NexusTheme.cs`、[09-figma-ui.md](../09-figma-ui.md)  
> 叙事世界观权威：[03-worldbuilding.md](../03-worldbuilding.md)

---

## 1. 美术定位与核心气质

本作围绕「**群星断航三百年 → 驾驶残破开拓舰重启航网**」展开，整体美术气质为 **硬朗写实风格化的深空科幻（Stylized Hard-Surface Sci-Fi）**：

- **克制而精密的工业感**：外露铆接、磨砂涂装、损伤修补痕迹与微弱导流光槽，体现「废墟中拼装维持运转」的开拓者处境。
- **高对比 UI 适配性**：所有资产最终服务于桌面端 `1920 × 1080` 的 `AppShell` 与战斗界面，必须压低环境杂讯，以清晰剪影和主次光源确保信息一眼可读。
- **两大阵营视觉锚点**：
  - **边境卫队（Frontier Guard）**：制式深海军蓝涂装、开拓局金色徽记（`#E8A832`）、规整装甲分块与冷青（`#38BDF8`）全息观测组件。
  - **裂隙商盟（Rift Syndicate）**：旧世代拼装宇航服、哑光炭灰/暗青织物、裸露管线与裂隙紫（`#A78BFA`）相位改造件。

---

## 2. 调色板（Nexus Palette）

严格对齐 `NexusTheme.cs`，禁止生成高饱和糖果色或全屏过曝亮白背景。

| 角色 | 名称 | Hex | 使用比例与场景 |
| --- | --- | --- | --- |
| 主背景基底 | Background / Deep Navy | `#07091A` | 深空底色、Icon/Portrait 棚拍背景底、画面暗部阴影 |
| 面板与表面 | Surface / SurfaceRaised | `#0D1228` / `#111830` | 建筑/舰体结构主色、星云暗层、卡牌下半部遮罩基底 |
| 结构描边 | Border / Slate | `#28324D` / `#64748B` | 金属倒角、工业骨架、冷调中间灰 |
| **核心主亮点** | **Nexus Gold** | **`#E8A832`** | 航标核心、高等级装备/稀有焦点、暖侧光与主信号光 |
| **核心冷科技** | **Nexus Cyan** | **`#38BDF8`** | 群星航网连线、护盾/能源导流槽、冷主光与边缘光 |
| 生物 / 修复 | Nexus Green | `#34D399` | 合成菌毯、维生模块、耐久修复指示 |
| 熵雾 / 相位 | Rift Purple | `#A78BFA` | 量子裂隙、航网残片、异常相位能量 |
| 敌对 / 过载 | Danger Red | `#F87171` | 失控机械警报灯、高危目标弱点、危险提示 |

**配比法则（70 / 20 / 10）**：70% 深海军蓝与冷炭灰暗部 + 20% 哑光金属/装甲中间色 + 10% Nexus 金或青高饱和能量发光。

---

## 3. 光照规范（Lighting）

1. **三点式冷暖强对比**：
   - **主光（Key Light）**：45° 顶侧冷青或冷银白方向光，勾勒立体体积与金属结构面。
   - **轮廓光（Rim Light）**：强边缘光（优先 Nexus 金 `#E8A832` 或 Nexus 青 `#38BDF8`），把主体从 `#07091A` 深色 UI 底板上清晰剥离。
   - **补光（Fill）**：低强度深海蓝环境反光，保留阴影层次但绝不死黑成一团。
2. **材质控制**：以哑光喷漆、拉丝钛合金、碳纤维与微发光玻璃为主；避免塑料感强镜面高光或全局均匀平光。
3. **自发光克制**：能量线条集中在核心/接口/眼部/护盾边缘，切忌整张图泛滥霓虹光晕。

---

## 4. 剪影规范（Silhouette）

1. **纯色剪影辨识**：将图片缩放到目标尺寸并转为纯剪影时，玩家应能在 0.5 秒内认出物品类别（枪械/护甲/矿石/核心）或角色职业特征（重装/侦察/工程/相位术士）。
2. **大块面优先**：合并细小零件，用明确的主体几何与辅助翼/手柄/管线形成大小对比（大轮廓 70% + 中结构 25% + 细微点缀 5%）。
3. **抠图友好边界**：`icon` 与 `portrait` 需保持**闭合、清晰、无半透明碎毛刺**的外轮廓，避免烟雾、半透明火焰或细碎漂浮颗粒贴边，确保 `rembg` 自动抠图边缘干净。

---

## 5. 分类型构图与尺寸规范（Composition per Type）

### 5.1 `icon`（道具 / 资源 / 装备 / 设施图标）

- **目标尺寸**：以 `512 × 512` 生成底图 → 经 `rembg` 去背景后以 Lanczos 缩放输出 **`64 × 64` PNG（RGBA）**（与 `Assets/Art/Placeholder/` 既有占位图标尺寸一致）。
- **48–96px 可读性硬约束**：
  - UI 中常见展示尺寸为 `28px`、`48px`、`64px`（详情/工坊格位最高 `96px`）。
  - **单一主体居中**，推荐略带倾斜角（约 30°–45°）或 3/4 等轴微俯视透视，最大化占满画幅有效区域。
  - **严禁**：多物体散落、复杂场景背景、细如发丝的线框/天线、图内文字或角标。
  - 在 `48 × 48` 预览下，主物体轮廓与高光分区必须依然清晰不糊。

### 5.2 `portrait`（舰员 / 敌方角色立绘）

- **目标尺寸**：生成 **`768 × 768`** → 经 `rembg` 去背景输出 **`768 × 768` PNG（RGBA）**。
- **构图规范**：
  - 胸部/肩部以上半身或头像特写，人物略微侧身（15°–30°），视线朝向画面中轴或略偏前。
  - 头顶预留 8–10% 余量，避免被 `NexusCardVisual` 的 `TierFrameSprite` 边框或圆形/方形头像框裁切头部。
  - 生成阶段使用纯暗海军蓝（`#07091A`）棚拍底，不加场景杂物，确保抠图后边缘无杂色泛边。

### 5.3 `card-art`（完整卡牌插画 / 事件插画）

- **目标尺寸**：生成并输出 **`768 × 1024` PNG（3:4）**（保留完整背景，不执行 `rembg`）。
- **构图规范**：
  - 主体位于画面**上半区**（黄金分割点附近）。
  - **下半区**保持低对比度暗色调（深蓝/阴影/烟尘渐变），以便游戏内叠加卡牌名称、费用、能级徽章与说明文字。
  - 环境元素服务叙事：星港栈桥、裂隙残骸、熵雾星云或古代航网锚点。

### 5.4 `background`（主界面 / 星图 / 界面全屏背景）

- **目标尺寸**：生成并输出 **`1920 × 1080` PNG（16:9）**（不执行 `rembg`）。
- **构图规范**：
  - 宏观深空尺度的环境远景：深空星野、破损航网环带、远方恒星/中枢微光或空间站剪影。
  - **UI 护眼与降噪原则**：画面中央及左侧导航区域（约 `x: 0–220px`）保持低频、低对比暗海军蓝（`#07091A`–`#0D1228`），高光亮点（Nexus 金/青）放置在右侧或上缘远景，避免干扰前景文字与按钮阅读。
  - 画面中不得出现近景人物立绘、HUD 框线或文字水印。

---

## 6. Prompt 模板基线（与 `Tools/gf-comfy/config.json` 同步）

| 类型 | 默认引擎 | 工作流模板 | 输出尺寸 | `rembg` | 默认种子 | 核心 `stylePrefix` |
| --- | --- | --- | --- | :---: | :---: | --- |
| `icon` | **z_image** | `workflows/z_image_icon_api.json` | `64×64`（生成 `512×512`） | 是 | `42001` | `flat game item icon, clear silhouette, nexus gold and cyan accents, readable at 48-96px, centered, transparent background,` |
| `portrait` | **illustrious** | `workflows/portrait_api.json` | `768×768` | 是 | `42002` | `anime sci-fi character portrait, head and shoulders, readable face, galactic frontier crew or enemy, dark void background,` |
| `card-art` | **illustrious** | `workflows/card_art_api.json` | `768×1024` | 否 | `42003` | `vertical card illustration, sci-fi anime, subject upper half, dark lower half for UI overlay, galactic frontier,` |
| `background` | **z_image** | `workflows/z_image_background_api.json` | `1920×1080`（潜空间 `1280×720` 再缩放） | 否 | `42004` | `cinematic space background, deep navy, subtle gold cyan stars, center negative space for UI, galactic frontier,` |

### 6.1 模型对比结论（art-pass / 2026-11）

同题同种子对照（`compare_*_s43001/02`，见 `Assets/Art/Placeholder/Generated/`）：

| 类型 | Illustrious XL | Z-Image Turbo | **选用** |
| --- | --- | --- | --- |
| Icon | rembg 后易碎边/糊成噪点，小尺寸轮廓不稳 | 剪影清晰、金/青高光可读、抠底干净 | **z_image** |
| Background | 易出文字水印、近景舰体占满 UI 中区 | 深海军蓝负空间、星云偏右上，适合星图/战斗底板 | **z_image** |
| Portrait / Card-art | 动画头肩立绘更贴风格指南 | 写实偏强，角色一致性弱于 Illustrious | **illustrious** |

Z-Image 权重：`diffusion_models/z_image_turbo_bf16.safetensors` + `text_encoders/qwen_3_4b.safetensors` + `vae/ae.safetensors`（Apache-2.0，见 `third-party-licenses.md`）。批量出图后务必 `gf_comfy.py --free` 释放显存。

> 补充或调整 Prompt 模板时，应先更新本文档再同步修改 `Tools/gf-comfy/config.json`，保证美术产出与程序调用一致。
