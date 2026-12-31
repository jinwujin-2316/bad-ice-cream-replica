# Bad Ice-Cream Replica

> 学习用复刻项目：用 Unity 6 + URP 2D 重做 Nitrome 经典小游戏《Bad Ice-Cream》的核心玩法（网格冰面 / 破冰 / 收集水果 / 躲避敌人）。
> 不含任何原版美术与音频资源，画面全部使用占位图形，仅用于个人学习与作品集展示。

**当前状态**：`L3.3 已达标（稳 L3）` → `L4.1 待运行验证`（关卡可解性 BFS 求解器已交付：`LV_01` 可解 · 最少 26 步 · 321 状态；**74 个测试全绿**）
**仓库地址**：<https://github.com/jinwujin-2316/bad-ice-cream-replica>

| 项 | 内容 |
| --- | --- |
| 引擎 | Unity 6000.0.57f1（Unity 6）+ URP 17.0.4（2D） |
| 语言 | C#（.NET Standard 2.1） |
| 输入 | Input System 1.14.2 |
| 测试 | Unity Test Framework 1.5.1 |
| 平台 | Windows / macOS（PC 优先） |
| 工程化 | Git 按功能提交 · ScriptableObject 配置驱动 · 状态机 + 事件总线 · EditMode/PlayMode 测试 · 本地存档 |

---

## 演示视频

**[▶ 观看 53 秒实机演示（720p，1.4 MB）](docs/media/demo-60s.mp4)**

> 一次录成、无剪辑：主菜单 → 开始游戏 → 吃 3 个水果过关（500 分）→ 重来 → 返回主菜单 → 再开一局 → 暂停 → 被敌人抓住。

---

## 1. 玩法目标（复刻范围）

- 俯视网格竞技场，玩家用方向键 / WASD 上下左右移动（无跳跃）
- 地图由不可破坏的冰墙、可破坏的冰砖、水果、敌人出生点构成
- 部分水果被封在冰砖里，必须先把冰砖破掉才能吃到
- 吃完全部水果 → 过关；被敌人碰到 → 掉一条命；命耗尽 → 结算失败
- 敌人逐关变多、变快，布局变复杂
- 目标品质：**除美术资源外，达到可上架小游戏的标准**（流程完整、可暂停重开、存档、设置、打包可分发）

### 操作

| 动作 | 按键 / 入口 |
| --- | --- |
| 移动 | WASD / 方向键 |
| 暂停 / 继续 | 顶部 `暂停` 按钮 或 `Esc` |
| 开始游戏 / 退出游戏 | 主菜单按钮（编辑器里点「退出游戏」= 停止 Play） |
| 重来（结算后） | 结算面板 `重来` 按钮 或 `R` |
| 返回主菜单 | 暂停面板 / 结算面板的 `返回主菜单` |
| 破冰 | 朝冰砖方向持续按住（**尚未实现**，排在 L2 之后） |
| 打印事件流水（调试） | `F1` → Console 输出最近 20 条事件（时间 / 事件 / 载荷 / 发布方法） |

---

## 2. 当前进度与定级（按 L1–L5 细则）

> 定级只看“有证据的硬指标”，每达到一档就在 `README` / `DEVLOG` 里补上对应证据。

