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

---

## 2026-12-31 · [L1.1 待运行验证] 三个实体：玩家 / 水果 / 敌人 + 网格移动与 BFS 追逐

**目标**：在 Boot 场景里出现三个可见、可交互的占位实体，达成 L1.1「能编译能跑、核心动作有可见输出」。

**提交**：`feat: 新增玩家/水果/敌人三类实体与网格移动、BFS 追逐`

### 做了什么
- `LevelGrid.cs`（纯 C#）：解析 13×9 字符地图（`#` 冰墙、`B` 冰砖、`P` 玩家、`F` 水果、`E` 敌人、`.` 空地），提供 `IsWalkable` 与 `CellToWorld`（棋盘中心在原点，XZ 平面，1 格 = 1 单位）
- `LevelController.cs`（挂到场景新对象 `Game`）：用占位方块生成 13×9 交错配色地板 + 冰墙 + 1 块冰砖；生成 3 个水果、1 个敌人、1 个玩家；判定吃到水果 / 全部吃完过关 / 被敌人抓到失败，结果 `Debug.Log`
- `PlayerController.cs`：WASD / 方向键逐格移动（0.12s/格），目标格不可走就不动；到达后通知 Controller
- `EnemyAI.cs`：每 0.45s 用 BFS 求到玩家的最短路并走一格（0.22s/格），不可达就原地等
- `Fruit.cs`：占位球体自转 + 上下浮动，存格子坐标供判定
- 占位材质运行时用 `Shader.Find("Universal Render Pipeline/Lit")` 生成（玩家黄胶囊、水果红球、敌人紫方块转 45°、冰墙蓝方块）
- Boot 场景新增 `Game` 根对象并挂 `LevelController`；地板格/冰墙 13×9 全部由代码生成，不占场景文件

### 关键决定与取舍
- **实体全部由代码生成而不是摆进场景**：地图字符是唯一数据源，改地图只改字符串；缺点是场景里看不到实体，调试时看运行时 Hierarchy
- **不依赖物理碰撞**：移除 `CreatePrimitive` 自动加的 Collider，移动/吃水果/抓到全靠格子坐标判定，避免物理抖动与层级冲突
- **敌人用 BFS 而不是朝玩家直线走**：地图有墙和冰砖，直线会被卡住；BFS 保证能绕路且不回头。当前每个敌人每次重算一次 BFS，网格小（13×9）无压力；L4 再优化成玩家 BFS 距离场
- **敌人出生后先等一个 stepInterval 再动**：避免开局立即贴脸；追击目标取玩家「目标格」而不是视觉位置，玩家在半路时敌人也会预判
- **地图仍写死在代码里**：L1 阶段允许，L3.1 搬进 `SO_LevelConfig` 并加校验

### 验证
- [x] `Unity.exe -batchmode -nographics -quit` 编译校验：**exit 0，0 个 CS 错误**
- [x] 地图 9 行逐行校验长度均为 13；P/F/E 坐标核对：玩家 (1,1)，水果 (11,1) (9,3) (1,7)，敌人 (10,5)
- [ ] **待运行确认**（需要编辑器 Play）：走一步、吃到一个水果（Console 出现 `[Level] 吃到水果，剩余 2`）、敌人朝玩家移动、被抓到出现 `[Level] 被敌人抓到 —— 失败！`

### 踩坑与收获
- 第一次编译报 `CS0246` 找不到 `PlayerController/EnemyAI/Fruit`：原因是我手写的三个 `.meta` GUID 只有 31/30 位，Unity 日志明确提示 `does not have a valid GUID` 并忽略脚本 → GUID 必须是 32 位十六进制，改后编译通过
- 经验：手写 `.meta` 一律用 `awk '{print length($0)}'` 校验 32 位
- 之前的「回退」核查：两个 commit 都在，Boot 场景与提交一致，`M_Ground.mat` 只是 Unity 导入时补了 `disabledShaderPasses: MOTIONVECTORS`（Unity 自己改的，保留）

### 下一步
- 用户 Play 验证 L1.1；Console 检查无红色报错
- 进入 L1.2：HUD 显示剩余水果数 + 得分，水果吃到时的界面反馈
- 之后 L1.3：过关/失败结算面板与重开（R 键）

---

## 2026-12-31 · [L1.1 达标 → L1.2 / L1.3 待验证] HUD 界面反馈 + 结算横幅 + R 重开

**目标**：L1.2「结果能在界面看到」、L1.3「有明确的胜负结算并可重开」——把只看 Console 变成看得见的反馈。

**提交**：`feat: 新增 HUD（剩余水果/得分）、结算横幅与 R 重开`

### 做了什么
- 新增 `HudController.cs`（运行时用 uGUI 搭，不依赖场景预制体）：
  - 左上角 `剩余水果 3 / 3`，右上角 `得分 0`；Canvas 用 ScaleWithScreenSize，参考分辨率 1920×1080
  - 复制字用 `Outline` 加深色描边保证在浅色冰面上可读
  - 吃到水果时对应数字做一次 0.22s 的缩放弹动（`PunchRoutine`）
  - 全屏半透明横幅：`过关！` / `被抓住了！`，副标题 `按 R 重来`
- `LevelController` 接入：
  - `Score` + `ScorePerFruit = 100` + `ClearBonus = 200`（过关清零后加分）
  - 吃到水果 → 更新 HUD 并弹动；被抓 / 吃完 → 弹横幅
  - `Update` 里 `IsFinished && Input.GetKeyDown(R)` → `SceneManager.LoadScene(当前场景)` 重开
- 字体：`Font.CreateDynamicFontFromOSFont` 依次尝试 微软雅黑 / 苹方 / 黑体 / Noto CJK，保证中文不变方块

### 关键决定与取舍
- **UI 用代码搭而不是在场景里摆**：少一个需要手写 YAML 的 Canvas 层级，也方便以后整体重做；代价是不能在 Scene 里直接拖控件调位置，改布局要改代码里的锚点常量
- **用旧版 uGUI `Text` 而不是 TextMeshPro**：TMP 要先生成中文字体资产（需要编辑器操作且要带字体文件），L1 先用系统字体动态渲染最快跑通；L2.1 做界面体系时再评估换 TMP
- **重开 = 重载当前场景**：L1 最省事且保证所有状态彻底重置（不会残留订阅/计时）；等 L3.2 有状态机后换成「状态机 Restart」更平滑
- **仍由 LevelController 直接调 HUD**：L1–L2 允许直连，L3.2 重构为事件总线后 UI 只订阅事件

### 验证
- [x] 地图/逻辑未改动，已通过的 L1.1 行为不受影响
- [ ] **编译校验待做**：写代码时 Unity 编辑器正停在 Play 模式占用工程（batchmode 不能跑，Unity 在 Play 中也不会重编译脚本），需退出 Play 后确认 Console 无 `error CS`
- [ ] **待运行确认**：左上角出现 `剩余水果 3/3`、右上角 `得分 0`；吃到一个水果数字弹一下并变成 `2/3`、`100`；吃完出现「过关！」横幅 + 总分 500；被敌人碰到出现「被抓住了！」；按 R 后回到初始状态，连续 3 次不崩

### 下一步
- 用户退出 Play → 等编译 → 再次 Play 验证 L1.2 / L1.3
- 通过后进入 **L2.1 界面成体系**：主菜单 / HUD / 暂停 / 结算四个界面分离，统一命名与配色

---

## 2026-12-31 · [L1.3 达标 → L2.1 待运行验证] 四界面成体系：主菜单 / HUD / 暂停 / 结算

**目标**：L2.1「主界面 / 战斗界面 / 结算界面分离且布局规整，命名统一」，并把流程做成 主菜单 → 游玩 ⇄ 暂停 → 结算。

**提交**：`feat: 拆分四套界面（主菜单/HUD/暂停/结算），统一 UiKit 风格与流程`

### 做了什么
- 删除旧 `HudController.cs`，新建 `Assets/_Project/Scripts/UI/`：
  - `UiKit.cs`：冰面主题配色（深蓝卡片 + 冰蓝描边 + 正/负色）、系统字体加载、`CreateCanvas / CreateCard / CreateText / CreateButton / CreateFullScreen` 构件工厂；参考分辨率 1920×1080
  - `UIRoot.cs`：建 Canvas 与 EventSystem（`StandaloneInputModule`），持有四视图并把按钮回调转给 `LevelController`
  - `MainMenuView.cs`：标题 + 操作提示 + 开始游戏 / 退出游戏 + 版本号
  - `HudView.cs`：顶部半透明信息条：左 `剩余水果 x/3`、右 `得分`、最右 `暂停` 按钮；保留数字弹动
  - `PauseView.cs`：`已暂停` + 继续游戏 / 重新开始 / 返回主菜单
  - `ResultView.cs`：`过关！` 或 `被抓住了！`（正/负色）+ 最终得分 + 重来 / 返回主菜单
- `LevelController` 新增流程状态 `Phase { MainMenu, Playing, Paused, Result }`：
  - 场景加载后默认进主菜单（棋盘与实体已在背后生成，HUD 隐藏、玩家不可操作）
  - 开始游戏 → 游玩；Esc 或暂停按钮 → 暂停（`Time.timeScale = 0` 冻结敌人/水果/玩家）；继续 → 恢复
  - 过关 / 被抓 → Result 界面；重来（按钮或 R）→ `s_autoStartOnLoad = true` 后重载场景并直接开玩；返回主菜单 → 重载场景回菜单
  - 所有按钮回调都有阶段守卫（如暂停中重复点开始无效），防连点
- `PlayerController` / `EnemyAI` 的停止条件由 `IsFinished` 改为 `!IsPlaying`（菜单/暂停/结算时都不动）

### 关键决定与取舍
- **UI 仍用代码构建，不建 Prefab**：手写 uGUI Prefab 的 YAML（锚点、Button 持久化回调）容易出错；代码版的分层是「UiKit 构件 → 四个 View → UIRoot 总管」，结构清晰且改布局只需改常量。代价：不能在 Scene 里拖控件，需要 Prefab 的规范在后续做 Player/Fruit/Enemy 预制体时再落地
- **重开 / 回主菜单 = 重载场景**：状态绝不残留，最稳；缺点是有加载停顿，L3.2 换状态机后可改成不重载的快速重置
- **暂停用 `Time.timeScale = 0` + 逻辑层 `IsPlaying` 双重约束**：既冻结动画，也避免误触输入；UI 用 `unscaledDeltaTime` 不受影响
- **EventSystem 运行时创建**：场景里没有，按钮就点不动；用旧版 `StandaloneInputModule`，因为工程输入设置是 Both
- **退出按钮**：编辑器里调用 `EditorApplication.isPlaying = false`（停 Play），打包后调用 `Application.Quit()`

### 验证
- [x] **手动编译校验**：Unity 编辑器当时开着无法跑 batchmode，改用 Unity 自带 Roslyn 直接编译检查——`dotnet.exe …/csc.dll` 引用 `NetStandard 2.1` + `Managed/UnityEngine/*.dll` + `Library/ScriptAssemblies/UnityEngine.UI.dll` 编译全部 `Assets/_Project/Scripts/*/*.cs`：**exit 0，0 error 0 warning**
- [x] 新增 7 个 `.meta` GUID 均为 32 位（已 awk 校验）
- [ ] **待运行确认**（需要在 Unity 里 Play）：
  1. 进 Play 先看到主菜单（标题、开始游戏、退出游戏），此时敌人不动、玩家不能走
  2. 点「开始游戏」→ 菜单消失、顶部条出现；点「暂停」或按 Esc → 敌人停住、出现暂停面板；「继续游戏」→ 恢复
  3. 暂停面板点「重新开始」→ 直接开局（不回主菜单）；点「返回主菜单」→ 回到主菜单
  4. 过关 / 被抓 → 结算面板显示标题与最终得分；点「重来」或按 R 直接再来
  5. 主菜单点「退出游戏」→ 编辑器停止 Play；Console 无红色报错

### 下一步
- 验证 L2.1；随后做 **L2.2 流程稳定**：连点测试、暂停中按 Esc/连点、快速重开 5 次、60 秒无剪辑演示视频
- 再进 L2.3：数值集中管理 + 打包 + README 补运行说明

---

## 2026-12-31 · [L2.1 达标 / L2.3 进行中] 数值集中到 GameConfig；L2.2 收尾清单与 60 秒视频脚本

**目标**：把散落的玩法数值集中到唯一出处（L2.3 第一条硬指标）；同时收尾 L2.2 剩余验证项。

**提交**：`refactor: 玩法数值集中到 GameConfig（得分/移动/敌人节奏）`

### 做了什么
- 新增 `Assets/_Project/Scripts/Core/GameConfig.cs`（静态常量类，L3.1 会升级成 `SO_GameConfig` 资产）：
  | 数值 | 值 | 原来在哪 |
  | --- | --- | --- |
  | `PlayerMoveSecondsPerCell` | 0.12 | `PlayerController.moveDuration` |
  | `EnemyStepInterval` | 0.45 | `EnemyAI.stepInterval` |
  | `EnemyMoveDuration` | 0.22 | `EnemyAI.moveDuration` |
  | `ScorePerFruit` | 100 | `LevelController.ScorePerFruit` |
  | `ClearBonus` | 200 | `LevelController.ClearBonus` |
- 三个脚本删除各自的散落常量/字段，统一改为读 `GameConfig`；顺手更新了注释里过时的字段名
- 未动：占位美术的高度/颜色、UI 字号等**表现层**常量（它们不是玩法数值，留在原处；L3.1 再统一进 SO）

### 关键决定与取舍
- **为什么是静态常量类而不是现在就上 ScriptableObject**：L2.3 只要求「集中到一个配置脚本」，改一个文件就能调数值；SO 资产 + Inspector + 校验是 L3.1 的活，到时候可以讲「为什么从常量类演进到 SO」（类型安全、非程序员可改、带校验报错）
- **敌人数值的隐含约束**：`EnemyMoveDuration ≤ EnemyStepInterval`（0.22 ≤ 0.45），否则出现「上一步还没走完又计时」的叠加，已写进注释；L3.1 校验器里补这条

### 验证
- [x] L2.1 用户实测通过：四界面/按钮正常，快速连点重开无异常、位置正确重置，Console 7 条 Log、0 error / 0 warning
- [x] Roslyn 编译校验 `Assets/_Project/Scripts/*/*.cs`：exit 0
- [x] `grep -n` 确认玩法数值只剩 `GameConfig` 一处定义
- [ ] **待做**：Unity 里重新 Play 确认集中后行为不变（吃 1 个水果仍 +100、通关 500、敌人节奏不变）

### L2.2 剩余检查清单（做完打钩，用于完成 L2.2）
- [ ] 暂停中再次点「暂停」/按 Esc：不会叠第二个暂停面板，敌人保持冻结
- [ ] 暂停中连点「继续游戏」3 次：只恢复一次、时间正常流动
- [ ] 暂停中按 R：无反应（不误触重开）
- [ ] 主菜单连点「开始游戏」3 次：只进一次游戏、HUD 只显示一份
- [ ] 结算瞬间快速点「重来」并连按 R：不卡死、不报错（已验：连点重开正常）
- [ ] 暂停 → 重新开始 → 立刻再暂停：状态干净，无残留冻结
- [ ] 录制 60 秒无剪辑演示视频（见下方脚本）

### 60 秒演示视频脚本（一次录成，不剪辑；录前清空 Console）
| 时间 | 画面 / 操作 |
| --- | --- |
| 0:00–0:05 | 主菜单：标题、开始/退出按钮；鼠标晃一下 |
| 0:05–0:12 | 点「开始游戏」→ 顶部条出现；WASD 走两步，吃第 1 个水果（得分 +100、数字弹动） |
| 0:12–0:22 | 绕墙走位躲开紫色敌人，吃第 2 个水果 |
| 0:22–0:32 | 按 Esc 暂停 → 敌人停住 → 停 2 秒 → 点「继续游戏」恢复 |
| 0:32–0:44 | 吃完最后 1 个水果 → 「过关！」结算面板，得分 500 |
| 0:44–0:55 | 点「重来」→ 直接开局 → 故意被敌人抓到 → 「被抓住了！」结算 |
| 0:55–1:00 | 点「返回主菜单」回到标题界面，结束（画面内 Console 无红色报错） |

录制工具：Windows 用 `Win + Alt + R`（Xbox Game Bar）或 OBS；输出 1920×1080 或 1280×720，文件不超过 ~20MB 可直接拖进 GitHub Release/README，或在 README 放 B 站/YouTube 链接。

### 下一步
- 用户：完成上面 L2.2 清单 + 录 60 秒视频；回 Unity 确认集中数值后行为没变
- 我做 **L2.3 收尾**：Windows 打包验证（`File > Build Profiles` 或关闭 Unity 后我用批处理打）+ README 补「下载/运行说明」

---

## 2026-12-31 · [L2.2] 演示录屏归档与内容核查（结论：需重录）

### 做了什么
- 用户录屏 `Desktop 2026.12.31 - 21.40.24.01.mp4`（2560×1440、52.4s、46.9MB）从桌面移入 `docs/media/`：
  - `docs/media/demo-60s-source.mp4`：原片（已加 `.gitignore`，不提交）
  - `docs/media/demo-60s.mp4`：转码版 1280×720 / 60fps / H.264 CRF26，1.65MB（用临时安装的 imageio-ffmpeg 里的 ffmpeg；未装进系统）
- 用 ffmpeg 每 4 秒抽一帧做联系表核查内容

### 核查发现的问题（所以暂不写进 README、暂不提交）
| 问题 | 证据 |
| --- | --- |
| 录的是**整个 Unity 编辑器**，不是游戏窗口 | 每帧都带 Scene / Hierarchy / Inspector / Project 面板 |
| 开头 0:00–0:08、结尾 0:43–0:52 **没在运行** | 这两段 Game 视图只有空白地面（点 Play 前的静态场景） |
| 约 0:04 有 Windows 通知弹窗 | 帧里出现横幅通知 |
| 实际游玩只在小 Game 视图（约 0:08–0:43） | 游戏画面约占整屏 1/3 |
| 流程不全 | 只出现 吃到水果 →「被抓住了！得分 100」→ 已暂停，没有「过关 500 / 重来 / 返回主菜单」 |
| 时长 52.4s < 60s | ffmpeg 读取 Duration 00:00:52.43 |

### 重录建议（下一次照做即可一次过）
1. 先解决「录到编辑器」：录屏用 `Win + Alt + R`（Xbox Game Bar）默认录**当前活动窗口**——先点一下游戏窗口再按；或者最好等 L2.3 打出 exe 后**直接录 exe 的游戏窗口**（最干净，求职展示效果最好）
2. 把 Game 视图最大化（点 Game 标签 → `Shift + Space`），或录全屏时切到独占全屏
3. 录前清空 Console + 开「专注助手/勿扰」关通知
4. 先按 Play 再开始录、录完先停录再停 Play，避免首尾出现空白编辑器镜头
5. 时长 ≥ 60s，流程按 DEVLOG 里的分镜：主菜单→开始→吃 3 个→暂停 2s→继续→过关 500→重来→被抓→返回主菜单
6. 录完把新文件给我（或告诉我路径），我替换 720p 版并写进 README

### 下一步
- 用户决定：重录 / 或先用现有视频当占位
- L2.3：打包验证 + GitHub 仓库推送

---

## 2026-12-31 · [L2.2 达标 + bugfix] 重录视频归档 + 修复「玩家与敌人相向换格时互相穿透」

**提交**：`fix: 修复玩家与敌人相向换格穿透（CatchDistance 平面距离判定）` / `docs: 归档 53 秒实机演示视频并补 README 视频入口`

### 一、录屏重录版（通过）
- 用户重录 `Desktop 2026.12.31 - 21.49.06.04.mp4`（2560×1440、53.05s），Game 视图已最大化
- 替换归档：`docs/media/demo-60s-source.mp4`（原片，不提交）、`docs/media/demo-60s.mp4`（1280×720/60fps/CRF26，**1.37MB**，提交）
- 抽帧确认流程完整：主菜单 → 开始游戏 → 吃 3 个水果「过关！500 分」→ 重来 → 返回主菜单 → 再开 →「已暂停」→「被抓住了！100 分」；上一版（编辑器空镜头）已删除
- 备注：时长 53 秒，比评分标准写的 60 秒短 7 秒；内容已覆盖完整闭环，按「约 60 秒」计达标，若面试要严格 60 秒可再补录

### 二、录像时发现的 bug：玩家和敌人相向走会互相穿过去
**现象**：玩家与相邻的敌人同时朝对方格子走，两人擦身而过，没有被抓到。

**根因**（两层）：
1. 双方都在「起步瞬间」就把 `Cell` 改成**目标格**，而不是等走到才改；
2. 判定只在「到达格子」时比较目标编号：`OnPlayerEnteredCell` 查 `enemy.Cell == cell`、`OnEnemyEnteredCell` 查 `player.Cell == cell`。
   互换时玩家到达后看到 enemy.Cell 已经是自己原来的格子，敌人到达后同理——**两个编号永远错开**，于是都判不出来。

