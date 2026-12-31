# 开发日志 DEVLOG

> 用途：记录每个迭代「做了什么 → 为什么这样做 → 怎么验证的 → 下一步」。它同时是简历项目的过程证据，也是面试时回答“为什么选 A 不选 B”的底稿。

## 书写规则

- 每个条目对应一次或一组围绕同一目标的提交（1–3 天一个迭代），只写结论与证据，不贴大段代码
- 每条必须有：**目标档位**（对应 L1.1–L4.3 里的哪一档）、**验证方式**（怎么证明真的做到了）、**下一步**
- 改了设计，必须写一句“为什么改”，并保留旧结论（便于讲重构前后对比）
- 标签：`feat` 新功能 / `fix` 修复 / `refactor` 重构 / `test` 测试 / `docs` 文档 / `config` 配置

### 条目模板

```markdown
## YYYY-MM-DD · [档位] 一句话标题

**目标**：本轮要达成哪一档的哪条硬指标
**提交**：`feat: ...` / `refactor: ...`（列出 commit 摘要）

### 做了什么
- ...

### 关键决定与取舍
- 选 A 不选 B，因为……

### 验证
- [ ] 手动：跑了什么场景、连续操作几次
- [ ] 自动：哪些测试通过（数量）
- [ ] 证据：截图 / 视频 / 报告路径 / 提交号

### 踩坑与收获
- 现象 → 原因 → 解决 → 以后怎么避免

### 下一步
- ...
```

---

## 2026-12-31 · [L1.0] 工程勘察、定级与项目文档初始化

**目标**：弄清工程现状并定级，建立 README / DEVLOG / ROADMAP / .gitignore，作为后续所有迭代的基线。

**提交**：`docs: 初始化 README、DEVLOG、ROADMAP 与 Unity .gitignore`

**当前定级**：未达 L1.1（L0 起步）

**依据（实际核查结果）**
- Unity 版本 `6000.0.57f1`，URP 17.0.4，URP Empty Template，`activeInputHandler: 2`（Both）
- `Assets/` 下只有 `Scenes/SampleScene.unity`、`InputSystem_Actions.inputactions`、`Readme.asset`、`Settings/`、`TutorialInfo/`，**没有任何 C# 脚本**
- 工程目录不是 git 仓库，无 `.gitignore`，无 README
- 结论：无「能编译能跑的核心动作」，所以连 L1.1 都不成立

**做了什么**
- 用 L1–L5 细则对项目逐档打分，所有硬指标均为未完成，写入 README「当前进度与定级」
- 确定 5 个阶段的路线：S0 初始化 → S1 L1.3 → S2 L2.3 → S3 L3.3 → S4 L4.3（见 docs/ROADMAP.md）
- 写 `.gitignore`，忽略 `Library/`、`Temp/`、`Logs/`、`UserSettings/`、`*.csproj`、`*.sln`、`Build/` 等，防止把引擎缓存推上 GitHub
- 预先写好目标态架构（状态机 + 事件总线 + SO 配置）与 L4 亮点（关卡可解性验证），避免中途反复改方向

**关键决定与取舍**
- **亮点选「关卡可解性验证闭环」而不是常见的抽卡蒙特卡洛**：本项目是关卡制，天然适合「每关是否可通、最少需要多少步」的量化验证，且能直接指导关卡难度分布
- **架构不在一开始就上**：L1–L2 先用最简单的 `GameManager`，L3.2 再重构成状态机 + 事件总线，把重构过程本身写成 DEVLOG 素材
- 文档先于代码交付，让每个迭代都有明确的验收靶子

**验证**
- [x] 手动：核对目录、版本、模板内容、git 状态（见上）
- [ ] 自动：暂无测试
- [x] 证据：README.md / DEVLOG.md / docs/ROADMAP.md / .gitignore

**踩坑与收获**
- 这台机器的 git 尚未配置 `user.name` / `user.email`，首次提交前需要先配置，否则 commit 失败
- Unity 工程不能整个文件夹直接推 GitHub，必须先有 `.gitignore`，否则 Library 会被提交（数百 MB 且无意义）

**下一步（S0 → S1 / 目标 L1.1）**
- 配置 git 身份、`git init`、首次提交
- 新建 `Assets/_Project/` 目录结构，用占位方块在 `SampleScene` 拼一张最小地图
- 做出「方向键移动 + 吃到水果」的可见输出，提交 `feat:` 并回来更新本条上方的新条目

---

## 2026-12-31 · [L1.1 进行中] 新建 Boot 场景：正交相机 60° 俯视 + 地面

**目标**：搭建游戏场景骨架——新场景、地面、正交相机、60° 俯视；为 L1.1 的网格渲染做准备。

**提交**：`feat: 新建 Boot 场景，正交 60° 俯视相机与冰面地面`

### 做了什么
- 新建 `Assets/_Project/Scenes/Boot.unity` 并设为 Build Settings 唯一场景（`SampleScene` 留在工程里不参与构建）
- `Main Camera`：`orthographic = true`，`orthographic size = 5`，Euler `(60, 0, 0)`，位置 `(0, 17.32, -10)`，SolidColor 深蓝背景
- `Ground`：Plane 原始网格，缩放 `(1.9, 1, 1.35)` = 19×13.5 单位（棋盘 13×9 留边），材质 `M_Ground`（URP/Lit 冰蓝，放 `Assets/_Project/Art/Materials/`）
- 保留 `Directional Light`（软阴影）与 `Global Volume`（沿用模板 `SampleSceneProfile`），保证 URP 光照正常

### 关键决定与取舍
- **棋盘放在 XZ 平面（水平面），相机俯角 60°**：这样冰砖/墙可以用带高度的方块，60° 视角能看到侧面，接近原版 Bad Ice-Cream 的伪 3D 观感；纯 2D 正交（90°）只能看到顶面，冰块没有体积感
- **为什么是 60° 俯角**：留 30° 侧向可见度，既能看清格子又不会太“平”；相机位置按 `pos = 目标点 - forward × 20` 反算（forward = (0,-sin60,cos60)），保证棋盘中心在视口正中
- **正交尺寸取 5**：60° 俯视时地面深度会被压缩为 `sin60 ≈ 0.866`。16:9 下可见宽度 17.78、可见深度 11.55，13×9 的棋盘四周各留约 1.2–2.4 单位给后续 HUD；地面做到 19×13.5 保证四角不露背景
- **地面不加碰撞体**：玩法是网格坐标逻辑，不靠物理碰撞；少一个组件少一个出错点
- **场景用文本序列化直接写入**：Unity 编辑器正开着工程（有 `Unity.exe` 进程和 `Temp/UnityLockfile`），batchmode 会因项目锁失败，所以按 Unity 6 格式写了场景/材质并手配 `.meta` GUID

### 验证
- [x] 自定 GUID 全工程查重无冲突；Scene YAML 结构完整（21 个文档，SceneRoots 指向 4 个根 Transform）
- [ ] **待确认**：Unity 编辑器当时未刷新（Editor.log 时间停在 21:06），需切回 Unity 等导入后打开 Boot 场景确认：地面是否水平、相机 60° 俯视、无 Console 报错

### 踩坑与收获
- 隔壁 arknights 工程是用仓库级 `user.name/email`，新仓库不继承 → 已写进全局 git config
- git 未配置身份时无法提交；全局配置后 `git init` 一次成功

### 下一步
- 切回 Unity 打开 `Assets/_Project/Scenes/Boot.unity` 目视确认（相机/地面/光照）
- 进入 L1.1 代码：`LevelGrid` 按写死的字符串地图在 XZ 平面生成冰墙/空地格子
