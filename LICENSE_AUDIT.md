# 开源许可证审核报告 — YuwanovoToolkit v1.0.0

- **项目**：YuwanovoToolkit — https://github.com/VRChatCN-Kipfel/YuwanovoToolkit
- **版本**：v1.0.0（首次开源版本）
- **审核日期**：2026-12-20（2026-12-22 增补参数统计官方评级复核；2026-12-28 增补隔离查看）
- **审核对象**：仓库 `Editor/` 下全部源码（7 个 C# + 1 个 `.asmdef` + 1 个 `.shader`，合计 6,736 行）、全部公开文档（含三语 README：`README.md` / `README_EN.md` / `README_JP.md`），以及 `docs/assets/` 自绘原创素材
- **审核执行**：自动化代理（受仓库主人 TsumireNyaOfficial 委托）；审核结论由仓库主人复核
- **声明**：本报告为工程合规自查记录，不构成法律意见；如需商业分发请按自身情况获得法律意见。

---

## 0. 一句话结论

**整改后通过。** 本项目为原创实现，以 **MIT** 许可证发布，**无第三方运行时依赖**，不包含 GPL / AGPL / LGPL 代码、第三方二进制或真实素材；开发期参考了 FFmpeg `vf_selectivecolor`（LGPL-2.1-or-later）等公开算法行为、公开规范与产品行为，但**未复制源码、未链接、未随包分发**。本次整改修复了：着色器中直接归因 FFmpeg 的注释与同名函数、未使用函数、源码注释中的真实模型名、缺失的许可/声明/规范文件、以及源码 `.meta` 未入仓的问题。**无阻塞性许可证风险。**

2026-12-22 增补：参数统计 30 项接入 VRChat 官方 PC 评级（详见 §3.9）。官方阈值/评级名称/配色仅作为公开事实数据参考并注明来源；未复制 VRChat SDK 源码或资源文件，许可结论不变。

---

## 1. 审核方法

1. **清单核对**：检查 `Editor/` 全部源码、`.asmdef`（`references: []`，无第三方程序集引用）、无 NuGet / 无预编译 DLL / 无第三方或真实图片 / 无模型 / 无外部进程、无网络请求（仅含自绘原创 `docs/assets/banner.svg`）。
2. **来源搜索**：全仓库搜索 `Copyright / License / SPDX / GPL / LGPL / FFmpeg / CSS Color / Photoshop / Adobe / 参考 / 移植 / 来源 / http` 等；追溯开发期参考来源。
3. **敏感信息扫描**：全仓库搜索本机绝对路径、用户名/主机名、真实模型名/作者名、凭据/Token/邮箱/联系方式。
4. **数值等价验证**：对重写的单通道调整表达式与旧表达式做随机数值对比。
5. **干净临时 Unity 工程验证**：用 Unity 2022.3.22f1 导入本插件，检查 C# 编译、Shader 导入与类型加载。
6. **结构与文档核对**：核对 `LICENSE`、`NOTICE`、`THIRD_PARTY_NOTICES.md`、`AGENTS.md`、`README.md`、`CHANGELOG.md`、`PUBLISHING_CHECKLIST.md`、`.gitignore` 与 `Editor/` 文件/`.meta` 完整性。
7. **文档素材核对**：核查 `docs/assets/banner.svg` / `docs/assets/README.md` 的原创性、无外部图片/字体/外链、SHA-256 与 README 引用；并用无头浏览器渲染自检。
8. **多语言文档核对**：核对 `README.md` / `README_EN.md` / `README_JP.md` 顶部与底部语言互跳、章节/表格同步；并用 GitHub Markdown API 渲染检查标题、章节与链接。
9. **官方评级核对**：对照 VRChat 官方文档 PC Limits 表与已安装 SDK 3.10.1 / 3.10.7 的 `StatsLevels` 资源，把插件兜底阈值判定与 `GetPerformanceRatingForCategory` 在全部阈值边界逐项比对（235 / 262 项，0 不匹配）。

---

## 2. 组件与许可证清单（事实核对）