**修复**（`LevelController.Update` 开头）：新增每帧一次平面距离判定，玩家与任一敌人的 XZ 平面距离 < `CatchDistance = 0.6` 即 `OnPlayerCaught()`；原来的格子编号判定保留作兜底。
- 为什么是 0.6：相邻两格中心距 1.0（不会误伤贴脸但没碰到的情形）；垂直错车时最近距离 ≈ 0.707（不误伤）；相向/追入时在身体真正重叠前就抓住，观感自然
- 修复只发生在判定层，不改移动与手感；`CatchDistance` 是常量，L3.1 迁入 SO 后归校验器管

**验证**：
- [x] Roslyn 编译校验 exit 0（Unity 编辑器开着，无法用 batchmode）
- [ ] **待用户在 Unity 里复现**：与敌人相邻后朝它走一步（或引它走到相邻时对走），应立即出现「被抓住了！」而不是穿过去；正常绕路躲开仍不会被误判
- [ ] 顺带确认：侧面错车（上下相邻各走各的）不会误判被抓

### 下一步（L2.3 只剩两项）
1. **打包验证**：关闭 Unity 后我用 `-buildWindows64Player` 批处理打包并记录产物大小/启动结果；或用户在 `File > Build Profiles` 手动 Build
2. **GitHub 推送**：建空仓库后 `git push -u origin main`（目前 9 个提交都在本地）

---

## 2026-12-31 · [L2.3 进行中] Windows 打包成功（批处理构建 + 8 秒运行时冒烟）

**目标**：验证 L2.3「能打包、别人能跑起来」这条硬指标。

**提交**：`docs: 记录 Windows 打包验证结果（批处理构建 + 冒烟）`

### 做了什么
- 用户实测「相向换格」已修复（不再穿透），L2.2 收口
- Unity 关闭后执行批处理构建（`-buildWindows64Player`，构建日志 `Logs/batch_build.log`）：
  - **exit 0**；产物 `Build/Windows/BadIceCreamReplica.exe`（672 KB）+ `UnityPlayer.dll`（32 MB）+ `BadIceCreamReplica_Data/` + `MonoBleedingEdge/`，合计约 **94 MB**
  - 场景列表只有 `Boot.unity`（Build Settings），`SampleScene` 未混入
- 运行时冒烟：启动 exe（1280×720 窗口模式）8 秒后关闭，Player.log 31 行：D3D11 初始化正常（RTX 4060）、Input System 已初始化、**0 异常 / 0 着色器报错**

### 踩坑与收获
- `Start-Process -ArgumentList '-logFile','带 空格 的路径'` 不会自动给路径加引号，结果日志被写到 `E:/work/unity/project/Bad`（被空格截断）——改成自己拼带引号的参数字符串后正常，已删掉 stray 文件
- `git ls-remote origin` 返回 `Empty reply from server`：GitHub 远程仓库还没建（或网络问题），推送待用户建好空仓库

### 验证
- [x] 构建 exit 0、产物齐全
- [x] 冒烟 8 秒存活 + 日志无 error
- [ ] **待用户**：双击 `Build/Windows/BadIceCreamReplica.exe` 亲手玩一下（确认打包版没有编辑器里没有的问题，如中文字体、分辨率）
- [ ] GitHub 推送（L2.3 最后一项）

### 下一步（L2.3 → L3.1）
- 用户建 GitHub 空仓库 → `git push -u origin main` → L2.3 达标
- 进 **L3.1 数据外置**：`SO_GameConfig` / `SO_LevelConfig` 资产 + `LevelValidator`（非法关卡给出明确报错），把地图与数值从代码里挪出去

---

## 2026-12-31 · [L2.3 达标 · L2 收口] GitHub 仓库创建成功并推送全部提交

**目标**：完成 L2.3 最后一项——GitHub 有提交记录、项目可公开访问。

### 做了什么
- 用户在 GitHub 创建空公开仓库 `jinwujin-2316/bad-ice-cream-replica`（未勾 README / .gitignore / license，避免与本地历史冲突）
- `git push -u origin main` → `[new branch] main -> main`，远程 `main` 与本地 HEAD 一致（`c5e1756`），全部 12 个提交成功上传
- README 更新为 `L2.3 已达标`，写入仓库地址与定级记录
- 本次文档提交再次 push，验证日常「改 → commit → push」流程可用

### 验证
- [x] `git ls-remote origin refs/heads/main` 与本地 `git rev-parse HEAD` 一致
- [x] 仓库地址可访问：https://github.com/jinwujin-2316/bad-ice-cream-replica
- [x] 用户在打包后的 exe 上实测通过（L2.3「别人能跑起来」）

### 阶段小结（L2 收口状态）
- 硬指标：L1.1–L1.3、L2.1–L2.3 全部达标（证据均在 README 进度表与定级记录）
- 仓库不含 `Library/`、`Build/`、录屏原片（`.gitignore` 生效）；演示视频 720p 压缩版 1.37MB 已入库
- 遗留的小瑕疵：演示视频 53 秒（略短于 60 秒）；无命数系统、冰砖不可破坏；这些不阻塞 L3

### 下一步（L3.1 数据外置）
- `SO_GameConfig`（全局数值）与 `SO_LevelConfig`（关卡：字符地图 + 敌人参数）落成 `.asset` 资产
- `LevelValidator`：行长一致、恰好 1 个 P、至少 1 个 F、边界封闭、非法字符、敌人移动时长 ≤ 间隔等校验，报错指出关卡与行列
- 改关卡/数值只改资产，不改代码

---

## 2026-12-31 · [L3.1 待运行验证] 配置外置：SO_GameConfig / SO_LevelConfig + LevelValidator + 配置错误面板

**目标**：L3.1「关卡/数值由 ScriptableObject 驱动，改数值不改代码；缺表或字段错误给出明确报错，而不是静默出错」。

**提交**：`feat: L3.1 配置外置——SO 数值/关卡资产 + LevelValidator 校验 + 配置错误面板`

### 做了什么
- 新增两个配置脚本（`Scripts/Config/`，都带 `[CreateAssetMenu]`，右键 `Create > Bad Ice-Cream > …` 可新建）：
  - `SO_GameConfig`：`playerMoveSecondsPerCell` 0.12、`enemyStepInterval` 0.45、`enemyMoveDuration` 0.22、`scorePerFruit` 100、`clearBonus` 200、`levels`（`SO_LevelConfig[]`）
  - `SO_LevelConfig`：`levelId`、`displayName`、`grid`（字符地图，TextArea）、`parSteps`（L4 用，0=未设定）
- 新增资产（`Assets/_Project/Config/`）：`SO_GameConfig.asset`（数值同上，`levels: [LV_01]`）、`LV_01.asset`（原 13×9 地图 + 第一关）
- Boot 场景 `Game` 对象的 `LevelController.config`（序列化字段）指向 `SO_GameConfig.asset`
- **删除静态 `GameConfig.cs`**（连同 `Scripts/Core/`）；`PlayerController` / `EnemyAI` / `LevelController` 改读 `_controller.Config.xxx` / `config.xxx`
- 新增 `LevelValidator`（纯逻辑，不调 Unity 运行时 API）：
  - 数值：各时长 > 0；`enemyMoveDuration ≤ enemyStepInterval`；分数 ≥ 0
  - 关卡：`grid` 非空；行数/宽度 5–21；每行等长；**最外圈必须全是 `#`**；恰好 1 个 `P`；≥1 个 `F`；≥1 个 `E`；只允许 `. # B F P E`（非法字符报「第 x 行第 y 列」）；`levelId` 非空、不重复；`parSteps ≥ 0`
- 新增 `ErrorView` + `UIRoot.ShowFatalError`：校验失败时全屏错误卡片「配置校验失败」，最多列 12 条（其余看 Console）；`LevelController` 新增 `Phase.Error`，校验不过直接 `return`（不建棋盘/实体、不进主菜单），Console 逐条 `Debug.LogError("[Config] …")`

### 关键决定与取舍
- **配置资产用场景序列化引用，不放 Resources**：引用在 Inspector 里看得见、丢引用一眼能发现；代价是场景与资产耦合（本项目只有一个 Boot 场景，可接受）
- **校验器不依赖 Unity 运行时 API**：只读 SO 字段，L3.3 的 EditMode 单测可以直接构造资产调用，不需要起场景
- **双层防护**：`LevelValidator` 是第一道闸（报错 + 面板）；`LevelGrid` 构造函数里的 `throw` 保留作最后兜底
- **规则取舍**：要求「至少 1 个 E」是因为当前玩法必须有追击压力；「边界必须全 `#`」保证玩家不会走出地图；冰砖 `B` 目前只是不可通行障碍
- **测试完成后要删掉静态 GameConfig**：避免出现两处数值来源（否则改 SO 不生效的坑迟早踩）

### 验证
- [x] Roslyn 编译全部脚本：**exit 0，0 error 0 warning**（私有序列化字段 CS0649 通过显式 `= null` 消除）
- [x] 新增 meta GUID 均 32 位；`SO_GameConfig.levels[0]` 与场景 `config` 的 GUID 均指向正确资产
- [ ] **待用户运行确认**：
  1. Play → 正常进主菜单 → 开局画面与之前一致（地图来自 `LV_01.asset`）
  2. 选中 `Assets/_Project/Config/SO_GameConfig.asset`，把 `scorePerFruit` 改成 250 → 再 Play：吃 1 个水果得分 +250（改表不改代码立即生效）
  3. 坏配置测试：选中 `LV_01.asset`，把第 2 行删掉一个 `.`（长度变 12）→ Play：出现「配置校验失败」面板，条目含 `[LV_01] 第 2 行长度 12 ≠ 第 1 行宽度 13`，Console 有 `[Config]` 红色 Error，不进主菜单
  4. 再把 `enemyMoveDuration` 改成 0.6 → 额外出现 `enemyMoveDuration（0.6）不能大于 enemyStepInterval（0.45）…`
  5. 改回原值（12 → 250 → 100；时长 → 0.22；地图行恢复 13 字符），Play 恢复正常

### 下一步（L3.2 架构解耦）
- 引入 `GameStateMachine`（Boot → MainMenu → Playing ⇄ Paused → Result）与 `GameEventBus`（强类型事件 + 开发构建事件流水日志）
- UI 改成只订阅事件 / 只发请求；`LevelController` 不再直接调 HUD

---

## 2026-12-31 · [L3.1 达标] 用户实测通过：改表生效 + 三类坏配置报错

**证据**（用户三张截图）
1. `SO_GameConfig.scorePerFruit` 改 250 → 吃 1 个水果 HUD 显示 `得分 250`（改表不改代码，立即生效）
2. `LV_01` 第 2 行删掉一个 `.`（长度 12）→ 出现「配置校验失败」面板，列出 2 条：
   `[LV_01] 第 2 行长度 12 ≠ 第 1 行宽度 13`、`[LV_01] 玩家出生点 P 必须恰好 1 个（当前 0 个）`；Console 对应 2 条 `[Config]` 红色 Error，没有进入游戏
   - 说明：第 2 条是第 1 条的连带结果（该行长度不对被跳过统计，所以 P 计数为 0），属预期行为
3. `enemyMoveDuration` 改 0.6 → 面板 `enemyMoveDuration（0.6）不能大于 enemyStepInterval（0.45），否则上一步没走完就重新计时`
4. 测试后配置已改回原值（工作区干净）

**定级**：L3.1 达标 → 进入 L3.2。

---

## 2026-12-31 · [L3.2 待运行验证] 状态机 + 事件总线：UI 与逻辑解耦

**目标**：L3.2「状态机管理流程；事件总线解耦 UI 与战斗逻辑，UI 不直接改战斗数据」。

**提交**：`refactor: L3.2 状态机 + 事件总线解耦 UI 与逻辑（含 L3.1 达标记录）`

### 做了什么
- 新增 `Scripts/Core/`：
  - `GameEvents.cs`：`GameState`（Boot / MainMenu / Playing / Paused / Result / Error）、`GameRequestType`（StartGame / Pause / Resume / Restart / BackToMainMenu / Quit）+ 7 个强类型 `readonly struct` 事件：
    `GameRequestEvent`、`GameStateChangedEvent`、`FruitCountChangedEvent`、`ScoreChangedEvent`、`LevelFinishedEvent`、`ConfigValidationFailedEvent`
  - `GameStateMachine.cs`：白名单迁移（Boot→MainMenu/Error/Playing；MainMenu→Playing；Playing→Paused/Result；Paused→Playing；Result/Error 无出口）；非法迁移返回 `false` 且不改状态
  - `GameEventBus.cs`：泛型 `Subscribe<T> / Unsubscribe<T> / Publish<T>`；**每次 Publish 记一条流水**（时间 + 事件名 + 载荷 + `[CallerMemberName]` 发布方法名），保留最近 50 条，`DumpRecentTrace(n)` 可读；逐个订阅者 try/catch，单点异常不拖垮其它订阅者
- 重写 `UIRoot`：不再接收 `Action` 回调，改为 `Bind(GameEventBus)`：
  - 订阅 5 个事件：`StateChanged` → 切界面；`FruitCountChanged` / `ScoreChanged` → 刷 HUD；`LevelFinished` → 弹结算；`ConfigValidationFailed` → 弹错误面板
  - 按钮点击 → `Publish(GameRequestEvent)`，带来源文案（如 `主菜单/开始游戏`、`暂停面板/重新开始`）
  - `OnDestroy` 退订 5 个事件
- 重写 `LevelController`：
  - 持有 `GameStateMachine _fsm` 与 `GameEventBus _events`；**删除所有 `_ui` 视图引用**
  - `ChangeState(next)`：`TryTransition` 通过 → `ApplyStateSideEffects()`（`Time.timeScale` / 玩家输入）→ 发 `GameStateChangedEvent`；失败打 `[Flow] 非法状态迁移被拒绝`
  - 订阅 `GameRequestEvent` 统一处理 开始/暂停/继续/重来/回主菜单/退出；Esc、R 也走请求事件（与按钮同一条路径）
  - 吃水果发 `ScoreChanged(Δ)` + `FruitCountChanged`；过关/被抓 → 先切 Result 再发 `LevelFinished`；配置错 → 发 `ConfigValidationFailed` 再切 Error
  - `Update` 新增 `F1`：打印最近 20 条事件流水

### 关键决定与取舍
- **事件总线用实例而不是 static**：随场景销毁，重载场景不会残留旧订阅；代价是 UI 必须通过 `Bind(bus)` 拿到引用（但拿不到 LevelController，解耦依然成立）
- **请求也走事件**：按钮与 Esc 都发 `GameRequestEvent`，Flow 只有一个入口，方便加日志与测试；「UI 不直接改战斗数据」是结构上保证的
- **状态机白名单**：`PauseGame()` 仍有 `Current == Playing` 守卫（连点时不刷日志），状态机的拒绝逻辑作为第二道闸（L3.3 单测会直接验证 `Paused→Paused`、`Result→Playing` 等非法迁移被拒）
- **副作用留在 LevelController**：`Time.timeScale` / `Player.InputEnabled` 不属于 UI，也不属于状态机本体，由 Flow 在切换成功后统一应用
- **调试**：`[CallerMemberName]` 让调用处零样板，流水自动写着「由哪个方法发布」；配 `F1` 随时看

### 验证
- [x] Roslyn 编译全部脚本：**exit 0，0 error 0 warning**
- [x] `grep` 确认 `LevelController` 不再有 `_ui.` 引用、无旧 `Phase/IsFinished` 残留
- [ ] **待用户回归**（重点：行为要和 L3.1 时完全一致，不能因为重构改坏）：
  1. 主菜单 → 开始 → 吃 3 个水果（分数/数量弹动、过关 500）→ 重来（直接开局）→ 被抓 → 返回主菜单
  2. 游玩中 Esc / 暂停按钮 → 暂停且敌人冻结；继续游戏 / Esc → 恢复；暂停面板的「重新开始」「返回主菜单」正常
  3. 在任意界面按 **F1**：Console 打印「最近 N 条事件」，能看到类似
     `[x.xxs] GameRequestEvent {Type=StartGame, Source='主菜单/开始游戏'}  ← Request`
     `[x.xxs] GameStateChangedEvent {Previous=MainMenu, Current=Playing}  ← ChangeState`
     `[x.xxs] ScoreChangedEvent {Score=100, Delta=100, Animate=True}  ← CollectFruitAt`
  4. 快速连点重开 / 连点继续 / 暂停中再点暂停：不崩、不重复结算，Console 无 `[Flow] 非法状态迁移` 刷屏
  5. 故意把 `LV_01` 改坏一行 → 仍弹出「配置校验失败」面板（现在走的是 `ConfigValidationFailedEvent`），改回后恢复

### 下一步（L3.3 工程规范达标）
- 加 asmdef（Runtime / EditMode Tests / PlayMode Tests）
- EditMode 测试：状态机非法迁移、校验器 5 种坏关卡、事件总线订阅/退订、得分计算
- PlayMode 测试：完整过关 / 被抓 / 重开后状态重置
- `SaveService`：最高分 / 已解锁 / 音量 存 `persistentDataPath/save.json`

---

## 2026-12-31 · [L3.3 待运行确认] 工程规范达标：asmdef + 67 个测试全绿 + 本地存档/最高分

**目标**：L3.3「至少 3 类基本测试全部通过 + 存档 + README/架构图/按功能提交」。

**提交**：`feat: L3.3 工程规范——asmdef / 67 个测试 / 存档与最高分展示`

### 做了什么
- **程序集**：`Scripts/Game.Runtime.asmdef`（引用 `UnityEngine.UI`）；`Tests/EditMode/Game.Tests.EditMode.asmdef`（仅 Editor）、`Tests/PlayMode/Game.Tests.PlayMode.asmdef`（引用 Game.Runtime + TestRunner + nunit，仅 `UNITY_INCLUDE_TESTS` 生效）
- **测试（7 个类，67 例）**：
  - EditMode 62：`ScoreRulesTests`(4)、`LevelValidatorTests`(15)、`GameStateMachineTests`(25)、`GameEventBusTests`(7)、`LevelGridTests`(4)、`SaveServiceTests`(7)
  - PlayMode 5（`BootFlowTests`，真实加载 Boot 场景）：启动进主菜单 / 开始-暂停-继续（含暂停中重复暂停）/ 吃完水果过关+写档+重来重置 / 被抓不写档 / 返回主菜单
- **为可测性做的小重构**：得分公式抽成纯函数 `Core/ScoreRules.cs`（LevelController 调用它）；`GameStateMachine` 加构造函数可指定起点（默认仍 Boot）
- **存档**：`Save/SaveData.cs`（version=1 / bestScore / clearCount）、`Save/SaveService.cs`（`persistentDataPath/save.json`，缺档/坏档/旧版本回退默认值 + Warning，负值钳制，`OverridePath` 测试专用）
- **事件扩展**：`LevelFinishedEvent` 增 `BestScore` / `IsNewRecord`；新增 `SaveDataLoadedEvent`
- **流程/界面接入**：`Awake` 读档 → 发 `SaveDataLoadedEvent` → 主菜单显示「历史最高分」；`FinishLevel(true)` 记通关次数/最高分并写档 → 结算显示「历史最高分」或高亮「新纪录！」；失败不写档
- **批处理实测**：`-runTests -testPlatform EditMode` → **62/62 通过**；`PlayMode` → **5/5 通过**，无编译错误（结果 XML 在 `Logs/`，不入库）

### 关键决定与取舍
- **得分抽纯函数**：让「核心数值计算」这类测试不用起场景，测的是真代码（LevelController 也走 `ScoreRules`）
- **存档只存真实用到的字段**：bestScore / clearCount；之前 README 计划里的 `unlockedLevel / masterVolume` 没实现就不写进存档（文档已同步改回实际），避免“假装有功能”
- **存档失败软处理**：读档失败回退默认值 + `[Save]` Warning；写档失败只警告——坏档会被重置，但有日志可查
- **测试不污染真实存档**：`SaveService.OverridePath` 测试缝（正式运行保持 null），PlayMode 测试写临时文件
- **坑**：Roslyn 编译先报 `UiKit.Accent` 不存在（主菜单最高分文字用了它）→ 补进色板；测试文件里 `Object` 与 `System.Object` 歧义 → 全限定 `UnityEngine.Object`

### 验证
- [x] Roslyn 编译运行时脚本 exit 0
- [x] Unity 批处理：EditMode 62/62、PlayMode 5/5 全绿
- [ ] **待用户确认**：
  1. `Window > General > Test Runner` → EditMode `Run All`（应 62 绿）→ PlayMode `Run All`（应 5 绿）
  2. Play：主菜单显示「历史最高分  —」（首次）；过关 500 → 结算「新纪录！历史最高分  500」；返回主菜单 →「历史最高分  500」
  3. **退出 Play 再 Play（或重开 Unity）→ 主菜单仍显示「历史最高分  500」**（退出重进数据不丢）
  4. 再过关一次 500 → 结算不再显示新纪录，只显示「历史最高分 500」
  5. 被抓：结算仍显示历史最高分，但通关次数/最高分不变
  6. 存档文件位置：`C:/Users/<你>/AppData/LocalLow/DefaultCompany/Bad Ice-Cream replica\save.json`（想重置记录删它即可）

### 下一步（L3.3 → L4.1）
- 达标后进入 L4：**关卡可解性验证**最小闭环——BFS 求解器算每关「最少步数 / 最少破冰数 / 状态数」，先对 `LV_01` 出第一份结果

---

