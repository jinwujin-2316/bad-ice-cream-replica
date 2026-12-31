# Bad Ice-Cream Replica

> 学习用复刻项目：用 Unity 6 + URP 2D 重做 Nitrome 经典小游戏《Bad Ice-Cream》的核心玩法（网格冰面 / 破冰 / 收集水果 / 躲避敌人）。
> 不含任何原版美术与音频资源，画面全部使用占位图形，仅用于个人学习与作品集展示。

**当前状态**：`L2.3 已达标`（L2 全部达成）→ `L3.1 待运行验证`（数值/关卡外置到 SO + 校验器 + 错误面板已交付，csc 编译 0 error）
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
| L2.3 投得出简历 | 数值集中管理、可打包、README 完整、GitHub 提交记录 | [x] 达标 | 数值集中在 `Core/GameConfig.cs`；Windows 包批处理构建 + 8 秒冒烟 ✓；README 操作/依赖/已知问题完整；GitHub 仓库公开并推送全部提交 |
| L3.1 数据外置 | ScriptableObject 配置驱动 + 缺表/字段校验报错 | [ ] 待运行验证 | `Config/SO_GameConfig.asset` 引用 `LV_01.asset`；`LevelValidator` 校验数值与地图（行列/边界/P/F/E/非法字符/levelId 重复）；坏配置停在「配置校验失败」面板；csc 编译 0 error |
| L3.2 架构解耦 | 状态机管理流程 + 事件总线解耦 UI 与逻辑 | [ ] | — |
| L3.3 工程规范达标 | 3 类测试全过 + 存档 + 架构图 + 按功能提交 | [ ] | — |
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

`Window > General > Test Runner` → EditMode / PlayMode → `Run All`（当前尚无测试，L3.3 前补齐至少 3 类）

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
- `Assets/_Project/Scripts/Gameplay/`：`LevelGrid`（纯 C# 地图解析/坐标换算/可通行判断）、`LevelController`（先校验配置，再按 `SO_LevelConfig.grid` 用占位方块生成地板/冰墙/冰块，生成并管理实体，管流程：主菜单→游玩⇄暂停→结算，判定得分与胜负，重开/回主菜单靠重载场景）、`PlayerController`（WASD/方向键网格移动）、`Fruit`（占位球体 + 悬浮动画）、`EnemyAI`（按间隔用 BFS 最短路朝玩家走一格）
- `Assets/_Project/Scripts/UI/`：`UiKit`（统一配色/字号/锚点 + 文本、按钮、卡片工厂）、`UIRoot`（建 Canvas 与 EventSystem、持有四个视图、转发按钮回调）、`MainMenuView`（开始游戏/退出）、`HudView`（顶部条：剩余水果 / 得分 / 暂停按钮）、`PauseView`（继续/重新开始/返回主菜单）、`ResultView`（过关/被抓结算 + 重来）
- `Assets/_Project/Scripts/Config/`：`SO_GameConfig`（全局数值 + 关卡表）、`SO_LevelConfig`（单关字符地图）、`LevelValidator`（L3.1 校验：坏配置给出关卡 ID + 行列 + 原因的报错）
- `Assets/_Project/Config/`：`SO_GameConfig.asset`、`LV_01.asset`（配置资产，改数值/关卡只改这里）
- 尚未创建：Save、Tests、Prefabs；`Assets/Scenes/SampleScene.unity` 为模板遗留，未加入构建

---

## 5. 架构设计（目标态）

> L1–L2 阶段先用最简单的 `GameManager` 跑通，L3.2 再重构成下面这版，并在 DEVLOG 里记录重构前后对比。

### 5.1 流程状态机

```mermaid
stateDiagram-v2
    [*] --> Boot
    Boot --> MainMenu: 配置加载与校验通过
    Boot --> [*]: 配置错误 → 报错面板
    MainMenu --> Playing: 开始游戏 / 选关
    Playing --> Paused: Esc
    Paused --> Playing: 继续
    Paused --> MainMenu: 返回主菜单
    Playing --> Result: 水果清空 / 命耗尽
    Result --> Playing: 重开本关
    Result --> MainMenu: 返回
```

