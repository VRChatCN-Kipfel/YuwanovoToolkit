# Third-Party Notices / 第三方与参考声明 — YuwanovoToolkit v1.0.0

本文件随插件源码与发布包分发（包内副本：`Editor/THIRD_PARTY_NOTICES.md`）。
This file is distributed with the plugin source and the release package
(in-package copy: `Editor/THIRD_PARTY_NOTICES.md`).

## 摘要 / Summary

- 本插件（`Editor/` 下全部 C# 与 shader 源码）为原创实现，**运行时无第三方库依赖**
  （仅 Unity Editor API 与 .NET Standard 2.1 `System.*`）。
  **不包含 GPL / AGPL / LGPL 代码，不含第三方二进制、贴图、模型、字体或参考源码副本。**
- 开发期仅参考了公开规范、算法行为与产品行为；未复制其源码，未在构建期或运行期
  链接其库/二进制，未随仓库或发布包分发。
- `VRChat SDK` 仅在用户 Unity 工程已安装时，通过反射**可选读取**其公开性能统计类型；
  插件不依赖、不分发 SDK。
- 完整合规审核见仓库根 `LICENSE_AUDIT.md`。

---

## 1. 本项目许可 / Project License

**YuwanovoToolkit** — MIT License，Copyright (c) 2026 yuwanovo contributors。
完整文本见包内 `Editor/LICENSE.md`（仓库根 `LICENSE`）。贡献即同意以 MIT 许可发布。

---

## 2. 开发期参考（不随包分发）/ Development-time references (not redistributed)

以下项目/规范/产品仅作为**开发期行为与算法参考**；最终代码在 C#/HLSL 中独立实现，
不含其源码、头文件、宏、注释、二进制或素材。

### 2.1 FFmpeg — libavfilter `vf_selectivecolor` — LGPL-2.1-or-later

- 项目：FFmpeg — https://ffmpeg.org/ ；参考文件：`libavfilter/vf_selectivecolor.c`
  （https://github.com/FFmpeg/FFmpeg ）
- 许可：GNU Lesser General Public License v2.1 or later（LGPL-2.1-or-later）
  — https://www.gnu.org/licenses/old-licenses/lgpl-2.1.html
- 参考用途：可选颜色（Selective Color）的公开算法行为 — 颜色范围权重（`max / mid / min`
  的关系）、C/M/Y/黑墨的单通道调整量、相对/绝对两种模式。
- 实现：在 `Editor/YuwanovoTuner.shader` 中以 HLSL **独立重写**（`ChannelShift`、范围权重、
  9 范围循环等），命名、表达式结构与注释均为本项目自己的实现；行为数学上等价。
  未复制 FFmpeg 的 C 源码、宏、头文件、常量表或注释；**未链接、未捆绑、未调用
  FFmpeg 库或二进制**，仓库与发布包中不含任何 FFmpeg 文件。
- 合规说明：LGPL-2.1+ 的约束适用于 FFmpeg 的文件；本项目不包含 FFmpeg 文件，故整体
  以 MIT 发布。若未来把 FFmpeg 代码、库或二进制引入本项目，必须另行遵守 LGPL
  （并更新本文件与仓库根 `LICENSE_AUDIT.md`）。
- 开发期曾查阅该公开实现以理解算法行为；本轮开源准备中已再次清理对该项目的直接
  归因注释与同名函数（见 仓库根 `LICENSE_AUDIT.md` §4）。

### 2.2 W3C CSS Color Module Level 5 — 公开规范（仅思路参考）

- URL：https://www.w3.org/TR/css-color-5/
- 参考用途：色域映射（gamut mapping）思路 — 超出 sRGB 时降低饱和度直到回到色域内，
  同时保持色相与明度。
- 仅参考公开规范描述；未复制规范文本或示例代码，未随包分发。

### 2.3 Adobe Photoshop — 产品行为参考（无代码 / 无素材）

- Photoshop、Adobe 是 Adobe Inc. 的商标。本项目与 Adobe 无关联、未获其赞助或背书。
- 参考用途：调色/色阶/色彩平衡/可选颜色/明度/着色等产品行为对照（HSL 明度语义、
  三 tone 折叠为色阶、9 范围 CMYK 墨量等）与界面命名习惯。
- **未使用**任何 Adobe 源码、SDK、插件、素材或文档文本；不调用 Photoshop；不读写
  PSD/PSB 文件（本插件只处理 Unity 贴图与材质）。

### 2.4 VRChat SDK — 可选运行环境 API（不随包分发）

- VRChat 是 VRChat Inc. 的商标。本项目为社区工具，与 VRChat 无关联、未获其背书。
- `Editor/ModelStatsModule.cs` 在检测到用户 Unity 工程已安装 `VRCSDKBase` 时，通过
  `Type.GetType("VRC.SDKBase.Validation.Performance.AvatarPerformance, VRCSDKBase")`
  等反射读取官方统计；`PhysBoneStatsModule.cs` 通过类型名（`VRCPhysBone`、
  `VRCPhysBoneCollider` 等）识别组件；若无 SDK 则回退到本地估算。
- **性能评级阈值**：`ModelStatsModule.cs` 的 30 项明细评级按 VRChat 官方文档
  《Avatar Performance Ranking System》的 PC Limits 表
  （https://creators.vrchat.com/avatars/avatar-performance-ranking-system/）与已安装 SDK 的
  `StatsLevels` 资源核对；SDK 可用时直接读取官方 `GetPerformanceRatingForCategory`。
  仅使用官方公开的阈值数字、评级名称与配色；**不复制 SDK 源码或资源文件，不分发 SDK**。
- SDK 代码不随仓库或发布包分发；使用者应自行遵守 VRChat SDK 许可协议与 VRChat
  使用条款。

### 2.5 Unity Editor API

- Unity 是 Unity Technologies 的商标。本项目仅使用 Unity Editor 的公开 API（编辑器扩展）；
  不复制、不重分发 Unity 源码或二进制；使用需遵守 Unity 的许可条款。

### 2.6 .NET / C# 标准库

- 仅使用 .NET Standard 2.1 `System.*`；无 NuGet 包、无第三方 `package.json` 依赖。

---

## 3. 第三方素材 / Third-party assets

本仓库与发布包 **不包含** 任何第三方或用户的贴图、模型、PSD、字体、图标、截图或测试样例。
README 中的徽章为 shields.io 外部图片链接；仓库不存放图片文件。

---

## 4. 许可证文本获取 / License texts

由于本仓库不分发上述第三方代码或素材，未在仓库内捆绑其完整许可文本；引用的许可文本
可在对应项目官网/仓库获取。若未来引入任何第三方代码或素材，必须把其版权声明与许可
全文加入本文件，更新 `LICENSE_AUDIT.md`，并重新检查发布包。