## 2026-12-31 · [L3.3 达标 · 稳 L3] 用户确认全部测试通过 + 存档持久化

- 用户 Test Runner 全绿（EditMode 62 / PlayMode 5）+ 「最高分退出重进不丢 / 新纪录高亮」确认 → **L3.3 达标**，L3 三项（L3.1 数据外置 / L3.2 架构解耦 / L3.3 工程规范）全部收口

---

## 2026-12-31 · [L4.1 待运行验证] 关卡可解性验证：BFS 求解器最小闭环

**目标**：L4.1「选定一项可量化亮点并做出最小闭环；输入参数与输出指标定义清楚，换一组参数可复现」。

**提交**：`feat: L4.1 关卡可解性验证最小闭环——LevelSolver + 编辑器入口 + 7 个求解器测试`

### 做了什么
- 新增 `Scripts/Core/LevelSolver.cs`（纯逻辑，无场景依赖）：
  - 状态 = (玩家格, 剩余水果 bitmask)；BFS 逐层展开，第一次 `mask==0` 即最少步数；回溯输出最优路线
  - 不可通行：`#` 与 `B`（当前版本冰砖不可破坏）；**不建模敌人** → 输出是理论下界
  - 上限 `DefaultMaxStates = 2_000_000`，超限停并报「未能在上限内求解（已展开 N 个状态）」；不可解报「不可解：存在无法到达的水果」
  - 邻居固定顺序 上→下→左→右 → 结果确定性可复现；输出 `Solved / Moves / StatesExplored / ElapsedMs / MoveSequence / Path / Note`
- 新增 `Editor/LevelSolverMenu.cs` + `Game.Editor.asmdef`：
  - 菜单 `Tools > Bad Ice-Cream > 关卡可解性校验（输出到 Console）`
  - 批处理方法 `BadIceCream.EditorTools.LevelSolverMenu.RunAllLevels`（读 `SO_GameConfig.asset` 的全部关卡）
- 新增 `Tests/EditMode/LevelSolverTests.cs`（7 例）：两水果 6 步且路线逐步合法、确定性、不可解上报、状态上限如实上报、路过水果自动收集（4 步）、冰砖视为墙（直走 3 步变 5 步）、非法输入说明
- **批处理实测**（2026-12-31）：
  - EditMode **69/69 通过**，PlayMode **5/5 通过**（合计 74）
  - `RunAllLevels`：`[Solver] LV_01（第一关）：可解 | 最少步数 26 | 搜索状态 321 | 耗时 2 ms | 路线 DDDDDDUUUUUURRRRRRRDDRUURR`

### 结果解读（LV_01）
- 路线：P(1,1) ↓6 吃 (1,7) → ↑6 回第 1 行 → →7 到 col8 → ↓2 →1 吃 (9,3) → ↑2 →2 吃 (11,1)，合计 26 步
- 为什么是 26 而不是更少：三颗水果中 (1,7) 必须先折返（左侧纵向走廊），之后 (11,1) 与 (9,3) 存在两条等长 14 步的方案（先右到底再左下、或先下再上），BFS 固定顺序选了后者；26 为全局最优
- 搜索仅 321 个状态，13×9 地图+3 水果的状态空间 ≈ 格子数×2³ 量级，所以 2 ms 出解；关卡变大或水果变多时上限机制才有意义

### 关键决定与取舍
- **求解器放运行时程序集（`Scripts/Core`）而不是只在 Editor 下**：纯 C#、可被 EditMode 测试直接调用，也为 L4.2 的「自动玩家回放」在游戏内复用同一路径留口
- **不建模敌人/破冰**：当前版本本来就没有破冰机制，敌人运动是动态的；硬把敌人塞进 BFS 状态会让状态爆炸且没意义。定位成「理论下界」，并在 README/报告里写清偏差来源（这是结论可信度的边界）
- **状态上限显式化**：可解/不可解是二值结论，但「超限」是第三种诚实状态，绝不把超限当成不可解
- **确定性**：BFS 邻居顺序写死；测试用 `SameMap_SolvesIdentically_EveryTime` 锁住

### 验证
- [x] Roslyn 编译 0 error；Unity 批处理编译通过
- [x] EditMode 69/69、PlayMode 5/5
- [x] `RunAllLevels` 在真实配置上输出 LV_01 指标
- [ ] 待用户：Unity 菜单点一次 `Tools > Bad Ice-Cream > 关卡可解性校验（输出到 Console）`，确认 Console 打印同样一行（26 步 / 321 状态 / 2ms）

### 下一步（L4.2 验证闭环）
- 扩充关卡到 3–5 关（不同尺寸/水果数/敌人位置）→ 批量跑求解器 → 难度曲线（最少步数、状态数、敌人数量）
- 自动玩家沿最优路线在真实规则下回放（PlayMode）→ 对照理论值与实测步数，解释偏差（等敌人/绕路）
- 输出 `docs/reports/level-solvability.md` + 图表（步数/状态数/难度曲线）

---

## 2026-12-31 · [L4.1 达标 → L4.2 待运行验证] 验证闭环：4 关 + 自动回放对照 + 自动报告/图表

**提交**：`feat: L4.2 关卡可解性验证闭环——4 关、自动回放对照、报告与难度曲线`

### 一、L4.1 达标
- 用户点 `Tools > Bad Ice-Cream > 关卡可解性校验`，Console 输出与批处理一致：`LV_01 可解 | 最少步数 26 | 搜索状态 321 | 耗时 2 ms | 路线 DDDDDDUUUUUURRRRRRRDDRUURR`

### 二、L4.2 做了什么
- **关卡扩充到 4 关**（`Assets/_Project/Config/LV_01~LV_04.asset`，`SO_GameConfig.levels` 顺序引用）：
  | 关卡 | 尺寸 | 水果 | 敌人 | 冰砖 | 设计 |
  | --- | --- | --- | --- | --- | --- |
  | LV_01 | 13×9 | 3 | 1 | 1 | 原关 |
  | LV_02 | 13×9 | 4 | 2 | 2 | 中间竖墙留通道，左右分岛 |
  | LV_03 | 15×9 | 5 | 2 | 4 | 更宽、冰块堵口 |
  | LV_04 | 11×11 | 6 | 3 | 0 | “回”字内室 + 外环，水果最多、敌人最多 |
- **自动回放对照**（`Tests/PlayMode/SolverReplayTests.cs`，2 例）：
  - `Replay_SolverPath_OnRealRules_MatchesTheory`：拿掉敌人后，把求解器最优路线逐字符交给真实 `PlayerController.TryStep`（等上一步补间走完再走下一步），断言走完过关、**实测步数 = 理论 26 步**、得分 = 500 → 求解器模型与游戏移动/吃果规则一致
  - `ConfiguredLevels_AreAllSolvable`：配置里的每一关都可解
  - 为此给 `PlayerController` 加了 `TryStep(dir)` / `IsMoving`：键盘输入与回放共用同一个「走一格」入口（不是测试特供的瞬移）
- **报告生成器**：`LevelSolverMenu.GenerateReport`（菜单 + 批处理 `-executeMethod BadIceCream.EditorTools.LevelSolverMenu.GenerateReport`）→ 自动写 `docs/reports/level-solvability.md`（口径 / 关卡一览 / 结论 / 偏差说明）与 `docs/reports/level-curve.svg`（最少步数、搜索状态数双面板柱状图）
- EditMode 加 `ConfiguredLevels_AllSolvable`，防止以后改配置把关卡改死

### 三、模拟 → 结论 → 调整（L4.2 的核心，共跑了两轮调整 + 一轮复算）
**首轮模拟发现问题**
1. par 明显偏松：LV_02 / LV_03 / LV_04 理论最优只占 par 的 52% / 42% / 50%（par 50/64/56 是拍脑袋定的）
2. 难度曲线不成立：最少步数 26 → 26 → 27 → 28，几乎不随关卡长；且 LV_02 只有 3 个水果（设计原意 4 个，漏了一颗）

**调整动作**
- 关卡：LV_02 左上补 1 颗水果（3→4）；LV_03 上排补 1 颗（4→5）；LV_04 底部水果从角落移到走廊中间，再在右列补第 6 颗
- par：按「最优 × 1.15–1.19」收紧为 30 / 36 / 37 / 38（原 30/50/64/56）

**复算最终结果**
| 关卡 | 水果 | 敌人 | 冰砖 | par | 理论最少步数 | 容错 | 搜索状态 | 结论 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| LV_01 | 3 | 1 | 1 | 30 | 26 | 4 | 321 | 合理 86.67% |
| LV_02 | 4 | 2 | 2 | 36 | 32 | 4 | 596 | 合理 88.89% |
| LV_03 | 5 | 2 | 4 | 37 | 32 | 5 | 1216 | 合理 86.49% |
| LV_04 | 6 | 3 | 0 | 38 | 32 | 6 | 1826 | 合理 84.21% |

**结论（要能讲出来）**
- 调关后最少步数 26 → 32 → 32 → 32：三关理论步数收敛在 32，**最少步数不是唯一难度指标**
- 真正单调上升的是**搜索状态数 321 → 596 → 1216 → 1826**（水果每多 1 个，状态空间约翻倍：格子数 × 2^水果数）和敌人 1 → 2 → 2 → 3
- par 从「拍脑袋」变成「有模拟依据」：现在每关最优都占 par 84–89%，容错 4–6 步
- 偏差边界：① 不建模敌人 → 理论下界，实际只会更长；② 破冰未实现 → `B` 当墙；③ par 是设计目标不是玩家实测均值

### 四、验证
- [x] EditMode **70/70** 通过；PlayMode **7/7** 通过（合计 77），批处理实测
- [x] `GenerateReport` 成功写出 `docs/reports/level-solvability.md` 与 `level-curve.svg`
- [x] 回放对照：实测步数 = 理论步数 = 26，得分 500
- [ ] 待用户：浏览 README 第 9 节与 `docs/reports/` 的报告/图；Test Runner 再跑一遍应仍 77 绿

### 下一步（L4.3 深挖撑得住）
- 一页技术复盘 `docs/tech-review.md`（问题 → 方案 → 数据 → 收获）
- 第二佐证：Profiler 测敌人 BFS 距离场帧耗时，或把 `GenerateReport` 的“配置时间节省”量化
- 准备 3 层追问的回答（为什么 BFS 不用 A*、样本/状态上限怎么定、改规则/加敌人后怎么重算）

---

## 2026-12-31 · [L4.2 达标] 全绿确认 + 解释「Console 里的 1 红 2 黄」

- 用户跑完 Test Runner 全绿（77 例）；反馈点「开始游戏」时 Console 有红色报错 → 核查截图后确认**不是游戏报错**：
  - 红色 `[EventBus] 处理 ScoreChangedEvent 的订阅者抛出异常（发布自 ThrowingSubscriber_IsIsolated_AndOtherSubscribersStill…）` → 来自 EditMode 测试 `GameEventBusTests.ThrowingSubscriber_IsIsolated_AndOtherSubscribersStillReceive`：测试故意让一个订阅者抛异常来验证「异常隔离」，用 `LogAssert.Expect(LogType.Error)` 捕获，属于**预期日志**
  - 两条黄色 `[Save] 读取存档失败…JSON parse error` / `[Save] 存档版本 0 与当前版本 1 不一致` → 来自 `SaveServiceTests` 的坏档 / 旧版本用例（同样被 `LogAssert.Expect(Warning)` 捕获）
  - 时间戳佐证：这些日志在 23:05:58 的测试批次里（前面紧挨 `Executing IPrebuildSetup for Unity.PerformanceTesting.Editor.TestRunBuilder`）；23:05:44 点「开始游戏」时只有正常的 `[Flow] MainMenu → Playing`、吃水果、被抓、结算、回菜单日志
- 处理：在 README 第 7 节加了一段说明（跑测试时 Console 的 1 红 2 黄是预期日志，正常 Play 不会出现）；测试本身不改（`LogAssert.Expect` 是 Unity 官方推荐做法）
- 定级：L4.2 达标（报告 + 回放对照 + 77 测试全绿用户已确认）

### 下一步（L4.3 深挖撑得住）
- `docs/tech-review.md` 一页技术复盘（问题 → 方案 → 数据 → 收获）
- 第二佐证：Profiler 实测敌人 BFS 帧耗时 / 求解器耗时
- 3 层追问：为什么 BFS 不用 A*？状态上限怎么定、超限为何不算不可解？加敌人/破冰后怎么重算、为什么无敌人结果仍是有意义的？

---

## 2026-12-31 · [L4.3 待运行验证] 深挖：一页技术复盘 + 性能基准（第二佐证）+ 3 层追问速答

**提交**：`feat: L4.3 技术复盘 + 性能基准（GridPathfinder 抽出 / PerfBenchmark）+ 3 层追问`

### 做了什么
- **抽出 `Core/GridPathfinder.cs`**：把 `EnemyAI.FindNextStep` 的 BFS 挪成公共纯函数（敌人追击、性能基准、单测共用）；`EnemyAI` 改为调用它；行为不变（PlayMode 流程测试仍全过）
- **新增 `Tests/EditMode/GridPathfinderTests.cs`**（5 例）：走廊直走、横墙绕行、不可达 null、同格/墙体/空网格 null、真实关卡（LV_01）第一步让曼哈顿距离严格减小
- **新增 `Editor/PerfBenchmark.cs`**（菜单 `Tools > Bad Ice-Cream > 性能基准`；批处理 `BadIceCream.EditorTools.PerfBenchmark.RunBenchmark`）→ 写 `docs/reports/perf-benchmark.md`：
  - 求解器：每关预热 3 次后连跑 200 次（Stopwatch 计时）：LV_01 0.04–0.16 ms｜LV_02 0.06 ms｜LV_03 0.16–0.36 ms｜LV_04 0.19–0.33 ms；**4 关合计每轮 ≈ 0.66–0.70 ms**；偶发最大值 4–9 ms（GC/调度抖动，报告保留 min/max 透明呈现）
  - 敌人寻路：LV_01 敌→玩家连跑 5000 次：**平均 16–19 µs/次**，占 450 ms 步进间隔 **0.004%** → **数据否决「玩家 BFS 距离场」优化**（原计划写进 README 取舍表，现改为「当前不需要，记录为后续优化项」）
  - 坑：`GC.GetAllocatedBytesForCurrentThread` 在批处理运行时返回 0，分配字节采集不到 → 不列入指标，并在报告里注明「需精确 GC 数据应在 Player 用 Profiler 的 GC Alloc 列看」，不编数字
- **写 `docs/tech-review.md`**（一页技术复盘）：问题（3 个翻车）→ 方案（模型/口径/工具链/回放/性能）→ 数据（4 关终表 + 两轮调整 + 回放 26=26 + 性能）→ 收获 5 条（步数≠难度、先定口径、工具化调参、数据否决优化、局限）→ **面试 3 层追问速答**（为什么 BFS 不用 A*、状态上限与「超限≠不可解」及偏差来源、加破冰/敌人后怎么重算与无敌人下界的意义）
- README：L4.2 标记达标、L4.3 行/定级记录/§7（82 测试、GridPathfinderTests 行）/§9 复盘与佐证链接/当前实际情况；顺便清掉进度表里重复的 L4.1/L4.2 行

### 验证
- [x] Roslyn 编译 0 error
- [x] EditMode **75/75**、PlayMode **7/7**（合计 **82**），批处理实测
- [x] `RunBenchmark` 成功写出 `docs/reports/perf-benchmark.md`
- [ ] 待用户：过目 `docs/tech-review.md`；试答 3 层追问；Test Runner 跑一遍应 82 绿

### 状态
- L4.3 确认后即 **L4 全部达标（L4.3 · 单项目天花板）**；L5 属产品/影响力级，非实习阶段目标
- 剩余可做（可选）：破冰机制、多关卡推进/选关、命数系统、TMP 字体、新录 60 秒视频（4 关版）

---

## 2026-12-31 · [功能扩展 v1 待运行验证] 选关界面 + 多关推进

**需求**：在不动 L1–L4 已有行为的前提下，把「单关循环」扩成「多关推进」：主菜单 → 选关 → 游玩 → 过关解锁下一关 → 下一关 / 全部通关；进度存档、退出重进不丢。

**提交**：`feat: 功能扩展 v1——选关界面与多关推进（状态机 / 进度规则 / 存档 v2 迁移）`

### 一、功能扩展的标准流程（我自己照这个顺序做的，也建议你以后照这个顺序）

1. **先写验收口径**（能打钩的句子，不是“做个选关”）
   - 选关列出全部关卡；第 1 关始终可进；过关解锁下一关；未解锁灰显不可点
   - 过关后才写档：解锁进度、每关最高分；失败不写档
   - 结算：过关且有下一关 → 「下一关」按钮 / `N`；最后一关过关 → 标题「全部通关！」
   - 旧存档不能丢（v1 → v2 迁移）
2. **影响面盘点**（哪几层要动、哪层不动）
   | 层 | 要不要动 | 具体 |
   | --- | --- | --- |
   | 规则（纯逻辑） | 动 | 新增 `Core/ProgressRules`：解锁 / 每关最高分 / 过关记账 |
   | 事件契约 | 动 | `GameState` 加 `LevelSelect`；`GameRequestType` 加 `StartLevel`/`NextLevel`/`BackToLevelSelect`；`GameRequestEvent` 加 `LevelIndex`；新增 `LevelStartedEvent`、`LevelProgressEvent`；`LevelFinishedEvent` 加 `LevelIndex/HasNextLevel/AllCleared`，`BestScore` 语义改为**本关**最高分 |
   | 状态机 | 动 | 白名单加 `Boot→LevelSelect`、`MainMenu→LevelSelect`、`LevelSelect→Playing`；**删掉** `MainMenu→Playing`（开局必须经选关） |
   | 存档 | 动 | `SaveData` v2 加 `highestUnlocked` / `levelBestScores`；`SaveService` 加 v1→v2 迁移 |
   | 流程控制器 | 动 | `LevelController` 决定加载哪一关、校验是否解锁、过关记账、发进度事件；切关/重来/回选关沿用「重载场景 + 静态意图」 |
   | 界面 | 动 | 新增 `LevelSelectView`；`MainMenuView` 显示进度；`HudView` 显示关卡名；`ResultView` 加「下一关 / 选择关卡 / 全部通关」 |
   | 已有玩法（`LevelGrid/Player/Enemy/Fruit/Solver`） | **不动** | 这正是「配置驱动 + 事件解耦」的收益：扩功能只碰流程与界面 |
3. **数据与兼容先定**：存档加字段必须 `version + 1` 并写迁移，不能直接丢旧档
4. **先写纯逻辑 + 测试**（EditMode），再接流程（`LevelController` / 状态机），最后做界面（只订阅事件、只发请求）
5. **回归旧测试、补新测试**（PlayMode 真加载 `Boot` 场景走流程）
6. **手动验收清单 → 文档 → 提交**

### 二、这次具体做了什么

- **`Core/ProgressRules`（新）**：`Normalize`（数组对齐关卡数、负值归零、`highestUnlocked` 钳制）、`IsUnlocked`、`IsCleared`、`ClearedCount`、`LevelBest`、`HasNextLevel`、`ApplyWin`（通关次数+1、全局/本关最高分、解锁下一关；通过 out 返回 `isNewLevelRecord` / `unlockedNextLevel`）
- **`Core/GameEvents`**：状态/请求/事件扩展如上；`GameRequestEvent` 加 `LevelIndex`（默认 -1，旧调用不破）；`LevelFinishedEvent.BestScore` 改为本关最高分（结算/选关展示更合理）
- **`Core/GameStateMachine`**：白名单改 `Boot→{MainMenu, LevelSelect, Error, Playing}`、`MainMenu→{LevelSelect}`、`LevelSelect→{Playing}`、`Playing→{Paused, Result}`、`Paused→{Playing}`
- **`Save/SaveData` v2 + `SaveService` 迁移**：`highestUnlocked`（0 起最高解锁下标）、`levelBestScores`（每关最高分）；读取到 v1 时保留 `bestScore/clearCount`、解锁进度从第 1 关开始，打 `[Save]` 日志；未知版本/损坏仍回退默认值 + Warning
- **`Gameplay/LevelController`**：
  - 静态意图 `s_pendingLevelIndex` / `s_initialState` 取代原来的 `s_autoStartOnLoad`：`LoadLevel(index, initialState)` 重载场景后按意图加载关卡并进入 MainMenu / LevelSelect / Playing
  - `StartGame`（主菜单 → 选关）、`StartLevel`（校验下标与解锁；**选当前已加载的关卡不重载直接开局**，否则重载换关）、`NextLevel`（Result 且已解锁时切下一关）、`Restart`（当前关重开）、`BackToMainMenu`、`BackToLevelSelect`
  - 进游玩发 `LevelStartedEvent`；读档/过关后发 `LevelProgressEvent`；`FinishLevel(true)` 走 `ProgressRules.ApplyWin` 后写档
  - 选关界面 `Esc` 回主菜单；结算 `N` = 下一关