| 档位 | 硬指标 | 状态 | 证据 |
| --- | --- | --- | --- |
| L1.1 能编译能跑 | 场景能运行、核心动作有可见输出 | [x] 达标 | 用户 Play 实测：吃 3 个水果→过关，Console 4 条 Log，0 error / 0 warning |
| L1.2 有简易反馈 | 按键/点击触发，结果能在界面看到 | [x] 达标 | 用户实测：HUD 显示 `剩余水果 x/3`、`得分`，吃水果数字弹动 |
| L1.3 闭环成立 | 开始→胜负→结算→重开，连玩 3 次不崩 | [x] 达标 | 用户实测连续 3 局（过关、过关、被抓失败），Console 10 条 Log、0 error / 0 warning |
| L2.1 界面成体系 | 主菜单/战斗界面/结算界面分离，命名有规范 | [x] 达标 | 用户实测四界面与按钮正常；四个独立视图 + `UiKit` 统一配色字号 + `UI_` 命名 |
| L2.2 流程稳定 | 开始/暂停/结束/重开不丢状态，边界不崩，有 60 秒演示视频 | [x] 达标 | 53 秒无剪辑演示视频 `docs/media/demo-60s.mp4`（完整流程）；快速连点重开正常；已修复相向换格穿透 bug |
| L2.3 投得出简历 | 数值集中管理、可打包、README 完整、GitHub 提交记录 | [x] 达标 | Windows 包批处理构建 + 8 秒冒烟 ✓；README 操作/依赖/已知问题完整；GitHub 仓库公开并推送全部提交（数值集中一项后来演进为 `SO_GameConfig`） |
| L3.1 数据外置 | ScriptableObject 配置驱动 + 缺表/字段校验报错 | [x] 达标 | 用户实测：`scorePerFruit=250` 改表生效；`LV_01` 删 1 字符 →「配置校验失败」面板列出 `[LV_01] 第 2 行长度 12 ≠ 第 1 行宽度 13` 等；`enemyMoveDuration=0.6` → 报不能大于 stepInterval；Console 打 `[Config]` Error |
| L3.2 架构解耦 | 状态机管理流程 + 事件总线解耦 UI 与逻辑 | [x] 达标 | 用户回归全流程无误；`Core/GameStateMachine`（白名单迁移）、`Core/GameEventBus`（强类型事件 + 流水 + F1 查看）、`Core/GameEvents`；`UIRoot` 只订阅/发请求；`LevelController` 不引用界面 |
| L3.3 工程规范达标 | 3 类测试全过 + 存档 + 架构图 + 按功能提交 | [x] 达标 | 用户 Test Runner 全部通过并确认「最高分退出重进不丢」；asmdef 三件套；存档 + 最高分/新纪录；README 含架构图/配置/运行步骤；按功能多次提交 |
| L4.1 亮点立项 | 选定“关卡可解性验证”并做出最小闭环 | [ ] 待运行验证 | `Core/LevelSolver`（BFS，状态 = 位置 + 已吃水果 bitmask）：输岀 最少步数 / 搜索状态数 / 耗时 / 最优路线 / 不可解或超限说明；Editor 菜单 `Tools > Bad Ice-Cream > 关卡可解性校验`；批处理实测 `LV_01`：**可解 · 26 步 · 321 状态 · 2 ms**；`LevelSolverTests` 7 例，全套 74 测试全绿 |
| L4.1 亮点立项 | 选定“关卡可解性验证”并做出最小闭环 | [ ] | — |
| L4.2 验证闭环 | 假设→实现→模拟→结论，有图表与报告 | [ ] | — |
| L4.3 深挖撑得住 | 3 层追问不卡壳 + 一页技术复盘 + 第二佐证 | [ ] | — |

**定级记录**