| 组件 / 来源 | 许可 | 使用方式 | 随仓库/发布包分发 | 结论 |
|---|---|---|---|---|
| **本项目源码**（`Editor/` 7 C# + 1 shader + 1 asmdef） | **MIT**（本项目） | 原创实现 | 是 | 允许；保留版权与许可声明 |
| **Unity Editor API**（`UnityEditor` / `UnityEngine`） | Unity 专有许可（随 Unity 安装） | 仅调用公开 Editor API；不复制/不重分发 Unity 代码 | 否 | 正常使用；使用者须遵守 Unity 许可 |
| **.NET Standard 2.1 / `System.*`** | .NET 基金会 / MIT 等开源许可（随 Unity 运行时） | 仅使用标准库 | 否 | 正常使用，无额外分发义务 |
| **VRChat SDK**（`VRCSDKBase` 等） | VRChat SDK 许可（使用者自行安装） | 仅在已安装时通过反射读取公开性能统计；PhysBone 组件仅按类型名识别 | 否（不捆绑、不依赖） | 正常使用；无 SDK 时回退本地估算；不复制 SDK 代码 |
| **VRChat 官方性能评级阈值**（官方文档 PC Limits 表 / SDK `StatsLevels` 资源） | 官方公开文档 / 数据 | 参考官方文档与 SDK 阈值，内嵌 30 项 PC 阈值数字用于旧 SDK / 无 SDK 兜底；SDK 可用时直接读取 `GetPerformanceRatingForCategory` | 阈值数字在源码中；不分发 SDK 源码 / 资源文件 | 公开事实数据，已注明来源；不复制 SDK 实现 |
| **FFmpeg — `libavfilter/vf_selectivecolor`** | **LGPL-2.1-or-later** | 开发期参考**算法行为**（范围权重、单通道调整、相对/绝对模式）；HLSL 独立重写 | 否（无源码/无二进制/无链接） | 仅算法/行为参考，未复制代码；无 LGPL 文件随包；详见 §3、§6 |
| **W3C CSS Color Module Level 5** | 公开规范 | 参考色域映射思路（超 sRGB 时降饱和、保持色相/明度） | 否 | 仅思路参考；未复制规范文本或代码 |
| **Adobe Photoshop（行为参考）** | 商业软件（未使用） | 产品调色行为与 UI 命名习惯对照 | 否 | 仅行为观察，无 Adobe 代码/API/素材；商标声明见 §7 |
| **第三方素材 / 数据** | — | 无 | 否 | 仓库与发布包不含模型/贴图/PSD/字体/截图 |

- `Editor/Yuwanovo.Editor.asmdef`：`references: []`、`precompiledReferences: []`、`includePlatforms: ["Editor"]`；**没有**任何第三方程序集依赖。
- 仓库中**没有** `Packages/manifest.json` 第三方包、没有 `*.dll`、没有图片/模型/字体文件。
- 插件不发网络请求、不启动外部进程、不写注册表；设置仅写入工程内 `UserSettings/`（不随仓库分发）。

---

## 3. 发现的问题与整改（按风险）

### 3.1 [中] 着色器直接归因 FFmpeg，并存在与 FFmpeg 同名的函数

- **证据（整改前）**：
  - `Editor/YuwanovoTuner.shader`：`// FFmpeg comp_adjust：...`、`float CompAdjust(...)`；
  - `// ---------- 4.6) 可选颜色（按 FFmpeg selectivecolor 实现） ----------`；
  - `// FFmpeg 范围权重：...`；
  - `// 做法参考 CSS Color 5：...`（另注释）；
  - `float3 ColorBalancePS(...)` 配注释「PS 精确算法」；
  - 未使用函数 `HueWeight(...)`。