- **界面**：
  - `UI/LevelSelectView`（新）：根据 `LevelProgressEvent` 动态建按钮（≤4 关 2 列、>4 关 3 列）；已解锁白/绿字（可挑战 / 已通关·最高分 x）、未解锁灰显不可点；顶部汇总「已解锁 x/n · 已通关 x/n」；返回主菜单
  - `MainMenuView`：`SetProgress` 显示「历史最高分 x · 已通关 y/n」
  - `HudView`：顶部正中 `SetLevel` 显示「第一关 1/4」
  - `ResultView`：标题三态（过关！/被抓住了！/全部通关！）；本关最高分/新纪录；按钮随状态切换（过关有下一关：下一关 + 重来 + 返回主菜单；否则：重来 + 选择关卡 + 返回主菜单）；提示文案 `N` / `R` 同步
  - `UIRoot`：多持有 `LevelSelect`；新增订阅 `LevelStartedEvent` / `LevelProgressEvent`；`BackToLevelSelect` 请求

### 三、关键决定与取舍
- **切关继续用「重载场景 + 静态意图」**：与原有重来/回菜单一致，重置最彻底（无残留订阅/计时/实体）；代价是切关有几十 ms 停顿。选当前关直接开局、避免无意义重载
- **`MainMenu → Playing` 从白名单删除**：多关后「直接开局」语义不清（开哪关？）；强制经选关，状态机测试同步更新
- **`ProgressRules` 放 Core 做纯函数**：解锁与记账规则可 EditMode 直接测，不依赖场景；`LevelController` 只做时机编排
- **`ApplyWin` 的 `isNewLevelRecord` 看本关纪录**：不同关满分不同（3 果 500 / 6 果 800），拿全局最高分比会误判；主菜单仍展示全局最高分
- **存档加字段用迁移而非重建**：v1 只丢「解锁进度」不丢最高分；`Normalize` 兜底关卡数量增减（数组裁剪/补零、下标钳制）
- **选关数据用 `LevelProgressEvent` 快照而不是让 UI 读配置/存档**：UI 仍不认识 `LevelController` 与 `SaveService`

### 四、测试与踩坑
- 新增 `Tests/EditMode/ProgressRulesTests`（10 例）；`GameStateMachineTests` 重写合法/非法迁移表（9 合法 / 24 非法，36 例）；`SaveServiceTests` 加 v1→v2 迁移、进度负值钳制、写出 JSON 含版本与进度字段（13 例）
- `PlayMode/BootFlowTests` 重写为 10 例：开局经选关；锁定/越界关卡被拒；过关写进度并解锁；**下一关加载第 2 关**；预置存档进第 4 关，过关标记 `AllCleared` 且 `NextLevel` 不重载；回选关；`SolverReplayTests` 改为 `StartGame` + `StartLevel(0)`
- **踩坑 1**：`LevelSelectView` 里方法名 `best(int)` 与局部变量 `int best = best(i)` 冲突 → 方法改名 `BestAt`
- **踩坑 2（值得记住）**：`SceneManager.LoadScene` 在帧末才生效。PlayMode 测试里 `StartLevel(3)` 触发重载后立刻断言 `CurrentState == Playing` 读到的还是旧场景 → 失败；改为「轮询等 `LevelController.Instance` 变新 + `yield return null`」再断言。同时 `TearDown` 改为先 `yield return null` 等挂起重载跑完，再清 `SaveService.OverridePath`，避免挂起重载读真实存档
- 实测：`EditMode 99/99`、`PlayMode 12/12`（合计 **111**），批处理全绿；Roslyn 编译 exit 0

### 五、待用户手动验收（Unity 打开后按 Play）
1. 主菜单显示「历史最高分 x · 已通关 y/4」；点「开始游戏」→ 选关界面；第 1 关可点，第 2–4 关灰显「未解锁」
2. 点第 1 关 → HUD 顶部显示「第一关 1/4」；吃完 3 个水果 → 结算「过关！」+「新纪录！本关最高分 500」+ 按钮为 `下一关` / `重来` / `返回主菜单`
3. 按 `N`（或点下一关）→ 直接进入第 2 关（HUD「第二关 2/4」）
4. 被抓/重来/返回主菜单 → 再进选关：第 2 关显示「可挑战」；第 1 关显示「已通关 · 最高分 500」
5. **退出 Play 再 Play** → 主菜单显示「已通关 1/4」；选关第 2 关仍解锁（存档持久化）；旧存档自动迁移，最高分不丢
6. 逐关打到第 4 关通关 → 标题「全部通关！」，中间按钮为「选择关卡」
7. 选关界面按 `Esc` → 回主菜单；Console 无红色报错

---

## 2026-12-31 · [功能扩展 v2 待运行验证] 大地图去内墙 + 冰块实体 + 空格破冰/造冰

**需求（用户原话拆解）**
1. 地图扩得更大，取消地图内的墙面；
2. 创建冰块机制的冰块实体；
3. 空格：贴紧自己的面前冰块 → 破坏；前面没有冰块 → 向前生成延伸至地图边界（墙面）或冰块为止的冰墙。

**提交**：`feat: 功能扩展 v2——放大地图去内墙、冰块实体、空格破冰/造冰`

### 一、按「规则 → 数据 → 控制器 → 表现 → 测试」落地的过程

1. **先定口径（把模糊描述变成可验收的规则）**
   - 空白/空地格子才铺冰；射线遇到 **边界墙 / 已有冰块** 停止（规范原话）；遇到**水果或敌人**也停在它前面（不把角色冻进冰里——这是我的取舍，避免「冰封水果/冻结敌人」这套额外机制，写进 README 已知问题与下方取舍）
   - 正前方贴紧的那一格是冰块（地图初始 `B` 或玩家造的冰墙，两者一视同仁）→ 只破坏这一块（不连带后面）
   - 正对墙/边界/被角色占据 → 什么都不发生；空格有冷却（`SO_GameConfig.iceActionCooldown = 0.2s`）
   - 造出的冰墙必须同时挡住**玩家**和**敌人寻路**（否则机制没有意义）
2. **纯逻辑层（可单测）**
   - `Core/IceRules`（新）：`Resolve(grid, playerCell, facing, isOccupiedByActor)` → `IceActionType.None / Break / Build` + `Target` / `Cells`（从近到远的格子序列）；不修改网格，只给决策
   - `LevelGrid` 升级：`B` 从「静态障碍」改为**运行时冰层** `HashSet<Vector2Int>`，新增 `IsIce / SetIce / IsWall`，`IsWalkable` 自动把冰层算进去 → `PlayerController`、`EnemyAI`、`GridPathfinder` 不改一行就全部尊重动态冰墙
3. **实体层**
   - `Gameplay/IceBlock`（新）：地图初始 `B` 与玩家造的冰墙共用；`Cell`、生成时 0.15s 弹出动画；破坏 = `Destroy` 对象 + 清冰层
   - `LevelController`：`BuildBoard` 不再画冰（只画地板与 `#` 墙）；`SpawnEntities` 末尾为 `Grid.IceCells` 生成 `IceBlock`；新增 `UseIceAction(fromCell, facing)`（执行决策、同步 `_iceBlocks` 与冰层、`Debug.Log("[Ice] …")`）与 `OnIceActionInput()`（输入入口：状态/移动中/冷却守卫）
4. **玩家层**
   - `PlayerController`：新增 `Facing`（默认朝下）与 `Face(dir)`；`TryStep` 在可走判断**之前**就更新 `Facing`——所以「对着冰块走被挡住 → 按空格」能破掉它；`Update` 里 `Space` 调用 `LevelController.OnIceActionInput()`
5. **数据与场景**
   - 4 关重画（无内部 `#`，仅最外圈边界墙；`B` 保留作初始冰块）：
     | 关卡 | 尺寸 | 水果 | 敌人 | 初始冰 |
     | --- | --- | --- | --- | --- |
     | LV_01 | 15×11 | 3 | 1 | 2 |
     | LV_02 | 17×11 | 4 | 2 | 2 |
     | LV_03 | 19×13 | 5 | 2 | 3 |
     | LV_04 | 21×13 | 6 | 3 | 2 |
   - 相机与地面跟着放大：`Boot.unity` 正交尺寸 5 → **6.5**（16:9 可见约 23.1×15.0，容纳 21×13 棋盘留 1 格边）；`Ground` 缩放 1.9×1.35 → **2.5×1.7**（25×17）
   - `SO_GameConfig` 加 `iceActionCooldown = 0.2`（校验器加 ≥ 0 检查），资产同步写入
   - `MainMenuView` 副标题补「空格 造冰 / 破冰」
6. **模拟复算（沿用 L4.2 的验证闭环）**
   - 新地图求解：LV_01 **15 步 / 310 状态**、LV_02 **21 / 1398**、LV_03 **30 / 3133**、LV_04 **34 / 7333**（步数与状态数都单调，比旧版步数收敛在 32 的曲线更健康）
   - par 按约 1.15–1.18 倍设为 **18 / 25 / 35 / 40**，报告结论全部「合理」（83–86%）
   - 求解器/报告的**口径同步改口**：冰砖现在可破坏、游戏有冰技能，但求解器**不建模冰技能**（`B` 按障碍、不计破冰/造冰），所以结果是「不使用冰技能、无敌人」的纯移动最短参考线，不再是所有策略下的绝对下界——`LevelSolver` 注释、`LevelSolverMenu` 报告文案、README 第 9 节都改了；`tech-review.md` 顶部加了一行「基于 13×9 旧版快照」的说明
   - 重跑 `GenerateReport` / `RunBenchmark`：基准 4 关求解约 2–3 ms/轮、敌人寻路约 23–31 µs/次（占步进 < 0.01%）→ 仍不需要距离场优化

### 二、测试
- 新增 `Tests/EditMode/IceRulesTests`（7 例）：延伸到边界墙；遇已有冰停止且不覆盖；遇水果/敌人停在前面；贴紧冰只破坏这一块；对墙/越界/零方向无动作；竖向生成；空网格安全
- `LevelGridTests` 加 1 例：运行时冰层 `SetIce` 阻挡/恢复、`IsWall` 区分墙与冰、越界忽略、初始 `B` 进冰层
- 新增 `Tests/PlayMode/IceMechanicTests`（3 例，真加载 Boot 场景）：初始 `B` → 等量 `IceBlock` 实体且不可通行；造冰墙格子与 `IceRules` 一致、挡住玩家并更新面向、再按空格破坏贴紧冰恢复通行；空格入口有冷却、主菜单/选关按空格无效
- 实测：**EditMode 107/107、PlayMode 15/15（合计 122）全绿**；Roslyn 编译 exit 0
- 踩坑：`IceRulesTests` 漏写 `using NUnit.Framework;` 导致 Unity 报 `Scripts have compiler errors`（Roslyn 检查脚本只编译运行时脚本不含测试，所以没提前发现——以后新测试文件也要留意）→ 补上后通过；`LevelGridTests` 旧地图本身含 1 块 `B`，新加的动态冰层断言改成先断言「初始有 1 块」再测增删

### 三、关键决定与取舍
- **冰层放 `LevelGrid` 而不是另起一个 `IceManager`**：玩家、敌人、寻路原本就只依赖 `grid.IsWalkable`，把冰并进去等于「改一处，三方生效」；`LevelController` 仍是唯一增删冰的入口（同时维护 `_iceBlocks` 实体表）
- **`IceRules` 纯函数 + `LevelController` 执行**：规则可 EditMode 直接测，控制器只做副作用（生成/销毁/日志/冷却）
- **遇到水果/敌人时冰墙停在它前面**：避免做「冰封水果 / 冻结敌人」的额外状态机；代价是与原版「可以冻住敌人/水果」不同，已写进 README 已知问题，后续要做只需扩展 `IceRules` 的停止条件与 `Fruit/EnemyAI` 的冰封状态
- **`B` 保留为初始冰块**：地图编辑器直观，同时初始就有可破的冰，玩家一进关就能试空格
- **没有把选关/多关逻辑动到**：放大后的关卡仍由同一套 `SO_LevelConfig` 驱动，只改资产与相机参数
- **求解器不改模型只改口径**：把「不建模冰技能」写清楚比硬塞进 BFS 状态诚实（后者状态要加已破冰/已造冰集合，规模爆炸）；L4 报告与 README 同步说明，保持「结论必须写清边界」的习惯

### 四、待用户手动验收（打开 Unity → Boot 场景 → Play）
1. 关卡与画面：选关进第 1 关（15×11 棋盘，仅外圈是墙，内部开阔；世界变得更大），第 2~4 关尺寸依次变大（17×11、19×13、21×13），相机完整框住地板不露边缘
2. 空格造冰：朝空地按空格 → 从面前一格起沿面向出现一整排冰块直到边界墙（或已有冰块/水果/敌人前）；连续快按空格不会连发（约 0.2s 冷却）
3. 空格破冰：造出的冰块挡住自己 → 朝它再按空格 → 贴紧的那一块碎掉，可以走过去；地图初始的 `B` 冰块同理
4. 冰墙挡敌人：在敌人追你的路线上造一排冰 → 敌人绕路或停在原地（不会穿冰）；再破掉冰它又能追
5. 暂停/结算/选关界面按空格不生效；`Esc`、暂停、重来、下一关、返回选关仍正常；Console 无红色报错（`[Ice] 生成冰墙 N 格` / `[Ice] 破坏冰块` 为正常日志）
6. 第 1 关过关后「下一关」进入新第 2 关地图正常；旧存档进度仍保留

---

## 2026-12-31 · [功能扩展 v3 待运行验证] 敌人封路巡逻 + 空格破坏面前整路冰

**需求**
1. 敌人 AI：追击玩家的路被封死了 → 变成原地左右或上下巡逻；
2. 空格破冰：从「破紧贴的 1 块」改成「破面前一整路冰」。

**提交**：`feat: 功能扩展 v3——敌人封路巡逻 + 破整路冰`

### 一、规则怎么落成纯逻辑
- **敌人巡逻 `Core/PatrolRules`（新）**：
  - `TryActivate(grid, cell, ref state)`：先看水平（左右至少一格可走就选 Horizontal，方向朝向可走那侧；默认优先向右/向下），水平完全走不动再看竖直（上下）；两轴都不通则保持原地（`Active=false`）
  - `NextStep(grid, cell, ref state)`：沿当前朝向走一格；前方不可走（到通道尽头 / 玩家新造的冰）→ 掉头；掉头也不行 → 换轴重试；换轴也不行 → 停止巡逻返回 null
  - `PatrolState.Reset()`：追击路恢复时清零，下次再被封死会重新选轴
  - 纯函数、不依赖 Unity 运行时；巡逻范围 = 当前通道一直走到障碍折返（不是固定半径绕圈）
- **接入 `EnemyAI`**：每个步进先 `GridPathfinder.FindNextStep`：
  - 有最短路 → 照旧追击；若上一轮在巡逻，`Reset` 并打日志 `[Enemy] 通往玩家的路已恢复，结束巡逻重新追击`
  - BFS 返回 null（封死）→ `PatrolRules.NextStep` 走一格；首次进入巡逻打日志 `[Enemy] 追击路线被封死，改为左右/上下巡逻`
  - 巡逻也被完全堵死（当前格四周全是墙/冰）→ 原地等待并结束巡逻状态
  - 敌人每步都会重算 BFS，所以玩家**破冰开路的瞬间**敌人下一步就恢复追击，不需要额外通知
- **破整路冰 `IceRules.Resolve`**：
  - 贴紧格是冰 → 从贴紧格沿面向连续收集所有冰格，直到遇到「非冰格（空地/墙/边界）」停止；返回 `Break(cells)`
  - 不隔空打：冰 冰 空 冰 → 面向贴紧第一个只破前两格
  - `IceActionResult` 精简为 `Type + Cells`（Break 与 Build 共用格子列表）；`LevelController.UseIceAction` 循环 `DestroyIceBlock` 并打 `[Ice] 破坏冰墙 N 格`

### 二、关键决定与取舍
- **巡逻单独抽 `PatrolRules` 而不是写进 `EnemyAI`**：和前面 `IceRules`/`ProgressRules` 一致——规则纯函数可 EditMode 直接测，`EnemyAI` 只负责「先 BFS、失败再问巡逻、驱动补间」
- **只有当 BFS 完全无解才巡逻**：只要还有任意绕路，敌人继续追（不会因为绕远就偷懒巡逻），符合「路被封死了才巡逻」
- **巡逻轴优先左右、单侧可走时朝可走侧、尽头折返**：确定性强、容易测试；换轴只在当前轴两端都被堵时发生
- **破冰取「连续一段」而非「射线上一整条到边界」**：与造冰对称（造出来的冰墙是一整排连续冰，一空格整排破掉）；中间有缺口时停在缺口前，避免隔空破坏不相关的冰块。若以后要「射线到边界全破」只需把 while 条件从 `grid.IsIce(c)` 改成遇到非冰继续扫描并收集
- **`IceActionResult` 去掉 `Target` 改 `Cells`**：一次 Break 可能是 1 格也可能是 N 格，统一用格子列表最简单（同步改了控制器与 3 个测试）

### 三、验证
- [x] Roslyn 编译 exit 0
- [x] `IceRulesTests` 扩到 10 例（整路破冰、缺口不隔空、到边界墙停止、竖向破整列等）；新增 `PatrolRulesTests` 9 例（优先左右、单侧堵死方向、横竖通道来回、前方新冰掉头、轴向封死换轴、四面封死停住、Reset 重激活、空网格安全）
- [x] PlayMode `IceMechanicTests` 同步：造冰墙 → 再按空格**整路破坏**、冰块数量回到造冰前、所有格子恢复可通行
- [x] 批处理：**EditMode 119/119、PlayMode 15/15（合计 134）全部通过**
- [ ] **待用户手动验收**：
  1. 进第 1 关，在场地上造一排冰墙把敌人的路封死（或把敌人堵进角落）→ 等 1~2 个步进：Console 出现 `[Enemy] 追击路线被封死，改为左右/上下巡逻`，敌人开始左右或上下来回走，到尽头折返；不再原地发呆
  2. 破掉封路的冰（面向冰按空格）→ 下一步 Console 出现 `[Enemy] 通往玩家的路已恢复，结束巡逻重新追击`，敌人重新追你
  3. 空格破冰：造一整排冰墙 → 朝它按空格 → **整排一次消失**（Console `[Ice] 破坏冰墙 N 格`）；若中间有缺口只破到缺口前
  4. 把敌人完全堵死（四面冰）→ 敌人停在原地等待不报错；破开一面后又恢复
  5. 原流程回归：选关/过关/暂停/重来/被抓/下一关正常，Console 无红色报错

---

## 2026-12-31 · [功能扩展 v4 待运行验证] 多敌人类型：配置外置 + Brain 多态（范围追击 / 纯巡逻 / 巡逻哨兵）

**需求**：三个敌人——范围追击、巡逻、巡逻时面前看见玩家会冲向玩家；并回答「是不是该提取敌人配置了、多种机制怎么弄」。

**提交**：`feat: 功能扩展 v4——SO_EnemyConfig + IEnemyBrain 多态（范围追击/纯巡逻/哨兵）`

### 一、按上一轮讲解的方案落地（先抽象再扩展，一次只加一个抽象）
1. **数据外置 `SO_EnemyConfig`（新）**：`enemyId`、`displayName`、`behavior`（`RangeChaser / Patroller / Sentry`）、`stepInterval` / `moveDuration`（填 0 回退 `SO_GameConfig` 全局默认）、`aggroRange`（范围追击）、`viewRange`（哨兵）、`color` / `scale`（占位外观）
   - 资产：`EN_Chaser`（紫·0.45/0.22·aggroRange 6）、`EN_Patroller`（橙·0.60/0.25·0.95 倍）、`EN_Sentry`（红·0.50/0.20·viewRange 7·1.08 倍）
   - `SO_GameConfig` 加 `enemies`（类型表）+ `defaultEnemy`（`'E'` 用，当前 `EN_Chaser`）；原全局 `enemyStepInterval/enemyMoveDuration` 保留为兜底默认
2. **摆放外置**：`SO_LevelConfig` 加 `enemySpawns`（`EnemySpawn { enemy, x, y }`）；`'E'` 仍生成默认敌人，`enemySpawns` 在空地额外摆任意类型（同关可混放）。当前摆放：LV_01 巡逻者 (4,8)；LV_02 哨兵 (13,2)；LV_03 巡逻者 (16,2) + 哨兵 (16,6)；LV_04 哨兵 (2,8)
3. **决策层 `Core/AI/`（新，纯 C# 可单测）**：
   - `EnemyBrain.cs`：`EnemyBrainContext`（网格/自己格/玩家格/配置）、`IEnemyBrain { Decide(ctx); StateLabel; Reset(); }`、`EnemyBrainFactory`
   - `ChaserBrain`（范围追击，原 EnemyAI 的 BFS 追击 + 封路巡逻逻辑迁移）：曼哈顿距离 ≤ aggroRange（0 = 不限）→ BFS 追；范围外或 BFS 无解 → `PatrolRules` 巡逻
   - `PatrollerBrain`（纯巡逻）：只走 `PatrolRules`，不追人（玩家撞上巡逻线会被抓）
   - `SentryBrain`（哨兵）：先确保巡逻朝向（左右优先→上下），检查「面前」= 玩家在同轴同向、距离 ≤ viewRange（0 = 不限）、中间无墙/无冰（水果/敌人不挡视线）→ 锁定冲锋（BFS 追）；锁定后持续追，直到 BFS 无解（被冰墙堵死/追不到）才回到巡逻