| 日期 | 等级 | 依据 | 下一档差距 |
| --- | --- | --- | --- |
| 2026-12-31 | 未达 L1.1（L0 起步） | 仅有 URP 空模板与 `SampleScene`，无脚本、无 git 仓库 | L1.1：能运行并产生可见输出 |
| 2026-12-31 | **L1.1 达标** | Play 实测可运行；WASD 移动、吃水果、敌人 BFS 追逐；过关 Log 正常；Console 0 error | L1.2：HUD 界面反馈（已交付，待运行确认） |
| 2026-12-31 | **L1.2 / L1.3 达标** | 用户实测 HUD 与过关/失败界面正常；连续 3 局（两胜一负）不崩，Console 0 error | L2.1：界面成体系（已交付，待运行确认） |
| 2026-12-31 | L2.1 待验证 | 交付主菜单 / HUD / 暂停 / 结算四视图 + `UiKit`；csc 编译校验 0 error | 运行确认后升 L2.1，再冲 L2.2 |
| 2026-12-31 | **L2.1 达标**（L2.2 进行中） | 用户实测：四界面与按钮正常、快速连点重开无异常且位置正确重置、Console 0 error（7 Log） | L2.2：补边界清单 + 60 秒无剪辑视频；L2.3：打包验证 + README 收尾 |
| 2026-12-31 | **L2.2 达标** | 53 秒无剪辑演示视频覆盖完整流程；快速连点重开已验；修复相向换格穿透 bug；Console 0 error | L2.3：打包验证 + GitHub 推送（L2.2 视频 53s，若严格 60s 可补录） |
| 2026-12-31 | **L2.3 达标 · L2 收口** | 数值集中 ✓、Windows 可打包并可运行 ✓、README 完整 ✓、GitHub 仓库成功推送并可公开访问 ✓ | 进入 L3.1：SO 配置驱动 + 校验（护城河起点） |
| 2026-12-31 | L3.1 待验证 | 数值/关卡迁到 SO 资产、LevelValidator + 错误面板；静态 GameConfig 删除；Roslyn 编译 0 error 0 warning | 运行确认：改表生效 + 坏配置报错 |
| 2026-12-31 | **L3.1 达标** | 用户实测：改表生效（250 分）、坏地图报 `[LV_01] 行长度 12≠13`、时长约束报错面板 + Console `[Config]` Error | L3.2：状态机 + 事件总线（已交付待验证） |
| 2026-12-31 | L3.2 待验证 | 状态机 + 事件总线重构完成；csc 编译 0 error 0 warning | 运行回归全流程 + F1 事件流水 |
| 2026-12-31 | **L3.2 达标** | 用户回归测试全部无误（四界面/暂停/重来/坏配置面板/连点均正常） | 进入 L3.3：asmdef + 测试 + 存档 |
| 2026-12-31 | L3.3 待运行确认 | 67 测试全过（EditMode 62 / PlayMode 5，批处理）；存档读写 + 最高分展示 + 新纪录；csc 0 error | 用户确认：最高分退出重进不丢、新纪录高亮、Test Runner 可跑 |
| 2026-12-31 | **L3.3 达标 · 稳 L3** | 用户 Test Runner 全部通过 + 存档持久化确认；L3 三项（数据外置 / 架构解耦 / 工程规范）收口 | 进入 L4.1：关卡可解性求解器 |
| 2026-12-31 | L4.1 待验证 | 求解器最小闭环 + Editor 入口；`LV_01` 26 步 / 321 状态 / 2ms；求解器测试 7 例，全套 74 测试批处理全绿 | 用户点一次菜单确认识别结果 |

---

## 3. 快速开始

### 环境

- Unity Hub + **Unity 6000.0.57f1**（含 URP 模板所需模块）
- 无需安装额外包，依赖见 `Packages/manifest.json`

### 运行

1. `git clone <repo-url>` 后，用 Unity Hub「Add project from disk」选择根目录
2. 用 6000.0.57f1 打开，等待首次导入完成
3. 打开 `Assets/_Project/Scenes/Boot.unity`
4. 点击 Play

### 测试

`Window > General > Test Runner` → EditMode / PlayMode → `Run All`（现有 74 个用例全部通过，详见第 7 节；命令行跑法也在第 7 节）

### 打包

**编辑器内**：`File > Build Profiles` → 确认场景列表只有 `Assets/_Project/Scenes/Boot.unity` → Windows x64 → Build。

**命令行（已实测，2026-12-31）**：

```bash
"<Unity 安装目录>/Editor/Unity.exe" -batchmode -nographics -quit \
  -projectPath "<项目目录>" \
  -buildWindows64Player "<项目目录>/Build/Windows/BadIceCreamReplica.exe" \
  -logFile "<项目目录>/Logs/batch_build.log"
```

- 实测结果：exit 0，产物 `Build/Windows/BadIceCreamReplica.exe`（约 94 MB，含 `UnityPlayer.dll` 与 `BadIceCreamReplica_Data/`）
- 冒烟：直接运行 exe（1280×720 窗口）8 秒，进程存活，Player.log 31 行、**0 异常 / 0 着色器报错**
- `Build/` 已在 `.gitignore` 中忽略，**不要把 exe 提交进仓库**；可把 `Build/Windows` 整个文件夹打成 zip 发给别人跑

