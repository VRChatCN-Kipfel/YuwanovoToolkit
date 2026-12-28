# AGENTS.md — YuwanovoToolkit 仓库规范（面向自动化代理与贡献者）

本文件约束在本仓库（`VRChatCN-Kipfel/YuwanovoToolkit`）内工作的人员与自动化代理。
**每一轮操作开始与结束前，都必须先验证当前 git 变更与远端状态（issue、PR、是否落后/领先、标签/Release 等）、本项目结构与本项目开发规范，再按许可与发布规范执行。**

- 默认分支：`main`；默认远程：`origin`（`https://github.com/VRChatCN-Kipfel/YuwanovoToolkit.git`）。
- 当前版本：`v1.0.0`（首次开源版本；tag / Release 是否已创建以仓库主人确认为准）。
- 许可：**MIT**；第三方与商标声明见 `NOTICE` 与 `THIRD_PARTY_NOTICES.md`；合规审核见 `LICENSE_AUDIT.md`；发布检查见 `PUBLISHING_CHECKLIST.md`。

---

## 1. 每轮必做：远端状态 + 项目结构 + 开发规范验证（强制）

任何修改、提交、推送、发布前，先执行并记录以下三类检查（必须全部核对，不得假设）：

### 1.1 Git / GitHub 远端状态

```bash
git fetch --prune --tags
git status -sb                                   # 期望：## main...origin/main，无 behind/ahead 标记
git status --porcelain                           # 开始时应为空或仅本轮预期改动；结束前必须清理或提交
git diff --stat                                  # 本轮工作区改动概览
git diff --cached --stat                         # 暂存区改动概览
git log --oneline HEAD..origin/main              # 必须为空；非空 = 落后，先同步
git log --oneline origin/main..HEAD              # 非空 = 本地领先，确认后推送
git rev-parse --abbrev-ref --symbolic-full-name @{u}   # 必须为 origin/main
git remote -v                                    # origin 必须指向 VRChatCN-Kipfel/YuwanovoToolkit
gh auth status                                   # 必须为 TsumireNyaOfficial，Active
gh repo view VRChatCN-Kipfel/YuwanovoToolkit --json nameWithOwner,visibility,defaultBranchRef,url,licenseInfo
gh issue list --repo VRChatCN-Kipfel/YuwanovoToolkit --state open --limit 50
gh pr list --repo VRChatCN-Kipfel/YuwanovoToolkit --state open --limit 50
gh release list --repo VRChatCN-Kipfel/YuwanovoToolkit --limit 10
git tag -l
```

规则：

1. **落后（behind）**：先 `git pull --rebase origin main`（或 merge）同步；同步后重新验证编译与本项目结构/规范，再继续工作。
2. **领先（ahead）**：确认改动完整、验证通过、无敏感信息后再 `git push origin main`；推送后再次核对 `git status -sb`。
3. **issue / PR**：每轮至少读取一次 open issue/PR；涉及本次改动的须在提交信息/记录中说明处理情况（修复/未处理原因）。无 issue/PR 时记录“无”。
4. **Release / 标签**：发布前用 `gh release view <tag>` 检查是否已存在；**打 tag、移动或删除 tag、创建/更新 Release 前必须先向仓库主人取得明确确认**（见规则 6）；已发布的 tag 不得随意移动。
5. **工作区干净**：结束前 `git status --porcelain` 必须为空（或说明未提交的临时文件并清理）；`work/`、测试素材、临时脚本不得入库。
6. **授权边界**：`commit` / `push` 可在需要时进行（按 §7 规范）；**`git tag`、`git push --tags`、`gh release create/edit/delete`（含移动/删除 tag、替换 Release 附件）必须先取得仓库主人确认**。未获确认时只提交/推送代码，不发布、不动 tag/Release。若确认前已存在 tag/Release，须主动说明并请主人确认保留/撤销，不得自行删除。
7. **禁止**：未经协调对 `main` 强制推送；删除他人分支/标签/Release；修改组织设置；把 token 写入命令行历史、仓库、日志或回复。若本机需代理，只在**仓库本地 `.git/config`** 或命令环境变量中设置 `http.proxy` / `HTTPS_PROXY`；**不要**把代理地址、token、本机路径写入仓库文件、提交信息或日志。

