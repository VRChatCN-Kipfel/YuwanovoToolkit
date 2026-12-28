<div align="center">
  <img src="docs/assets/banner.svg" alt="YuwanovoToolkit — Unity Editor VRChat avatar toolkit（贴图优化 · 实时调色 · 参数统计 · PhysBone 统计）" width="100%">
</div>

# YuwanovoToolkit · 改模工具箱

<p align="center">
  <b>简体中文</b> · <a href="README_EN.md">English</a> · <a href="README_JP.md">日本語</a>
</p>

> **不用切 PS、不用装一堆插件、不用记公式。** 在 Unity 里看显存、压贴图、调颜色、查性能、找动骨 —— 全部一个窗口完成，改完直接看模型实时效果。

**YuwanovoToolkit** 是一个 **Editor-only、MIT 开源、零第三方运行时依赖** 的 Unity 编辑器工具箱，面向 **VRChat 改模 / 角色制作 / 贴图与材质创作者**。它把改模过程中最常用的四步做成四个页签：**贴图优化 → 贴图调色 → 参数统计 → PhysBone 统计**。

<p align="center">
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-22c55e.svg" alt="License: MIT"></a>
  <img src="https://img.shields.io/badge/Unity-2022.3%20LTS%2B-111827.svg?logo=unity&logoColor=white" alt="Unity 2022.3 LTS+">
  <img src="https://img.shields.io/badge/Editor--only-yes-8b5cf6.svg" alt="Editor-only">
  <img src="https://img.shields.io/badge/runtime%20deps-0-ffb86b.svg" alt="No runtime dependencies">
  <img src="https://img.shields.io/badge/version-v1.0.0-7c5cff.svg" alt="Version v1.0.0">
  <a href="https://github.com/VRChatCN-Kipfel/YuwanovoToolkit"><img src="https://img.shields.io/badge/GitHub-VRChatCN--Kipfel%2FYuwanovoToolkit-181717.svg?logo=github&logoColor=white" alt="GitHub"></a>
</p>

**文档索引**：[仓库规范 AGENTS.md](AGENTS.md) · [更新日志](CHANGELOG.md) · [许可证审核](LICENSE_AUDIT.md) · [第三方声明](THIRD_PARTY_NOTICES.md) · [发布检查](PUBLISHING_CHECKLIST.md) · [素材权利说明](docs/assets/README.md)

---

## ✨ 为什么值得一试

做 VRChat 改模时，一天可能要来回切好几个窗口：

> 贴图太大 → 去压缩工具 → 调色 → 去 PS → 导出 → 回 Unity → 再看 VRChat 面板数字 → 再去翻 PhysBone…

**Yuwanovo Toolkit 想做的，是把这些来回搬进 Unity 编辑器**：

| 你在烦的事 | 这个工具箱给你什么 |
|---|---|
| 不知道模型为什么显存高、哪张图最占地方 | 贴图列表按显存/未压缩占比排好；一键压缩未压缩贴图（DXT1/DXT5 + Crunch），**改前自动备份、可还原** |
| 想改颜色又被 PS ↔ Unity 来回折磨 | 在 Unity 里调色、**场景实时预览**，调好一键烘焙成新贴图并替换引用；**原贴图不改** |
| 调出来的颜色和 PS 不一样、一拖就过曝/出色块 | 明度/色阶/色彩平衡/可选颜色按 PS 的**行为**逐项对齐；高级模式每个参数可选算法 |
| 不知道超没超 VRChat 性能限制、或某项该是什么等级 | 参数统计对齐 Avatar Performance 面板 30 项，**逐项给出官方 PC 评级**（Excellent / Good / Medium / Poor / VeryPoor，绿/黄/红）；动画器/PhysBone/网格/材质一屏看 |
| 头发/衣服的 PhysBone 到底影响了多少根骨头 | 按部件分组 + 排序 + 完整骨骼树；场景视图画出骨骼链、影响半径、碰撞体框，点一下定位 |
| 不想为了某个小功能装一堆插件、拉一堆依赖 | **一个 Editor 窗口、四个页签、零第三方运行时依赖**，源码全在 `Editor/` 下，MIT 开箱可读可改 |

---

## 🚀 核心能力

### 🧵 贴图优化