---

## 4. 目录结构

```
Assets/
  _Project/                 # 全部自研内容，与模板/第三方隔离
    Scenes/                 # Boot.unity（唯一常驻场景），UI 面板用 Prefab 切状态
    Scripts/
      Core/                 # GameStateMachine、GameEventBus、GameEvents、ServiceLocator
      Config/               # SO_GameConfig、SO_LevelConfig、LevelValidator
      Gameplay/             # LevelGrid、PlayerController、IceBlock、Fruit、EnemyAI、LevelController
      UI/                   # MainMenuView、HudView、PauseView、ResultView
      Save/                 # SaveService、SaveData
    Config/                 # *.asset 配置资产（关卡表、全局数值）
    Prefabs/                # PF_ 前缀
    Art/                    # 占位图形（T_ / M_ 前缀），后续可整体替换
    Settings/               # URP / Input 资产
    Tests/
      EditMode/
      PlayMode/
docs/
  ROADMAP.md                # 分级制作路线与验收清单
  reports/                  # L4 验证报告与图表
DEVLOG.md                   # 开发日志（按迭代追加）
```

**命名规范**：脚本/类 `PascalCase`；资源前缀 `PF_`(Prefab) `SO_`(ScriptableObject) `SC_`(Scene) `T_`(Texture) `M_`(Material) `UI_`(UI 元素) `LV_`(关卡配置)；事件 `OnXxx`；私有字段 `_camelCase`。

**当前实际情况**（2026-12-31）：
- `Assets/_Project/Scenes/Boot.unity`（Build Settings 唯一场景）：`Main Camera`（正交，Euler X=60°，Size 5，实色背景）、`Ground`（Plane 19×13.5 单位，`M_Ground` 材质）、`Directional Light`、`Global Volume`、`Game`（挂 `LevelController`，运行时生成棋盘与实体）
- `Assets/_Project/Scripts/Gameplay/`：`LevelGrid`（纯 C# 地图解析/坐标换算/可通行判断）、`LevelController`（校验配置 → 按 `SO_LevelConfig.grid` 用占位方块生成地板/冰墙/冰块 → 生成并管理实体 → 流程交由 `GameStateMachine`，对外只发事件、只订阅请求，不引用界面）、`PlayerController`（WASD/方向键网格移动）、`Fruit`（占位球体 + 悬浮动画）、`EnemyAI`（按间隔用 BFS 最短路朝玩家走一格）
- `Assets/_Project/Scripts/Core/`：`GameEvents`（强类型事件结构 + `GameState` / `GameRequestType`）、`GameEventBus`（订阅/发布 + 最近 50 条事件流水，`DumpRecentTrace`）、`GameStateMachine`（状态白名单迁移）、`ScoreRules`（得分纯函数，便于单测）、`LevelSolver`（L4 关卡可解性 BFS 求解器：最少步数 / 状态数 / 耗时 / 路线）
- `Assets/_Project/Editor/`：`LevelSolverMenu`（`Tools > Bad Ice-Cream > 关卡可解性校验`，批处理方法 `BadIceCream.EditorTools.LevelSolverMenu.RunAllLevels`）
- `Assets/_Project/Scripts/Save/`：`SaveData`（version / bestScore / clearCount）、`SaveService`（`persistentDataPath/save.json` 读写；缺失/损坏/旧版本回退默认值并打 Warning；`OverridePath` 供测试）
- 程序集：`Scripts/Game.Runtime.asmdef`、`Tests/EditMode/Game.Tests.EditMode.asmdef`、`Tests/PlayMode/Game.Tests.PlayMode.asmdef`
- `Assets/_Project/Tests/`：`EditMode/` 7 个测试类 69 例（数值 / 校验 / 状态机 / 事件总线 / 网格 / 存档 / 关卡求解），`PlayMode/BootFlowTests.cs` 5 例（主菜单→开始→暂停/继续→过关写档→重来重置→被抓→返回主菜单）
- `Assets/_Project/Scripts/UI/`：`UiKit`（统一配色/字号/锚点 + 文本、按钮、卡片工厂）、`UIRoot`（建 Canvas/EventSystem、持有四个视图、**订阅事件切界面、把按钮点击翻成 `GameRequestEvent`**，不认识 `LevelController`）、`MainMenuView`（开始游戏/退出/历史最高分）、`HudView`（顶部条：剩余水果 / 得分 / 暂停按钮）、`PauseView`（继续/重新开始/返回主菜单）、`ResultView`（过关/被抓结算 + 最高分/新纪录 + 重来）、`ErrorView`（配置校验失败面板）
- `Assets/_Project/Scripts/Config/`：`SO_GameConfig`（全局数值 + 关卡表）、`SO_LevelConfig`（单关字符地图）、`LevelValidator`（L3.1 校验：坏配置给出关卡 ID + 行列 + 原因的报错）
- `Assets/_Project/Config/`：`SO_GameConfig.asset`、`LV_01.asset`（配置资产，改数值/关卡只改这里）
- 尚未创建：Prefabs（占位实体仍由代码生成）；`Assets/Scenes/SampleScene.unity` 为模板遗留，未加入构建

