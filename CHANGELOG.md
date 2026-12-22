# Changelog

本文件记录 YuwanovoToolkit 的重要变更；版本号遵循 `vX.Y.Z`，最新版本在最上方。

## v1.0.0 — 2026-12-20（首次开源版本）

### 包含（四个工具页）

- **贴图优化**：扫描模型材质中所有贴图并去重，统计显存 / 未压缩占用 / 占比；
  逐张或批量调整分辨率、压缩、Crunch 与质量；「一键压缩」只处理可压贴图
  （未压缩 → DXT1/DXT5 + Crunch，已压缩未 Crunch → 仅补 Crunch；保持分辨率与 mip）；
  修改前自动备份 `.meta` 到 `Library/Yuwanovo/Backups/<时间>`（含 manifest），可还原/撤销；
  支持按对象分组、排除项、定位贴图/物体。
- **贴图调色**：实时预览（材质临时引用 + 场景同步，不改原贴图），烘焙生成新 PNG 并可替换引用；
  色相 / 饱和度 / 明度 / 对比度（高级模式各三种算法）、自然饱和度、灰度、不透明度；
  亮度曲线、着色；相对色转换（基准色 → 目标色，容差只影响近似色）；
  色阶（RGB + 红/绿/蓝通道）、色彩平衡（阴影/中间调/高光 × 互补色，保持明度）、
  可选颜色（9 个范围 × 青/洋红/黄/黑，相对/绝对）；记住每张贴图参数；
  可选保存到原贴图旁边、烘焙前备份原图；预览状态崩溃恢复。
- **参数统计**：对齐 VRChat Avatar Performance 面板的 30 项指标；5 张大卡
  （动骨数量、显存占用、模型总纹理大小、参数占用、上传文件大小）+ 更多参数折叠；
  优先调用已安装的 VRChat SDK 官方统计，未检测到 SDK 时使用本地估算并明确标注；
  超阈值标红。
- **PhysBone 统计**：按部件分组列出所有 `VRCPhysBone`；名称/动骨/骨骼/碰撞体四种排序；
  精简/完整目录；骨骼树查看；场景视图绘制骨骼链、影响半径与碰撞体框；点击定位。

### 开源前整改 / 修复

- **许可证合规**：新增根 `LICENSE`（MIT）、`NOTICE`、`THIRD_PARTY_NOTICES.md`、
  `LICENSE_AUDIT.md`、`PUBLISHING_CHECKLIST.md`、`AGENTS.md`；源码与着色器添加 SPDX 头；
  包内补充 `Editor/LICENSE.md` 与 `Editor/THIRD_PARTY_NOTICES.md`。
- **着色器**：可选颜色/色彩平衡相关函数改为中性命名（`ChannelShift`、`ColorBalanceFold`），
  重写单通道调整表达式（经 20 万组随机数值验证等价）；移除未使用的旧范围权重函数；
  中性化算法注释，参考来源改由 `THIRD_PARTY_NOTICES.md` 如实记录。
- **隐私**：源码注释中的真实模型名改为通用描述；全仓库敏感扫描为 0。
- **贴图优化**：单通道格式（`R8` / `A8` / `R16` 等）不再被误判为「可压缩」；
  修复会话同步（其他页先载入模型后也能同步）。
- **贴图调色**：修复相对色转换的范围判定（改用 HSL 加权距离，亮度变化不再误选）；
  烘焙色彩空间/Alpha 处理修正；不透明度对称控制输出 Alpha；
  「记住每张贴图的调整」覆盖色阶/色彩平衡/可选颜色等全部参数；
  只调不透明度时不再被直通分支跳过；保存位置/备份原图选项；
  高级编辑开关仅在整体调整页显示。


- **README / 文档视觉**：README 顶部改为自绘原创 SVG 横幅
  `docs/assets/banner.svg`（1200×340，四张玻璃卡片示意调色轮盘、亮度曲线、统计条与
  PhysBone 骨骼链；无外部图片 / 字体 / 外链 / 第三方素材），配套 `docs/assets/README.md`
  （来源、权利、SHA-256）；README 采用 banner → 标题 → 语言 → 要点 → 徽章 → 文档索引的
  版式（参考同组织项目的展示方式，图形、配色与文案为原创）。
- **多语言 README**：新增 `README_EN.md` 与 `README_JP.md`（与中文版逐节同步的完整翻译）；
  三个 README 的顶部与底部均加入语言切换（`简体中文 · English · 日本語`），banner / 徽章 / 文档链接保持一致。
- **参数统计 30 项官方评级（2026-12-22）**：把「更多参数（VRChat 面板 30 项）」补齐为 30 项
  （新增粒子碰撞 / 拖尾渲染器 / 线渲染器），并逐项给出评级结果：有官方等级的按 VRChat 官方
  PC 评级（Excellent / Good / Medium / Poor / VeryPoor，官方绿/黄/红配色）。SDK 可用时直接读取
  `GetPerformanceRatingForCategory`；SDK 较旧缺少 Raycasts / Forwarded Parameters /
  Face Tracking Operations 时按官方阈值 + 本地值兜底，官方无评级的「解压大小」保留原判定并标注
  「无官方评级」。5 项主要指标卡片（BigRow）逻辑、阈值与展示未改。同时修复：Raycasts 改为统计
  `VRCRaycast` 组件数；Forwarded Parameters 不再把 Expression Parameters 数量当官方值；
  可空 SDK 字段为 null 时不再导致整段官方统计回退。

### 已知限制

- 调色行为以 Photoshop 为目标做人工/公开资料对照，并非 Adobe 官方实现，个别参数可能与
  最新 Photoshop 存在细微差异；以实机效果为准。
- 已在 Unity 2022.3.22f1 / Windows / Built-in / Linear 下验证；URP/HDRP 及其它平台未验证。
- 参数统计为编辑器内统计；最终数值请以上传后的 VRChat 面板为准。30 项评级按 VRChat 官方
  PC（Windows）阈值，不覆盖 Quest/移动端；未安装 SDK 时数值为本地估算、评级按官方阈值套用。
- 贴图优化改的是 `TextureImporter` 设置（分辨率/压缩/Crunch）；贴图内容与模型网格不变。
- 相对色转换、着色、可选颜色等作用于整张颜色贴图；本版本不支持局部蒙版/图层叠加。