| 能力 | 你能得到什么 |
|---|---|
| **贴图总览** | 扫描模型所有 Renderer 的材质贴图并去重；显示每张的尺寸、格式、显存占用（按导入格式 + mip 链）、未压缩占用、占比；可按对象分组、按名称排序 |
| **逐张 / 批量优化** | 逐张或全选后修改分辨率（Max Size）、压缩方式、Crunch、质量；在应用前可比较「改后显存 / 省多少」 |
| **一键压缩** | 只处理还能压的贴图：未压缩的 → DXT1/DXT5 + Crunch；已压缩但没开 Crunch 的 → 只补 Crunch；**不动分辨率与 mip**；尺寸非 4 倍数/过小、Packages 内只读的自动跳过 |
| **备份 / 还原** | 修改前把 `.meta` 备份到 `Library/Yuwanovo/Backups/<时间>/`（带 `manifest.json`）；可「撤销上次修改」或还原图像（恢复为不压缩）|
| **定位** | 每张贴图可「定位贴图」或「定位物体」直达使用它的场景对象；也可把不想统计的贴图放进排除列表 |
| **隔离查看** | 优化模式里每张贴图旁新增「隔离查看」：在 Scene 视图临时只显示这张贴图所在的最上级分组（模型根下一级，例如衣服目录；扫全场景时为场景根下一级），选中框住并自动打开检查器；原本关闭的分组或目标对象会临时启用，退出隔离时还原。只改变 Scene 视图可见性和临时启用状态，不改材质/贴图/导入设置；离开优化模式、切换模型或关窗时自动退出 |

> R8 / A8 / R16 这类**单通道贴图**本身已是最优格式，不会被误算为「可压缩」；包体/显存也不会因此虚高。

### 🎨 贴图调色（PS 式，但不用去 PS）

| 能力 | 你能得到什么 |
|---|---|
| **实时预览** | 选一张贴图 → 拖滑块 → 场景模型立刻变色（材质临时指向预览 RT，**不改原贴图文件**）；左侧还有一块带边框的方形细节预览 |
| **整体调整** | 色相 / 饱和度 / 明度 / 对比度；**高级编辑模式**下每个参数各有 3 种算法（色相：标准/矩阵/柔和；饱和度：标准/自然/加权；明度：标准(PS)/等比/线性；对比度：标准/柔和/曲线）|
| **辅助参数** | 自然饱和度、灰度（-100 增色 / 0 不变 / +100 全灰）、不透明度（-100 全透明 / 0 原样 / +100 全不透明，同时写进输出 Alpha）|
| **亮度曲线** | 可拖动的曲线（LUT 1024 点 / 16 位精度）；左边暗部、右边亮部，中间拉高 = 提亮中间调 |
| **着色** | 同 PS：图先去色，再用「色相 / 饱和度」决定颜色，明暗保留原图；勾选后默认给一点饱和度，不是灰白 |
| **相对色转换** | 选「基准色 → 目标色」，按 HSL 加权距离只影响近似色（可开容差 / 只影响近似色）；原图明暗保留；适合「只把红发改蓝、皮肤不动」|
| **色阶** | RGB + 红/绿/蓝四通道；输入黑场 / 灰度系数 / 输入白场 / 输出黑场 / 输出白场；范围与 PS 一致（输入黑场 ≤253、输入白场 ≥2）|
| **色彩平衡** | 阴影 / 中间调 / 高光 × 青红 / 洋红绿 / 黄蓝（9 滑块）+ 保持明度；三 tone 折叠为一组色阶参数（非简单叠加）|
| **可选颜色** | 红/黄/绿/青/蓝/洋红/白/中性/黑 9 个范围 × 青/洋红/黄/黑 4 个墨量（36 参数）；相对 / 绝对模式；强度与范围经过与 PS 行为对照调整 |
| **记住参数** | 每张贴图的调整自动记住（切走再回来 / 重新打开自动恢复）；可开关 |
| **烘焙应用** | 生成新 PNG 并替换所有引用该贴图的材质槽（**原图不变**）；可选保存到**原贴图旁边**或 `Assets/Yuwanovo_Tuned/`；可选烘焙前把**原图**备份到 `Assets/Yuwanovo_Backup/`；带时间戳不覆盖 |
| **崩溃恢复** | 预览期间把「哪个材质槽用了哪张临时 RT」记到 `EditorPrefs`；域重载/编辑器重启后自动把材质改回原贴图，避免贴图丢失（黑洞/相机图标）|