---

## 5. 架构设计（L3.2 已落地）

### 5.1 流程状态机（`GameStateMachine`）

状态：`Boot / MainMenu / Playing / Paused / Result / Error`。**只允许白名单内的迁移**，非法迁移（如 暂停中再暂停、结算后再操作）返回 `false` 并记一条警告，不会把状态搞乱。

```mermaid
stateDiagram-v2
    [*] --> Boot
    Boot --> MainMenu: 配置校验通过
    Boot --> Error: 校验失败（错误面板）
    Boot --> Playing: 重开（重载场景后直接开局）
    MainMenu --> Playing: 开始游戏（请求）
    Playing --> Paused: Esc / 暂停按钮
    Paused --> Playing: 继续 / Esc
    Playing --> Result: 水果清空 / 被敌人抓到
    Result --> [*]: 重来 / 回主菜单 = 重载场景 → 新 Boot
    Error --> [*]
```

### 5.2 模块与数据流

```mermaid
flowchart LR
    subgraph 输入与表现层
        In[键盘输入]
        UI[UIRoot + 4 个 View]
    end
    subgraph 流程与逻辑层
        LC[LevelController]
        SM[GameStateMachine]
        PL[PlayerController]
        EN[EnemyAI]
    end
    subgraph 数据层
        Cfg[SO_GameConfig / SO_LevelConfig]
    end
    EB[(GameEventBus)]

    In --> PL
    In -- "Esc / R（发请求）" --> EB
    PL -- "OnPlayerEnteredCell" --> LC
    EN -- "OnEnemyEnteredCell" --> LC
    LC -- 白名单迁移 --> SM
    LC -- "发布 StateChanged / ScoreChanged / FruitCountChanged / LevelFinished / ConfigValidationFailed" --> EB
    EB --> UI
    UI -- "发布 GameRequestEvent（开始/暂停/继续/重来/回主菜单/退出）" --> EB
    EB -- "订阅 Request" --> LC
    Cfg --> LC
    Cfg --> PL
    Cfg --> EN
```

**分工原则**

- `LevelController` 是唯一改战斗数据（剩余水果、得分、状态）的地方；`Time.timeScale` 与玩家输入开关由它的 `ApplyStateSideEffects()` 统一管
- 界面（`UIRoot` + 4 个 View）**不认识 `LevelController`、不读战斗数据**：按钮只发 `GameRequestEvent`；显示全靠订阅事件——`GameStateChangedEvent` 切界面，`ScoreChangedEvent` / `FruitCountChangedEvent` 刷 HUD，`LevelFinishedEvent` 弹结算，`ConfigValidationFailedEvent` 弹错误面板
- 事件总线是**实例**（不 static，随场景销毁），事件是强类型 `struct`；每次 `Publish` 记一条流水（时间 + 事件名 + 载荷 + `[CallerMemberName]` 发布方法名），保留最近 50 条；**按 `F1` 打印最近 20 条** → 回答“事件总线怎么定位谁发的事件”
- 订阅方在 `OnDestroy` 退订（`UIRoot`、`LevelController` 都已做），重载场景后不会重复触发