### 1.2 项目结构验证

每轮必须确认下列结构完整（缺一即不合格，先修复再提交）：

根目录：`AGENTS.md`、`README.md`、`README_EN.md`、`README_JP.md`、`LICENSE`、`NOTICE`、`THIRD_PARTY_NOTICES.md`、
`LICENSE_AUDIT.md`、`CHANGELOG.md`、`PUBLISHING_CHECKLIST.md`、`.gitignore`；
素材目录：`docs/assets/banner.svg`、`docs/assets/README.md`（README 顶部横幅与权利/SHA-256 说明）。

`Editor/`：

- 7 个 C# 源文件：`YuwanovoWindow.cs`、`TextureOptimizerModule.cs`、`TextureTunerModule.cs`、
  `ModelStatsModule.cs`、`PhysBoneStatsModule.cs`、`YuwanovoSession.cs`、`YuwanovoSettings.cs`
- `Yuwanovo.Editor.asmdef`、`YuwanovoTuner.shader`
- 上述 9 个文件的 `.meta`
- `Editor/LICENSE.md`、`Editor/THIRD_PARTY_NOTICES.md` 及其 `.meta`

PowerShell 自检示例（在仓库根执行）：

```powershell
$reqRoot = 'AGENTS.md','README.md','README_EN.md','README_JP.md','LICENSE','NOTICE','THIRD_PARTY_NOTICES.md',
            'LICENSE_AUDIT.md','CHANGELOG.md','PUBLISHING_CHECKLIST.md','.gitignore',
            'docs/assets/banner.svg','docs/assets/README.md'
$reqEditor = 'YuwanovoWindow.cs','TextureOptimizerModule.cs','TextureTunerModule.cs',
             'ModelStatsModule.cs','PhysBoneStatsModule.cs','YuwanovoSession.cs',
             'YuwanovoSettings.cs','Yuwanovo.Editor.asmdef','YuwanovoTuner.shader',
             'LICENSE.md','THIRD_PARTY_NOTICES.md'
foreach ($f in $reqRoot) { if (-not (Test-Path $f)) { Write-Warning "缺根文件: $f" } }
foreach ($f in $reqEditor) {
  if (-not (Test-Path "Editor/$f")) { Write-Warning "缺源文件: Editor/$f" }
  if ((Test-Path "Editor/$f") -and $f -notmatch '\.(md)$' -and -not (Test-Path "Editor/$f.meta")) {
    Write-Warning "缺 meta: Editor/$f.meta"
  }
}
```

禁止入库：真实模型/贴图/PSD/截图/字体/二进制、`*.unitypackage`、`*.zip`、`Library/`、`Temp/`、
`obj/`、`*.csproj`、`*.sln`、`work/`、本机路径/用户名/凭据、第三方源码副本。
`.meta` 与 `Editor/` 源码必须随仓库提交（保证 Unity GUID 稳定）。

### 1.3 开发规范验证

- **同步**：若本机有对应 Unity 工程（`Assets/Editor/Yuwanovo/`），9 个源文件的 SHA-256 必须与
  本仓库 `Editor/` 一致（每次删改同步）。
- **编译**：Unity 2022.3.22f1（或验证过的兼容版本）编译 0 error；
  `Library/ScriptAssemblies/Yuwanovo.Editor.dll` 时间戳晚于源码，或 Editor.log 中无
  `error CS`；`YuwanovoTuner.shader` 导入无 `Shader error`。
  若本机工程被其他模块的编译错误阻塞，使用干净临时工程验证并在记录中写明。