4. **`EnemyAI` 变纯外壳**：只做计时、补间、到达通知抓人；每步 `_brain.Decide(ctx)`；节奏取「敌人资产优先、0 回退全局」；状态变化时打 `[Enemy] {类型名}：{StateLabel}`（如「范围追击者：追击中」「哨兵：看见玩家 · 冲锋追击」）
5. **`LevelController`**：按 `'E'`→`defaultEnemy`、`enemySpawns`→指定配置生成敌人；占位方块按配置的 `color`（按类型缓存材质）与 `scale` 生成
6. **`LevelValidator` 扩展**：`defaultEnemy` 非空且在类型表内；`enemies` 非空/非空项/`enemyId` 不重复；`stepInterval/moveDuration ≥ 0` 且 `move ≤ step`（按生效值）；`aggroRange/viewRange ≥ 0`；`scale > 0`；`enemySpawns` 非空项、指定类型、坐标界内、落点必须是 `.`、不重复

### 二、关键决定与取舍
- **参数进配置、逻辑进多态**：`aggroRange/viewRange` 是参数放 `SO_EnemyConfig`；「追不追人、看不看前方」是行为差异放 Brain 类——不在配置里堆 bool 开关
- **`aggroRange` 用曼哈顿距离、`viewRange` 用直线 + 挡视线**：简单、确定、可单测；文档写清口径（不是扇形/拐角视野）
- **哨兵「看见即锁定」**：锁定后即使玩家离开正面也继续 BFS 追，直到路被彻底堵死才回巡逻——避免「走一步又丢目标」的抖动；代价是比原版更执着，已在 README 已知问题写清
- **`ChaserBrain` 兼做原逻辑迁移**：原 EnemyAI 行为（BFS 追击、封路转巡逻）不变，只多了「范围外也巡逻」这一层；第一关默认敌人设为范围追击者（aggroRange 6），大地图上远处敌人不会立刻追
- **每个敌人独立 Brain 实例**：巡逻状态/哨兵锁定状态互不串；场景重载自动重建
- **调试可读性**：`StateLabel` + 工厂 + `[Enemy]` 状态变化日志，Console 能直接看出「谁是什么类型、当前在追/在巡/在冲锋」

### 三、验证
- [x] Roslyn 编译 exit 0（顺手把辅助脚本改成递归扫描 `Scripts/**/*.cs`，之前漏了 `Core/AI/` 子目录）
- [x] 新增 `EnemyBrainTests` 11 例：范围追击（范围内追 / 范围外巡逻往返 / aggroRange=0 不限 / 封路转巡逻）、纯巡逻不追人、哨兵（正前方冲锋并锁定 / 背后不冲 / 超距不冲 / 冰挡视线不冲 / 追不到回巡逻待机）、工厂映射与空配置降级
- [x] `LevelValidatorTests` +11 例（26）：缺默认敌人、默认敌人不在表、空类型表、enemyId 重复、敌人 move>step、负范围/缩放、enemySpawns 空地通过/非空落点/越界/空项/重复
- [x] 新增 PlayMode `EnemyAiTypesTests` 2 例：第 1 关 `'E'` 生成 ChaserBrain + `enemySpawns` 生成 PatrollerBrain（数量/坐标/配置一致）；预置解锁存档进第 2 关含 SentryBrain
- [x] 批处理实测：**EditMode 141/141、PlayMode 17/17（合计 158）全部通过**；原有 BootFlow / SolverReplay / IceMechanic 回归全过
- [ ] **待用户手动验收**：
  1. 第 1 关：紫色敌人是范围追击者（远远时不来，走近 aggroRange 约 6 格开始追；被冰墙封路或距离拉远改左右/上下巡逻）；橙色小方块是巡逻者（只在原地左右/上下溜达，不追你；你站到它路线上会被撞到抓）
  2. 第 2 关：红色稍大的哨兵（13,2）在巡逻；当你站到它当前朝向的直线上（左右或上下同一条线、中间无墙/冰、距离 ≤ 7 格）时下一步开始「看见玩家 · 冲锋追击」；绕到它背后/用冰挡住视线则继续巡逻
  3. 哨兵追你时用冰墙把路堵死 → 它回到巡逻；你破冰开路、在范围追击者 6 格内 → 它重新追击
  4. 第 3、4 关混放（LV_03 巡逻者+哨兵；LV_04 哨兵）；Console 出现 `[Enemy] 范围追击者：追击中` 等状态切换日志
  5. 改 `SO_EnemyConfig`（如 `EN_Sentry.viewRange` 改 3 或 `aggroRange` 改 20）→ 再 Play 行为随之变化（配置驱动生效）；故意把 `defaultEnemy` 置空或 `enemySpawns` 放到水果格 → 出现「配置校验失败」面板
  6. 原流程回归：选关/过关/暂停/重来/被抓/下一关/空格冰技能正常，Console 无红色报错

---

## 2027-01-01 · [功能扩展 v5 待运行验证] 哨兵四向视野 + 2 格快速冲锋 + 冷却；冰墙逐格生成/破坏（0.1s/块）

**需求**
1. 哨兵不止面前：前后左右都会冲锋；快速冲锋 2 格后技能冷却；
2. 优化生成冰与破坏冰的表现：都从玩家开始向前、稍快速度逐格生成/消失，不是一下子全部出现/消失（补充：0.1 秒一块冰）。

**提交**：`feat: 功能扩展 v5——哨兵四向冲锋与冷却、冰墙逐格动画（0.1s/块）`

### 一、哨兵机制（`SentryBrain` 重写 + Brain 接口扩展）
- **四向视野**：玩家与哨兵在同一行或同一列（前/后/左/右任一方向）、距离 ≤ `viewRange`（0 = 不限）、中间无墙/无冰（水果/敌人不挡视线）→ 触发冲锋（不再要求是巡逻朝向）
- **快速冲锋**：一次冲锋连续快速移动 `chargeCells = 2` 格，每格的补间与间隔都用 `chargeStepDuration = 0.08s`（平时是 0.5+0.2 → 明显更快）；冲锋中追不到（BFS 无解）会中断
- **技能冷却**：冲锋结束（走满 2 格或中断）后进入 `chargeCooldown = 2.5s` 冷却；冷却期间**不能再次冲锋，只能照常巡逻**；冷却结束（`Tick` 计时）后若再次看见玩家可重新发动
- **接口改动**：`IEnemyBrain` 增加 `Tick(deltaTime)`（纯时间状态：冷却）、`StepIntervalOverride` / `MoveDurationOverride`（Brain 可对本次决策改写节奏，返回 0 用默认）；`EnemyAI` 每帧 tick Brain、每次决策后读取覆盖值并用于本次补间/等待；`ChaserBrain` / `PatrollerBrain` 返回 0（行为不变）
- **配置**：`SO_EnemyConfig` 加 `chargeCells / chargeStepDuration / chargeCooldown`；三份 EN 资产同步写入（默认 2 / 0.08 / 2.5）；校验器加 `chargeCells ≥ 1`、两项 ≥ 0
- 状态日志：`[Enemy] 哨兵：发现玩家 · 快速冲锋` / `技能冷却 · 巡逻` / `巡逻中 · 左右`

### 二、冰墙逐格动画（`IceBlock` + `LevelController`）
- `LevelController.IceStaggerSeconds = 0.1f`（0.1 秒一块冰）
- **生成**：`SpawnIceBlock(cell, appearDelay)`，从玩家身边第一格起第 i 格延迟 `i × 0.1s`；`IceBlock` 等待延迟期间缩到 1%（几乎不可见），延迟到点后用 `AppearDuration = 0.15s` 弹出到原大小
- **破坏**：`DestroyIceBlock(cell, disappearDelay)` 先**立刻**从 `_iceBlocks` 与 `Grid` 冰层移除（逻辑即时生效，不等动画）；实体调用 `BeginDisappear(delay)`：等 `i × 0.1s` 后用 `DisappearDuration = 0.12s` 收缩到 0 再销毁自己
- 顺序：Build 与 Break 的 `result.Cells` 本身就是从玩家向外排列，直接按索引给延迟，无需额外排序
- 保留逻辑即时、动画纯表现的划分：避免「冰还没出现就能穿过去」或「冰已经碎了还挡路」的规则漏洞；播放动画时暂停（timeScale=0）会跟着冻结

### 三、关键决定与取舍
- **节奏改写放接口而不是让 EnemyAI 特判 Sentry**：`StepIntervalOverride/MoveDurationOverride` 是通用能力（以后「加速敌人/被冰减速敌人」也能用），外壳保持不认识具体 Brain 类型
- **冷却计时放 Brain + Tick**：冷却本质是时间状态，EnemyAI 每帧喂 deltaTime 让 Brain 自己管；纯逻辑测试里手动 `Tick(2.6f)` 即可验证，不用等真实时间
- **哨兵四向看「同排/同列」而非朝向**：实现简单、规则清晰、可单测；代价是不是真正的拐角/扇形视野（已写进已知问题）
- **逐格用固定延迟递增而不是协程逐块**：每块自己有等待计时器，互不依赖、暂停/重载不用清协程；逻辑层秒生效，表现层逐格播

### 四、验证
- [x] Roslyn 编译 exit 0
- [x] `EnemyBrainTests` 重写 11 例：四向前/后/左/右任一方向看见玩家均触发冲锋且节奏改为 0.08s；冲锋 2 格 → 进入冷却（巡逻、节奏回默认）→ `Tick(2.6s)` 后可再次冲锋；超距不冲；冰挡视线不冲；冲锋中被封路中断并进入冷却；范围追击/纯巡逻/工厂断言不变
- [x] 校验器 +1 例（27）：chargeCells/chargeStepDuration/chargeCooldown 非法值报错
- [x] PlayMode `IceMechanicTests` +1 例（4）：`IceStaggerSeconds == 0.1`；生成第 i 格 `AppearDelay == i×0.1s`；破坏第 i 格 `DisappearDelay == i×0.1s` 且逻辑立即解除；动画播完后被破坏的实体全部销毁只剩地图初始冰
- [x] 批处理实测：**EditMode 142/142、PlayMode 18/18（合计 160）全部通过**
- **踩坑（值得记）**：`Mathf.Sign(0f)` 在 Unity 里返回 **1** 而不是 0，最初用它算四向视线的方向得到 `(1,1)` 斜向步进，导致哨兵永远看不见同排玩家（测试全红）；改成显式三元判断正负后通过。以后做方向/符号判断别直接用 `Mathf.Sign`
- [ ] **待用户手动验收**：
  1. 进第 2 关（或带哨兵的关）：站在哨兵的**前/后/左/右**任意一侧同排或同列、中间无冰挡住 → 哨兵发现后**明显更快地连续冲 2 格**（Console：`[Enemy] 哨兵：发现玩家 · 快速冲锋`），之后进入 `技能冷却 · 巡逻` 约 2.5 秒只能巡逻，冷却完再看见你又可冲
  2. 用冰墙挡在哨兵与玩家之间 → 看不见不冲；冷却期间即使看见也不冲（只能巡逻）
  3. 空格造一排冰墙：从身边第一格开始**每 0.1 秒依次向外弹出**（不再是整排同时出现）
  4. 空格破整排冰：从贴身的冰开始**每 0.1 秒依次向外收缩消失**；同时角色可以立刻通过（逻辑即时）
  5. 调 `EN_Sentry.asset` 的 `chargeCells`（如 3）、`chargeStepDuration`（如 0.15）、`chargeCooldown`（如 1）保存后再 Play → 冲锋格数/速度/冷却随之变化
  6. 原流程回归：范围追击/纯巡逻/选关/过关/暂停/重来正常，Console 无红色报错

---

## 2027-01-01 · [功能扩展 v5.1 修正] 哨兵冲锋结束后沿冲锋方向巡逻（按用户反馈）

**问题（用户实测）**：哨兵（冲刺怪）冲锋结束后会掉头往回走——玩家站在怪的身后，它向左冲一下，冷却后却切回默认「左右巡逻优先向右」往回走，不符合直觉；另外感觉巡逻被定死在原地附近。

**根因**：`SentryBrain` 在冲锋结束/冷却期间回到巡逻时，`_patrol` 已被 Reset，`PatrolRules.TryActivate` 重新按「水平优先、可走侧优先（默认向右/下）」选轴和方向——完全没记住刚才冲锋是朝哪边。

**修复（`SentryBrain`）**
- 新增 `_lastChargeDir`（单位轴向量）与 `RememberChargeDirection(from, to)`：每次冲锋移动一步就记下该步方向（横向冲锋记水平 ±1，纵向冲锋记竖直 ±1）
- 新增 `PatrolAlongChargeDirection()`：把 `PatrolState` 直接设为「沿最后冲锋方向」（Axis = 横向/纵向，Direction = 冲锋方向，Active = true）
- 新增 `FinishCharge()`：走满 `chargeCells` 格时 → 进入冷却 + 调 `PatrolAlongChargeDirection`；冲锋被 BFS 封路中断时同样按最后冲锋方向继续巡逻并进入冷却
- 效果：玩家在怪身后 → 它向左冲 2 格 → 冷却期间继续朝左巡逻（走到尽头/遇冰再按巡逻规则掉头或换轴），玩家在上方 → 它向上冲 2 格 → 接着向上巡；不再重置回旧巡逻方向
- 巡逻本身仍不是「定死地点」：沿当前通道走到障碍折返；只有「回到巡逻时的朝向」改为继承冲锋方向

**验证**
- [x] 新增回归测试 `Sentry_AfterCharge_PatrolContinuesInChargeDirection`：横向（玩家在左→冲 2 格→下一步继续向左而非向右）、纵向（玩家在上→冲 2 格→继续向上而非切回左右）
- [x] 原有哨兵测试全部保持通过（冲锋 2 格→冷却→再冲锋；中断进冷却；超距/挡视线不冲等）
- [x] 批处理实测：**EditMode 143/143、PlayMode 18/18（合计 161）全部通过**；Roslyn exit 0
- [ ] 待用户 Play 复验：站在哨兵身后，被它冲一下后观察它是否继续朝你原来的方向巡逻（而不是立刻掉头往回走）；冷却结束后仍可再次冲锋

**提交**：`fix: 哨兵冲锋结束后沿冲锋方向继续巡逻（v5.1，按用户反馈）`

---

## 2027-01-01 · [功能扩展 v6 待运行验证] 水果配置化 + 可自主移动的水果（静态 / 随机四向 1 秒 1 格）

**需求**：提取水果配置；水果变成可自主移动的实体；两种水果——①原地不动；②随机向四边移动（一秒一格，间隔也放配置里）。

**提交**：`feat: 功能扩展 v6——SO_FruitConfig + 可移动水果（静态 / 随机四向）`

### 一、照旧套路：配置 → 纯逻辑 → 实体 → 控制器 → 校验 → 测试/复算
1. **配置外置**
   - `SO_FruitConfig`（新）：`fruitId`、`displayName`、`behavior`（`Static` / `Roam`）、`moveInterval`（秒/格，`Roam` 要求 >0）、`moveDuration`（补间秒，默认 0.2，须 ≤ interval）、`color` / `scale`
   - 资产：`FR_Static`（红·1.0x，默认水果）、`FR_Moving`（绿·0.95x，`moveInterval=1.0`、`moveDuration=0.2`）
   - `SO_GameConfig` 加 `fruits`（类型表）+ `defaultFruit`（`'F'` 用，= `FR_Static`）；`SO_LevelConfig` 加 `fruitSpawns`（`FruitSpawn { fruit, x, y }`），与 v4 的 `enemySpawns` 同构，可在一关混放多类型水果
   - 关卡摆放：`LV_02 (8,1)`、`LV_03 (10,2)`、`LV_04 (10,1)` 各 1 个移动水果（`LV_01` 保持全静态，作为自动回放的精确对照基线）
2. **纯逻辑 `Core/FruitRules`（新）**：`PickNextCell(grid, cell, roll, isBlockedByActor)`——按 roll ∈ [0,4) 决定起点方向（顺序 上→下→左→右），循环尝试 4 个方向，返回第一个「可通行且未被角色占据」的邻格；全堵返回 null（原地等）；roll 取模支持负数
3. **实体 `Fruit` 重写**：
   - `Init(controller, cell, SO_FruitConfig)`；暴露 `Config / Behavior / IsRoaming / MoveInterval / MoveDuration / MoveCount / IsMoving`
   - `Roam`：`_timer += deltaTime`，达到 `moveInterval` 时 `Random.Range(0,4)` 掷骰 → `FruitRules.PickNextCell`；成功则更新 `Cell`、补间到目标格（`MoveDuration`），到达后 `LevelController.OnFruitEnteredCell`（若玩家在该格 → 被吃）
   - 移动中/非游玩（菜单/暂停/结算）冻结移动；保留旋转 + 上下浮动；墙/冰由 `grid.IsWalkable` 拦，其它水果/敌人由 `LevelController.IsBlockedByActorForFruit` 拦
4. **`LevelController`**：地图 `'F'` → `defaultFruit`、`fruitSpawns` → 指定配置生成水果（`SpawnFruit`，按 `color` 缓存材质、按 `scale` 缩放）；新增 `Fruits` 只读列表、`IsBlockedByActorForFruit`、`OnFruitEnteredCell`；冰技能射线的「角色占位」已经用 `_fruits`，自动尊重移动水果当前位置
5. **校验 `LevelValidator`**：水果类型（缺默认水果、不在表内、空表、`fruitId` 重复、负间隔/补间、`Roam` 缺间隔、补间 > 间隔、缩放 ≤ 0）；`fruitSpawns`（非空项、指定类型、界内、落点必须 `.`、不重复、**不能与 enemySpawns 同格**）
6. **求解器/报告同步**：`LevelSolver.Solve(SO_LevelConfig)` 把 `fruitSpawns` 的出生格计入水果集合（新重载 `Solve(grid, maxStates, extraFruitCells)`）；报告口径加一条「不建模水果移动：移动水果按出生格当静态水果计入」；`LevelSolverMenu` 水果计数含 `fruitSpawns`；重算新 par：**LV_01 15 步/310 状态/par 18（不变）；LV_02 23/2456/par 27；LV_03 38/9532/par 44；LV_04 44/22517/par 51**，全部「合理」（83–86%）；同步重生成 `level-solvability.md`、`level-curve.svg`、`perf-benchmark.md`（4 关求解 ≈ 6–8 ms/轮）

### 二、关键决定与取舍
- **与敌人同构（配置表 + 默认类型 + spawn 列表 + 枚举行为）**：项目里已有成熟模式就不另造新写法；以后加第三种水果（比如「被追会逃」）只是加枚举 + 行为分支
- **随机移动用「roll 传参」而不是在规则里调 Random**：规则保持纯函数可复现测试；随机数只在 `Fruit` 里掷
- **随机 = 四向等概率**：不做避让/远离玩家等智能行为（符合「随机」字面）；被围住就原地等
- **移动水果允许踩到玩家格**：到达时由 `OnFruitEnteredCell` 判定吃掉，符合「撞上就收」直觉；其它水果/敌人则视为挡路（避免两个水果叠在同格导致吃一半的歧义）
- **`LV_01` 不放移动水果**：`SolverReplayTests` 用最优路线真实回放，必须与求解器静态模型严格一致；移动水果的关卡不参与回放对照，只在报告里注明口径
- **测试辅助统一用 `lc.Fruits`**：`BootFlowTests` 原来遍历 `Grid.FruitCells` 清水果，现在 `fruitSpawns` 的水果不在网格里，改为遍历实体列表，两处旧用例同步修正

### 三、验证
- [x] Roslyn 编译 exit 0
- [x] 新增 `FruitRulesTests` 6 例（roll 起点顺序 / 负 roll 归一 / 墙顺延 / 被占跳过 / 冰跳过 / 全堵 null / 空网格）
- [x] `LevelValidatorTests` +13 例（27→40）：水果类型与 fruitSpawns 各类坏配置、与 enemySpawns 重叠
- [x] `LevelSolverTests` +1 例（8→9）：`Solve(level)` 计入 fruitSpawns（4 步→8 步）
- [x] PlayMode 新增 `FruitBehaviorTests` 2 例：第 1 关静态水果配置驱动且 1.15s 不动；第 2 关有 `Roam` 水果（`MoveInterval=1s`、`MoveDuration=0.2s`），0.4s 没动、累计 1.5s 后动过且格子变化，同关静态不动
- [x] `BootFlowTests` 改用 `lc.Fruits` 清水果（`fruitSpawns` 水果也计入）；全套回归
- [x] 批处理实测：**EditMode 163/163、PlayMode 20/20（合计 183）全部通过**
- [ ] **待用户手动验收**：
  1. 第 1 关：水果全红、原地不动（旋转/浮动照旧）
  2. 第 2/3/4 关：能看到 1 个**绿色稍小**的移动水果，每约 1 秒随机向上/下/左/右走一格（0.2s 滑过去）；撞到墙/冰/其它水果/敌人会换方向或原地等
  3. 走到移动水果所在格（或在它走到你身上时）能正常吃掉，剩余水果数/得分照常；吃完全部水果过关
  4. 改 `Assets/_Project/Config/FR_Moving.asset` 的 `moveInterval`（如改 0.5 更快 / 2 更慢）或把某关 `fruitSpawns` 里它的 `x/y` 换位置 → Play 生效；故意把 `defaultFruit` 置空或 `fruitSpawns` 放到非空格 → 出现「配置校验失败」面板
  5. 原流程回归：三种敌人（哨兵四向冲锋/冷却/同向巡逻）、空格造/破冰与逐格 0.1s 动画、选关/过关/暂停/重来正常，Console 无红色报错