### 5.3 关键设计取舍（面试用）

| 问题 | 选择 | 理由 | 代价 |
| --- | --- | --- | --- |
| 单场景 vs 多场景 | 单 `Boot` 场景 + 状态机 + 代码构建的 UI 视图 | 切状态零加载、状态集中可控 | 界面显隐与生命周期要自己管，不能在 Scene 里拖控件 |
| 配置用 SO 还是 CSV/JSON | `ScriptableObject` | 类型安全、Inspector 直接改、无需写解析器、带 `LevelValidator` 校验 | 不能热更；批量编辑多了再补 CSV 导入层 |
| 重来 / 回主菜单 为什么重载场景 | `SceneManager.LoadScene` + `s_autoStartOnLoad` 静态标记 | 所有状态彻底重置，不用处理残留订阅 / 计时 / 实体 | 有一次加载停顿（几十 ms）；后续做多关时再改成不重载的快速重置 |
| 敌人寻路（现状） | 每个敌人每次步进各跑一次 BFS（13×9 网格，开销可忽略） | 实现最简单、必然绕开墙 | 敌人多时重复计算；L4 再优化为「玩家 BFS 距离场」 |
| 事件总线是否难调试 | 保留总线 + 强类型事件 + 流水日志（F1）+ CallerMemberName 来源 | 解耦收益大于调试成本 | 订阅/退订必须成对；事件多了要克制，避免“到处都在发事件” |
| 双人模式 | 放到 L4 之后的可选扩展 | 不阻塞主线达标 | 输入与相机需要再抽象一层 |

---

## 6. 配置表说明

### 6.1 `SO_GameConfig`（全局数值）

资产：`Assets/_Project/Config/SO_GameConfig.asset`，由 Boot 场景 `Game` 对象的 `LevelController.config` 引用。改数值只需在 Inspector 里改，不用动代码。

| 字段 | 含义 | 当前值 | 校验规则 |
| --- | --- | --- | --- |
| `playerMoveSecondsPerCell` | 玩家每格移动耗时（秒） | 0.12 | > 0 |
| `enemyStepInterval` | 敌人每步间隔（秒） | 0.45 | > 0 |
| `enemyMoveDuration` | 敌人走一格耗时（秒） | 0.22 | > 0 且 ≤ `enemyStepInterval` |
| `scorePerFruit` | 每吃 1 个水果得分 | 100 | ≥ 0 |
| `clearBonus` | 过关奖励分 | 200 | ≥ 0 |
| `levels` | 关卡资产数组 `SO_LevelConfig[]` | `[LV_01]` | 至少 1 个、元素非空、`levelId` 不重复 |

### 6.2 `SO_LevelConfig`（关卡）

资产：`Assets/_Project/Config/LV_01.asset` 等。字段：`levelId`（唯一 ID，报错定位用）、`displayName`、`grid`（字符地图）、`parSteps`（L4 可解性验证用，0 = 未设定）。

`grid` 每个字符是一格：

| 字符 | 含义 |
| --- | --- |
| `.` | 空地 |
| `#` | 不可破坏冰墙 |
| `B` | 冰砖（**当前与墙一样不可通行**，破冰操作未实现） |
| `F` | 水果 |
| `P` | 玩家出生点（每关恰好 1 个） |
| `E` | 敌人出生点（至少 1 个） |

> 计划中的 `I`（冰封水果）、`Q`（2P 出生点）尚未实现，写进地图会被校验器当非法字符拦下。