- **调色算法回归**（改动涉及 `YuwanovoTuner.shader` 或调色模块时必做）：保持以下已验证行为，
  不得在无对照验证的情况下改动：
  - 明度：变暗 `L * (1 + light/100)`；提亮 `L + (1 - L) * (light/100)`（0 中性，±100 极限）；
  - 色阶：输入黑/白场 + 灰度系数 + 输出黑/白场（`LevelOne`），RGB 主通道 + 单通道；
  - 色彩平衡：三个 tone 折叠为一组色阶参数（相对/保持明度模式）；
  - 可选颜色：9 个范围权重（max/mid/min 关系）+ 青/洋红/黄/黑调整（相对/绝对模式）；
  - 相对色转换：HSL 加权距离选范围（色相/饱和度为主、明度权重低），基准色→目标色；
  - 灰度：`-100` 增色 / `0` 不变 / `+100` 全灰；增色超出 sRGB 时迭代降低增益；
  - 不透明度：负向透明 `src.a * (1 + ok)`，正向不透明 `src.a + (1 - src.a) * ok`（0 中性）。
  - 修改数学表达式时，用大样本随机数值与旧版对比（例如 ±1 范围内的 adjust/k/value 20 万组，
    最大误差应为 0 或记录可接受阈值）。
- **数据安全**：预览只临时替换材质引用、不改原贴图；烘焙必须写新文件并替换引用，不覆盖原图；
  原图可选备份到 `Yuwanovo_Backup`（跳过 `_tuned_` 结果图）；预览还原/崩溃恢复
  （`EditorPrefs` + `beforeAssemblyReload`）必须保留；材质修改带 `Undo.RecordObject`；
  贴图优化改 `.meta` 前必须备份到 `Library/Yuwanovo/Backups/<时间>`（含 manifest，可还原）。
- **参数统计评级**：30 项明细必须按 VRChat 官方 PC（Windows）阈值给出
  Excellent / Good / Medium / Poor / VeryPoor 评级（官方图标配色：绿/黄/红）；SDK 可用时
  直接读取 `GetPerformanceRatingForCategory`，旧 SDK 缺少类别时用官方阈值 + 本地值兜底，官方
  无评级项（如「解压大小」）保留原判定并标注「无官方评级」；**5 项主要指标卡片（BigRow 与 5 个调用）
  的逻辑、阈值与展示保持不变**。修改阈值表或评级展示后，必须用 SDK 3.10.1/3.10.7（或当前官方
  文档/SDK 资源）做逐项边界对照并记录 checks 与误差。当前基线：235/262 项检查、0 误差。
- **贴图优化**：`R8`/`A8`/`R16` 等单通道格式不算“未压缩”；已压缩仅补 Crunch；保持分辨率与 mip；
  Packages 内只读贴图跳过；一键压缩完成后的统计与备份目录必须一致。
- **会话同步**：四个模块在 `Draw()` 开头从 `YuwanovoSession.Root` 同步当前模型。

---

## 2. 项目结构（必须保持）

```text
.
├─ AGENTS.md                      # 本文件（仓库规范）
├─ README.md                      # 项目主页/营销速览（简体中文；顶部+底部语言互跳）
├─ README_EN.md                   # English README（与 README.md / README_JP.md 顶部+底部互跳；内容同步）
├─ README_JP.md                   # 日本語 README（与 README.md / README_EN.md 顶部+底部互跳；内容同步）
├─ LICENSE                        # MIT 全文（GitHub 许可证识别依据）
├─ NOTICE                         # 归属摘要
├─ THIRD_PARTY_NOTICES.md         # 第三方参考与商标声明
├─ LICENSE_AUDIT.md               # 开源许可证审核报告（含本轮整改与校验）
├─ CHANGELOG.md                   # 版本变更（顶部为最新版本）
├─ PUBLISHING_CHECKLIST.md        # 发布前检查清单
├─ .gitignore                     # 禁止入库素材/构建产物/内部工作区
├─ docs/assets/                   # 自绘原创文档素材：banner.svg + README.md（来源/权利/SHA-256）
└─ Editor/                        # Unity Editor 插件源码（随仓库分发；含 .meta）
   ├─ Yuwanovo.Editor.asmdef / .meta
   ├─ YuwanovoWindow.cs            # 主窗口 + IYuwanovoModule + 导航栏
   ├─ TextureOptimizerModule.cs    # 贴图优化（显存统计、压缩、Crunch、备份/还原）
   ├─ TextureTunerModule.cs        # 贴图调色（实时预览、烘焙、色阶/色彩平衡/可选颜色）
   ├─ ModelStatsModule.cs         # 参数统计（VRChat 面板 30 项 + SDK 反射）
   ├─ PhysBoneStatsModule.cs      # PhysBone 统计（部件/动骨/骨骼树/场景绘制）
   ├─ YuwanovoSession.cs          # 跨模块共享当前模型
   ├─ YuwanovoSettings.cs         # 本机工程设置（UserSettings JSON）
   ├─ YuwanovoTuner.shader        # Hidden/Yuwanovo/TextureTuner（调色/预览/烘焙共用）
   ├─ LICENSE.md / .meta          # 包内许可副本
   └─ THIRD_PARTY_NOTICES.md / .meta
```

