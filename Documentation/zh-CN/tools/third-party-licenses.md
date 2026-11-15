# 第三方工具库许可证登记

> 仅登记本项目为商用明确允许的开源库（MIT / BSD / ISC / Apache）。Unity 自带包与已有插件不在此重复列出。

| 库 | 用途 | 许可证 | 版本 / 来源 | 引入阶段 |
| --- | --- | --- | --- | --- |
| LitMotion (`com.annulusgames.lit-motion`) | UI / 战斗卡牌动效 | MIT | **2.0.2** via UPM git `https://github.com/annulusgames/LitMotion.git?path=src/LitMotion/Assets/LitMotion` | tooling |
| UIEffect (`com.coffee.ui-effect`) | 稀有度发光 / 灰度 / 选中描边 | MIT | **5.11.9** via UPM git `https://github.com/mob-sakai/UIEffect.git?path=Packages/src#5.11.9` | tooling |
| LeanTween | 既有 Nexus 按钮按压缩放 | MIT | 项目内 `Assets/LeanTween/`（已有，未新增副本） | 既有 |
| DOTween | 既有卡牌翻转 / 部分序列 | 见 Demigiant 许可（既有） | `Assets/Plugins/Demigiant/DOTween` | 既有 |

**Mask / ScrollRect：** UIEffect 通过 `IMaterialModifier` 作用在 Graphic 上，与 uGUI Mask / RectMask2D / ScrollRect 兼容；稀有度采样模糊强度限制在 `UiEffectRules.MaxSamplingForMaskedUi`（0.35）以内，避免裁剪发糊。

后续条目（ParticleEffectForUGUI、pixelmatch、rembg 等）在对应子项落地后追加到本表。