**校验规则（`LevelValidator`，L3.1 已实现）**：
- 数值：见 6.1 表
- 关卡：`grid` 非空；行数/宽度在 5–21；每行长度与第 1 行一致；**最外圈必须全是 `#`**；恰好 1 个 `P`；至少 1 个 `F`、至少 1 个 `E`；只允许 `. # B F P E`，非法字符报出「第 x 行第 y 列」；`levelId` 非空且不重复；`parSteps` ≥ 0
- 失败行为：Console 逐条 `Debug.LogError("[Config] …")`，画面直接停在「**配置校验失败**」面板（最多列 12 条，其余看 Console），不生成棋盘与实体、不进主菜单

---

## 7. 测试策略

框架：Unity Test Framework（NUnit）。程序集隔离：`Game.Runtime`（`Scripts/Game.Runtime.asmdef`）、`Game.Tests.EditMode`（仅 Editor）、`Game.Tests.PlayMode`。

**怎么跑**
- 编辑器：`Window > General > Test Runner` → EditMode / PlayMode → `Run All`
- 命令行：`Unity.exe -batchmode -runTests -testPlatform EditMode -projectPath <项目目录> -testResults Logs/editmode-results.xml`（PlayMode 把 `EditMode` 换成 `PlayMode`，建议去掉 `-nographics`）

**当前 74 个用例全部通过**（2026-12-31 批处理实测：EditMode 69/69，PlayMode 5/5）

| 测试类 | 类型 | 覆盖内容 | 用例数 |
| --- | --- | --- | --- |
| `ScoreRulesTests` | 核心数值 | 吃果得分读配置、过关总分公式（3 果=500、0 果=200、线性缩放） | 4 |
| `LevelValidatorTests` | 边界条件 | 合法配置放行；空配置 / 短行 / 缺 P / 双 P / 边界非墙 / 非法字符（带行列定位）/ 无水果 / 无敌人 / 空 grid / 时长约束 / 负分 / 空关卡表 / 空引用 / 重复 levelId | 15 |
| `GameStateMachineTests` | 状态切换 | 7 条合法迁移成功；15 条非法迁移被拒且状态不变；完整通关路径；Result 无出口 | 25 |
| `GameEventBusTests` | 事件总线 | 发布送达、退订生效、多订阅者、无订阅者不抛、异常订阅者隔离、流水含事件/载荷/发布方法、流水容量裁剪 | 7 |
| `LevelGridTests` | 边界条件 | 地图解析（尺寸/出生点/水果/敌人）、可通行规则（墙/冰砖/越界）、格子↔世界坐标、坏地图抛异常 | 4 |
| `SaveServiceTests` | 存档 | 缺档默认值、读写往返、覆盖写、旧版本忽略、损坏 JSON 回退、负值钳制、空数据保护 | 7 |
| `LevelSolverTests` | 关卡可解性（L4） | 两水果最少 6 步且路线逐步合法、同输入结果确定、不可解上报、状态上限如实上报、路过水果自动收集、冰砖视为墙、非法输入说明 | 7 |
| `BootFlowTests` | 对局流程（PlayMode） | 启动进主菜单；开始/暂停/继续（含暂停中重复暂停）；吃完水果过关 + 写档 + 重来重置；被抓结算不写档；返回主菜单 | 5 |

---

## 8. 存档

- 位置：`Application.persistentDataPath/save.json`（JSON 文本，人可读）。PlayMode/EditMode 测试用 `SaveService.OverridePath` 指向临时文件，不碰真实存档
- 字段：`version`（结构版本，当前 1）、`bestScore`（历史最高单局得分）、`clearCount`（累计通关次数）
- 写入时机：**过关时**（`FinishLevel(true)`）；失败不写档
- 读取时机：`LevelController.Awake()` 读档后发 `SaveDataLoadedEvent` → 主菜单显示「历史最高分」；结算界面显示「历史最高分」或高亮「新纪录！」
- 容错：文件不存在 / JSON 损坏 / 版本不一致 → 回退默认值并打 `[Save]` Warning；负值钳制为 0；写档失败只警告不阻断流程

---

## 9. 关卡可解性验证（L4.1 最小闭环）