- 仓库**只存**插件源码、`.meta`、公开文档、许可/合规文件。
- 发布产物（`YuwanovoToolkit_vX.Y.Z.unitypackage`、`.zip`、`SHA256SUMS.txt`）走 **GitHub Releases**，不提交到 git 历史。
- 本仓库当前不含示例模型/贴图/截图/PSD；不要把它们带进仓库或 Release。

---

## 3. 技术约束

- **运行环境**：Unity 2022.3 LTS 或更新（已验证 2022.3.22f1）；Windows x64（开发验证平台）；
  **Built-in 渲染管线 + Linear** 已验证；URP/HDRP 及其它平台未验证。Editor-only，不进入运行时构建。
- **零第三方运行时依赖**：仅 Unity Editor API + .NET Standard 2.1 `System.*`；无 NuGet 包、
  无 DLL、无外部进程、无网络请求。VRChat SDK 仅通过反射**可选读取**用户已安装的 SDK 类型
  （`VRCSDKBase`），缺失时回退本地估算。
- **C# 约定**：C# 9 / .NET Standard 2.1；命名空间 `Yuwanovo`；4 空格缩进；UI 与注释以中文为主；
  Editor-only 程序集 `Yuwanovo.Editor`（`includePlatforms: ["Editor"]`）。
- **架构边界**：
  - `YuwanovoWindow`：导航栏 + 模块注册 `CreateModules()`；新功能实现 `IYuwanovoModule` 并注册。
  - `YuwanovoSession`：跨模块共享当前模型；`YuwanovoSettings`：本机 JSON 设置，不写注册表/不联网。
  - `TextureOptimizerModule`：按材质槽去重、显存核算（导入格式+mip）、`TextureImporter` 写法；
    备份/还原链路（`Library/Yuwanovo/Backups` + `manifest.json`）不得破坏。
    隔离查看只调用 `SceneVisibilityManager.Isolate` / `ExitIsolation` 改变 Scene 视图可见性，并可临时启用原本 `activeSelf=false` 的目标路径对象；
    不得改父子层级/Layer/组件/材质/贴图/导入设置，不得持久改 active 状态；退出隔离必须还原临时启用状态；
    隔离范围必须是贴图对象所在的最上级分组（模型根下一级；扫全场景为场景根下一级；目标直接挂在根下时取自身），
    不能只隔离使用贴图的 Renderer 对象，也不能一律隔离整个模型根；
    隔离后选中/框住该分组，原「定位层级」仍只定位使用贴图的部件。
    激活隔离后还要打开/切到 Inspector（`Window/General/Inspector`）显示选中分组；对象锁定状态保持 Unity 原有行为。
    离开优化模式、切换/扫描模型、关闭窗口、域重载时必须 `ExitSceneIsolation()`；压缩后同模型 `Rescan` 要保留隔离。
  - `TextureTunerModule`：实时预览（临时 RT → 材质引用，`_previewBackup` / `StopPreviewGlobal` /
    `RecoverPreviewState`）；烘焙写出新 PNG（sRGB RT、Alpha 正确、导入 `alphaIsTransparency`）；
    `ParamSnapshot` 必须覆盖全部参数（含色阶/色彩平衡/可选颜色）。
  - `YuwanovoTuner.shader`：`Hidden/Yuwanovo/TextureTuner`；参数/属性一一对应（`_MainTex` 由
    Blit 提供）；属性用 `_Sc0.._Sc8` 独立 Vector（不要改回数组属性）；输出 Alpha 受不透明度控制。
  - `ModelStatsModule`：SDK 对象字段可能为 `Nullable<T>`，**值也可能为 null**（`RawField` 必须先判 null）；
    反射失败必须回退且不抛异常。30 项评级口径、旧 SDK 兜底与「无官方评级」规则见 §1.3；
    5 项主要指标卡片（BigRow）保持不变。
  - `PhysBoneStatsModule`：组件可能缺失（空组件保护）；场景绘制不修改场景数据。