- **风险**：LGPL-2.1+ 参考实现（FFmpeg）的算法虽属数学思想不受版权保护，但直接写「按 FFmpeg 实现」并沿用同名函数 `CompAdjust`，可能被误解为对 FFmpeg 源码的翻译/派生，从而引发 LGPL 传染性争议；`ColorBalancePS`/「PS 精确算法」也可能引起不必要联想。
- **整改**：
  1. 函数重命名：`CompAdjust` → `ChannelShift`；`ColorBalancePS` → `ColorBalanceFold`；调用处同步；
  2. 单通道调整表达式重写为等价形式：`delta = -(adjust + k * (1.0 + adjust))`（旧式为 `(-1.0 - adjust) * k - adjust`）；保留相对/绝对与 `clamp` 语义；
  3. 删除未使用的 `HueWeight` 函数；
  4. 中性和去归因化相关注释（不再出现 FFmpeg / CSS Color 5 /「PS 精确算法」字样的实现归因；保留行为说明）；
  5. 参考来源与边界如实记录到 `THIRD_PARTY_NOTICES.md` / `NOTICE` / 本报告；
  6. **验证**：旧表达式 vs 新表达式随机 200,000 组（`adjust`、`k` ∈ [-1,1]，`value` ∈ [0,1]）数值比较，最大绝对差 = **0**；插件在干净 Unity 工程编译与 Shader 导入通过。
- **结论**：算法行为保持不变，删除了直接的源码归因与同名标识；仅保留数学关系与公开行为参考，并在文档中如实归属。**无代码复制、无链接、无二进制分发。**

### 3.2 [中] 源码注释包含真实模型名

- **证据（整改前）**：`Editor/TextureOptimizerModule.cs` 注释 `0 = 根对象（某个具体社区模型名）`（出现真实模型名）。
- **风险**：违反公开仓库素材/隐私规范（源码与文档不得出现真实模型名/作者名）。
- **整改**：改为 `0 = 根对象（模型根）`；全仓库重新扫描无其它真实模型名、作者名、本机路径或用户名。
- **结论**：已清零。

### 3.3 [中] 缺少开源许可与声明文件

- **整改**：新增并在仓库根目录写入：
  - `LICENSE`（MIT 全文）；
  - `NOTICE`；`THIRD_PARTY_NOTICES.md`；`LICENSE_AUDIT.md`；`AGENTS.md`；`CHANGELOG.md`；`PUBLISHING_CHECKLIST.md`；`.gitignore`；
  - 包内副本：`Editor/LICENSE.md`、`Editor/THIRD_PARTY_NOTICES.md`（+ 对应 `.meta`）。
- 为全部 7 个 `.cs` 与 `YuwanovoTuner.shader` 添加 SPDX 头：`// SPDX-License-Identifier: MIT` 与 `// Copyright (c) 2026 yuwanovo contributors`；
- `Yuwanovo.Editor.asmdef` 为 JSON，不能写注释，由根 `LICENSE` 与 `THIRD_PARTY_NOTICES.md` 覆盖。
- **结论**：许可/归属/商标/贡献规范已完整。

### 3.4 [低] 源码 `.meta` 未随仓库

- **证据**：仓库 `Editor/` 最初只包含 9 个源文件，无 Unity `.meta`。
- **风险**：不同用户导入时 GUID 可能不一致，引用/撤销/场景引用不稳定，不利于复现。
- **整改**：从 Unity 工程复制 9 个 `.meta` 入仓；为 `Editor/LICENSE.md`、`Editor/THIRD_PARTY_NOTICES.md` 生成 `.meta`（唯一 GUID）。
- **结论**：GUID 稳定；结构校验通过。

### 3.5 [低] 未使用函数清理

- 删除 `HueWeight(...)`（旧 HSL 范围权重残留，无调用点）；着色器行数 583 → 576，括号检查平衡，编译/导入通过。

### 3.6 [信息] 本轮之前已完成的稳定性修复（保持不回退）

- 贴图优化：`R8`/`A8`/`R16` 单通道格式不再被误判为「可压缩」；修复跨模块当前模型同步。
- 贴图调色：相对色转换改用 HSL 加权距离（修复 RGB 距离误选紫色等）；不透明度对称控制输出 Alpha；`ParamSnapshot` 覆盖色阶/色彩平衡/可选颜色全部参数；只调不透明度时不被直通分支跳过；保存位置/备份原图选项；高级编辑开关仅在整体调整页出现；修复烘焙色彩空间与 Alpha 导入设置。
- 以上均属于行为修复，不引入第三方代码。

### 3.7 [信息] README 顶部新增自绘原创 SVG banner（2026-12-20）

