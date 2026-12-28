# PUBLISHING_CHECKLIST — 发布前检查清单

每次公开推送/发布前按本清单逐项检查；本文件随仓库分发。当前版本：**v1.0.0**。

## A. 仓库结构

- [ ] 根目录存在：`AGENTS.md`、`README.md`、`LICENSE`、`NOTICE`、`THIRD_PARTY_NOTICES.md`、
      `LICENSE_AUDIT.md`、`CHANGELOG.md`、`PUBLISHING_CHECKLIST.md`、`.gitignore`
- [ ] `Editor/` 存在 7 个 C# + 1 个 `.asmdef` + 1 个 `.shader` 及对应 9 个 `.meta`
- [ ] `Editor/LICENSE.md`、`Editor/THIRD_PARTY_NOTICES.md` 及其 `.meta` 存在
- [ ] 无 `Library/`、`Temp/`、`obj/`、`*.csproj`、`*.sln`、`*.unitypackage`、`*.zip` 入库
- [ ] 无真实模型/贴图/截图/PSD/字体/二进制进入仓库
- [ ] `docs/assets/banner.svg` 与 `docs/assets/README.md` 存在；`README` 顶部横幅引用正确；`docs/assets/README.md` 记录来源/权利/SHA-256（与文件一致）
- [ ] README 顶部横幅为自绘原创 SVG；无外部图片/字体/外链；素材变更已同步 `docs/assets/README.md` 与 `LICENSE_AUDIT.md`
- [ ] `README.md`、`README_EN.md`、`README_JP.md` 内容同步；三个 README 顶部与底部的语言互跳入口正确（`简体中文 · English · 日本語`）
- [ ] 三语 README 的 banner / 徽章 / 文档链接一致；命令、代码块、菜单路径保持原样
- [ ] README 链接有效、与版本号一致

## B. 许可与合规

- [ ] `LICENSE` 为 MIT 全文，GitHub 能识别为 MIT
- [ ] `LICENSE_AUDIT.md` 记录本轮变更与审计结论
- [ ] `THIRD_PARTY_NOTICES.md` / `NOTICE` 记录全部开发期参考（FFmpeg、W3C CSS Color 5、
      Photoshop 行为、VRChat SDK 反射、Unity）
- [ ] 无 GPL/AGPL/LGPL 源码、无第三方二进制或构建产物
- [ ] 商标声明存在（VRChat / Unity / Adobe / Photoshop 无关联）
- [ ] 每个 C#/shader 源码有 SPDX（MIT）头；`Yuwanovo.Editor.asmdef`（JSON）由根 LICENSE 覆盖

## C. 隐私与素材

- [ ] 全仓库敏感扫描（token/密钥/私钥/密码/邮箱/本机绝对路径/用户名/主机名/真实模型名/
      服务账号）真实命中 = 0（允许的只有 GitHub noreply 提交邮箱）
- [ ] 提交身份为 `TsumireNyaOfficial <179639229+TsumireNyaOfficial@users.noreply.github.com>`
- [ ] 不在命令行历史/仓库/日志/回复中写 token
- [ ] 本机代理仅写在仓库本地 `.git/config` 或命令环境变量，不随仓库分发

## D. 构建与验证

- [ ] 源码与 Unity 工程 `Assets/Editor/Yuwanovo/` 的 9 个文件 SHA-256 一致（本机有工程时）
- [ ] Unity 2022.3.22f1 编译 0 error；`Library/ScriptAssemblies/Yuwanovo.Editor.dll`
      时间戳晚于最新源码；Editor.log 无 `error CS` / `Shader error`
      （若本机工程被其它模块错误阻塞，用干净临时工程验证并记录）