- **性能/安全**：不长时间阻塞 Unity 主线程；大贴图预览使用临时 RT；不自动删除用户资源；
  任何批量写入都有备份、Undo 或确认弹窗。

---

## 4. 开发规范（改动流程）

1. **同步与验证**（§1）→ 明确本轮目标、涉及文件、是否需变更版本号。
2. **修改代码**：保持模块边界与既有风格；新增第三方来源/算法参考前先做许可审查（§5）；
   不要直接引入 GPL/AGPL 代码；不要把参考源码复制进仓库。
3. **编译**：在本机 Unity 2022.3.22f1 工程中 0 error；不得新增未处理警告；修改着色器后确认
   `Shader error` 为 0。Unity 工程不可用/被阻塞时用干净临时工程验证并记录。
4. **验证**（§1.3）：算法改动按列出的回归点验证；涉及数据写入时验证备份/还原；结束前清理
   测试残留（不留在仓库或用户工程）。
5. **文档同步**：`README.md` / `README_EN.md` / `README_JP.md`（三语同步：功能/步骤/技术/许可/致谢；语言切换入口在顶部与底部）、`CHANGELOG.md`（新版本）、
   `LICENSE_AUDIT.md`（增量复核）、`THIRD_PARTY_NOTICES.md`/`NOTICE`（新增参考时）、`AGENTS.md`
   （规范变更时）；三语 README 内容/格式保持一致，语言切换入口放顶部与底部；`README.md` 顶部横幅或 `docs/assets/` 变更时同步 `docs/assets/README.md`（来源/权利/SHA-256）。版本号同步：README 徽章、CHANGELOG 顶部、LICENSE_AUDIT。
6. **打包**（作者内部流程；只在发布前做）：重新从 `Editor/` 导出 `unitypackage`（含 `.meta`、
   `LICENSE.md`、`THIRD_PARTY_NOTICES.md`；无样例/截图/二进制）与公开 zip（源码+公开文档+
   `.gitignore`+unitypackage）；生成 `SHA256SUMS.txt`；对目录/zip/unitypackage 做敏感扫描。
7. **发布（需主确认）**：先取得仓库主人对本次 tag/Release 的明确确认；获确认后执行
   `git tag vX.Y.Z && git push origin vX.Y.Z`、`gh release create vX.Y.Z --title ... --notes-file ... --target main`，
   附 `unitypackage` / `zip` / `SHA256SUMS.txt`；核对 Release 资产 digest 与本地 SHA；
   Release notes 不放本机路径/凭证/真实样例。**未获确认时不得打新 tag 或更新 Release。**
8. **提交与推送（可按需）**：提交信息用 `feat/fix/docs/chore/refactor: <摘要>`（可含中文细节）；
   提交前复核 `git status --porcelain`、做敏感扫描；`git push -u origin main`；推送后按 §1 再验证。

### 4.1 验证入口（本仓库无 Unity 自动化测试）

- 本插件没有自动化 Unity 测试套件；每次改动通过：Unity 编译 0 error + 人工/探针验证（调色对照、
  压缩/还原、预览/烘焙、统计读数等）。开发期临时探针必须在提交前清理，不进入仓库。