**要回答的问题**：一关按当前规则能不能通？最少要走多少步？难度是否合理？（把「关卡设计」从手感猜测变成可量化验证）

**模型与口径（重要，写结论前先声明）**
- 状态 = (玩家所在格, 剩余水果集合 bitmask)；走过水果即吃掉，自动计入收集
- 可通行 = 地图内且不是 `#`、不是 `B`（当前版本冰砖不可破坏）
- **不建模敌人**：输出是**理论下界**；实际游玩为了躲敌人只会走 ≥ 最少步数
- 状态上限 2,000,000；超限如实报「未能在上限内求解」，不假装有结论
- 邻居按 上→下→左→右 固定顺序入队 → 同一张图永远得到同样的步数与路线（可复现）

**输出指标**：是否可解 / 最少步数 / 搜索状态数 / 耗时 / 最优路线 / 不可解或超限原因

**怎么跑**
- 编辑器：`Tools > Bad Ice-Cream > 关卡可解性校验（输出到 Console）`
- 批处理：`Unity.exe -batchmode -nographics -quit -projectPath <项目> -executeMethod BadIceCream.EditorTools.LevelSolverMenu.RunAllLevels -logFile Logs/solver.log`

**当前结果**（2026-12-31，`SO_GameConfig.levels` 全部关卡）：

| 关卡 | 可解 | 最少步数 | 搜索状态 | 耗时 | 最优路线 |
| --- | --- | --- | --- | --- | --- |
| `LV_01` | 是 | 26 | 321 | 2 ms | `DDDDDDUUUUUURRRRRRRDDRUURR` |

路线读法：P(1,1) 下 6 步吃 (1,7) → 上 6 步回第 1 行 → 右 7 步 → 下 2 右 1 吃 (9,3) → 上 2 右 2 吃 (11,1)，合计 26 步。

> 下一步 L4.2：扩充关卡、跑全量报告（步数/难度曲线）、自动玩家回放对照理论值、偏差来源说明。

---

## 10. 路线图与制作流程

详细的分级任务清单、验收标准、面试追问见 **[docs/ROADMAP.md](docs/ROADMAP.md)**；每次迭代记录见 **[DEVLOG.md](DEVLOG.md)**。

| 阶段 | 目标档位 | 核心交付 | 预估 |
| --- | --- | --- | --- |
| S0 工程初始化 | L1.0 | git、.gitignore、目录规范、首次提交 | 0.5 天 |
| S1 最小闭环 | L1.1 → L1.3 | 网格、移动、破冰、水果、胜负、重开 | 2–4 天 |
| S2 可玩 Demo | L2.1 → L2.3 | 三套 UI、状态稳定、可打包、README 完整 | 6–10 天 |
| S3 工程化 | L3.1 → L3.3 | 配置驱动 + 校验、状态机 + 事件总线、测试、存档 | 6–10 天 |
| S4 技术亮点 | L4.1 → L4.3 | 关卡可解性验证闭环 + 报告 + 技术复盘 | 5–8 天 |

> 合计约 20–33 天。单项目做到 L4.3 即封顶，不要继续堆功能。

---

## 11. 已知问题

- [ ] 仅 1 关、无选关；被抓一次即失败（无命数）；冰砖不可破坏；只能捡水果，没有破冰操作
- [ ] 关卡可解性求解器目前不建模敌人与破冰（输出为理论下界）；破冰机制、敌人建模在后续版本再做
- [ ] 存档只记录最高分 / 通关次数（没有设置项、选关解锁）；仅 1 关
- [ ] 界面全部用代码构建（无 Prefab），HUD 字体动态取系统字体（换到无中文字体的机器会变方块）
- [ ] 美术全部为占位图形，手感（移动/破冰节奏）尚未调

---

## 12. 版权声明

本项目为个人学习用途的玩法复刻，非商业用途；`Bad Ice-Cream` 原作版权归 Nitrome 所有。仓库不包含原作的贴图、音频、关卡数据等任何受版权保护的资源。