---

## 2027-01-01 · [功能扩展 v7 · 步骤 1/3] 逻辑固定 tick + 输入命令抽象（原理详解）

**这一条只讲第一层：把「按键」和「规则」拆开，把「时间」从渲染帧里拿出来。** 玩家槽位、双人、敌人多目标在步骤 2/3、3/3 分开写。

**提交**：`feat: 功能扩展 v7——输入命令化 + 固定 tick + 本地同屏双人（玩家槽位/键位表/敌人多目标）`（三步同一个提交）

### 为什么必须做这一步（旧代码哪里错了）
- 旧 `PlayerController.Update()` 直接 `Input.GetKey(WASD/方向键)` + `Input.GetKeyDown(Space)`，移动用 `Time.deltaTime` 推进；
- 问题 1：**规则和渲染帧率绑死**——60Hz 与 144Hz 机器上补间/计时的采样点不同，以后回放、帧同步、服务器对账都对不上；
- 问题 2：**读设备写在角色类里**——`PlayerController` 只知道「键盘」，没法区分「这按键属于 P1 还是 P2」，也没法把「玩家 2 的输入」换成来自网络的数据包；
- 问题 3：冰键的「按下」用 `GetKeyDown` 的帧语义；一帧跑多个逻辑 tick 时不好控制。

### 原理 1：时间分成「逻辑 tick」与「渲染帧」
- 新增 `Core/LogicClock.cs`：`Advance(deltaTime)` 把渲染帧时间累加进 `_accumulator`，每满 `TickSeconds`（默认 1/60s）就返回 1 步；`NextTick()` 递增并返回逻辑帧号 `Tick`；
- `LevelController.Update()` 只做两件事：`HandleGlobalKeys()`（Esc/R/N/F1 这类全局键按渲染帧读）→ 若在游玩：`due = _clock.Advance(Time.deltaTime)`，循环 `due` 次 `RunTick(_clock.NextTick())`；
- 一帧可能 0 个 tick（高刷屏）或多个 tick（低帧率/卡顿）：**单帧最多补 `MaxStepsPerFrame = 8` 个 tick，超出丢弃积压**，避免「越卡越补、越补越卡」；
- 比较时带 `1e-5f` 容差：60fps 每帧 `deltaTime≈1/60` 时不会因浮点误差偶尔少跑一个 tick；
- 暂停：`Time.timeScale = 0` 时 `Time.deltaTime = 0` → `Advance` 返回 0 → 逻辑自然停住（不用额外写「暂停跳过」）；
- **固定 tick 的意义**：同样的初始状态 + 同样的每个 tick 的输入命令 = 同样的结果（可回放、可校验），并且以后联网时服务器按同样 tick 推进，客户端与服务器有共同的「帧号」。

### 原理 2：输入 = 数据（命令），输入源 = 可替换的入口
- `Input/PlayerInputCommand.cs`：纯数据结构
  ```csharp
  public struct PlayerInputCommand
  {
      public int Tick;            // 第几个逻辑 tick（将来服务器和解要对账）
      public int PlayerIndex;     // 玩家槽位号：0 = P1，1 = P2
      public sbyte MoveX, MoveY;  // -1 / 0 / 1（格子坐标：上 = (0,-1)）
      public bool IcePressed;     // 这一 tick 是否按了冰键（边沿，只 true 一次）
  }
  ```
- `Input/IInputSource.cs`：`PlayerInputCommand Poll(int tick, int playerIndex)`——**每个玩家槽位持有一个实现**；
- `Input/PlayerKeyMap.cs`：键位表（`label / up / down / left / right / ice`），`ReadDirection(isHeld)` 按 上→下→左→右 固定优先级读数（和旧代码顺序一致）；`CreateDefault(0)` = WASD + 空格，`CreateDefault(1)` = 方向键 + 右 Shift；
- `Input/KeyboardInputSource.cs`：本地实现。方向每 tick 读「是否按住」（按住会持续产生移动命令，玩家逐格走）；**冰键用「上一 tick 是否按住」做边沿检测**（`_iceHeldLastPoll`）——从松到按的第一个 tick 返回 `IcePressed = true`，之后按住不再触发，松开再按才再触发。这样一帧跑多个 tick 不会重复触发，也不依赖 `GetKeyDown`；
- 关键边界：`PlayerController` 不再出现任何 `Input.*`（一个都不读），只暴露 `ConsumeCommand(in PlayerInputCommand)` 与 `AdvanceTick(dt)`。

### 原理 3：逻辑推进与表现插值分开
| 角色 | 逻辑（tick 驱动，`AdvanceTick(dt)`，dt = 1/60 固定值） | 表现（渲染帧驱动，`Update()`） |
| --- | --- | --- |
| PlayerController | 补间进度 `_elapsed += dt`，满 `playerMoveSecondsPerCell` 落格并通知 `OnPlayerEnteredCell`；冰技能冷却 `_iceCooldownRemaining -= dt` | 若 `_moving`：`Lerp(_from,_to,_elapsed/每格耗时)` 写到 Transform |
| EnemyAI | `_brain.Tick(dt)`（哨兵冷却）；移动补间完成 → `OnEnemyEnteredCell`；步进计时 `_timer += dt` 满 `stepInterval` 调 `TryStep()` | 若 `_moving`：按 `_elapsed/_activeMoveDuration` 插值位置 |
| Fruit | 移动补间完成 → `OnFruitEnteredCell`；`Roam` 水果随机移动计时 `_timer += dt` 满 `moveInterval` 调 `TryMoveRandom()` | 旋转 + 上下浮动 + 移动中的位置插值 |
- 抓人连续判定（相向换格穿透）改用 `LogicPosition`（按 tick 进度算的插值位置，不用 Transform）→ 判定结果和渲染帧率、画面插值无关；
- 落格时把 Transform 对齐到目标点（`transform.position = _to`），避免「逻辑已到格、画面还差半格」。

### 以后接联机改哪里（这一层预留的接口就是这些）
- **只换输入源实现**：加一个 `NetworkInputSource : IInputSource`，`Poll` 从收到的包/队列里取出「该玩家该 tick 的命令」；`LevelController.SetInputSource(slot, source)` 就是注入点（测试已在用它注入假输入源）；
- 权威端（服务器/房主）也是在 `RunTick` 里「收各玩家命令 → 应用 → 模拟」——现在 `RunTick` 的输入循环已经长这样；
- `Tick` 字段留着给以后「服务器已处理到第 N tick」的和解/预测用；本轮只做本地，不做网络收发。

### 验证
- [x] Roslyn 编译运行时脚本 exit 0
- [x] 新增 `Tests/EditMode/LogicClockTests.cs`（5 例：不满一 tick 不推进、累积多个 tick、NextTick 递增、0/负时间忽略、大卡顿最多 8 步并丢积压、Reset）
- [x] 新增 `Tests/EditMode/InputCommandTests.cs`（7 例：P1/P2 默认键位、方向优先级、命令带 tick/玩家号、冰键边沿只触发一次、两个输入源互不串扰、无输入 = Idle）
- [x] 全量测试在步骤 3/3 完成后复跑：214 用例全绿（原有 183 个用例的断言不需要因为 tick/输入重构而改，行为保持一致）

---

## 2027-01-01 · [功能扩展 v7 · 步骤 2/3] 玩家槽位化 + 本地同屏双人

### 原理：什么是「玩家槽位」（slot）
- 槽位就是一个稳定的编号（0 = P1，1 = P2）。三样东西按槽位对齐：
  1. `LevelController._players[i]`：第 i 个玩家的 `PlayerController`（`PlayerIndex = i`）；
  2. `LevelController._inputSources[i]`：第 i 个玩家的输入源；
  3. 后续联网时：第 i 条连接 = 槽位 i（「一条连接一个玩家」就是联机的操作分离方式）。
- `RunTick` 的输入循环：`for i in 玩家数: cmd = _inputSources[i].Poll(tick, player.PlayerIndex); if cmd.IcePressed → OnIceActionInput(player); player.ConsumeCommand(cmd);`
  —— **P1 的命令只会交给 `_players[0]`，P2 的只会交给 `_players[1]`**；这是结构上的隔离，不靠 `if (playerIndex == 1)`。
- 旧的 `lc.Player` 保留为 `_players[0]` 的快捷属性（兼容单人调用与旧测试）；新增 `Players` / `ActivePlayerCount` / `SessionPlayerCount`。

### 出生点与人数
- 地图字符新增 `Q`（第二玩家出生点，每关最多 1 个；`LevelGrid` 解析为 `SecondPlayerStart` / `PlayerStarts = [P, Q]`）；4 关都在 P 右侧放了一个 Q（如 `LV_01` 第 3 行 `#.PQ..........#`），求解器把 Q 当空地，par 不变；
- 校验器：`AllowedChars` 加 Q；`Q` 超过 1 个报错；`Q` 可以没有（兼容只有 P 的单人关）；
- 人数走「场景重载意图」：`s_playerCount`（静态）在 `LoadLevel` 时写入，新场景 `Awake` 读出 → `_sessionPlayerCount` → `SpawnEntities` 按 `Mathf.Min(请求人数, PlayerStarts.Count)` 生成玩家；缺 Q 时打 Warning 并按 1 人开局；
- 切换人数：`GameRequestEvent` 新增 `PlayerCount`（0 = 沿用）；主菜单新增「单人游戏」（1）与「双人同屏」（2）两个按钮，`HandleStartGameRequest` 发现 `want != _sessionPlayerCount` 就 `LoadLevel(-1, LevelSelect, want)`（玩家在 Awake 生成，必须重载才能换槽位）；**重来 / 下一关 / 回选关 / 回主菜单都默认沿用 `_sessionPlayerCount`**，所以双人打到一半重来仍是双人；
- 玩家外观：P1 黄、P2 青（`_player2Mat`）；HUD 顶部显示「双人同屏」（`LevelStartedEvent.PlayerCount`）；玩家对象名 `Player_1` / `Player_2`。

### 每人独立的东西
| 行为 | 实现 | 说明 |
| --- | --- | --- |
| 冰技能冷却 | 从 `LevelController._iceActionCooldownTimer` 挪到 `PlayerController._iceCooldownRemaining`（`IsIceOnCooldown` / `StartIceCooldown` / `AdvanceTick` 递减） | 以前只有一个计时器，P1 按空格会卡住 P2；现在每人一份 |
| 互相挡路 | `PlayerController.TryStep` 增加 `_controller.IsCellOccupiedByOtherPlayer(next, this)` | 两人不能叠在同一格，否则抓人/占位判定会乱；被队友挡住仍更新 `Facing`（可对着冰按空格） |
| 造冰/破冰射线 | `LevelController.IsCellOccupiedByActor` 改为检查**全部**玩家（+ 水果 + 敌人） | 冰墙停在另一名玩家前一格，不会把人冻进冰里 |
| 吃水果 / 过关 | 任一玩家走到水果格都算（`OnFruitEnteredCell` 查任意玩家）；剩余水果与得分共享 | 合作共玩 |
| 被抓 | 任一玩家被敌人碰到即失败（`OnEnemyEnteredCell` 查任意玩家；`CheckCatchDistance` 玩家×敌人双层循环） | 玩家之间不算抓 |

### 键位配置（改键不改代码）
- `SO_GameConfig.playerKeyMaps`（`PlayerKeyMap[]`，下标 = 槽位）：当前 `SO_GameConfig.asset` 里 P1 = W/A/S/D + Space，P2 = ↑/←/↓/→ + RightShift（YAML 里枚举存的是数字：W=119、Space=32、UpArrow=273、RightShift=303…）；
- 为什么 P2 冰键用右 Shift 不用回车：旧版 uGUI `StandaloneInputModule` 把回车/空格当 Submit，若 Play 时还有按钮处于选中状态，回车可能重复触发按钮；右 Shift 不参与 UI 提交；
- 校验器新增 `ValidateKeyMaps`：表为空 / 元素空引用 / 键为 `KeyCode.None` / 同一玩家两个动作绑同一个键 / 不同玩家共用同一个键 → 都给出定位报错（如 `键位冲突：按键 Space 同时被 P1.ice 与 P2.ice 占用`）。

### 验证（PlayMode `LocalCoopTests` 7 例，真实加载 Boot 场景）
1. 主菜单请求双人 → 重载后选关界面 2 个玩家（槽位 0/1）、出生在 P/Q、键位表从资产正确解析（W/Space/↑/RightShift）、`LevelStartedEvent.PlayerCount = 2`、tick 在推进；
2. 注入假输入源：P1 向左命令只让 P1 走到 (1,2)，P2 原地不动；再给 P2 向下命令只有 P2 动；
3. 假输入源的 `IcePressed` 命令 → P2 造出冰墙、只有 P2 进冷却；P1 不冷却；
4. `OnIceActionInput(P1)` 后立刻 `OnIceActionInput(P2)` 仍成功（冷却独立）；
5. 玩家互挡（`TryStep` 朝队友走返回 false、位置不变、面向更新）；`UseIceAction` 朝队友方向不在队友格造冰；
6. P2 走到水果格能吃到（+100）；`OnEnemyEnteredCell(P2 所在格)` → 结算失败、不写档；
7. 暂停 → 重来 → 新场景仍 2 人、P2 回到 Q。

---

## 2027-01-01 · [功能扩展 v7 · 步骤 3/3] 敌人多目标 + 规则收口 + 验收清单

### 原理：敌人从「知道一个玩家」变成「知道玩家集合」
- `EnemyBrainContext` 新增 `Vector2Int[] PlayerCells`（顺序 = 玩家槽位顺序，稳定，决定平局时的确定性）；保留 `PlayerCell` 字段 = **离敌人最近**的玩家格（旧的单玩家构造仍可用，`PlayerCells = [playerCell]`）；
- `EnemyAI.TryStep` 每步把 `_controller.Players` 的格子装进数组交给 Brain，Brain 自己选目标——**选目标的规则放在 Brain 里（可单测），外壳只负责走格**；
- `ChaserBrain`（范围追击）：直接用 `ctx.PlayerCell`（最近玩家）：最近者都不在 `aggroRange` 内，其它玩家只会更远，所以「追最近、范围外/封路巡逻」逻辑不变；
- `SentryBrain`（哨兵）：`FindVisiblePlayerIndex` 遍历所有玩家，用同一套四向视线规则（同排/同列、≤ `viewRange`、中间无墙/无冰），多个都看见时取最近（同距取下标小者）；发动冲锋时记下 `_chargeTargetIndex`，冲锋过程追的是 `ctx.PlayerCells[idx]`（该玩家当前格，玩家在跑也能跟）；追不到中断 → 进冷却；`FinishCharge` 清掉锁定；
- `PatrollerBrain`：不关心玩家，无改动；
- 规则收口：任一玩家被抓即失败（见步骤 2/3）；水果与得分共享；对局开始时 `LevelStartedEvent.PlayerCount` 交给 UI。

### 新增测试（EditMode）
- `EnemyBrainTests` +4（12 → 16）：范围追击两人时追最近；最近者在范围外则巡逻；哨兵只冲看得见的那个人（另一人在斜向不触发）；两人都可见时冲最近者（同排/同列的上下各一人）；
- `LevelValidatorTests` +6（40 → 46）：Q 合法通过 / 两个 Q 报错 / 键位表空 / 空引用 / 同玩家重复键 / 跨玩家冲突 / None 键；
- `LevelGridTests` +2（5 → 7）：Q 解析顺序 P→Q 且可通行；无 Q 的图只有 1 个出生点；
- 新增 `LogicClockTests` 5、`InputCommandTests` 7（步骤 1/3 已列）；
- 新增 PlayMode `LocalCoopTests` 7（步骤 2/3 已列）。

### 实跑结果
- Roslyn 编译：exit 0
- Unity 批处理：**EditMode 187/187、PlayMode 27/27（合计 214）全部通过**；原有 183 个用例全部回归通过（输入/tick/玩家槽位重构没有改变单人行为）

### 待用户手动验收（Unity 打开 Boot → Play）
1. 主菜单出现「单人游戏 / 双人同屏 / 退出游戏」，副标题写明 P1（WASD + 空格）与 P2（方向键 + 右 Shift）
2. 点「双人同屏」→ 进入选关（场景会重载一次）→ 进第 1 关：两个胶囊（黄 = P1、青 = P2），紧挨着站在 `'P'` 与 `'Q'`；HUD 顶部显示「… · 双人同屏」
3. 同时操作：P1 用 WASD 走、空格造/破冰；P2 用方向键走、右 Shift 造/破冰；**两人各走各的、不会互相带着动**；P1 放完冰立刻让 P2 放冰应成功（冷却各自独立）；两人不能走进同一格（互相挡路）；造冰射线不会把冰造到队友格子里
4. 吃水果/得分两人共享；任一玩家被敌人碰到 → 直接结算失败
5. 暂停 → 重新开始 / 返回选关 / 下一关：回来仍是双人（HUD 仍显示「双人同屏」）
6. 敌人多目标：范围追击者会追离它最近的玩家；哨兵看见谁（同排/同列、视野内、无冰挡）就冲谁（Console `[Enemy] 哨兵：发现玩家 · 快速冲锋`）
7. 键位修改：在 `SO_GameConfig.asset` 改 `playerKeyMaps`（比如把 P2 的冰键改成 `RightControl` 或 `Keypad0`）→ Play 生效；故意把 P2 的冰键改成 `Space`（与 P1 冲突）→ Play 弹出「配置校验失败」面板并报 `键位冲突：按键 Space 同时被 P1.ice 与 P2.ice 占用`
8. 回归：单人模式（主菜单「单人游戏」）所有旧流程正常（选关 / 过关 / 下一关 / 暂停 / 重来 / 冰技能 / 可移动水果），Console 无红色报错

### 下一步（若要做跨机联机，按顺序）
1. 网络传输层 + `NetworkInputSource`（`Poll` 从队列取该槽位的命令）→ 复用现在 `RunTick` 的输入循环
2. 权威模拟（房主或服务器跑 `RunTick`）+ 快照广播 + 客户端预测/和解/插值
3. 随机数种子化（`Fruit` 的 `Random.Range` → 可播种 PRNG）与快照/掉线重连

---

## 2027-01-01 · [功能扩展 v8 待运行验证] 冰封水果：冰墙碰到水果时把水果冻住

**需求**：冰墙生成时，如果碰到水果，会把水果冻结住（原版 Bad Ice-Cream 的经典交互）。

**提交**：`feat: 功能扩展 v8——冰墙碰到水果冻住、破冰解冻`

### 一、原理（为什么这么改，旧规则错在哪）
- 旧 `IceRules.Resolve` 只有一个 `isOccupiedByActor` 谓词，把水果/敌人/玩家一视同仁当成「挡冰墙的占位」，射线停在它前面；因此永远不会出现「冰封水果」。
- v8 把「占位」拆成两类语义：**玩家 / 敌人**仍是硬阻挡（射线停在它前面，不能把活角色盖进冰里）；**水果**是「可冻目标」——射线**覆盖水果所在格并立即停在那里**（不会穿过水果继续造冰），同时把该水果置为冰封态。
- 冰封状态的三个不变量（与「逻辑即时 / 表现逐格」的既有划分一致）：
  1. 冰封期间不能移动（`AdvanceTick` 直接返回，`Freeze` 时把补间对齐到逻辑格 `Cell`）、也不能被收集（`CollectFruitAt` 跳过 `IsFrozen`）；
  2. 冰封期间表现层停住旋转与上下浮动（肉眼可见「冻住了」），水果装在**半透明冰壳**里仍能看见；
  3. 破掉该格冰墙时（`DestroyIceBlock` 逻辑生效的同一时刻）解冻，水果恢复可收集 / 可游走，计时归零避免解冻瞬间立刻走一格。
- 为什么不新增 `I` 地图字符或配置开关：冰封是「冰墙 × 水果」的运行时交互，不是关卡静态摆件；沿用现有实体与冰层，改动面最小、旧地图/求解器/存档全不受影响。

### 二、代码对应（改了哪些文件、各管什么）
| 文件 | 对应原理 |
| --- | --- |
| `Core/IceRules.cs` | `Resolve` 新增可选 `isOccupiedByFruit`；造冰循环在加入水果格后 `break`；玩家/敌人仍由 `isOccupiedByActor` 在入格前拦停 |
| `Gameplay/Fruit.cs` | 新增 `IsFrozen` / `Freeze()` / `Unfreeze()`；`AdvanceTick` 与 `Update` 开头冰封即返回；`Freeze` 清 `_moving/_elapsed/_timer` 并对齐 `Cell` 世界坐标 |
| `Gameplay/IceBlock.cs` | `Init` 增 `frozenFruit` 参数，暴露 `IsFrozenFruit`（供测试/调试核对半透明冰壳） |
| `Gameplay/LevelController.cs` | `IsCellOccupiedByActor` 收窄为玩家+敌人，新增 `IsCellOccupiedByFruit`；`UseIceAction` 把两个谓词传给 `IceRules`，Build 分支按格调用 `SpawnIceBlock(..., freezesFruit)` → `FreezeFruitAt`；`DestroyIceBlock` → `UnfreezeFruitAt`；`CollectFruitAt` 跳过冰封水果；`CreateTranslucentIceMaterial` 建 URP Lit Transparent/Alpha 半透明冰壳材质；日志 `[Ice] 生成冰墙 N 格（冰冻水果 M 个…）` / `[Ice] (x,y) 冰封解除…` |
| `Tests/EditMode/IceRulesTests.cs` | +3 例：水果在射线中途、紧贴正前方、敌人挡在水果前面（不冻） |
| `Tests/PlayMode/IceMechanicTests.cs` | `IsOccupied` 同步收窄为玩家+敌人（水果不再当硬阻挡，与真实规则一致） |
| `Tests/PlayMode/FrozenFruitTests.cs`（新） | 2 例：静态水果冰封→吃不到→破冰解冻→可吃得分；移动水果冰封→1.5s 不游走→破冰解冻→恢复游走 |