- 已验证的核心行为记录在 `CHANGELOG.md` 与 `LICENSE_AUDIT.md`；新改动不得无故改变。
- 若可在 Unity 中打开：菜单 `yuwanovo → 打开主窗口`；四个工具页：贴图优化、参数统计、
  PhysBone 统计、贴图调色。

---

## 5. 许可、隐私与素材规范（红线）

- **本项目许可**：MIT（根 `LICENSE` 全文）；贡献即同意以 MIT 发布。不接受 GPL/AGPL 或未授权
  代码/素材。
- **允许的开发期参考**（仅公开规范/算法行为/产品行为参考，**不复制源码、不随包分发**）：
  FFmpeg `libavfilter/vf_selectivecolor`（LGPL-2.1-or-later，算法行为参考）、W3C CSS Color 5
  （色域映射思路）、Adobe Photoshop（行为参考，无代码/素材）、VRChat SDK（可选反射）、Unity Editor API。
  新增任何参考/依赖前必须：
  1. 先确认许可（优先 MIT/BSD/Apache-2.0；**禁止 GPL/AGPL**；若涉及 LGPL，仅可参考公开算法
     思想与数学关系，不得复制/链接其代码，并在文档中记录理由）；
  2. 在 `THIRD_PARTY_NOTICES.md`（及 `Editor/THIRD_PARTY_NOTICES.md`）记录准确来源与用途；
  3. 在 `LICENSE_AUDIT.md` 记录审核结论与残余风险；
  4. 若代码表达源自第三方，须保留其版权声明与完整许可文本；如无代码复制，如实说明参考范围。
- **提交身份**：`user.name = TsumireNyaOfficial`，
  `user.email = 179639229+TsumireNyaOfficial@users.noreply.github.com`（与 `gh api user` 的 id/login 匹配）；
  不要使用他人身份或伪造邮箱；不要在仓库中配置 token。
- **禁止进入仓库 / Release / 公开文档**：
  - token、密码、私钥、API key、SSH 公私钥、Bearer、Cookie、凭据文件；
  - 本机绝对路径（Windows 盘符路径等）、本机用户名/主机名/个人工程路径、QQ/微信/邮箱等联系方式
    （GitHub noreply 提交邮箱除外）；
  - 真实模型/贴图/PSD/截图、用户工程 `Assets/`、含其内容的截图、参考源码副本、内部证据归档；
  - 真实模型名/作者名（例如社区模型名、作者昵称）出现在源码注释或文档中；
    一律使用通用描述（如“模型根对象”）。
- **截图/验证素材**：默认不随仓库或 Release 分发。README 顶部横幅 `docs/assets/banner.svg` 为本项目
  **手写原创 SVG**（纯矢量渐变 / 文字 / 几何图形；无外部图片 / 字体 / 外链 / 第三方素材 / 商标 Logo），
  随仓库以 MIT 分发，来源/权利/SHA-256 记录在 `docs/assets/README.md`。若未来需要公开截图或新增
  素材，仅使用自绘/自制、逐张确认权利的素材，并同步更新 `docs/assets/README.md`、`LICENSE_AUDIT.md`
  与 `.gitignore` 放行规则；新增/替换素材须复扫。
- **发布前敏感扫描（强制）**：对工作区、暂存内容、git 历史、zip、unitypackage 扫描
  （凭证/密钥/私钥/密码赋值/Token/Bearer/SSH 公钥/IPv4/联系账号/邮箱/绝对路径/用户名/
  主机名/个人工程名/真实模型名）；**真实敏感命中必须为 0**；唯一允许的邮箱是 GitHub noreply 提交身份。
- **历史清洗**：若历史含敏感信息，先用 `git log -p`/`git grep` 定位，用 `git filter-repo`
  重写并通知协作者；已泄露凭据立即轮换。新仓库在提交前过滤并做提交后全量历史扫描。
- **商标声明**：`VRChat`（VRChat Inc.）、`Unity`（Unity Technologies）、`Adobe` / `Photoshop`
  （Adobe Inc.）为各自商标；本项目为社区独立开源工具，无关联、无赞助或背书。