> 调色算法以「**行为对齐**」为目标：明度（变暗乘法 / 提亮向白插值）、色阶、色彩平衡（三 tone 折叠）、可选颜色（9 范围 CMYK）、相对色转换（HSL 距离）都经过与 Photoshop 的人工对照与多轮修正。**不是 Adobe 官方实现**，最新版 PS 的个别细微差异可能存在，以你眼睛看到的实机效果为准。

### 📊 参数统计

| 能力 | 你能得到什么 |
|---|---|
| **5 张大卡** | 动骨数量（PhysBone 组件）、显存占用、模型总纹理大小、参数占用（bits）、上传文件大小（估算）—— 每张卡带进度条、当前值/阈值和口径说明 |
| **30 项详细参数** | 「更多参数（VRChat 面板 30 项）」折叠：网格、材质槽、PhysBone 变换/碰撞体/碰撞检测、触发器、约束/约束链、动画器、骨骼、灯光、粒子系统/粒子总数/网格粒子三角面/粒子尾迹/粒子碰撞、拖尾渲染器、线渲染器、布料/布料顶点、碰撞体、刚体、音源、射线检测、Forwarded Parameters、Face Tracking Operations |
| **逐项官方评级** | 30 项明细全部显示评级结果：有官方等级的按 VRChat 官方 PC 评级（Excellent / Good / Medium / Poor / VeryPoor），颜色与官方图标一致（绿 / 黄 / 红）；SDK 可用时直接读取官方 `GetPerformanceRatingForCategory`，无 SDK 时按官方阈值对本地估值评级；官方无等级项保留原判定并标注「无官方评级」 |
| **官方统计优先** | 检测到工程里有 VRChat SDK（`VRCSDKBase`）时，通过反射读取官方 `AvatarPerformance` 统计与逐项评级，覆盖本地估算；没有 SDK 时用本地估算并明确提示「仅供参考」 |

### 🦴 PhysBone 统计

| 能力 | 你能得到什么 |
|---|---|
| **部件 → 动骨 → 骨骼树** | 按对象分组列出模型里所有 `VRCPhysBone`，显示影响骨骼数、碰撞体数、半径；可展开完整骨骼树 |
| **排序 / 目录** | 名称优先 / 动骨优先 / 骨骼优先 / 碰撞体优先；精简 / 完整目录切换 |
| **场景可视化** | 在 Scene 视图里画出所有 PhysBone 的骨骼链、影响半径与碰撞体框；点「选」/「定位」跳到对象；「定位全部骨骼（慎用）」一次选中全部 |

---

## 🧭 三步开始

**环境**：Unity **2022.3 LTS** 或更新（已在 2022.3.22f1 验证）；Windows x64；Built-in 渲染管线 + Linear；VRChat SDK（Avatars 3.0）可选。
**没有第三方运行时依赖**，不需要安装 Burst / Collections / Mathematics 等包。

**安装（二选一）**