### 5.2 模块与数据流

```mermaid
flowchart LR
    Input[Input System] --> Player[PlayerController]
    Player -- 发布: 移动/破冰/拾取 --> EB[(GameEventBus)]
    Enemy[EnemyAI] -- 发布: 抓到玩家 --> EB
    LC[LevelController] -- 订阅: 计分与胜负判定 --> EB
    LC -- 请求切换状态 --> SM[GameStateMachine]
    SM -- 发布: 状态变化 --> EB
    EB --> HUD[HudView]
    EB --> Result[ResultView]
    HUD -- 请求: 暂停/重开 --> SM
    Cfg[SO_GameConfig / SO_LevelConfig] --> LC
    Cfg --> Player
    Cfg --> Enemy
    Save[SaveService] <--> SM
```

**分工原则**

- `LevelController` 是唯一改战斗数据（命数、剩余水果、得分）的地方
- UI 只订阅事件、只发“请求”（暂停/重开），**不直接改战斗数据**
- 事件总线用静态 `GameEventBus` + 强类型事件结构体；开发构建下记录事件流水日志，解决“谁发的事件难定位”（`Debug` 面板按帧倒序查看）

### 5.3 关键设计取舍（面试用）

| 问题 | 选择 | 理由 | 代价 |
| --- | --- | --- | --- |
| 单场景 vs 多场景 | 单 `Boot` 场景 + 状态机 + UI 面板 Prefab | 切状态零加载、重开不重建场景、状态集中可控 | 需要自己管理面板生命周期 |
| 配置用 SO 还是 CSV/JSON | `ScriptableObject` | 类型安全、Inspector 直接改、可引用 Prefab/贴图、无需写解析器 | 不能热更；若后续要做策划批量编辑再补 CSV 导入层 |
| 敌人寻路 | 从玩家做一次 BFS 距离场，敌人沿梯度下降 | N 个敌人只算 1 次 BFS，无卡顿；天然回溯可追踪 | 只适用于均匀网格 |
| 事件总线是否难调试 | 保留总线 + 事件流水日志 + 编译期强类型事件 | 解耦收益大于调试成本 | 需要约定“事件命名 / 谁发布谁负责” |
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

| 类型 | 内容 | 模式 |
| --- | --- | --- |
| 核心数值 | 得分计算、命数扣减与下限、过关奖励 | EditMode |
| 状态切换 | 合法/非法状态迁移（暂停时不能再暂停、结算后不能直接改数据） | EditMode |
| 边界条件 | `LevelValidator` 对缺 `P` / 多 `P` / 行长不等 / 无水果的拦截 | EditMode |
| 对局流程 | 开始→吃果→过关→结算→重开；被敌人抓到→掉命→失败 | PlayMode |

---

## 8. 存档

`Application.persistentDataPath/save.json`，字段：`bestScore`、`unlockedLevel`、`masterVolume`、`sfxVolume`、`version`。
退出重进后最高分与解锁进度不丢；存档带版本号，读取失败时回退默认值并提示。

---

## 9. 路线图与制作流程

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

## 10. 已知问题

- [ ] 仅 1 关、无选关；被抓一次即失败（无命数）；冰砖不可破坏；只能捡水果，没有破冰操作
- [ ] 界面全部用代码构建（无 Prefab），HUD 字体动态取系统字体（换到无中文字体的机器会变方块）
- [ ] 暂无测试、无存档、无打包验证
- [ ] 美术全部为占位图形，手感（移动/破冰节奏）尚未调

---

## 11. 版权声明

本项目为个人学习用途的玩法复刻，非商业用途；`Bad Ice-Cream` 原作版权归 Nitrome 所有。仓库不包含原作的贴图、音频、关卡数据等任何受版权保护的资源。