---

## 6. 版本、发布与校验规范

- **版本号**：`README.md` 徽章、`CHANGELOG.md` 顶部、`LICENSE_AUDIT.md` 同步；GitHub tag/Release 同名
  `vX.Y.Z`（当前 `v1.0.0`）。破坏性变化才升 minor（当前无破坏性变化用 patch/保持）。
- **CHANGELOG**：顶部新增 `## vX.Y.Z — 标题（YYYY-MM-DD）`；列新增/修复/许可整改/已知限制；
  不写本机路径/凭证/真实样例。
- **Release assets**（需主确认后创建）：
  - `YuwanovoToolkit_vX.Y.Z.unitypackage`（含 `Editor/` 源码/`shader`/`.meta`、
    `Editor/LICENSE.md`、`Editor/THIRD_PARTY_NOTICES.md`；无样例/截图/二进制）
  - `YuwanovoToolkit_vX.Y.Z.zip`（`Editor/` 源码 + 公开文档 + `.gitignore` + unitypackage；
    不含 `.meta`/截图/内部证据/`SHA256SUMS.txt`）
  - `SHA256SUMS.txt`（pkg/zip 的 SHA-256；与 Release digest 一致）
- **校验**：`LICENSE_AUDIT.md` 记录当前版本 pkg/zip 大小与 SHA-256、条目数、解包检查、文档与源一致性；
  Release 创建后 `gh release download` 复算 SHA 并与 asset `digest` 比对。
- **标签/Release 更正**：发布后如需更新资产/说明且 tag 必须移动，**先取得仓库主人确认**，再
  `gh release delete <tag> --yes --cleanup-tag` 并在目标提交上重新创建；记录原因；避免静默改 tag。
- **发布前检查**：按 `PUBLISHING_CHECKLIST.md` 逐项执行。
- **发布后验证**：`gh repo view`、`gh release view`、`gh api repos/.../commits/main`（身份）、
  `gh issue list`/`gh pr list`、`git fetch --prune --tags` 后再确认 `git status -sb` 与 tag/追踪。

---

## 7. 提交（Commit）与 PR 约定

- 提交信息：`<type>: <摘要>`（`feat`/`fix`/`docs`/`chore`/`refactor`/`test`），正文说明改动、
  验证与影响；不写敏感信息。
- 小改动可直接在 `main` 提交（**需要时可提交**；保持线性、单个主题）；较大功能/破坏性变化优先
  开分支 + PR；不要对他人分支强推。**打 tag / 创建或更新 Release 必须求主确认（§1 规则 6）。**
- 每轮结束前：`git fetch --prune`、核对 ahead/behind、推送（如有）、确认 `main...origin/main`、
  issue/PR 已读、工作区干净；在记录中写明远端状态结论（含无 issue/PR 的说明）。
- 不提交构建产物（`Library/`、`Temp/`、`obj/`、`*.csproj`、`*.sln`、`*.unitypackage`、`*.zip`、
  图片/模型等；`.meta`、源码 `.cs`/`.shader`/`.asmdef` 与公开文档例外）。

---

## 8. 快速自检（提交前）

```bash
git fetch --prune --tags
git status -sb
git status --porcelain
git log --oneline HEAD..origin/main
gh issue list --repo VRChatCN-Kipfel/YuwanovoToolkit --state open
gh pr list --repo VRChatCN-Kipfel/YuwanovoToolkit --state open
git diff --cached --stat
# PowerShell 结构自检（见 §1.2，含 docs/assets）；敏感扫描（见 §5）：真实命中必须 0
# 源码与 Unity 工程同步；编译 0 error；Shader error 0；调色算法回归
# 文档/版本：README、CHANGELOG、LICENSE_AUDIT、THIRD_PARTY_NOTICES 同步
```

> 本文件随仓库分发；若修改本规范，需同步 `README.md` 文档列表、`CHANGELOG.md` / `LICENSE_AUDIT.md`
> 并（如涉及发布）重新打包。**打 tag/Release 永远需要仓库主人确认。**