1. **使用发布包**（发布后）：从 [GitHub Releases](https://github.com/VRChatCN-Kipfel/YuwanovoToolkit/releases) 下载
   `YuwanovoToolkit_vX.Y.Z.unitypackage`，在 Unity 中 `Assets → Import Package → Custom Package…` 导入。
2. **使用源码（当前可用）**：
   ```bash
   git clone https://github.com/VRChatCN-Kipfel/YuwanovoToolkit.git
   ```
   把仓库里的 **`Editor/` 整个文件夹**（连 `.meta`）复制到你的 Unity 工程：
   `Assets/Editor/Yuwanovo/`，然后回到 Unity 等待编译完成。

**打开**

- 菜单：**`yuwanovo → 打开主窗口`**（窗口顶部「模型工具」下拉可切换四个页签）。
- 把模型（层级对象 / 预制体）**拖到顶部虚线框**，或选中对象后点「用当前选中的物体」/「扫描整个场景」。
- 四个页签共享当前模型：在一个页载入后，切到其它页会自动同步。

```
yuwanovo → 模型工具
┌──────────── 贴图列表 + 实时预览（左）────────────┬──── 参数区（右，可滚动）────┐
│ 贴图（N）  ▼ 部件名（数量）                        │ 滑块 / 折叠调整 / 应用按钮      │
│   [缩略图] 贴图名   （悬停看全名，超长自动截短）        │ 色阶 / 色彩平衡 / 可选颜色…    │
│   ┌──────────────┐                              │ 亮度曲线  ☑着色               │
│   │  预览（带框）   │                              │ 保存到原贴图旁边  ☐备份原图     │
│   └──────────────┘                              │ [应用到这张贴图] [停止预览]     │
└──────────────────────────────────────────────────┴──────────────────────────────┘
```

**推荐流程**

1. **贴图优化**：扫描模型 → 看哪张显存最大 / 哪些未压缩 → 一键压缩（自动备份）→ 确认省了多少；
2. **贴图调色**：选中要改的贴图 → 调色（实时预览）→ 满意后「应用到这张贴图」；
3. **参数统计**：看超没超 VRChat 面板上限，超了的项回到对应工具处理；
4. **PhysBone 统计**：核对动骨数量、骨骼链与碰撞体是否合理，点一下定位问题部件。

---

## 🛡️ 数据安全（改模人的底线）

改模工具最怕「一按下去素材没了」。本工具箱的约定：

- **预览不改原贴图**：实时预览只是把材质槽临时指向一张 RenderTexture；原图文件、原 `.meta` 在你点「应用到这张贴图」之前完全不动。
- **烘焙写新文件**：输出 `原名_tuned_HHmmss.png`，可以保存在**原贴图旁边**（默认）或 `Assets/Yuwanovo_Tuned/`；时间戳避免覆盖旧结果。
- **原图可备份**：勾选「烘焙前备份原图到 Yuwanovo_Backup」会把**原始贴图**（跳过 `_tuned_` 结果图）复制一份到 `Assets/Yuwanovo_Backup/`，只备份一次不覆盖。
- **预览还原四层保险**：刷新前还原 → 停止预览 → 关窗/域重载前还原（`beforeAssemblyReload`）→ 编辑器启动时从 `EditorPrefs` 自动修复材质引用；每次改材质带 `Undo.RecordObject`，可以用 Unity 撤销。
- **贴图优化可还原**：改 `TextureImporter` 前备份 `.meta` 到 `Library/Yuwanovo/Backups/<时间>/`（带 `manifest.json`），支持「撤销上次修改」与还原图像。
- **不联网 / 不开外部进程 / 不写注册表**：设置只存工程内 `UserSettings/Yuwanovo.TextureOptimizer.json`（本机用户各自独立，不入库）。
- **不自动删除资源**：所有覆盖/批量操作都有确认弹窗与备份/Undo。

---

## 🧪 质量、验证与「不吹不黑」

- **已验证环境**：Unity **2022.3.22f1**（Windows x64）、Built-in 渲染管线、Linear 色彩空间；Editor-only 程序集（`includePlatforms: ["Editor"]`）。
- **调色行为对照**（开发过程逐轮与 Photoshop 人工核对）：
  - **明度**：`0` 到 `-100` 由浅色 → 深色 → 纯黑；`0` 到 `+100` 由原色 → 向白插值，`+100` 才纯白（不会一拖就过曝）；
  - **色阶**：输入黑/白场、灰度系数、输出黑/白场按 PS 范围实现并验证；
  - **色彩平衡**：三 tone 折叠为色阶参数；保持明度开/关两种行为；
  - **可选颜色**：相对/绝对模式、9 范围 + 青/洋红/黄/黑，强度与范围按 PS 行为修正；
  - **相对色转换**：改用 HSL 加权距离（以饱和/色相为主、明度权重低），修复选色范围和大色块问题；
  - **灰度 / 不透明度**：对称范围（-100 ~ +100，0 为中性）；
  - **曲线**：1024 点 16 位 LUT，避免拉陡时出现量化色块。
- **贴图优化**：`R8`/`A8`/`R16` 单通道格式不再被误判为可压缩；单通道贴图与未压缩贴图的统计口径区分；压缩→还原闭环经实际工程验证。
- **参数评级对照（2026-12-22）**：30 项明细的官方 PC 阈值与 SDK 3.10.1 / 3.10.7 的 StatsLevels 资源及 `GetPerformanceRatingForCategory` 逐项比对；阈值边界共检查 235 项（3.10.1）/ 262 项（3.10.7），官方与插件输出 **0 误差**；5 项主要指标卡片（BigRow）逻辑与阈值未改动。
- **已知限制（诚实版）**：
  - 调色为 PS **行为对齐**，非 Adobe 官方实现；不同 PS 版本/色彩配置文件下可能有细微差异；
  - 已测 Built-in + Linear；**URP / HDRP 未验证**；Windows 之外的平台未验证；
  - 参数统计为编辑器内读数，可能与上传后 VRChat 面板略有差异——**最终以上传后的面板为准**；30 项评级按 VRChat 官方 **PC（Windows）** 阈值，不覆盖 Quest/移动端；SDK 较旧缺少 Raycasts / Forwarded Parameters / Face Tracking Operations 字段时按官方阈值 + 本地值兜底；未装 SDK 时评级仅按官方阈值套用本地估算；
  - 调色作用于整张颜色贴图；本版本不支持局部蒙版/调整图层叠加；
  - 贴图优化只改导入设置（分辨率/压缩/Crunch），不解码/修改贴图内容，也不处理模型网格；
  - 本仓库没有自动化 Unity 测试套件；验证方式为编译 + 手动/探针回归（已在 `CHANGELOG.md` 记录）；
  - 「一键压缩」只压缩能压的贴图，尺寸非 4 倍数、过小、Packages 内只读或单通道格式会被跳过。

---

## 🏗️ 技术一览

- **Editor-only C#**（Unity 2022.3 LTS / C# 9 / .NET Standard 2.1、IMGUI）；命名空间 `Yuwanovo`；程序集 `Yuwanovo.Editor`（仅 Editor 平台）。
- **`Editor/` 9 个源文件 ~6.7k 行**：7 个 C#（窗口、贴图优化、贴图调色、参数统计、PhysBone 统计、会话、设置）+ 1 个 asmdef + 1 个 shader，含 `.meta`。
- **贴图调色渲染**：`Hidden/Yuwanovo/TextureTuner` shader（sRGB 空间 HSL 运算；色域映射：超 sRGB 时降饱和而非逐通道裁切；明度/灰度/不透明度/色阶/色彩平衡/可选颜色/着色/相对色转换都在 shader 内完成）；预览与烘焙共用同一 shader；烘焙使用 sRGB RenderTexture 保证 PNG 颜色正确。
- **实时预览**：原图 → 临时 RT（按参数 Blit）→ 临时写入材质槽；贴图列表 + 左侧方形预览 + 场景模型同步；关闭预览/崩溃后自动恢复。
- **贴图优化**：通过 `TextureImporter` 修改 `maxTextureSize` / `textureCompression` / `crunchedCompression` / `compressionQuality` 并 `SaveAndReimport()`；`.meta` 备份 + `manifest.json` 支持还原。
- **VRChat SDK 交互**：全部通过**反射**（不产生编译期依赖）：存在 SDK 时读取 `VRC.SDKBase.Validation.Performance.AvatarPerformance/AvatarPerformanceStats`；PhysBone 组件按类型名识别（`VRCPhysBone` / `VRCPhysBoneCollider` 等）。无 SDK 时可正常使用本地统计。
- **参数评级**：SDK 可用时调用官方 `AvatarPerformanceStats.GetPerformanceRatingForCategory`（PC/Windows 阈值）；SDK 版本较旧缺少的类别与无 SDK 场景使用与官方文档 / SDK StatsLevels 资源一致的阈值表兜底；官方无评级的「解压大小」保留原显示并标注「无官方评级」。
- **数据位置**：设置 → `<Project>/UserSettings/Yuwanovo.TextureOptimizer.json`；优化备份 → `Library/Yuwanovo/Backups/`；调色输出 → 原贴图旁（默认）或 `Assets/Yuwanovo_Tuned/`，可选备份 `Assets/Yuwanovo_Backup/`。
- **无第三方运行时依赖**：仅 Unity Editor API + .NET Standard `System.*`；不打包 DLL、不调用外部程序、不联网。

---

## 🧭 适合谁

- **VRChat 改模新人 / 老手**：想要一个窗口解决贴图压缩、调色、性能检查与 PhysBone 查看，不想装一堆插件。
- **贴图 / 材质 / 服饰创作者**：在 Unity 里直接调颜色并实时看模型，不必来回切 PS。
- **工具开发者 / 贡献者**：MIT 源码、单文件职责清晰（每个页签一个模块），可读可改可扩展。
- **愿意读规范的人**：仓库有一份写得很细的 [AGENTS.md](AGENTS.md)——每轮验证远端/结构/规范，tag 与 Release 需仓库主人确认。

---

## 🤝 贡献与仓库规范

- 欢迎 Issue / PR！提交前请读 **[AGENTS.md](AGENTS.md)**：**每轮操作先验证 git 变更与远端状态（issue/PR/是否落后/领先/tag/Release）和项目结构/开发规范**，再按流程执行。
- **提交（commit / push）可按需进行**；**打 tag、移动/删除 tag、创建或更新 Release 必须取得仓库主人确认**。
- 禁止引入 GPL/AGPL 或未授权代码/素材；第三方算法/规范参考须更新 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) 与 [LICENSE_AUDIT.md](LICENSE_AUDIT.md)。
- 不允许把真实模型/贴图/PSD/截图、本机路径/用户名/凭据/联系方式带入仓库。
- 本项目是 [VRChatCN-Kipfel](https://github.com/VRChatCN-Kipfel) 社区维护的 MIT 开源工具之一。

---

## ⚖️ 许可与致谢

- **本项目**：**MIT License**（[LICENSE](LICENSE)）；欢迎使用、修改、分发与商用，保留版权与许可声明即可。
- **第三方参考**（仅公开规范 / 算法行为 / 产品行为参考，**未复制源码、不随包分发、无运行时依赖**）：
  - FFmpeg `libavfilter/vf_selectivecolor`（LGPL-2.1-or-later）— 可选颜色算法行为；HLSL 独立重写；
  - W3C CSS Color Module Level 5 — 色域映射思路；
  - Adobe Photoshop — 调色行为对照（无 Adobe 代码/素材）；
  - VRChat SDK — 可选运行环境反射（不随包分发）；
  - Unity Editor API。
  完整说明与合规审核见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)、[NOTICE](NOTICE) 与 [LICENSE_AUDIT.md](LICENSE_AUDIT.md)。