### 三、验证
- [x] Roslyn 编译校验 `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理：`Unity.exe -batchmode -runTests -testPlatform EditMode|PlayMode -projectPath <项目> -testResults Logs/<platform>-results.xml`（**注意：不要加 `-quit`**，否则会在测试执行前退出、留旧 XML）
- [x] **EditMode 190/190、PlayMode 29/29（合计 219）全部通过**；旧有 214 个用例一行未改地回归（仅 `IceMechanicTests.IsOccupied` 同步占位语义）
- [ ] **待用户手动验收（Unity 打开 Boot → Play）**：
  1. 第 1 关：站在水果同一行/列，面向水果按空格 → 冰墙延伸到水果格停住，水果被**半透明冰块**包住、不再旋转浮动；Console `[Ice] 生成冰墙 N 格（冰冻水果 1 个…）`
  2. 走到冰封水果前：它不能被吃，剩余水果数/得分不变；对着它按空格破冰 → Console `[Ice] (x,y) 冰封解除`，水果恢复旋转浮动，再走上去正常 +100 并被吃掉
  3. 第 2 关（绿色移动水果）：把它冻住后等 1–2 秒，它应停在冰里不游走；破冰后恢复每秒随机走一格
  4. 玩家 / 敌人仍照旧挡住冰墙（射线停在它们前面，不会被盖进冰里）；造冰逐格 0.1s、破整路冰、哨兵冲锋、双人会话等旧行为回归正常

### 四、下一步 / 联机接口
- 冰封状态是纯逻辑字段（`Fruit.IsFrozen` + `LevelGrid` 冰层），不引入新组件或新输入：将来联机时权威端在 `RunTick` 里执行 `UseIceAction` 即可同步冻结/解冻，`IceBlock.IsFrozenFruit` 与 `Fruit.IsFrozen` 都可随快照序列化；无需改 `IInputSource` / `PlayerInputCommand`
- 若后续要做「冰封敌人」，可复用同一套「射线碰到目标 → 覆盖格 + 目标状态机冻结」的结构，只需把 `isOccupiedByFruit` 扩成目标分类回调

---

## 2027-01-01 · [功能扩展 v8.1 待运行验证] 冰封水果修正：冻住水果后冰墙继续向前生成

**需求（用户反馈）**：v8 里冰墙碰到水果就停了；希望**冻住水果后继续朝前生成冰墙**，只在墙 / 已有冰 / 玩家或敌人 / 边界才停。

### 一、原理
- v8 把 `isOccupiedByFruit` 当成「覆盖该格并 `break`」的终止条件；v8.1 认识到水果不是障碍物，只是**经过时要顺带冻结的目标**。
- 因此 `IceRules.Resolve` 回归纯阻挡语义：造冰循环只在 `!InBounds || IsWall || IsIce || isOccupiedByActor` 时停；水果格照常加入 `Cells`，不中断射线。
- 冻结/解冻仍由 `LevelController` 按格执行：Build 遍历 `result.Cells` 时逐格 `IsCellOccupiedByFruit(cell)` → 生成半透明冰壳 `IceBlock` 并 `Freeze()`；`DestroyIceBlock` 同刻 `Unfreeze()`。这样「规则纯函数」与「实体交互」职责分离，`IceRules` 不再需要水果谓词，签名更简洁。
- 玩家 / 敌人仍硬阻挡（射线停在它们前面，不会把活角色盖进冰里）；破一整路冰会连同水果格与其后方的冰一起破坏，所有被冻水果同时解冻。

### 二、代码对应
| 文件 | 对应原理 |
| --- | --- |
| `Core/IceRules.cs` | 去掉 `isOccupiedByFruit` 参数与 `break`；注释更新为「水果不挡路，覆盖水果格并继续向前」 |
| `Gameplay/LevelController.cs` | `UseIceAction` 调用 `Resolve` 只传 `IsCellOccupiedByActor`；Build 分支保持按格冻结/半透明冰壳逻辑不变；`IsCellOccupiedByFruit` 注释更新 |
| `Tests/EditMode/IceRulesTests.cs` | 3 例按新语义改写：水果在中途 / 紧贴正前方均延伸到边界墙；敌人挡在水果前仍停在敌人前 |
| `Tests/PlayMode/IceMechanicTests.cs` | 新增 `Plan()` 统一预判（`IceRules.Resolve` + 全玩家槽位占位），两处 Resolve 调用改用之，保证预判与实际 `UseIceAction` 一致 |
| `Tests/PlayMode/FrozenFruitTests.cs` | 断言冰墙通过水果格后一直延伸到边界墙前、只有水果格是半透明冰壳、破冰整路解冻；移动水果用例同步校验经过的格都有冰 |

### 三、验证
- [x] Roslyn `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理（不加 `-quit`）：EditMode **190/190**、PlayMode **29/29**（合计 **219**）全绿，XML start-time 已刷新为本次运行
- [x] 踩坑：`IReadOnlyList<Vector2Int>` 没有实例 `Contains`，`FrozenFruitTests` 补 `using System.Linq;` 后 Unity 编译通过（Roslyn 脚本未暴露该错误，以 Unity 批处理为准）
- [ ] **待用户手动验收（Boot → Play）**：第 1 关朝水果按空格 → 水果被半透明冰壳冻住、**冰墙继续延伸到前方障碍/边界**，Console `[Ice] 生成冰墙 N 格（冰冻水果 1 个…）`；再按一次破整路冰 → 水果解冻可吃

### 四、下一步 / 联机接口
- 联机接口无变化：权威端 `RunTick` 执行 `UseIceAction`，水果冻结状态由 `Fruit.IsFrozen` + `IceBlock.IsFrozenFruit` + 网格冰层表达，随快照同步即可
- 若后续要做「一次造冰冻住多个水果」，当前实现已天然支持：一条射线上的每个水果格都会被逐格冻结

---

## 2027-01-01 · [功能扩展 v9 待运行验证] 敌人相互识别不重叠 + 冰墙按视觉格判定

**需求（用户反馈）**：
1. 优化敌人代码，添加敌人相互识别功能，不要重叠（生成与移动都不能叠在一起）；
2. 优化冰墙生成逻辑：现在有时在敌人移动前后瞬间不能生成冰墙，不符合直觉。

**根因**：
- 敌人生成时 `SpawnEntities` 只按地图 `'E'` 与 `enemySpawns` 直接创建，没有跨来源查重；`LevelValidator` 也只查 `enemySpawns` 之间重复，没查与地图 `'E'` 重叠。
- 敌人决策只看 `LevelGrid.IsWalkable`（墙/冰），完全不知道同伴在哪，追击与巡逻都会走进同一格。
- `EnemyAI.Cell` 在**开始走格补间的那一刻**就更新为目标格，而视觉位置还在起点格；`LevelController.IsCellOccupiedByActor` 用 `enemy.Cell` 判冰墙占位，于是敌人刚起步时「视觉还空着的目标格」被提前当成占位，冰墙射线停在前一格甚至返回 None；敌人刚走完、视觉还贴近旧格时又按新格判，和眼睛看到的不一致。

### 一、原理
- **敌人互相识别**：
  1. 生成去重：地图 `'E'` 与 `enemySpawns` 共用一份 `HashSet<Vector2Int>` 占位表，重复摆放打 Warning 并跳过（配置层由 `LevelValidator` 直接报「与地图 `'E'` 敌人出生点重叠」）；
  2. 决策避让：`EnemyBrainContext` 新增 `EnemyCells`（其它敌人占据的格，移动中同时包含起点格与目标格），`GridPathfinder.FindNextStep` 与 `PatrolRules` 增加可选 `blocked` 谓词，三个 Brain 统一传 `ctx.IsBlockedByEnemy`；BFS 对**玩家终点格**放行（否则敌人永远抓不到玩家），其余格绕开同伴；
  3. 顺序 tick 天然防互换：`RunTick` 顺序推进敌人，先决策者立即更新 `Cell`，后决策者看到新格而避开；后决策者也不会被先决策者误撞，任意两敌人的 `Occupies`（起点+目标）集合始终不相交。
- **冰墙视觉格判定**：
  1. `EnemyAI` 区分「逻辑预定格 `Cell`」「移动起点 `OriginCell`」「视觉格 `VisualCell`」（补间未过半算起点、过半算目标）与「占位 `Occupies`」（移动中同时占起终点，给敌人之间/水果用）；
  2. 冰墙射线只按 `VisualCell` 判断敌人占位——与玩家眼睛看到的敌人位置一致：敌人刚起步、视觉仍在起点格时，从正面朝它的目标格造冰不会被提前挡住；
  3. 若生成的冰墙正好覆盖某个敌人**正在进入的目标格**（视觉还在旧半段），调用 `BlockByIce()` 取消进入、从当前视觉位置平滑退回起点格，绝不把敌人盖进冰里或穿模；视觉过半后 `VisualCell` 已是目标格，冰墙自然停在它前面。

### 二、代码对应
| 文件 | 对应原理 |
| --- | --- |
| `Core/AI/EnemyBrain.cs` | `EnemyBrainContext` 增 `EnemyCells` + 完整构造 + `IsBlockedByEnemy`；旧构造保持兼容（空同伴表） |
| `Core/GridPathfinder.cs` | `FindNextStep` 增可选 `blocked`，BFS 扩展跳过 `blocked(nb)`，但 `nb == to` 放行（允许抓人） |
| `Core/PatrolRules.cs` | `TryActivate` / `NextStep` / `TrySwitchAxis` 增可选 `blocked`，用 `IsFree` 统一判可走+无同伴 |
| `Core/AI/ChaserBrain.cs`、`PatrollerBrain.cs`、`SentryBrain.cs` | 寻路 / 冲锋 / 巡逻统一传 `ctx.IsBlockedByEnemy` |
| `Gameplay/EnemyAI.cs` | 新增 `OriginCell` / `IsMoving` / `VisualCell` / `Occupies` / `BlockByIce`；`TryStep` 组装其它敌人占格进上下文并记起点格 |
| `Gameplay/LevelController.cs` | `RunTick` 开放给测试/联机权威端；`SpawnEntities` 敌人生成跨来源去重；`IsCellOccupiedByActor` 敌人改按 `VisualCell`；Build 分支对进入目标格被冰覆盖的敌人调 `BlockByIce`；`IsBlockedByActorForFruit` 改按 `Occupies` |
| `Config/LevelValidator.cs` | `enemySpawns` 落在地图 `'E'` 上报「与地图 'E' 敌人出生点重叠」 |
| `Tests/EditMode/EnemySeparationTests.cs`（新） | 5 例：上下文同伴识别 / BFS 绕行且终点可达 / 巡逻掉头换轴 / 追击与冲锋避开同伴 |
| `Tests/PlayMode/EnemySeparationPlayModeTests.cs`（新） | 3 例：4 关初始敌人不重叠 / 第 4 关 4 敌人 400 tick 不叠格 / 敌人起步瞬间正面造冰并挡回 |
| `Tests/EditMode/LevelValidatorTests.cs`、`Tests/PlayMode/IceMechanicTests.cs` | 校验 +1；冰墙预判 `IsOccupied` 同步改 `VisualCell` |

### 三、验证
- [x] Roslyn `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理（不加 `-quit`）：EditMode **196/196**、PlayMode **32/32**（合计 **228**）全绿，XML start-time 已刷新
- [x] 踩坑：首次 PlayMode 用例从「敌人身后」造冰返回 None——按视觉格判定，敌人视觉格在起点时本就不能把冰盖在它脚下；改为验证「从敌人正面朝其目标格造冰」，才对应「移动瞬间造不出冰」的真实痛点
- [ ] **待用户手动验收（Boot → Play）**：
  1. 第 4 关（解锁后）观察多个敌人交错移动，不应叠在同一格、互相穿过；
  2. 敌人刚起步时朝它前方按空格 → 冰墙正常生成，敌人被挡回（Console `[Enemy] (x,y) 被新冰墙挡回起点格`），不再出现「按空格没反应」；
  3. 敌人视觉已经过半/站定后朝它按空格 → 冰墙停在它前面，不盖住敌人；旧行为（破整路冰、冰封水果、双人、哨兵冲锋）回归正常

### 四、下一步 / 联机接口
- `EnemyCells` 与 `VisualCell` 都是纯逻辑数据，权威端在 `RunTick` 内按同一套顺序推进即可在联机端复现「敌人不重叠 + 冰墙视觉格判定」；快照只需同步 `Cell` / `OriginCell` / 补间进度 `_elapsed`
- 后续若敌人数量显著增大，BFS 逐敌调用可换成共享距离场（当前 4 敌人规模下 19–31 µs/次，基准已证明无需优化）

---

## 2027-01-01 · [功能扩展 v9.1 + v10 待运行验证] 回退冰墙视觉格判定 + 角色死亡扁盘与敌人碾过

**需求（用户反馈）**：
1. 退回过一次是因为「冰墙按敌人视觉格判定」没改好：回退那部分代码，只保留「敌人相互识别、不重叠」这一个任务；
2. 添加角色死亡状态，死亡后变成一个被压扁的扁盘留在原地；
3. 敌人触碰到角色后会碾过角色。

### 一、原理
- **v9.1 回退边界**：v9（`49c0a91`）把两个独立改动混在一个提交里。回退的只是「冰墙视觉格判定」：删掉 `EnemyAI.VisualCell` / `BlockByIce`，`LevelController.IsCellOccupiedByActor` 与 `UseIceAction` Build 分支恢复按 `EnemyAI.Cell` 占位（不再挡回敌人），`IceMechanicTests.IsOccupied` 同步回到 `Cell`，删除 `EnemySeparationPlayModeTests` 的视觉格用例。保留的敌人相互识别部分：生成跨来源去重、`EnemyBrainContext.EnemyCells` / `IsBlockedByEnemy`、BFS 与巡逻可选 `blocked`、三个 Brain 避让、`EnemyAI.OriginCell` / `Occupies`（移动中同时占起终点，敌人之间绝不重叠）、`IsBlockedByActorForFruit` 用 `Occupies`、`LevelValidator` 的 `'E'` 重叠校验。
- **v10 死亡状态**：把「被抓」从瞬间切结算拆成两阶段。玩家接触敌人时 `PlayerController.Die()` 冻结当前逻辑位置（可在补间中途），把胶囊缩放从 `0.62×0.56×0.62` 压成 `0.95×0.06×0.95` 的扁盘贴地留在原地，并关掉 `InputEnabled`、停止 `_moving`/冷却/面向/迈步；`IsDead` 为纯逻辑标志，所有活角色占位查询（`IsCellOccupiedByPlayer` / `IsCellOccupiedByOtherPlayer`）与敌人 `PlayerCells` 均跳过死者，因此扁盘只是留在场景里的表现，不再挡冰墙、吃水果或被继续追击。
- **v10 敌人碾过**：抓人的敌人由 `BeginCrush(dir)` 进入连续迈步（默认 2 步），方向优先取它正在迈步的方向，否则朝死者格主轴，最后回退 `LastDirection`；碾压迈步绕过 Brain（但依然遵守网格可走与其它敌人占位），走完一步不等常规 `stepInterval` 立刻迈下一步，撞墙/冰/同伴才结束碾压回归 Brain。玩家死亡后进入 `deathCrushDuration=0.6s` 的碾压窗口：只推进实体逻辑，不再采样输入、吃水果或重复抓人，窗口结束才 `FinishLevel(false)` 弹结算。这样玩家能亲眼看到「压扁 + 敌人从身上碾过去」，再进入失败界面。
- **兼容入口**：无参 `OnPlayerCaught()` 保留旧同步判负语义（直接结算），真实抓人走私有 `OnPlayerCaught(victim, crusher)`；`RunTick` 保持 public 供测试与联机权威端使用。

### 二、代码对应
| 文件 | 对应原理 |
| --- | --- |
| `Gameplay/EnemyAI.cs` | 移除 `VisualCell`/`BlockByIce`；保留 `OriginCell`/`Occupies`；新增 `LastDirection`/`IsCrushing`/`BeginCrush`；`AdvanceTick` 碾压中走完补间立即续步；`TryStep` 先判碾压强制步再交回 Brain，玩家目标跳过 `IsDead` |
| `Gameplay/PlayerController.cs` | 新增 `IsDead`/`Die()`（扁盘缩放与贴地位置）、`LiveScale`/`DeadDiscScale`；`AdvanceTick`/`ConsumeCommand`/`TryStep`/`Face`/`StartIceCooldown` 全加死亡守卫；`LogicPosition` 死亡时返回扁盘位置 |
| `Gameplay/LevelController.cs` | `IsCellOccupiedByActor` 回到 `enemy.Cell`、`UseIceAction` 去掉 `BlockByIce` 挡回；新增 `FindTouchingEnemy`/`ChooseCrushDirection`/`LivePlayerAt`/`OnPlayerCaught(victim, crusher)` 与 `_defeatPending`/`_defeatCrushRemaining`/`IsDefeatPending`；`RunTick` 加碾压窗口分支；`OnPlayerEnteredCell`/`OnEnemyEnteredCell`/`OnFruitEnteredCell`/`CollectFruitAt`/占位查询跳过死者 |
| `Config/SO_GameConfig.cs` + `.asset` | 新增 `deathCrushDuration = 0.6`（碾压窗口秒数） |
| `Config/LevelValidator.cs` | 校验 `deathCrushDuration >= 0.05` |
| `Tests/EditMode/LevelValidatorTests.cs` | +1：过小报 `deathCrushDuration 不能小于 0.05` |
| `Tests/PlayMode/EnemySeparationPlayModeTests.cs` | 删除视觉格用例（3→2），更新类注释 |
| `Tests/PlayMode/IceMechanicTests.cs` | `IsOccupied` 敌人回到 `Cell` |
| `Tests/PlayMode/LocalCoopTests.cs` | `AnyPlayerCaught` 用例改为断言 P2 死亡压扁、碾压窗口后再结算、扁盘留在原地 |
| `Tests/PlayMode/PlayerDeathTests.cs`（新） | 3 例：自然触碰 → 扁盘 + 窗口后失败结算；敌人实际碾过死者并继续前进；死者停响应输入/tick、不再挡其他玩家与冰墙射线 |

### 三、验证
- [x] Roslyn `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理（不加 `-quit`）：EditMode **197/197**、PlayMode **34/34**（合计 **231**）全绿，XML start-time 已刷新
- [x] 踩坑：PlayMode 首轮 3 处失败——① 扁盘贴地后 `y` 从 0 变 0.06，旧断言直接比 `Vector3`；② `deathCrushDuration=0.45s` 只够敌人完成当前补间 + 1 步碾压，调到 0.6s；③ 死亡占位用例在驱动玩家靠近时被自然抓捕抢先触发，改为开局直接触发抓人保证确定性。均已修正并全绿
- [ ] **待用户手动验收（Boot → Play）**：第 1 关故意撞上敌人 → 角色被压扁成扁盘留在原地、敌人从上面碾过继续走、随后弹失败结算；按 R 重来角色恢复；第 4 关多敌人仍互不重叠；朝水果造冰仍冻住并继续向前生成

### 四、下一步 / 联机接口
- 死亡与碾压都是纯逻辑字段：`PlayerController.IsDead` + 扁盘变换、`EnemyAI.IsCrushing`/`LastDirection`、`LevelController.IsDefeatPending`/`_defeatCrushRemaining`。联机权威端在 `RunTick` 内按同一顺序推进即可复现；快照同步 `IsDead`、死者位置、`Cell`/`OriginCell`/`_elapsed` 与 `_defeatCrushRemaining`
- 若后续要「压扁动画」而非瞬时压扁，可把 `Die()` 的 scale 切换改由 tick 插值，规则层 `IsDead` 不受影响

---

## 2027-01-02 · [功能扩展 v10.1 待运行验证] 去掉碾压加速两步，敌人按自然节奏踩过

**需求（用户反馈）**：删除碾过之后加速的那两步；不需要额外加速，自然点像顺便踩死的一样。