- [ ] `YuwanovoTuner.shader` 作为 Shader 资源导入无 `Shader error`
- [ ] 修改调色算法时已做回归（明度/色阶/色彩平衡/可选颜色/相对色转换/灰度/不透明度）
- [ ] 修改参数统计评级时已对照官方 SDK（3.10.1 / 3.10.7 或更高）与官方文档：30 项全部有评级或「无官方评级」标注；5 项主要指标卡片（BigRow）未改；记录检查数与误差
- [ ] 数据安全：预览不改原贴图；烘焙写新文件；备份/恢复可用
- [ ] 修改贴图优化「隔离查看」时：临时工程探针验证隔离/退出/切换模型/重扫保留、最上级分组范围（模型根下一级/场景根下一级）等断言全部通过；
      不修改材质/贴图/层级；未激活分组/目标的临时启用与退出还原已验证；原「定位贴图 / 定位层级」回归通过；
      自动打开/切到 Inspector 行为有界面实测或如实记录未验证；真实鼠标点击/截图未验证需如实记录
- [ ] 若打包发布：`YuwanovoToolkit_vX.Y.Z.unitypackage` 含 `Editor/` 全部源码/`shader`/
      `.meta`/`LICENSE.md`/`THIRD_PARTY_NOTICES.md`；公开 zip 为源码+公开文档+`.gitignore`；
      `SHA256SUMS.txt` 与资产 digest 一致

## E. Git / 远端

- [ ] `git status --porcelain` 干净；提交信息符合 `feat/fix/docs/chore: 摘要`
- [ ] `git fetch --prune --tags` 后无 behind；ahead 已确认推送
- [ ] tracking 为 `origin/main`；`git remote -v` 指向 `VRChatCN-Kipfel/YuwanovoToolkit`
- [ ] 已读取 open issue / PR（无则记录「无」）
- [ ] GitHub 仓库为 public；topics 含 `ai-code`、`unity-editor-plugin`、`unity`、
      `texture-color`、`texture-optimization`、`physbone`、`unity-editor`

## F. 发布（tag/release 必须先求仓库主人确认）

- [ ] 已取得仓库主人对本次 `vX.Y.Z` tag / Release 的**明确确认**
- [ ] `git tag vX.Y.Z && git push origin vX.Y.Z`
- [ ] `gh release create vX.Y.Z --title ... --notes-file ... --target main`
- [ ] 附件：`YuwanovoToolkit_vX.Y.Z.unitypackage`、`YuwanovoToolkit_vX.Y.Z.zip`、
      `SHA256SUMS.txt`；`gh release download` 复算 SHA-256 与 digest 一致
- [ ] Release notes 不含本机路径/凭据/真实样例
- [ ] 未获确认时：代码可提交/推送，但不得打 tag/动 Release/移动删除 tag

## 本轮记录（2026-12-20，初始开源）

- 本地仓库初始化、许可证审核与整改、文档同步已完成（见 `LICENSE_AUDIT.md`）；
- `origin/main` 指向 `VRChatCN-Kipfel/YuwanovoToolkit`，公开仓库与首次推送按本轮任务执行；
- **tag / Release 未创建**：按仓库规范等待仓库主人明确确认。
- 2026-12-20 后续：README 顶部视觉升级（自绘原创 SVG banner + `docs/assets/README.md`）；`AGENTS.md`、`LICENSE_AUDIT.md`、`CHANGELOG.md` 同步；**tag / Release 仍未创建**。

- 2026-12-20 后续 2：新增完整英文 / 日文 README（`README_EN.md`、`README_JP.md`）与三语顶部/底部互跳；`AGENTS.md`、`LICENSE_AUDIT.md`、`CHANGELOG.md` 同步；**tag / Release 仍未创建**。

- 2026-12-22 后续 3：参数统计 30 项接入 VRChat 官方 PC 评级（5 项主要指标卡片不变）；235/262 项边界对照 0 误差；`AGENTS.md`、`LICENSE_AUDIT.md`、`CHANGELOG.md`、`THIRD_PARTY_NOTICES.md`、三语 README 同步；**tag / Release 仍未创建**。