- **文档素材**：README 顶部横幅 `docs/assets/banner.svg` 为本项目手绘原创 SVG（纯矢量渐变 / 文字 / 几何图形；无外部图片 / 字体 / 外链、无第三方素材 / 商标 Logo）；来源、权利与 SHA-256 见 [docs/assets/README.md](docs/assets/README.md)。
- **商标**：VRChat（VRChat Inc.）、`Unity`（Unity Technologies）、`Adobe` / `Photoshop`（Adobe Inc.）为各自权利人商标；本项目为社区独立开源工具，**无关联、未获赞助或背书**。软件按 "AS IS" 提供；改模前请备份工程。
- **仓库文档**：[AGENTS.md](AGENTS.md) · [CHANGELOG.md](CHANGELOG.md) · [LICENSE_AUDIT.md](LICENSE_AUDIT.md) · [PUBLISHING_CHECKLIST.md](PUBLISHING_CHECKLIST.md) · [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) · [NOTICE](NOTICE) · [LICENSE](LICENSE) · [docs/assets/README.md](docs/assets/README.md)。

---

## English (short)

**Yuwanovo Toolkit** is an MIT-licensed, Editor-only Unity plugin for VRChat avatar editing. One window bundles four tools: **texture optimizer** (VRAM accounting, one-click DXT + Crunch compression with automatic `.meta` backup/restore), **texture color tuner** (live scene preview, Photoshop-style hue/saturation/lightness/contrast, curves, colorize, relative-color conversion, levels, color balance, selective color; bakes to a new PNG and repoints materials without touching the original), **performance stats** (VRChat Avatar Performance panel: 30 metrics with per-metric official PC ratings, optional VRChat SDK reflection with local fallback) and **PhysBone stats** (parts → bones → full bone tree, sorting, Scene-view bone/radius/collider visualization). Verified on Unity 2022.3.22f1 / Windows x64 / Built-in / Linear; zero third-party runtime dependencies; no GPL/AGPL code. Not affiliated with or endorsed by Adobe, VRChat or Unity. See [AGENTS.md](AGENTS.md), [LICENSE_AUDIT.md](LICENSE_AUDIT.md) and [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) for repository rules and notices.

Full English README: [README_EN.md](README_EN.md) · 日本語版: [README_JP.md](README_JP.md)

<div align="center">

**把改模的琐碎留在编辑器里 🐾**

`MIT · Unity 2022.3 LTS+ · Editor-only · Zero runtime deps · Made with care`

</div>

<p align="center">
  <b>简体中文</b> · <a href="README_EN.md">English</a> · <a href="README_JP.md">日本語</a>
</p>