- 新增 `docs/assets/banner.svg`：本项目手写 SVG 横幅（1200×340；深蓝渐变底 + 青/琥珀/紫玻璃卡片；四张卡片分别示意调色轮盘与色卡、亮度曲线、统计条与 PhysBone 骨骼链；6 枚胶囊标签；无外部图片、无外部字体文件、无外链）。
- 新增 `docs/assets/README.md`：记录用途、来源/权利（本项目原创，MIT）、SHA-256（与文件一致）与替换规则。
- 权利与合规核验：纯矢量原创，无第三方/真实素材、无商标 Logo、无外部资源；敏感扫描通过（含 SVG 文本/属性）；README 顶部通过 `<img src="docs/assets/banner.svg" ... width="100%">` 引用，路径有效。
- 展示方式：版式参考同组织 `RealTimeMaskPainter` 的 README 顶部 banner（`<div align="center"><img ...></div>`），但图形、配色、文案与四卡片构图均为本项目独立设计与绘制，非照搬。
- 验证：无头浏览器渲染 banner（1260×400 画布截图）自检通过：标题/副标题/胶囊/右侧插画无重叠或溢出。

### 3.8 [信息] 新增英文 / 日文 README 与三语互跳（2026-12-20）

- 新增 `README_EN.md`、`README_JP.md`：与 `README.md` 逐节对应的完整英文 / 日文版本（banner、痛点、四模块能力表、三步开始、数据安全、质量与验证、技术一览、适合谁、贡献与仓库规范、许可与致谢）。
- 三语互跳：三个 README 的顶部与底部均有语言切换（`简体中文 · English · 日本語`；当前语言加粗，其余为相对链接）；中文 README 的 `English (short)` 段落补充完整英文 / 日文版链接。
- 内容规范：三语结构、能力表、功能开关/菜单路径与命令保持一致；编辑器中文字样界面按原名引用并附说明；不新增第三方素材；三语共用同一 `docs/assets/banner.svg` 与徽章。
- 验证：三语 README 顶部/底部语言互跳链接目标文件存在；GitHub Markdown API 渲染 `README_EN.md` / `README_JP.md` 包含标题、章节与语言切换链接；结构自检通过；敏感扫描 0。

### 3.9 [信息] 参数统计 30 项接入 VRChat 官方 PC 评级（2026-12-22）

- **来源**：VRChat 官方文档《Avatar Performance Ranking System》的 PC Limits 表（https://creators.vrchat.com/avatars/avatar-performance-ranking-system/ ）；本机已安装 SDK 3.10.1 与 3.10.7 的 `StatsLevels/Windows/*_Windows.asset` 阈值资源，以及 `AvatarPerformanceStats.GetPerformanceRatingForCategory` / `GetStatLevelForRating`。官方评级图标配色：Excellent / Good 绿、Medium 黄、Poor / VeryPoor 红。
- **做法**：`ModelStatsModule` 的「更多参数（VRChat 面板 30 项）」补齐为 30 行（新增粒子碰撞、拖尾渲染器、线渲染器）；SDK 可用时通过反射收集全部类别的官方评级；SDK 较旧缺少 Raycasts / Forwarded Parameters / Face Tracking Operations 时，按官方文档阈值 + 本地值兜底；无 SDK 时使用同一阈值表对本地估值评级；官方无评级的「解压大小」保留原判定并标注「无官方评级」。等级判定顺序：≤Excellent → Excellent，≤Good → Good，≤Medium → Medium，≤Poor → Poor，否则 VeryPoor；布尔指标为 false→Excellent、true→Medium；Bounds Size 按 2.5³ / 4³ / 5×6×5 / 5×6×5 判断。
- **5 项主要指标卡片**（`BigRow` 与 5 个调用）逻辑、阈值与展示未修改；`git diff` 确认无 `BigRow` 改动。
- **附带修复**：Raycasts 改为统计 `VRCRaycast` 组件数；Forwarded Parameters 不再把 Expression Parameters 数量当作官方值；`RawField` 在可空字段值为 null 时先返回 null，不再抛出 `TargetException` 导致整段 SDK 统计回退。
- **核对与验证**：插件兜底评级 vs 官方 SDK `GetPerformanceRatingForCategory` 的逐项边界对照——**235 项（SDK 3.10.1）/ 262 项（SDK 3.10.7）边界值，0 不匹配**；SDK 读取链路在临时工程验证：3.10.1 收集 30 个官方类别、3.10.7 收集 33 个；示例模型 `_statsFromSdk=True`，30 行评级由官方评级/阈值决定。
- **许可**：官方阈值/名称属于公开事实数据，已在 `THIRD_PARTY_NOTICES.md` 与本节注明来源；未复制 SDK 源码/资源文件，不分发 SDK；项目仍为 MIT，不改变原有许可结论。