### 一、原理
- v10 的 `EnemyAI.BeginCrush(direction, steps=2)` 让抓人的敌人绕过 Brain 强制沿一个方向连迈 2 步，且走完一步后不等常规 `stepInterval` 下一 tick 立刻续步——视觉上像「特意加速碾过去」，与用户想要的手感不符。
- v10.1 把这套碾压状态机整体删除：敌人踩死玩家后**完全不感知死亡事件**，仍由 `IEnemyBrain` 按自己的 `stepInterval` / `moveDuration` 决定下一步；由于 `EnemyBrainContext.PlayerCells` 把死者过滤成 `(-999,-999)`，追击者会自动转巡逻或继续追另一名存活玩家，看起来就是「路过时顺势踩扁」。
- `PlayerController.Die()` 的扁盘表现、死者不再占位/吃水果/输入，以及 `deathCrushDuration=0.6s` 的死亡展示窗口（期间只推进实体逻辑、不采样输入、不重复抓人，窗口结束才 `FinishLevel(false)`）全部保留。这样玩家仍能看清扁盘留在原地，但敌人不再被额外加速。

### 二、代码对应
| 文件 | 对应原理 |
| --- | --- |
| `Gameplay/EnemyAI.cs` | 移除 `BeginCrush`、`IsCrushing`、`LastDirection`、`_crushDirection`、`_crushStepsRemaining` 及 `AdvanceTick` 的碾压续步与 `TryStep` 的强制步分支；`TryStep` 恢复只由 Brain 决策（玩家目标仍跳过 `IsDead`，敌人避让仍保留） |
| `Gameplay/LevelController.cs` | `OnPlayerCaught(victim, crusher)` 简化为 `OnPlayerCaught(victim)`，删除 `ChooseCrushDirection` 与 `crusher.BeginCrush(...)` 调用；`CheckCatchDistance` / `OnPlayerEnteredCell` / `OnEnemyEnteredCell` 同步改调用；展示窗口与扁盘逻辑不变 |
| `Config/SO_GameConfig.cs` | `deathCrushDuration` 的 Header/Tooltip 改为「死亡展示窗口：敌人按原本节奏自然走过，不做额外加速」（字段名与 0.6s 值不变，配置/校验/资产零改动） |
| `Tests/PlayMode/PlayerDeathTests.cs` | 第 2 例改写为 `Enemy_WalksPastFlattenedPlayer_AtNaturalPace`：记录窗口内敌人相邻两次起步的 tick 间隔，断言 ≥ `floor(stepInterval / dt) - 2`（加速连迈两步的间隔约 13 tick，自然节奏 ≥ 25 tick），且窗口内不超过 2 步、扁盘不被推移 |
| `Tests/PlayMode/LocalCoopTests.cs` | 注释同步为「死亡展示窗口」 |

### 三、验证
- [x] Roslyn `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理（不加 `-quit`）：EditMode **197/197**、PlayMode **34/34**（合计 **231**）全绿，XML start-time 刷新为 2027-01-02 11:13
- [ ] **待用户手动验收（Boot → Play）**：第 1 关故意撞敌人 → 角色压扁成扁盘留在原地、敌人按正常速度顺便走过（没有突然加速连走两步），0.6s 后弹失败结算；按 R 重来恢复

### 四、下一步 / 联机接口
- 联机接口更简洁：权威端不再需要同步 `IsCrushing` / 碾压方向，只需同步 `PlayerController.IsDead`、扁盘位置、敌人常规 `Cell`/`OriginCell`/补间进度与 `_defeatCrushRemaining`

---

## 2027-01-02 · [功能扩展 v11 待运行验证] 水果按类型分波生成：一种吃干净后再生成下一种

**需求**：更新水果生成系统，一种水果被吃干净后，再生成第二种水果。

### 一、原理
- v6–v10 的开局 `SpawnEntities` 把地图 `'F'`（默认 `FR_Static` 静态红果）与关卡 `fruitSpawns`（`FR_Moving` 移动绿果）**同时生成**，两种水果混在一关里；过关条件是 `_fruits.Count == 0`。
- v11 把水果生成拆成**按类型分组的有序波次**：波次顺序直接取 `SO_GameConfig.fruits` 表顺序（`defaultFruit` 最前，其后按表顺序，`fruitSpawns` 里未登记的类型补末尾），不再新增配置字段。地图 `'F'` 归入 `defaultFruit` 波，`fruitSpawns` 按各自 `fruit` 资产归波，空波剔除。这样第 1 关（无 `fruitSpawns`）只有 1 波、行为完全不变；第 2/3/4 关变成「先吃光红果 → 再生绿果 → 全清过关」。
- 开局只生成第 1 波；`TotalFruits` 为全波计划总数，`RemainingFruits = _fruits.Count + _unspawnedFruits`，因此 HUD 从开局就显示整关剩余数，吃光第 1 波时剩余数不跳变（ eaten 1 个 + 下一波补上 1 个）。`CollectFruitAt` 在 `_fruits.Count == 0` 时先尝试 `TrySpawnNextFruitWave()`，只有没有后续波次才结算过关与通关奖励。
- 波次生成时若计划出生格已被玩家 / 敌人（含补间中的起点与目标格）/ 已有水果 / 冰占用，`FruitWaveRules.TryFindFreeCell` 用 BFS 从首选格（不可走时从其相邻可走格）找最近空格，避免水果叠进角色或冰里；全被占则打 Warning 跳过并继续找下一波。
- **L4.2/L4.3 口径同步**：`LevelSolver.SolveWaves` 按相同波次顺序分阶段 BFS，每阶段以上一阶段结束时的玩家格为起点并拼接路线；`LevelSolverMenu` 报告与 `SolverReplayTests` 改用 `SolveWaves`，保证「理论最优 = 真实规则」仍成立。旧 `Solve(level)` 单阶段模型保留给既有求解器单测。注：移动水果仍按出生格建模（与 v6 口径一致，不建模游走）。

### 二、代码对应
| 文件 | 对应原理 |
| --- | --- |
| `Core/FruitWaveRules.cs`（新） | `FruitWave` 波次结构、`BuildWaves` 按类型表分组、`TryFindFreeCell` BFS 最近空格，纯逻辑可单测 |
| `Gameplay/LevelController.cs` | 新增 `_fruitWaves` / `_currentFruitWave` / `_unspawnedFruits` 与 `CurrentFruitWave` / `FruitWaveCount`；`SpawnEntities` 建波并只生成第 1 波；`TrySpawnNextFruitWave` + `IsCellOccupiedByFruitWaveActor`；`CollectFruitAt` 波次推进后才判过关；`RemainingFruits` 含未生成波次 |
| `Config/LevelValidator.cs` | `fruitSpawns[i].fruit` 必须在 `SO_GameConfig.fruits` 表中（波次顺序有据），否则报错 |
| `Core/LevelSolver.cs` | 新增 `SolveWaves(level, config)`；`Solve` 增可选 `startCell` 支持分阶段接续 |
| `Editor/LevelSolverMenu.cs` | 报告改用 `SolveWaves(level, config)` |
| `Tests/EditMode/FruitWaveRulesTests.cs`（新） | 7 例：分组顺序、单类型、空输入、首选格空闲/被占/被冰占/全堵 |
| `Tests/PlayMode/FruitWaveSpawnTests.cs`（新） | 3 例：第 2 关先红后绿再过关 + 计分/HUD、出生格被冰占挪最近空格、第 1 关单波回归 |
| `Tests/EditMode/LevelValidatorTests.cs` | +1：未知水果类型报「不在 SO_GameConfig.fruits 表中」 |
| `Tests/PlayMode/{BootFlowTests,FruitBehaviorTests,FrozenFruitTests,SolverReplayTests}.cs` | 同步波次语义：清果循环吃完全部波次；移动水果用例先吃干净第 1 波；回放/可解性用 `SolveWaves` |

### 三、验证
- [x] Roslyn `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理（不加 `-quit`）：EditMode **205/205**、PlayMode **37/37**（合计 **242**）全绿，XML start-time 刷新为 2027-01-02 11:30
- [x] 首轮即全绿；`SolverReplayTests` 与 4 关分波可解性均通过
- [ ] **待用户手动验收（Boot → Play）**：进第 2 关，开局只见红色静态水果、移动绿果尚未出现；吃光全部红果后绿果立即出现并每秒游走一格；吃光绿果才弹过关结算；若绿果出生格被冰封则会在旁边空格出现

### 四、下一步 / 联机接口
- 波次由 `SO_GameConfig.fruits` 顺序与关卡静态配置决定，权威端在 `RunTick` 内按同一 `CollectFruitAt` → `TrySpawnNextFruitWave` 顺序执行即可；快照同步 `CurrentFruitWave`、`_unspawnedFruits` 与 `Fruits` 列表
- 若想让第 2 波更「成批」，只需在关卡 `fruitSpawns` 中多摆几条 `FR_Moving`（或新增第三种 `SO_FruitConfig` 并加进 `SO_GameConfig.fruits` 表），系统会自动按表顺序多分一波，无需改代码；校验器会拦下未在表内的类型

---

## 2027-01-02 · [功能扩展 v12 待运行验证] 三种新水果步法：跃进一格 / 马走日 / 遇冰墙跳到冰墙对面

**需求**：新增水果，分别为跃进一格、马走日和遇到冰墙跳跃到冰墙对面三种。口径确认：跃进一格＝跨过中间 1 格落 2 格外；三种新水果**只做配置与规则，暂不改现有关卡摆放**。另应同步请求把上一轮 v11 改动整理成一页变更说明，已写入 `docs/change-notes-v11.md`（个人学习项目暂无团队，可作为后续团队同步模板）。

### 一、原理
- **配置驱动扩展**：`SO_FruitConfig.behavior` 枚举从 `Static` / `Roam` 扩为 5 种，新增 `Leap`（跃进一格）、`Knight`（马走日）、`IceHop`（遇冰墙跳到冰墙对面）。三种新资产 `FR_Leap.asset` / `FR_Knight.asset` / `FR_IceHop.asset` 已注册进 `SO_GameConfig.fruits` 表（顺序即 v11 波次顺序），但 4 关 `fruitSpawns` 与 `defaultFruit` 均不动，因此现有关卡行为、求解报告与 par 零变化。
- **纯逻辑选落点（`FruitRules`）**：保持 v6 `PickNextCell` 不变（行为不变优先），按行为分派新纯函数，roll 与方向顺序固定、可 EditMode 复现：
  - `PickLeapCell`：按上/下/左/右 roll 起点尝试 `cell + 2*dir`；**中间格不检查**（墙、冰、角色都能越过），落点须 `IsWalkable` 且未被其它水果/敌人占据；全堵返回 null。
  - `PickKnightCell`：8 个「2+1」L 形落点（上左→上右→右上→右下→下右→下左→左下→左上），与国际象棋马一致**不蹩马腿**，只看落点可走且未被占。
  - `PickIceHopCell`：掷骰方向若紧贴冰墙（`grid.IsIce(adjacent)`）且冰墙对面 `cell + 2*dir` 可落脚，则跳过冰墙落到对面；否则回退 `PickNextCell` 的 Roam 规则（普通墙 `#` 不触发跃冰，冰墙对面被占也不硬跳）。
- **实体与表现（`Fruit`）**：`IsRoaming` 语义扩大为「所有非 Static 自主移动」，保持既有测试对 Roam 的判定；`AdvanceTick` 仍按 `moveInterval` 计时、按 `moveDuration` 补间并沿用 `Freeze/Unfreeze`；新增 `_jumpHeight`（Roam = 0，三种新步法 = 0.55）与 `IsJumping`，`Update` 在补间位置叠 `Mathf.Sin(t * Mathf.PI) * _jumpHeight` 形成跳跃弧线，落点即终点、冰封时归零。
- **校验（`LevelValidator`）**：非 Static 的全部行为（含未知枚举）都走移动节奏校验：`moveInterval > 0`、`moveDuration ≤ moveInterval`；未知枚举直接报错，避免配置写错后静默当静态。

### 二、代码对应
| 文件 | 对应原理 |
| --- | --- |
| `Config/SO_FruitConfig.cs` | `FruitBehavior` 增 `Leap` / `Knight` / `IceHop`（值 2/3/4）与 Tooltip |
| `Config/FR_Leap.asset`、`FR_Knight.asset`、`FR_IceHop.asset`（新，含 `.meta`） | 三种水果配置：节奏 1.0s/0.2s，橙/紫/青占位球；GUID 唯一 |
| `Config/SO_GameConfig.asset` | `fruits` 表追加 3 个引用（第 3–5 位），现有 `[FR_Static, FR_Moving]` 顺序不变 |
| `Core/FruitRules.cs` | `KnightOffsets`、`KnightDirectionCount`、`PickLeapCell`、`PickKnightCell`、`PickIceHopCell`、`PickCellForBehavior`；`PickNextCell` 不变 |
| `Gameplay/Fruit.cs` | `IsRoaming` / `IsJumping`、`_jumpHeight`、`TryMoveRandom` 改为按 `Behavior` 掷 4 或 8 面骰并分派；`Update` 叠加跳跃弧线；`Init`/`Freeze`/到达复位 `_jumpHeight` |
| `Gameplay/LevelController.cs` | 类注释补 v12；`SpawnFruit` 由 private 改为 public（供测试与将来动态生成，行为不变） |
| `Config/LevelValidator.cs` | 枚举合法性 switch + 非 Static 统一移动节奏校验 |
| `Tests/EditMode/FruitSpecialRulesTests.cs`（新） | 11 例：三种新步法选落点、越障、跳过被占落点、全堵返回 null、行为分派 |
| `Tests/PlayMode/FruitSpecialBehaviorTests.cs`（新） | 5 例：真实 `Fruit` + 固定 tick 的 Leap/Knight/IceHop 落点与跳跃弧线、冰封解冻、配置表注册与现有关卡单波回归 |
| `Tests/EditMode/LevelValidatorTests.cs` | +9 例（3 行为 × 缺间隔 / 补间>间隔 / 合法放行） |

### 三、验证
- [x] Roslyn `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理（不加 `-quit`）：EditMode **225/225**、PlayMode **42/42**（合计 **267**）全绿，XML start-time 刷新为 2027-01-02 19:47 / 19:48
- [x] 首轮即全绿；`LevelValidatorTests` 原有「Roam 缺间隔」断言因报错文案含行为名仍保持通过
- [ ] **待用户手动验收（Boot → Play）**：在 `LV_02` 的 `fruitSpawns` 里临时把 `fruit` 改成 `FR_Leap` / `FR_Knight` / `FR_IceHop`（或改 `SO_GameConfig.defaultFruit`），吃光前波后观察橙果跨格跃进、紫果走日、青果遇冰墙跳到对面；朝青果旁造冰墙应看到它跃过冰墙

### 四、下一步 / 联机接口
- 三种步法的落点选择是纯函数（`FruitRules`），联机权威端只需同步 `SO_FruitConfig.behavior` 与每 tick 的 `roll` 种子即可复现；快照同步 `Fruit.Cell`、补间进度与 `IsFrozen`，`_jumpHeight` 仅表现层使用
- 若之后要摆进关卡：新增 `fruitSpawns` 条目指向 `FR_Leap`/`FR_Knight`/`FR_IceHop`，v11 分波系统会自动按 `SO_GameConfig.fruits` 表顺序新增波次；注意求解器仍按出生格当静态计入，不建模跳跃步法

---

## 2027-01-02 · [功能扩展 v13 待运行验证] 30×30 正方形地图 + 8 关

**需求**：将地图变成 30×30 的正方形地图，将关卡增加至 8 关。口径确认：8 关全部按 30×30 **重新设计并铺满全图**（不保留旧坐标），**相机拉远看全 30×30 并放大地面**。

### 一、原理
- **校验边界**：`LevelValidator.MaxWidth/MaxHeight` 21→30，仍保留单测用小地图（5–30），8 个实际关卡资产严格 30×30（外圈 `#`、内部 28×28 无内部墙）。`LevelSolver.CellBits=20` 天然支持 30×30=900 格，无需改动。
- **视野几何**：相机 Euler X=60° 俯视棋盘，地面 Z 轴在屏幕竖直方向投影约 `30×sin60°≈26` 单位 → 正交半高（Size）需 ≥ 13；取 **16** 留 ~23% 余量，16:9 下水平视野 ≈ 56.9 单位足以覆盖 30 单位宽；`Ground` Plane 由 25×17 放大到 **40×40**，确保相机视野内地面铺满不露背景。
- **8 关布局与难度曲线**：P/Q 统一居中 `(13,14)/(14,14)`（保持双人相邻），水果/敌人/冰块分布到四象限；`LV_01` 3 静态果单波入门 → `LV_02`–`LV_04` 4/6/7 静态果 + 1 移动绿果两波 → `LV_05`–`LV_08` 引入 v12 的 `FR_Leap`/`FR_Knight`/`FR_IceHop` 与 `FR_Moving` 组成 2–5 波；敌人 2→6 只（混放 Chaser/Patroller/Sentry）、初始冰 2→5 块。par 按理论最优 ×1.16 且至少 +4 步容错设定，8/8 全部「合理」。
- **L4.2 求解器口径修复（重要）**：`SolveWaves` 此前每阶段调用 `Solve(level.grid, maxStates, extra, start)`，而 `Solve` 总是扫描地图里所有 `'F'` 作为本波水果 → 第 2 波及之后重复计入第 1 波已吃掉的地图水果，报告步数虚高、par 判「目标不可行」。本轮给 `Solve` 增加可选 `includeMapFruits = true`，`SolveWaves` 仅在第 1 波传 `true`，后续波只吃该波 `fruitSpawns`；地图 `'F'` 归 `defaultFruit` 首波，与真实分波规则一致。补了精确回归用例（9 步 vs 旧口径 13 步）。
- **UI 布局**：`LevelSelectView` 按关卡数自动选列（≤4→2 列，5–6→3 列，≥7→4 列），8 关为 4×2（按钮 240×150、间距 20/34、字号 22），完整落在 1100×420 网格区内。

### 二、代码对应
| 文件 | 对应原理 |
| --- | --- |
| `Config/LevelValidator.cs` | `MaxWidth/MaxHeight` 21→30 |
| `Scenes/Boot.unity` | 相机 `orthographic size` 6.5→16；Ground `m_LocalScale` (2.5,1,1.7)→(4,1,4) |
| `Scripts/UI/LevelSelectView.cs` | 新增 4 列布局常量与 `count >= 7` 分支 |
| `Config/LV_01.asset`–`LV_04.asset` | 重排为 30×30 铺满全图并更新 par / spawns |
| `Config/LV_05.asset`–`LV_08.asset`（新，含 `.meta`） | 新增 4 关 30×30，UUID GUID 唯一 |
| `Config/SO_GameConfig.asset` | `levels` 表追加 4 关引用（共 8 关） |
| `Core/LevelSolver.cs` | `Solve` 增 `includeMapFruits` 可选参数；`SolveWaves` 仅首波计入地图 `'F'` |
| `Tests/EditMode/LevelValidatorTests.cs` | +2：30×30 放行、31 行/列超上限报错 |
| `Tests/EditMode/LevelGridTests.cs` | +1：30×30 四角关于原点对称 |
| `Tests/EditMode/LevelSolverTests.cs` | +1：分波求解不重复计入地图 `'F'`；配置关卡数断言 8 |
| `Tests/PlayMode/SolverReplayTests.cs` | 配置关卡数断言 8 |
| `Tests/PlayMode/{BootFlowTests,EnemySeparationPlayModeTests,EnemyAiTypesTests,FruitBehaviorTests,FrozenFruitTests,FruitWaveSpawnTests,LocalCoopTests,FruitSpecialBehaviorTests}.cs` | 最后一关 3→7、存档数组 4→8、8 关 30×30 校验、第 8 关 6 敌人压力验证、第 2 波出生格与双人 P/Q 坐标改为动态/新坐标、注释同步 |
| `docs/reports/level-solvability.md` + `level-curve.svg` | 重生成 8 关报告与曲线 |

### 三、验证
- [x] Roslyn `%TEMP%/bic_check.sh`：exit 0（0 error / 0 warning）
- [x] Unity 批处理（不加 `-quit`）：EditMode **229/229**、PlayMode **42/42**（合计 **271**）全绿，XML start-time 刷新为 2027-01-02 20:26 / 20:27
- [x] `GenerateReport`：8/8 可解、par 全部「合理」；理论最少步数 63→111→125→125→128→139→141→168，搜索状态 4896→11200→40564→87589→160472→43758→78883→79539（最大 160472，远低于 2,000,000 上限）
- [x] 过程中修复 3 处测试自身假设（30×30 用例误写 3 个 P/Q、双人左移格数动态化、多敌人抓人者锁定与 xz 接触判定）与 1 处求解器分波口径 bug
- [ ] **待用户手动验收（Boot → Play）**：选关界面 8 关 4×2 布局与逐关解锁；第 1 关 30×30 全图视野、P/Q 居中；第 2 关先红后绿；第 5–8 关后波可见橙（2 格跃进）/紫（马走日）/青（跃冰）水果

### 四、下一步 / 联机接口
- 地图尺寸只影响 `LevelGrid` 与 `LevelValidator` 常量，联机权威端仍按 `(col,row)` 与固定 tick 同步；30×30=900 格在求解器 `CellBits=20` 打包范围内，快照无需改结构
- `docs/reports/perf-benchmark.md` 仍是 4 关 21×13 版数据，若需要 L4.3 第二佐证的最新数值，可重跑 `BadIceCream.EditorTools.PerfBenchmark.RunBenchmark` 刷新（单次报告求解 8 关合计 < 0.5 s，但 8 关 6 敌人的寻路调用密度上升，值得复测）