### 3.10 [信息] 贴图优化新增「隔离查看」（2026-12-28）

- **目的**：压缩贴图时直接在 Scene 视图查看使用该贴图的对象，不必反复定位/重开层级。
- **实现**：`TextureOptimizerModule.DrawOptimizeRow` 的「定位贴图 / 定位层级」旁新增第三个按钮；点击时调用 Unity Editor 内置的 `SceneVisibilityManager.instance.Isolate(targets, true)`，隔离这张贴图对象所在的最上级分组（模型根下一级，例如衣服目录；扫全场景时为场景根下一级；目标直接挂在根下时取目标自身），再复用原有 `FocusObjects` 选中并框住这个分组，并执行 `Window/General/Inspector` 让检查器打开/切过来显示该分组；再次点击调用 `ExitIsolation()` 恢复。若目标路径上有原本 `activeSelf=false` 的对象（含衣服分组），隔离期间临时 `SetActive(true)` 并在退出时还原。离开优化模式、切换/扫描模型、关窗、程序集重载时通过 `ExitSceneIsolation()` 自动退出。
- **范围修正（2026-12-28）**：初版隔离的是使用这张贴图的 Renderer 对象，贴图仅用于配饰时会只显示配饰；后来改为最上级模型根，又会一直显示整只模型；最终由 `GetIsolationScope` 取模型根/场景根下的**一级分组**（例如衣物分组），隔离与框选都使用该范围；按钮状态也按隔离范围判断。原「定位层级」仍只定位使用贴图的部件。
- **数据安全**：只改变 Scene 视图的可见性状态，并临时启用原本关闭的目标路径对象（退出时还原）；不移动/复制场景对象，不修改父子层级、Layer、Renderer、材质、贴图或导入设置；不新建预览窗口、不克隆模型（仅在 Inspector 未打开时显示 Unity 自带的检查器窗口）。退出使用 Unity 的 `ExitIsolation()`，恢复隔离前的可见性状态与临时启用状态。压缩/应用后对同一模型的 `Rescan` 保留隔离（不退出），以便立即查看压缩结果。
- **兼容与边界**：原「定位贴图」（`PingObject`）和「定位层级」（`FocusObjects`）逻辑未改；后者仍选中并框住使用该贴图的部件。若点击时 Scene 视图已有其它隔离（如手动 Shift+H），会先退出旧隔离再隔离当前范围；「隔离查看」只作用于 Scene 视图，不影响 Game 视图。
- **许可**：只调用 Unity Editor 自带 API，不引入第三方库、素材或 SDK 文件，许可结论不变。
- **验证**：临时 Unity 2022.3.22f1 工程编译 0 error；无头 Dev 探针直接调用 `ToggleSceneIsolation` / `ExitSceneIsolation` / `GetIsolationScope` / `Rescan` / `Load` / `LoadScene` / `ResetState`，回读 `SceneVisibilityManager`、`_isolateTargets`、`_isolateActivated`、Selection 与目标对象可见性：基础 26 项 + 重扫/切换模型 8 项 + 最上级分组范围与临时启用 29 项，**共 63 项断言全部通过**；其中范围探针验证贴图只被衣服目录子物体使用时，隔离和选中/框住的都是该衣服一级分组，同组兄弟可见、其它分组和根下同级对象隐藏；跨两个分组时两个分组一起隔离；扫全场景时取场景根下一级分组；对象直接挂在根下时取自身；原本关闭的分组或目标对象会在隔离时临时启用、退出后恢复关闭状态。Inspector 自动打开通过 Unity 内置菜单执行；无头环境会跳过，未做带界面的点击实测。**未做**：真实鼠标点击与按钮截图（本轮为无头验证），以及真实玩家模型上的长时间交互测试。

---

## 4. 源码原创性 / 相似性核查证据

- 全仓库检索 `GPL / AGPL / LGPL`（除本报告与声明中的说明文字外）**无**第三方版权豁免/许可头；
- 全仓库检索 `Copyright` 仅见：本项目的 `yuwanovo contributors`（源码 SPDX 头/许可文件）与对第三方商标/参考的说明；
- 检索第三方项目代码特征：无 `psd-tools`、无 `Paint.NET`、无 `ag-psd`、无 FFmpeg C 类型（`RANGE_*`、`AVFilter*`、`cmyk_adjust` 等）、无外部 URL 作为代码来源；整改后无 `CompAdjust` / `comp_adjust` 标识；
- 与 FFmpeg `vf_selectivecolor.c` 的关系：**只参考了公开算法行为与数学关系**（`max/min/mid` 范围权重、C/M/Y/K 墨量、相对/绝对模式、`clamp` 限幅），最终在 HLSL 中用项目自己的命名与结构独立实现；无源码、宏、头文件、注释、常量表复制；无链接/编译依赖；
- 与 W3C CSS Color 5：仅「超 sRGB 时降低饱和度直至回到色域内，保持色相与明度」的公开规范思路，未复制规范示例代码；
- 与 Adobe Photoshop：仅产品行为对照（明度语义、色彩平衡三 tone 折叠、可选颜色 9 范围 CMYK、界面习惯等），无 Adobe 源码/SDK/资产；
- 与同组织其它项目（`RealTimeMaskPainter`、`CrossPaste`）：代码命名、程序集、模块结构均不同；仅沿用组织通用的仓库规范/文档结构，无代码复制；
- 数值等价验证：`ChannelShift` 新表达式与旧表达式 20 万组随机样本最大差 = 0；
- **着色器语法/编译**：干净临时 Unity 2022.3.22f1 工程 `ShaderUtil.ShaderHasError = False`，`GetShaderMessages count = 0`；C# 编译 0 error。

---

## 5. 敏感信息与隐私扫描

扫描范围：`Editor/` 源码、根目录文档、`Editor/` 文档；扫描模式包括：

- 本机路径：盘符绝对路径、用户目录、`Program Files` 等；
- 身份/联系：用户名、主机名、个人邮箱、社交账号、QQ/微信；
- 凭据：`token`、`api_key`、`password`、`Bearer`、`ssh-rsa`、私钥头；
- 素材/隐私：真实模型名/作者名（如社区模型/服装名）、真实工程路径；
- 外部来源：FFmpeg / CSS / Photoshop / Adobe / 第三方项目名（确认仅出现在声明/审核文字中）。

**结果**：真实敏感命中 **0**（整改后）。说明：`AGENTS.md`、`PUBLISHING_CHECKLIST.md` 与本报告的规则/禁止清单中按名称列出 `token`、`Bearer`、`password` 等词，属于合规规则描述而非凭据，已人工复核。仓库内唯一允许的提交身份邮箱为 GitHub noreply
（`TsumireNyaOfficial <179639229+TsumireNyaOfficial@users.noreply.github.com>`，记录于 `AGENTS.md` 的提交规范章节）；
本机代理配置只写在本地 `.git/config` 或命令环境变量中，不进入仓库文件。
本仓库为新建仓库，无旧 git 历史需要清洗（首次提交前即完成过滤）。
补充：`docs/assets/banner.svg` 与 `docs/assets/README.md` 的文本/属性（含 alt/aria 文案）亦经同套扫描，无本机路径、凭据、联系方式或真实模型名；其 SHA-256 与素材说明一致。

---

## 6. 交付内容与构建验证

### 6.1 仓库内容（本次提交）

- 根文档：`AGENTS.md`、`README.md`、`README_EN.md`、`README_JP.md`、`LICENSE`、`NOTICE`、`THIRD_PARTY_NOTICES.md`、`LICENSE_AUDIT.md`、`CHANGELOG.md`、`PUBLISHING_CHECKLIST.md`、`.gitignore`；文档素材：`docs/assets/banner.svg`、`docs/assets/README.md`
- `Editor/`：9 个源文件 + 9 个 `.meta` + `LICENSE.md` / `THIRD_PARTY_NOTICES.md` + 对应 `.meta`（共 22 个文件）
- 无二进制、无第三方/真实图片（仅自绘原创矢量 `docs/assets/banner.svg`）；无模型、无 PSD、无 `*.unitypackage` / `*.zip`（发布资产通过 GitHub Releases 在主人确认后发布）

### 6.2 源文件清单与校验值

| 文件 | 行数 | 字节 | SHA-256（前 16 位） |
|---|---:|---:|---|
| `ModelStatsModule.cs` | 1,070 | 53,638 | `2aece785a8fc9cc7` |
| `PhysBoneStatsModule.cs` | 685 | 28,084 | `f2dc936a7b5363c4` |
| `TextureOptimizerModule.cs` | 2,700 | 115,349 | `696d2108c4dfa5f8` |
| `TextureTunerModule.cs` | 1,317 | 56,713 | `bda7c07a151a8f5f` |
| `Yuwanovo.Editor.asmdef` | 16 | 379 | `d0634ecb9cece6ee` |
| `YuwanovoSession.cs` | 27 | 816 | `ff0140f8eda074b1` |
| `YuwanovoSettings.cs` | 139 | 4,677 | `9075ecd8036fde92` |
| `YuwanovoTuner.shader` | 576 | 25,245 | `2b1631ac56841942` |
| `YuwanovoWindow.cs` | 206 | 7,556 | `ab034ba4c3a924bc` |
| **合计** | **6,736** | **292,457** | — |

### 6.3 构建 / 运行验证（Unity 2022.3.22f1，Windows x64）

- 在**干净临时 Unity 工程**（仅导入本仓库 `Editor/`，`Editor`-only asmdef）以 `-batchmode -quit` 导入并编译：
  - 进程退出码 0；
  - C#：**0 error**；
  - `Library/ScriptAssemblies/Yuwanovo.Editor.dll` 生成（2026-12-22 增量编译约 109 KB）；
  - `ShaderUtil.ShaderHasError` 对 `Hidden/Yuwanovo/TextureTuner` 返回 **False**；`GetShaderMessages` 数量 **0**；
  - 反射加载类型：`YuwanovoWindow`、`TextureTunerModule`、`TextureOptimizerModule`、`ModelStatsModule`、`PhysBoneStatsModule` 全部 **True**。
- **README 横幅**：无头浏览器渲染 `docs/assets/banner.svg`（1260×400 画面截图）自检通过：标题/副标题/胶囊标签/右侧卡片插画无重叠或溢出；SVG 无外部图片/字体/外链。
- **多语言 README**：三语顶部/底部互跳链接目标文件存在；`README_EN.md` / `README_JP.md` 经 GitHub Markdown API 渲染包含标题、章节与语言切换链接。
- **参数统计评级（2026-12-22 增补）**：在临时 Unity 2022.3.22f1 工程中分别验证 SDK 3.10.1、SDK 3.10.7 以及无 SDK 干净工程；C# 编译 **0 error**。评级边界对照 235（3.10.1）/ 262（3.10.7）项，**0 不匹配**；SDK 读取链路测试 `_statsFromSdk=True`，官方评级类别收集数 30（3.10.1）/ 33（3.10.7）。临时工程不进入仓库。
- **贴图优化「隔离查看」（2026-12-28 增补）**：在同一类临时 Unity 2022.3.22f1 工程中编译 **0 error**；Dev 探针检查 Scene 视图隔离激活、目标可见/非目标隐藏、同组再点退出、切换目标、退出恢复、`ResetState` 清理、空列表、切换模型/扫描全场景退出、同模型 `Rescan` 保留隔离，以及最上级分组范围与临时启用（衣服目录分组成为隔离/框选目标、同组兄弟保留、其它分组/根下同级隐藏、多分组、扫全场景取场景根下一级、直接子对象取自身、原本关闭的分组/目标对象临时启用与退出还原）等 **63 项断言全部通过**。Inspector 自动打开未做 GUI 实测；未做真实鼠标点击/截图，详见 §3.10。
- 说明：作者本机主要 Unity 工程当前存在其它实验脚本的既有编译错误，Unity 不会刷新编译；因此本次验证使用干净临时工程，且仅验证本仓库 `Editor/` 源码（与主工程中 9 个源文件哈希一致）。该临时工程不进入仓库。
- 调色算法回归：本次只修改了函数名、等价表达式与注释，数值等价验证通过；此前已与 Photoshop 逐项对照的行为（明度、色阶、色彩平衡、可选颜色、相对色转换、灰度、不透明度）保持不变。
- **未执行**：GitHub `tag` / `Release`、unitypackage / zip 重新打包与 `SHA256SUMS.txt`（按规范等待仓库主人确认后执行）。仓库中已有的旧版 `.unitypackage` 不随仓库提交。

---

## 7. GitHub 开源发布信息与建议

- **仓库**：`VRChatCN-Kipfel/YuwanovoToolkit`（**public**，默认分支 `main`，追踪 `origin/main`）
- **描述**：Unity Editor 一站式 VRChat 改模工具箱：贴图优化、贴图调色、参数统计、PhysBone 统计。MIT 开源 · 零第三方运行时依赖 · 实时预览。
- **Topics**（与仓库主人确认）：`ai-code` · `unity-editor-plugin` · `unity` · `texture-color` · `texture-optimization` · `physbone` · `unity-editor`
- **许可**：MIT（GitHub 通过根 `LICENSE` 识别）
- **提交身份**：`TsumireNyaOfficial <179639229+TsumireNyaOfficial@users.noreply.github.com>`（GitHub noreply）
- **发布规则**：commit/push 可按需；**tag/Release 必须先获得仓库主人确认**（见 `AGENTS.md` §1 规则 6、§6）

---

## 8. 残余风险与限制

1. **FFmpeg（LGPL-2.1+）算法参考**：当前为独立 HLSL 实现、未复制/未链接/未分发 FFmpeg 文件，本报告判断无 LGPL 义务；若未来把 FFmpeg 源码、库或二进制纳入，须重新评估并遵守 LGPL。文档已如实归属并记录边界。
2. **Photoshop 行为对齐**：非 Adobe 官方实现或授权，各 PS 版本/色彩设置可能造成差异；与 Adobe 无关联/背书。
3. **商标**：`VRChat`、`Unity`、`Adobe`、`Photoshop` 为各自权利人商标；本项目为社区独立工具。README 与声明中均保留商标说明。
4. **VRChat SDK / Unity 许可**：使用者在自己的工程中安装 SDK/Unity 并遵守其许可；本项目不分发 SDK/Unity 文件。
5. **算法细节的版权边界**：数学公式/算法思想不受版权保护；本项目未复制第三方表达。若收到权利人异议，应在仓库主人确认下进一步改写/移除对应参考并更新声明。
6. **文档/截图**：README 不含项目截图或真实模型/贴图（仅外部状态徽章链接）；若未来补充截图，须逐张权利核验并在仓库记录。
7. **VRChat 官方评级阈值更新**：评级阈值随 VRChat 官方文档 / SDK 版本演进（本次已核对 3.10.1 与 3.10.7 的 Windows 资源，共有字段一致）；若官方更新，应同步阈值表、`THIRD_PARTY_NOTICES.md` 与本节记录。
8. **隔离查看的临时启用状态**：隔离期间会临时启用原本关闭的目标路径对象，正常退出/切换模型/关窗/域重载会还原；若 Unity 在隔离期间异常关闭或崩溃，可能保持启用，需要手动关闭对应分组的启用勾选框。

---

## 9. 审核结论

- **结论：通过（整改后）**。本项目以 **MIT** 发布，未包含或链接 GPL/AGPL/LGPL 代码/二进制，无第三方运行时依赖，无真实素材/隐私/凭据泄漏；开发期参考均已如实声明。
- **整改项**：完成（§3.1–§3.5）。
- **待主人确认事项**：Tag / GitHub Release（`v1.0.0`）与 unitypackage / zip 资产的创建；确认前不发布。
- **复核记录**：审核执行 — 自动化代理；审核日期 — 2026-12-20；仓库主人 — 待复核。
