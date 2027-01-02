# Bad Ice-Cream Replica

> 学习用复刻项目：用 Unity 6 + URP 2D 重做 Nitrome 经典小游戏《Bad Ice-Cream》的核心玩法（网格冰面 / 破冰 / 收集水果 / 躲避敌人）。
> 不含任何原版美术与音频资源，画面全部使用占位图形，仅用于个人学习与作品集展示。

**当前状态**：`L1.3 – L4.2 已达标` · `L4.3 已交付` → 功能扩展 v1 选关与多关推进 → v2 大地图 + 冰块实体 → v3 封路巡逻 + 破整路冰 → v4 多敌人类型 → v5 哨兵四向冲锋/冷却 + 冰墙逐格动画（v5.1 冲锋后同向巡逻）→ v6 水果配置化 + 可移动水果 → v7 输入命令化（`IInputSource` / `PlayerInputCommand`）+ 逻辑固定 tick + 本地同屏双人（玩家槽位 / 独立冰冷却 / 敌人多目标；待运行验证）→ v8.1 冰墙碰到水果时把水果冻住并继续向前生成 → v9.1 回退「冰墙按敌人视觉格判定」、仅保留敌人相互识别不重叠 → v10.1 角色死亡状态（压扁成扁盘留在原地）+ 敌人按原本节奏自然踩过 → v11 水果按类型分波生成，一种吃干净后再生成下一种（一页变更说明见 `docs/change-notes-v11.md`）→ 功能扩展 v12：新增三种水果步法（跃进一格 / 马走日 / 遇冰墙跳到对面）→ **功能扩展 v13：8 关全部改为 30×30 正方形地图（重排铺满全图、相机拉远看全图、选关 4 列布局、修复分波求解器口径，待运行验证；271 个测试全绿）**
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
| 移动（P1） | `W A S D` |
| 移动（P2，双人同屏） | `↑ ← ↓ →` |
| 破冰 / 造冰墙（P1） | `空格`：面向方向紧贴的格子是冰块 → **破坏面前一整路连续冰墙**（从贴紧那格起一直到不是冰的格子前，中间有缺口不隔空打）；否则从正前方一路**生成冰墙**到地图边界墙或已有冰块前（遇玩家 / 敌人**视觉所在格**停在它前面；**水果不挡路，经过水果格时冻住水果并继续向前生成**，破冰后水果才解冻可吃；敌人刚起步时冰墙可挡住它正在进入的格并把它挡回起点，不会出现「移动瞬间造不出冰」） |
| 破冰 / 造冰墙（P2，双人同屏） | `右 Shift`（同样的规则；冷却与 P1 **各自独立**） |
| 切换单人 / 双人 | 主菜单 `单人游戏` / `双人同屏`（切换人数会重载场景生成 2 个玩家槽位，直接进选关） |
| 暂停 / 继续 | 顶部 `暂停` 按钮 或 `Esc` |
| 开始游戏 / 退出游戏 | 主菜单按钮（编辑器里点「退出游戏」= 停止 Play） |
| 键位修改 | `Assets/_Project/Config/SO_GameConfig.asset` → `playerKeyMaps`（P1 / P2 的方向键与冰键；键位冲突会被校验器拦下） |
| 选关 | 主菜单「开始游戏」→ 选关界面点已解锁的关卡（未解锁灰显不可点；`Esc` 返回主菜单） |
| 下一关（过关后） | 结算面板 `下一关` 按钮 或 `N`（最后一关过关显示「全部通关！」） |
| 重来（结算后） | 结算面板 `重来` 按钮 或 `R` |
| 返回主菜单 / 选择关卡 | 暂停面板 / 结算面板的 `返回主菜单`；结算面板失败或全部通关时有 `选择关卡` |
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
| L4.1 亮点立项 | 选定“关卡可解性验证”并做出最小闭环 | [x] 达标 | 用户菜单实测与批处理一致：`LV_01` 可解 · 26 步 · 321 状态 · 2 ms；`Core/LevelSolver` + Editor 菜单 + 7 例求解器测试 |
| L4.2 验证闭环 | 假设→实现→模拟→结论，有图表与报告 | [x] 达标 | 用户确认 77 测试全绿；4 关配置；`GenerateReport` 生成 `docs/reports/level-solvability.md` + `level-curve.svg`；PlayMode 自动回放证明实测=理论（26 步/500 分）；两轮模拟调整（补果 + 收紧 par）复算全部合理 |
| L4.3 深挖撑得住 | 3 层追问不卡壳 + 一页技术复盘 + 第二佐证 | [x] 已交付 | 一页复盘 `docs/tech-review.md`（问题→方案→数据→收获 + 3 层追问速答）；第二佐证 `docs/reports/perf-benchmark.md`（求解器 4 关 ≈0.7 ms/轮、敌人寻路 18 µs/次占步进 0.004% → 否决距离场优化（功能扩展 v2 放大关卡后已重跑，见 §9））；`GridPathfinder` 抽出 + 5 例寻路测试；3 层追问需本人合上文档试答 |

**功能扩展记录（评级之外的产品化增量，朝 L5.1 完整产品外壳走）**

| 功能 | 硬指标（验收口径） | 状态 | 证据 |
| --- | --- | --- | --- |
| 选关 + 多关推进（v1） | 选关界面列出全部关卡（已解锁可点 / 未解锁灰显）；过关解锁下一关并存档；结算可「下一关」；最后一关通关显示「全部通关！」；旧存档 v1 自动迁移不丢最高分 | [x] 用户已实测 | 状态机新增 `LevelSelect`；`Core/ProgressRules`；`SaveData v2` + v1→v2 迁移；`UI/LevelSelectView` |
| 地图放大去内墙 + 冰块实体 + 空格破冰/造冰（v2） | 4 关放大为 15×11 / 17×11 / 19×13 / 21×13 且**无内部墙**；`B` 与玩家冰墙都是 `IceBlock` 实体；空格：贴紧冰块 → 破坏；前方无冰 → 沿面向铺冰墙到边界墙 / 已有冰块前；冰墙挡住玩家与敌人寻路；连续按空格有冷却 | [x] 已交付（用户进入 v3 迭代） | `LevelGrid` 动态冰层（`SetIce/IsIce/IsWall`）；`Core/IceRules`；`Gameplay/IceBlock`；`PlayerController.Facing` + 空格；`LevelController.UseIceAction`；`SO_GameConfig.iceActionCooldown=0.2`；相机正交 6.5 / 地面 25×17 |
| 敌人封路巡逻 + 破整路冰（v3） | 敌人 BFS 找不到通往玩家的路（被冰墙/墙封死）时改为原地**左右优先、走不动再上下**巡逻，遇尽头/新冰掉头，路恢复立刻重新追击；空格破冰改为破坏面前**一整路连续冰块**（从贴紧起，遇缺口/非冰停止） | [x] 已交付（用户进入 v4 迭代） | `Core/PatrolRules`；`IceRules` Break 返回整条连续冰格 |
| 多敌人类型（v4） | 敌人配置外置 `SO_EnemyConfig`（数值/外观/行为类型）+ `IEnemyBrain` 多态：**范围追击**（aggroRange 内追，范围外或封路改巡逻）、**纯巡逻**（不追人）、**哨兵**（巡逻时发现玩家 → 冲锋）；关卡 `'E'` = 默认敌人，`enemySpawns` 摆其它类型；校验器覆盖敌人表/默认敌人/摆放坐标 | [x] 已交付（用户进入 v5 迭代） | `Config/SO_EnemyConfig` + `EN_Chaser/EN_Patroller/EN_Sentry` 资产；`Core/AI/`（`IEnemyBrain`、`ChaserBrain`、`PatrollerBrain`、`SentryBrain`、工厂）；`EnemyAI` 纯外壳；`LevelValidator` 敌人校验 |
| 哨兵四向冲锋 + 冷却、冰墙逐格动画（v5） | 哨兵**前/后/左/右四向**任一方向直视玩家（同排/同列、≤ viewRange、中间无墙/冰）即发动**快速冲锋**：连续快速移动 `chargeCells=2` 格（每格 `chargeStepDuration=0.08s` 补间与间隔），冲锋结束（走满或追不到中断）进入 `chargeCooldown=2.5s` 技能冷却（期间只巡逻不能再冲），**冷却/回到巡逻时沿刚才冲锋的方向继续走**（不会掉头回旧巡逻方向，v5.1 按反馈修正）；冷却结束后可再次冲锋；冰墙**生成/破坏**从玩家位置向远处**逐格 0.1 秒/块**弹出/收缩消失（逻辑冰层仍即时生效） | [x] 已交付（用户进入 v6 迭代） | `SO_EnemyConfig` 加 `chargeCells/chargeStepDuration/chargeCooldown`；`IEnemyBrain` 加 `Tick/StepIntervalOverride/MoveDurationOverride`；`EnemyAI` 支持 Brain 改写节奏与冷却 tick；`SentryBrain` 四向视野 + 冲锋/冷却状态机；`IceBlock` 支持 `AppearDelay/BeginDisappear`；`LevelController.IceStaggerSeconds = 0.1f`；`EnemyBrainTests` 12 例（重写 + 冲锋后同向巡逻回归）+ 校验 +1 + PlayMode 逐格动画 1 例；**161 测试全绿**（EditMode 143 / PlayMode 18） |
| 水果配置化 + 可移动水果（v6） | 水果类型外置 `SO_FruitConfig`（行为/节奏/外观）+ 关卡 `fruitSpawns` 摆放指定类型；两种水果：**静态**（原地不动）与**移动**（`Roam`：每 `moveInterval=1.0s` 随机向上/下/左/右走 1 格，补间 0.2s；墙/冰/其它水果/敌人挡路，四向全堵原地等；走到玩家格会被吃）；求解器把 `fruitSpawns` 按出生格计入 | [x] 已交付（用户进入 v7 迭代） | `Config/SO_FruitConfig` + `FR_Static/FR_Moving` 资产；`Core/FruitRules`（四向随机选格纯逻辑）；`Gameplay/Fruit` 重写为配置驱动可移动实体；`LevelController` 按配置生成水果 + 移动占位/到达通知；`LevelSolver`/报告计入 fruitSpawns；校验器覆盖水果表/场景；`FruitRulesTests` 6 例 + `FruitBehaviorTests` 2 例 + 校验/求解新增；**183 测试全绿**（EditMode 163 / PlayMode 20） |
| 输入命令化 + 固定 tick + 本地同屏双人（v7） | 玩家操作与设备解耦：每个玩家槽位一个 `IInputSource`，每逻辑 tick 产出 `PlayerInputCommand`（tick / 玩家号 / 方向 / 冰键）；逻辑按固定 60Hz tick 推进（渲染帧只做插值）；主菜单可选「单人游戏 / 双人同屏」；P2 出生点 `'Q'`；每名玩家独立冰技能冷却、互相挡路、冰射线停在另一玩家前；任一玩家被抓即失败；敌人改为多目标（范围追击取最近、哨兵看见谁冲谁） | [ ] 待运行验证 | `Core/LogicClock`；`Input/`（`PlayerInputCommand`、`IInputSource`、`PlayerKeyMap`、`KeyboardInputSource`）；`SO_GameConfig.playerKeyMaps`；`LevelGrid` Q；`LevelValidator` 键位/Q 校验；`LevelController.RunTick` 输入路由；`EnemyBrainContext.PlayerCells`；`MainMenuView` 双人入口；**214 测试全绿**（EditMode 187 / PlayMode 27） |
| 冰封水果（v8 / v8.1） | 冰墙射线**不再被水果挡住**：经过水果格时在该格生成半透明冰壳把水果冻住，**并继续朝前生成到墙 / 已有冰 / 玩家或敌人 / 边界才停**；冰封期间水果不能被收集、移动水果停止游走、旋转/浮动也停住；破坏该格冰墙后水果解冻，恢复可收集 / 可游走；玩家与敌人仍照旧挡住冰墙不覆盖 | [ ] 待运行验证 | `IceRules.Resolve`（水果不挡路，只按墙/冰/角色/边界停）；`Fruit.Freeze/Unfreeze/IsFrozen`；`IceBlock.IsFrozenFruit`；`LevelController` 半透明冰壳材质 + 按格冰封/解冻时机 + `CollectFruitAt` 跳过冰封水果；`IceRulesTests` +3、`FrozenFruitTests` 2 例；**219 测试全绿**（EditMode 190 / PlayMode 29） |
| 敌人相互识别不重叠（v9 / v9.1） | 敌人生成时跳过与已有敌人重叠的 `enemySpawns`（校验器同时拦 `enemySpawns` 与地图 `'E'` 重叠）；每步决策把其它敌人占据的格（移动中同时占起点与目标格）当障碍，BFS 追击/冲锋与巡逻都绕开同伴，移动中不叠格；**v9.1 按用户反馈回退「冰墙按敌人视觉格判定」**：冰墙仍按 `EnemyAI.Cell` 占位，不再有 `VisualCell` / `BlockByIce` 挡回逻辑 | [ ] 待运行验证 | `EnemyBrainContext.EnemyCells`/`IsBlockedByEnemy`；`GridPathfinder.FindNextStep` 与 `PatrolRules` 加可选 `blocked`（目标玩家格始终可达）；`EnemyAI.OriginCell/Occupies`；`LevelController` 生成去重、冰射线按 `Cell`、`IsBlockedByActorForFruit` 用 `Occupies`；`LevelValidator` 加 `'E'` 重叠校验；`EnemySeparationTests` 5 + `EnemySeparationPlayModeTests` 2 + 校验 +1；**228 测试全绿**（EditMode 196 / PlayMode 32） |
| 角色死亡状态 + 敌人自然踩过（v10 / v10.1） | 敌人触碰到玩家后玩家进入死亡状态：**压扁成扁盘留在接触位置**（横向摊开、高度压到 0.12），不再移动 / 输入 / 吃水果 / 挡活角色；敌人**不做额外加速或强制迈步**，仍按 Brain 原本节奏自然走过（像顺便踩死），`deathCrushDuration=0.6s` 展示窗口后进入失败结算；多人时任一玩家被踩即判负 | [ ] 待运行验证 | `SO_GameConfig.deathCrushDuration`（校验器拦 `<0.05`）；`PlayerController.IsDead/Die`；`EnemyAI` 玩家目标跳过死者（v10.1 已移除 `BeginCrush`/`IsCrushing`/`LastDirection`）；`LevelController.OnPlayerCaught(victim)` / `FindTouchingEnemy` / `IsDefeatPending`，无参 `OnPlayerCaught()` 保留同步判负入口；`PlayerDeathTests` 3 + `LocalCoopTests` 更新 + 校验 +1；**231 测试全绿**（EditMode 197 / PlayMode 34） |
| 水果按类型分波生成（v11） | 开局**只生成第 1 种水果**（地图 `'F'` / `SO_GameConfig.defaultFruit` 静态红果）；把这一种吃干净后，才生成第 2 种水果（`fruitSpawns` 移动绿果，波次顺序由 `SO_GameConfig.fruits` 表决定，可扩展多种）；计划出生格此时被玩家/敌人/冰占用时自动挪到最近可走空格；**全部波次吃完才过关**，HUD 剩余数从开局就计入后续波次 | [ ] 待运行验证 | `Core/FruitWaveRules`（波次分组 + BFS 最近空格）；`LevelController` 开局只生成第 1 波、`TrySpawnNextFruitWave` 与 `RemainingFruits`；`LevelValidator` 拦 `fruitSpawns` 类型不在 `fruits` 表中；`LevelSolver.SolveWaves` 分阶段求解（报告/回放同步）；`FruitWaveRulesTests` 7 + `FruitWaveSpawnTests` 3 + 校验 +1；一页变更说明 `docs/change-notes-v11.md`；**242 测试全绿**（EditMode 205 / PlayMode 37） |
| 三种新水果步法（v12） | 新增 `FruitBehavior` 三种并配 `FR_Leap` / `FR_Knight` / `FR_IceHop` 资产（已加入 `SO_GameConfig.fruits` 表）：**Leap 跃进一格**＝跨过中间 1 格落到 2 格外（中间可是墙/冰/角色）；**Knight 马走日**＝8 个「2+1」L 形落点（不蹩马腿）；**IceHop 遇冰墙跳跃到冰墙对面**＝掷骰方向紧贴冰墙且对面可落脚时跳过冰墙落 2 格外，否则回退 Roam 走相邻一格；三种都带跳跃弧线，落点须可走且未被其它水果/敌人占据，冰封期间停止移动 | [ ] 待运行验证 | `SO_FruitConfig.FruitBehavior` +3；`Core/FruitRules` 增 `PickLeapCell`/`PickKnightCell`/`PickIceHopCell`/`PickCellForBehavior`；`Fruit` 行为分派与 `_jumpHeight` 弧线、`IsJumping`；`LevelValidator` 对全部非 Static 行为校验移动节奏并拦未知枚举；`LevelController.SpawnFruit` 开放给测试/后续动态生成；`FruitSpecialRulesTests` 11 + `FruitSpecialBehaviorTests` 5 + 校验 +9；**267 测试全绿**（EditMode 225 / PlayMode 42） |
| 30×30 正方形地图 + 8 关（v13） | 8 关全部为 **30×30** 正方形（外圈 `#`、内部 28×28 无内墙），P/Q 居中 `(13,14)/(14,14)`，水果/敌人/冰块重新铺满全图、难度递增；`LV_05`–`LV_08` 按 v11 波次真实摆放 `FR_Leap` / `FR_Knight` / `FR_IceHop`；相机正交 Size 6.5→16、Ground 25×17→40×40 完整入镜；选关界面 8 关 4 列×2 行；求解器分波模型修正（后续波不再重复计入地图 `'F'`），8 关 par 全部「合理」 | [ ] 待运行验证 | `LevelValidator.MaxWidth/MaxHeight` 30；`Boot.unity` 相机/地面；`LevelSelectView` 4 列布局；`LV_01`–`LV_08`（4 新资产 + `.meta`）注册进 `SO_GameConfig.levels`；`LevelSolver.Solve` 增 `includeMapFruits` 与 `SolveWaves` 修正；报告/图表重生成（63→111→125→125→128→139→141→168 步，8/8 可解）；校验 +2、网格 +1、求解器 +1、PlayMode 同步 8 关/30×30；**271 测试全绿**（EditMode 229 / PlayMode 42） |

**定级已冻结（2027-01-02）**：`L4.3` 封顶，后续功能扩展不再逐版重新定级、不再逐版复核尺子。每版只做「不回退自查」：① 测试全绿且数量不减少；② 新增配置/规则有校验与测试；③ 改动关卡或规则后同步重跑求解器报告；④ README 状态与 DEVLOG 有记录。仅当「想冲 L5」「动了 L4 证据链（求解器口径 / 测试体系 / 配置校验）」「对外投递/面试前一次性复核」时，才重新评估档位。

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
| 2026-12-31 | **L4.1 达标** | 用户菜单实测输出与批处理一致（26 步 / 321 状态 / 2ms） | 进入 L4.2：多关卡 + 自动回放对照 + 报告图表 |
| 2026-12-31 | L4.2 待验证 | 4 关；回放测试实测=理论；报告+SVG；两轮模拟调整（par 收紧、关卡补果）；77 测试全绿 | 用户看一眼报告/测试全绿即达标 |
| 2026-12-31 | **L4.2 达标** | 用户确认 77 测试全绿（Console 的 1 红 2 黄为测试预期日志，已核查说明） | 进入 L4.3：技术复盘 + 第二佐证 + 3 层追问 |
| 2026-12-31 | L4.3 待验证 | `tech-review.md` + `perf-benchmark.md` + `GridPathfinder` 抽出；82 测试全绿（EditMode 75 / PlayMode 7） | 用户过目复盘 / 试答 3 层追问 |
| 2026-12-31 | **L4.3 已交付 · 进入功能扩展** | 复盘/基准/寻路测试交付并推送；用户随后转入功能扩展（未单独反馈 L4.3 自测） | 功能扩展 v1：选关 + 多关推进（不改变 L1–L4 评级；朝 L5.1 产品化外壳累积） |
| 2026-12-31 | 功能扩展 v1 待运行验证 | 状态机加 `LevelSelect`、进度规则 `ProgressRules`、存档 v2 + v1 迁移、选关界面、HUD 关卡名、结算「下一关/全部通关」；**111 测试全绿**（EditMode 99 / PlayMode 12） | 用户 Play 走一遍 选关→过关→下一关→存档重进 |
| 2026-12-31 | **功能扩展 v1 用户实测可行** | 用户反馈「可行，打不过第四关」→ 选关、过关推进、解锁均正常 | 进入功能扩展 v2 |
| 2026-12-31 | 功能扩展 v2 待运行验证 | 4 关放大且无内部墙；冰块实体 + 空格破冰/造冰（`IceRules` 7 例、PlayMode 冰块测试 3 例）；求解器复算 15→21→30→34 步、par 改 18/25/35/40；**122 测试全绿**（EditMode 107 / PlayMode 15） | 用户在 Unity 里试玩：空格造冰墙挡敌人、贴冰按空格破冰、大地图观感 |
| 2026-12-31 | 功能扩展 v3 待运行验证 | 敌人封路改原地左右/上下巡逻（`PatrolRules` 9 例）、空格破冰改破坏面前整路连续冰（`IceRules` 更新 10 例、PlayMode 同步）；**134 测试全绿**（EditMode 119 / PlayMode 15） | 用户试玩：冰墙封路看敌人巡逻、破冰后恢复追击、空格破整排冰 |
| 2026-12-31 | 功能扩展 v4 待运行验证 | 多敌人类型：`SO_EnemyConfig` 资产 + `IEnemyBrain` 三个实现 + 关卡 `enemySpawns` + 校验扩展；`EnemyBrainTests` 11 例、`EnemyAiTypesTests` 2 例、校验器 +11 例；**158 测试全绿**（EditMode 141 / PlayMode 17） | 用户 Play：第 1 关识别范围追击者/巡逻者颜色与行为、第 2 关哨兵看见玩家冲锋、配置面板可调 |
| 2027-01-01 | 功能扩展 v5 待运行验证 | 哨兵四向视野 + 2 格快速冲锋 + 2.5s 冷却（`SentryBrain` 重写、`IEnemyBrain` 支持节奏改写/Tick、`EnemyAI` 接入）；冰墙生成/破坏从玩家向外逐格 0.1s（`IceBlock` 延迟弹出/收缩消失）；**160 测试全绿**（EditMode 142 / PlayMode 18） | 用户 Play：四向被哨兵看见→快速冲 2 格→冷却→可再冲；造/破冰墙逐格动画 |
| 2027-01-01 | 功能扩展 v5.1 修正（用户反馈） | 哨兵冲锋结束后改为**沿冲锋方向继续巡逻**（记录最后一步冲锋方向 → 巡逻轴/朝向同步），不再掉头回原巡逻方向；补横向/纵向回归测试；**161 测试全绿**（EditMode 143 / PlayMode 18） | 用户 Play 复验：站哨兵身后被冲一下，它应继续朝那边巡过去 |
| 2027-01-01 | 功能扩展 v6 待运行验证 | 水果配置化 `SO_FruitConfig`（静态 / 随机四向移动，1 秒一格可配）；`FR_Static` / `FR_Moving` 资产；`FruitRules` 纯逻辑 + `Fruit` 可移动实体；`LV_02/03/04` 加移动水果并重算 par 18/27/44/51；**183 测试全绿**（EditMode 163 / PlayMode 20） | 用户 Play：看到绿色水果每秒随机走一格、被撞到（或你走到它脸上）能吃到；改 `FR_Moving.moveInterval` 生效 |
| 2027-01-01 | 功能扩展 v7 待运行验证 | 输入命令化（`IInputSource` / `PlayerInputCommand` / 键位表）+ 逻辑固定 tick（`LogicClock` 60Hz）+ 本地同屏双人（玩家槽位、`'Q'` 出生点、独立冰冷却、互挡）；敌人多目标（追最近 / 看见谁冲谁）；`LogicClockTests` 5 + `InputCommandTests` 7 + `LocalCoopTests` 7 + 校验/网格/Brain 新增；**214 测试全绿**（EditMode 187 / PlayMode 27） | 用户 Play：主菜单进双人同屏，P1（WASD+空格）与 P2（方向键+右 Shift）各自操作；暂停/重来保持双人；改键位表生效 |
| 2027-01-01 | 功能扩展 v8.1 待运行验证 | 冰墙射线碰到水果 → 覆盖水果格并冻结水果（半透明冰壳、不可吃 / 移动水果停走、旋转浮动停），**随后继续向前生成到墙/冰/角色/边界**；破冰解冻并恢复可收集 / 游走；`IceRulesTests` +3、`FrozenFruitTests` 2；**219 测试全绿**（EditMode 190 / PlayMode 29） | 用户 Play：朝水果按空格看到水果被半透明冰块冻住、冰墙继续延伸到前方障碍、走过去吃不到；再破冰后水果恢复并能吃到 / 绿果继续游走 |
| 2027-01-01 | 功能扩展 v9 / v9.1 待运行验证 | 敌人互相识别不重叠（生成去重 + 决策绕开同伴 + 移动中占起点与目标格）；v9.1 回退冰墙按视觉格判定（冰墙仍按 `Cell` 占位）；`EnemySeparationTests` 5 + `EnemySeparationPlayModeTests` 2 + 校验 +1；**228 测试全绿**（EditMode 196 / PlayMode 32） | 用户 Play：多敌人关卡看它们绕开彼此不叠在一起；敌人移动瞬间造冰按旧规则停在敌人预定格前 |
| 2027-01-02 | 功能扩展 v10.1 待运行验证 | 承接 v10 死亡扁盘；删除碾压加速的两步（`BeginCrush`/`ChooseCrushDirection`），敌人按 Brain 原本节奏自然走过、不额外加速；`PlayerDeathTests` 第 2 例改为校验相邻起步间隔 ≥ 常规 `stepInterval`；**231 测试全绿**（EditMode 197 / PlayMode 34） | 用户 Play：故意被敌人碰到，看到角色被压扁成扁盘留在原地、敌人按正常速度顺便走过，随后弹失败结算；按 R 重来恢复原状 |
| 2027-01-02 | 功能扩展 v11 待运行验证 | 水果按类型分波生成：开局只有静态红果（`FR_Static`），吃干净后生成移动绿果（`FR_Moving`），出生格被占自动挪最近空格；HUD 剩余数含后续波次；`LevelSolver.SolveWaves` 分波求解；一页变更说明 `docs/change-notes-v11.md`；`FruitWaveRulesTests` 7 + `FruitWaveSpawnTests` 3 + 校验 +1；**242 测试全绿**（EditMode 205 / PlayMode 37） | 用户 Play：第 2 关开局只见红果，吃完全部红果后绿果凭空出现并开始游走；吃光绿果才过关；把出生格用冰封住时绿果应挪到旁边出现 |
| 2027-01-02 | 功能扩展 v12 待运行验证 | 新增三种水果步法（跃进一格 / 马走日 / 遇冰墙跳到冰墙对面）+ 三个 `FR_*.asset` 注册进 `config.fruits` 表；纯逻辑选落点 + 跳跃弧线表现 + 全行为节奏校验；现有关卡摆放未改；`FruitSpecialRulesTests` 11 + `FruitSpecialBehaviorTests` 5 + 校验 +9；**267 测试全绿**（EditMode 225 / PlayMode 42） | 用户 Play：把 `FR_Leap`/`FR_Knight`/`FR_IceHop` 摆进关卡 `fruitSpawns` 或改 `defaultFruit` 后试玩，观察 2 格跃进 / 马走日 / 跃过冰墙 |
| 2027-01-02 | 功能扩展 v13 待运行验证 | 8 关全改 30×30 正方形并重排铺满全图，新增 `LV_05`–`LV_08` 注册进 `levels`；相机 Size 16 / Ground 40×40 看全图，选关 8 关 4 列；`LevelValidator` 上限 30；修正 `LevelSolver.SolveWaves` 分波重复计入地图 `'F'` 的 bug；报告/图表重算 8/8 可解且 par 全合理；**271 测试全绿**（EditMode 229 / PlayMode 42） | 用户 Play：选关界面 8 关 4×2 布局、第 1 关居中 P/Q 与 30×30 全图视野；逐关吃光前波后生成后波，第 5–8 关可见橙/紫/青果按步法移动 |
| 2027-01-02 | **定级冻结于 L4.3**（不再逐版定级） | 用户明确不追求 L5、停止逐版复核；功能扩展 v1–v13 未回退任何 L1–L4 硬指标（测试 82→271，配置/校验/状态机/事件总线/求解器报告均在） | 后续只按上方「不回退自查」维护；唯一欠账：`docs/reports/perf-benchmark.md` 仍为 13×9 四关旧数据，下次开 Unity 时重跑 `PerfBenchmark.RunBenchmark` 即可 |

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

`Window > General > Test Runner` → EditMode / PlayMode → `Run All`（现有 271 个用例全部通过，详见第 7 节；命令行跑法也在第 7 节）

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
      Core/                 # GameStateMachine、GameEventBus、GameEvents、ProgressRules、ScoreRules、LevelSolver、GridPathfinder、FruitRules、FruitWaveRules
      Config/               # SO_GameConfig、SO_LevelConfig、LevelValidator
      Gameplay/             # LevelGrid、PlayerController、IceBlock、Fruit、EnemyAI、LevelController
      UI/                   # MainMenuView、LevelSelectView、HudView、PauseView、ResultView、ErrorView、UiKit
      Save/                 # SaveService、SaveData
    Config/                 # *.asset 配置资产（关卡表、全局数值）；Assets/_Project/Config/（非 Scripts）
    Prefabs/                # PF_ 前缀
    Art/                    # 占位图形（T_ / M_ 前缀），后续可整体替换
    Settings/               # URP / Input 资产
    Tests/
      EditMode/
      PlayMode/
docs/
  ROADMAP.md                # 分级制作路线与验收清单
  change-notes-v11.md       # v11 一页变更说明（团队同步模板）
  reports/                  # L4 验证报告与图表
DEVLOG.md                   # 开发日志（按迭代追加）
```

**命名规范**：脚本/类 `PascalCase`；资源前缀 `PF_`(Prefab) `SO_`(ScriptableObject) `SC_`(Scene) `T_`(Texture) `M_`(Material) `UI_`(UI 元素) `LV_`(关卡配置)；事件 `OnXxx`；私有字段 `_camelCase`。

**当前实际情况**（2027-01-01）：
- `Assets/_Project/Scenes/Boot.unity`（Build Settings 唯一场景）：`Main Camera`（正交，Euler X=60°，**Size 16**，实色背景，完整收入 30×30 棋盘）；`Ground`（Plane **40×40** 单位，`M_Ground` 材质）；`Directional Light`、`Global Volume`、`Game`（挂 `LevelController`，运行时按关卡地图生成棋盘与实体）
- `Assets/_Project/Scripts/Gameplay/`：`LevelGrid`（纯 C# 地图解析/坐标换算/可通行判断 + **动态冰层** `SetIce/IsIce/IsWall`，玩家、敌人、寻路共用；v7 解析 `'Q'` 第二出生点 → `PlayerStarts`）、`LevelController`（校验配置 → 按 `SO_LevelConfig.grid` 生成地板/墙 → 生成玩家槽位（1 或 2 人，`'P'`/`'Q'`）与水果/敌人/冰块实体 → **固定 tick 主循环 `RunTick`**：推进各实体逻辑 → 轮询每个玩家槽位的输入源得到 `PlayerInputCommand` → 应用命令（冰技能 / 移动）→ 抓人判定 → **冰技能 `UseIceAction`** → 流程交由 `GameStateMachine`，对外只发事件、只订阅请求，不引用界面）、`PlayerController`（**v7：玩家槽位 `PlayerIndex` + 只消费输入命令**（`ConsumeCommand` / `AdvanceTick`）+ 面向 `Facing` + 自己的冰冷却；不再直接读键盘；`Update` 只做位置插值；**v10 新增 `IsDead`/`Die`：被碰到后压扁成扁盘留在原地、停止移动/输入/占位**）、`Fruit`（**v6 配置驱动可移动水果**；**v7 起 `AdvanceTick` 由 tick 推进计时/移动，`Update` 只做旋转/浮动/位置插值**；**v8 起 `Freeze/Unfreeze/IsFrozen` 支持冰封：停计时/补间/动画且不可收集；v12 按 `FruitBehavior` 分派 Leap/Knight/IceHop 步法并加跳跃弧线 `IsJumping`**）、`EnemyAI`（**v4 起是纯外壳；v7 改为 `AdvanceTick(dt)` 由 tick 驱动、上下文带全部存活玩家格子；v9 上下文再带其它敌人占位格，敌人之间互相识别不重叠**：按 `SO_EnemyConfig` 的节奏走格、每步委托 `IEnemyBrain`、到达后通知抓人、状态变化打 `[Enemy] 类型：状态` 日志；**v9 新增 `OriginCell`/`Occupies`（v9.1 已回退 `VisualCell`/`BlockByIce`，冰墙仍按 `Cell` 占位）；v10 起玩家目标跳过死者，v10.1 删除碾压加速逻辑，敌人保持 Brain 原本节奏**）、`IceBlock`（**冰块实体**：地图 'B' 与玩家造冰墙共用；生成支持 `AppearDelay` 延迟弹出，破坏走 `BeginDisappear(delay)` 延迟收缩后自毁——从玩家位置逐格 0.1s 一块；**v8 加 `IsFrozenFruit` 标记冰封水果的半透明冰壳**）
- `Assets/_Project/Scripts/Core/`：`LogicClock`（**v7 固定步长逻辑时钟**：渲染帧时间 → 固定 60Hz tick，单帧最多补 8 步）、`FruitRules`（**水果选落点纯逻辑**：v6 `PickNextCell` 四向随机选格 v12 扩展 `PickLeapCell` 跨一格落两格外 / `PickKnightCell` 马走日 8 向 / `PickIceHopCell` 遇冰墙跳到对面 / `PickCellForBehavior` 行为分派）、`FruitWaveRules`（**v11 水果波次纯逻辑**：按 `SO_GameConfig.fruits` 表顺序把地图 `'F'` 与 `fruitSpawns` 分组，BFS 找最近可走空格避让占位）、`GameEvents`（强类型事件结构 + `GameState`（含 `LevelSelect`）/ `GameRequestType`（含 `StartLevel` / `NextLevel` / `BackToLevelSelect`））、`GameEventBus`（订阅/发布 + 最近 50 条事件流水，`DumpRecentTrace`）、`GameStateMachine`（状态白名单迁移）、`ScoreRules`（得分纯函数，便于单测）、`ProgressRules`（多关推进纯函数：解锁 / 每关最高分 / 过关记账）、`IceRules`（**空格冰技能纯逻辑**：贴紧冰 → Break 破坏面前一整路连续冰；否则 Build 一条冰墙到墙/冰/玩家或敌人前，**水果不挡路，经过水果格时一并生成冰墙把水果冻住并继续向前（v8.1）**）、`PatrolRules`（**敌人巡逻纯逻辑**：左右优先→上下，遇堵掉头/换轴/停下；**v9 可选 `blocked` 绕开其它敌人**）、`Core/AI/`（**多敌人决策**：`IEnemyBrain`（含 `Tick` 冷却与 `StepIntervalOverride/MoveDurationOverride` 节奏改写）+ `ChaserBrain` 范围追击（v7 追最近玩家）/ `PatrollerBrain` 纯巡逻 / `SentryBrain` 巡逻+**四向看见玩家 → 2 格快速冲锋 → 技能冷却**（v7 看见谁冲谁、锁定目标）+ `EnemyBrainFactory`；`EnemyBrainContext` v7 新增 `PlayerCells`、**v9 新增 `EnemyCells`/`IsBlockedByEnemy`**）、`LevelSolver`（L4 关卡可解性 BFS 求解器：最少步数 / 状态数 / 耗时 / 路线；**v11 增 `SolveWaves` 按水果波次分阶段求解，报告与回放均使用**）、`GridPathfinder`（L4.3 从 EnemyAI 抽出的 BFS 寻路，供敌人与性能基准共用；**v9 可选 `blocked` 绕开同伴，玩家终点格始终可达**）
- `Assets/_Project/Scripts/Input/`（**v7 输入抽象**：`IInputSource` / `KeyboardInputSource` / `PlayerKeyMap` / `PlayerInputCommand`）
- `Assets/_Project/Editor/`：`LevelSolverMenu`（菜单 `Tools > Bad Ice-Cream > 关卡可解性校验` / `生成关卡可解性报告`；批处理 `BadIceCream.EditorTools.LevelSolverMenu.GenerateReport` / `RunAllLevels`）、`PerfBenchmark`（菜单 `性能基准（求解器 + 敌人寻路）`；批处理 `BadIceCream.EditorTools.PerfBenchmark.RunBenchmark`；写 `docs/reports/perf-benchmark.md`）
- `Assets/_Project/Scripts/Save/`：`SaveData`（v2：version / bestScore / clearCount / highestUnlocked / levelBestScores）、`SaveService`（`persistentDataPath/save.json` 读写；v1→v2 自动迁移；无法识别的版本/损坏文件回退默认值并打 Warning；`OverridePath` 供测试）
- 程序集：`Scripts/Game.Runtime.asmdef`、`Tests/EditMode/Game.Tests.EditMode.asmdef`、`Tests/PlayMode/Game.Tests.PlayMode.asmdef`
- `Assets/_Project/Tests/`：`EditMode/` 18 个测试类 229 例（数值 / 校验（含敌人与水果配置、摆放、**键位表与 Q、`enemySpawns` 与地图 `'E'` 重叠、deathCrushDuration**）/ 状态机 / 事件总线 / 网格（含动态冰层、**Q 解析**）/ 存档 / 关卡求解 / 敌人寻路 / 多关推进 / 冰技能规则（含**水果不挡路、玩家/敌人仍挡路**）/ 敌人巡逻 / 敌人 Brain（含**多玩家目标**）/ **敌人相互识别 `EnemySeparationTests` 5 例** / 水果移动规则 / **三种新水果步法 `FruitSpecialRulesTests` 11 例** / **v13 30×30 边界与坐标对称、分波求解不重复计入地图 `'F'`** / **逻辑时钟 `LogicClockTests`** / **输入命令 `InputCommandTests`**），`PlayMode/` 11 个测试类 42 例（`BootFlowTests` 10 例；`SolverReplayTests` 2 例；`IceMechanicTests` 4 例；`EnemyAiTypesTests` 2 例；`FruitBehaviorTests` 2 例；**`LocalCoopTests` 7 例：双人槽位生成（P/Q + 键位表）/ 输入源隔离各自移动 / 冰键命令只触发该玩家且独立冷却 / 玩家互挡与冰射线停在玩家前 / 任一玩家被碾死变扁盘 + P2 可吃水果 / 重来保持双人会话**；**`FrozenFruitTests` 2 例：冰墙碰到水果冻住且继续向前生成、破冰解冻可收集 / 移动水果冰封期间停止游走、解冻后恢复**；**`EnemySeparationPlayModeTests` 2 例：4 关初始敌人不重叠 / 第 4 关 4 敌人跑 400 tick 不叠格**；**`PlayerDeathTests` 3 例：触碰后压扁成扁盘留在原地且展示窗口后结算 / 敌人按自然节奏走过（相邻起步间隔 ≥ 常规 `stepInterval`，无额外加速）/ 死者不再移动、挡玩家或挡冰墙**；**`FruitWaveSpawnTests` 3 例：第 2 关开局只有第 1 波静态水果、第 1 波吃干净才生成第 2 波移动水果且全清才过关 / 第 2 波出生格被冰占用时挪最近空格 / 第 1 关单波行为不变**；**`FruitSpecialBehaviorTests` 5 例：Leap 每次沿单轴落 2 格外且带跳跃弧线 / Knight 只落 8 个 L 形偏移 / IceHop 四面冰笼下必跃过冰墙落到对面 / 新水果冰封停走解冻恢复 / 三个新配置资产在 fruits 表中且第 1 关仍单波**）
- `docs/`：`ROADMAP.md`、`tech-review.md`（L4 一页技术复盘 + 3 层追问速答）、`reports/level-solvability.md`、`reports/level-curve.svg`、`reports/perf-benchmark.md`、`media/demo-60s.mp4`
- `Assets/_Project/Scripts/UI/`：`UiKit`（统一配色/字号/锚点 + 文本、按钮、卡片工厂）、`UIRoot`（建 Canvas/EventSystem、持有五个视图、**订阅事件切界面、把按钮点击翻成 `GameRequestEvent`**，不认识 `LevelController`）、`MainMenuView`（单人游戏 / 双人同屏 / 退出 / 历史最高分+通关进度 / P1·P2 键位提示）、`LevelSelectView`（选关：已解锁可点、未解锁灰显、显示每关最高分与已通关数）、`HudView`（顶部条：剩余水果 / 关卡名与进度 / 得分 / 暂停按钮）、`PauseView`（继续/重新开始/返回主菜单）、`ResultView`（过关/被抓住/全部通关标题 + 得分/本关最高分 + 下一关/重来/选择关卡/返回主菜单）、`ErrorView`（配置校验失败面板）
- `Assets/_Project/Scripts/Config/`：`SO_GameConfig`（全局数值 + **`playerKeyMaps` 本地多玩家键位表** + 关卡表 + 敌人类型表/默认敌人 + 水果类型表/默认水果）、`SO_LevelConfig`（单关字符地图 + `parSteps` + `enemySpawns` + **`fruitSpawns` 额外水果摆放**）、`SO_EnemyConfig`、**`SO_FruitConfig`**（水果类型：行为/移动节奏/颜色/大小）、`LevelValidator`（校验数值、敌人/水果类型表、关卡地图、两种 spawns 坐标与重叠）
- `Assets/_Project/Config/`：`SO_GameConfig.asset`（含 `playerKeyMaps`：P1 WASD+空格 / P2 方向键+右 Shift）、`LV_01.asset` ~ `LV_08.asset`（**8 关，全部 30×30**，均含 `'Q'` 第二出生点在 P 右侧 `(13,14)/(14,14)`）、`EN_Chaser/EN_Patroller/EN_Sentry.asset`（三种敌人）、**`FR_Static/FR_Moving/FR_Leap/FR_Knight/FR_IceHop.asset`**（五种水果；改数值/关卡/敌人/水果只改这里）
- 尚未创建：Prefabs（占位实体仍由代码生成）；`Assets/Scenes/SampleScene.unity` 为模板遗留，未加入构建

---

## 5. 架构设计（L3.2 已落地）

### 5.1 流程状态机（`GameStateMachine`）

状态：`Boot / MainMenu / LevelSelect / Playing / Paused / Result / Error`。**只允许白名单内的迁移**，非法迁移（如 暂停中再暂停、结算后再操作、主菜单绕过选关直接开局）返回 `false` 并记一条警告，不会把状态搞乱。

```mermaid
stateDiagram-v2
    [*] --> Boot
    Boot --> MainMenu: 配置校验通过
    Boot --> Error: 校验失败（错误面板）
    Boot --> LevelSelect: 回选关（重载场景，功能扩展）
    Boot --> Playing: 重开 / 下一关 / 选关开局（重载场景后直接开局）
    MainMenu --> LevelSelect: 开始游戏（请求）
    LevelSelect --> Playing: 点已解锁的关卡（StartLevel）
    Playing --> Paused: Esc / 暂停按钮
    Paused --> Playing: 继续 / Esc
    Playing --> Result: 水果清空 / 被敌人抓到
    Result --> [*]: 下一关 / 重来 / 回选关 / 回主菜单 = 重载场景 → 新 Boot
    Error --> [*]
```

### 5.2 模块与数据流

```mermaid
flowchart LR
    subgraph 输入与表现层
        In["键盘（P1 / P2 键位表）"]
        Src["IInputSource × 玩家槽位"]
        UI[UIRoot + 5 个 View（含选关）]
    end
    subgraph 流程与逻辑层
        LC[LevelController（固定 tick）]
        SM[GameStateMachine]
        PL["PlayerController[0..N]"]
        EN[EnemyAI（多目标）]
    end
    subgraph 数据层
        Cfg[SO_GameConfig / SO_LevelConfig]
    end
    EB[(GameEventBus)]

    In --> Src
    Src -- "PlayerInputCommand（tick / 玩家号 / 方向 / 冰键）" --> LC
    LC -- "每 tick 路由到对应玩家" --> PL
    In -- "Esc / R（发请求）" --> EB
    PL -- "OnPlayerEnteredCell" --> LC
    EN -- "OnEnemyEnteredCell" --> LC
    LC -- 白名单迁移 --> SM
    LC -- "发布 StateChanged / LevelStarted / LevelProgress / ScoreChanged / FruitCountChanged / LevelFinished / ConfigValidationFailed" --> EB
    EB --> UI
    UI -- "发布 GameRequestEvent（开始/选关/暂停/继续/下一关/重来/回选关/回主菜单/退出）" --> EB
    EB -- "订阅 Request" --> LC
    Cfg --> LC
    Cfg --> PL
    Cfg --> EN
```

**分工原则**

- `LevelController` 是唯一改战斗数据（剩余水果、得分、状态）的地方；`Time.timeScale` 与玩家输入开关由它的 `ApplyStateSideEffects()` 统一管
- 界面（`UIRoot` + 5 个 View）**不认识 `LevelController`、不读战斗数据**：按钮只发 `GameRequestEvent`；显示全靠订阅事件——`GameStateChangedEvent` 切界面，`LevelStartedEvent` 设 HUD 关卡名，`LevelProgressEvent` 刷新选关与主菜单进度，`ScoreChangedEvent` / `FruitCountChangedEvent` 刷 HUD，`LevelFinishedEvent` 弹结算，`ConfigValidationFailedEvent` 弹错误面板
- 事件总线是**实例**（不 static，随场景销毁），事件是强类型 `struct`；每次 `Publish` 记一条流水（时间 + 事件名 + 载荷 + `[CallerMemberName]` 发布方法名），保留最近 50 条；**按 `F1` 打印最近 20 条** → 回答“事件总线怎么定位谁发的事件”
- 订阅方在 `OnDestroy` 退订（`UIRoot`、`LevelController` 都已做），重载场景后不会重复触发
- **v7 输入分工**：`PlayerController` 只消费 `PlayerInputCommand`、不认识设备；`IInputSource` 才是设备/网络边界——本地是 `KeyboardInputSource`，将来联网只需把某个槽位换成 `NetworkInputSource`（`LevelController.SetInputSource` 就是注入点）

### 5.3 关键设计取舍（面试用）

| 问题 | 选择 | 理由 | 代价 |
| --- | --- | --- | --- |
| 单场景 vs 多场景 | 单 `Boot` 场景 + 状态机 + 代码构建的 UI 视图 | 切状态零加载、状态集中可控 | 界面显隐与生命周期要自己管，不能在 Scene 里拖控件 |
| 配置用 SO 还是 CSV/JSON | `ScriptableObject` | 类型安全、Inspector 直接改、无需写解析器、带 `LevelValidator` 校验 | 不能热更；批量编辑多了再补 CSV 导入层 |
| 重来 / 下一关 / 回选关 / 回主菜单 为什么重载场景 | `SceneManager.LoadScene` + 静态意图（`s_pendingLevelIndex` / `s_initialState`） | 所有状态彻底重置，不用处理残留订阅 / 计时 / 实体；选关界面点「当前已加载的关卡」则不重载直接开局 | 切关有一次加载停顿（几十 ms）；后续可改成原地重建棋盘 |
| 敌人寻路（现状） | 每个敌人每次步进各跑一次 BFS（现为 30×30 网格） | 实现最简单、必然绕开墙与冰 | 敌人多时重复计算；v13 放大地图后需重跑性能基准确认占比 |
| 事件总线是否难调试 | 保留总线 + 强类型事件 + 流水日志（F1）+ CallerMemberName 来源 | 解耦收益大于调试成本 | 订阅/退订必须成对；事件多了要克制，避免“到处都在发事件” |
| 输入分离（本地同屏 / 将来联机） | 玩家槽位 + `IInputSource` + `PlayerInputCommand`（纯数据，带玩家号与 tick） | 本地键盘与网络收包是同一接口的两种实现：规则层不认识设备；命令带玩家号/tick，天然可序列化 | 多一层抽象，比直接读键多几个文件；但把「以后接联机」从重写变成换实现 |
| 逻辑时间 | 固定 tick（`LogicClock` 60Hz）+ 渲染帧只做插值 | 规则与帧率/机器无关、可回放、能与服务器 tick 对齐；卡顿有 8 tick/帧上限防雪崩 | 移动/步进按 tick 量化（约 ±8ms）；逻辑与表现必须分开写（`AdvanceTick` / `Update`） |
| 玩家互挡（v7） | `TryStep` 查另一名玩家、冰射线停在另一玩家前、玩家间不算抓 | 避免两人叠在同一格导致抓人/占位/吃果判定歧义 | 双人同屏走位要绕队友；`IceRules` 的「被占格」现在含全部玩家 |

---

## 6. 配置表说明

### 6.1 `SO_GameConfig`（全局数值）

资产：`Assets/_Project/Config/SO_GameConfig.asset`，由 Boot 场景 `Game` 对象的 `LevelController.config` 引用。改数值只需在 Inspector 里改，不用动代码。

| 字段 | 含义 | 当前值 | 校验规则 |
| --- | --- | --- | --- |
| `playerMoveSecondsPerCell` | 玩家每格移动耗时（秒） | 0.12 | > 0 |
| `playerKeyMaps` | 本地多玩家键位表 `PlayerKeyMap[]`（下标 0 = P1，1 = P2；方向 4 键 + 冰键） | P1：WASD + Space；P2：方向键 + RightShift | 非空、元素非空、键不能是 None、同一玩家内不重复、不同玩家之间不共用 |
| `enemyStepInterval` | 敌人每步间隔（秒）**全局默认**（敌人资产填 0 时使用） | 0.45 | > 0 |
| `enemyMoveDuration` | 敌人走一格耗时（秒）**全局默认**（敌人资产填 0 时使用） | 0.22 | > 0 且 ≤ `enemyStepInterval` |
| `enemies` | 敌人类型表 `SO_EnemyConfig[]` | `[EN_Chaser, EN_Patroller, EN_Sentry]` | 非空、元素非空、`enemyId` 不重复、节奏/范围/缩放参数合法 |
| `defaultEnemy` | 地图字符 `'E'` 使用的默认敌人类型 | `EN_Chaser` | 非空且必须是 `enemies` 表里的一项 |
| `fruits` | 水果类型表 `SO_FruitConfig[]`（顺序即 v11 波次顺序） | `[FR_Static, FR_Moving, FR_Leap, FR_Knight, FR_IceHop]` | 非空、元素非空、`fruitId` 不重复、节奏/缩放参数合法、行为枚举合法 |
| `defaultFruit` | 地图字符 `'F'` 使用的默认水果类型 | `FR_Static` | 非空且必须是 `fruits` 表里的一项 |
| `scorePerFruit` | 每吃 1 个水果得分 | 100 | ≥ 0 |
| `clearBonus` | 过关奖励分 | 200 | ≥ 0 |
| `iceActionCooldown` | 空格破冰/造冰的最短间隔（秒） | 0.2 | ≥ 0 |
| `levels` | 关卡资产数组 `SO_LevelConfig[]` | `[LV_01 … LV_08]`（8 关） | 至少 1 个、元素非空、`levelId` 不重复 |

### 6.2 `SO_LevelConfig`（关卡）

资产：`Assets/_Project/Config/LV_01.asset` 等。字段：`levelId`（唯一 ID，报错定位用）、`displayName`、`grid`（字符地图）、`parSteps`（L4 可解性验证用，0 = 未设定）、**`enemySpawns`**（`EnemySpawn[]`：`enemy` 敌人类型资产 + `x` 列 / `y` 行，0 起；在指定空格额外摆放任意类型敌人，可与 `'E'` 默认敌人混放）、**`fruitSpawns`**（`FruitSpawn[]`：`fruit` 水果类型资产 + `x` / `y`；在空格额外摆放指定类型水果，如移动水果，可与 `'F'` 默认水果混放）。

`grid` 每个字符是一格：

| 字符 | 含义 |
| --- | --- |
| `.` | 空地 |
| `#` | 不可破坏冰墙 |
| `B` | 初始冰块：生成 `IceBlock` 实体，**可被空格破坏**；阻挡玩家与敌人寻路 |
| `F` | 默认水果出生点：使用 `SO_GameConfig.defaultFruit`（当前是静态水果 `FR_Static`） |
| `P` | 1 号玩家出生点（每关恰好 1 个） |
| `Q` | 2 号玩家出生点（本地双人 / 将来联机的槽位 1；每关 0 或 1 个，当前 8 关都在 P 右侧放 1 个，P/Q 居中 `(13,14)/(14,14)`） |
| `E` | 默认敌人出生点（至少 1 个）：使用 `SO_GameConfig.defaultEnemy`（当前是范围追击者 `EN_Chaser`） |

> 冰封水果自 v8 起由**冰墙射线碰到水果动态产生**（没有 `I` 地图字符，写进地图会被校验器当非法字符拦下）。`Q` 自 v7 起已支持。
> 功能扩展 v2 起关卡不再放内部墙 `#`（最外圈仍是 `#` 边界）；`LevelValidator` 仍允许内部墙，只是当前关卡不使用。

### 6.3 `SO_EnemyConfig`（敌人类型，功能扩展 v4）

资产：`Assets/_Project/Config/EN_Chaser.asset` 等。字段：`enemyId`（唯一）、`displayName`、`behavior`（`RangeChaser` / `Patroller` / `Sentry`）、`stepInterval`（0 = 全局默认）、`moveDuration`（0 = 全局默认）、`aggroRange`（RangeChaser：与玩家曼哈顿距离 ≤ 此值才追，0 = 不限）、`viewRange`（Sentry：**前后左右**直视距离，0 = 不限）、`chargeCells`（哨兵一次冲锋格数，默认 2）、`chargeStepDuration`（冲锋每格补间/间隔秒，默认 0.08）、`chargeCooldown`（冲锋后技能冷却秒，默认 2.5）、`color` / `scale`（占位外观）。

| 资产 | 行为 | 节奏 step/move | 参数 | 外观 | 关卡摆放 |
| --- | --- | --- | --- | --- | --- |
| `EN_Chaser` | RangeChaser 范围追击 | 0.45 / 0.22 | aggroRange 6 | 紫 · 1.0 | 8 关地图 `'E'`（默认敌人） |
| `EN_Patroller` | Patroller 纯巡逻 | 0.60 / 0.25 | — | 橙 · 0.95 | `LV_01 (6,22)`、`LV_03 (23,22)`、`LV_05 (21,21)`、`LV_06 (14,15)`、`LV_08 (10,14)` |
| `EN_Sentry` | Sentry 巡逻+四向看见冲锋 | 0.50 / 0.20 | viewRange 7 · chargeCells 2 · chargeStep 0.08s · cooldown 2.5s | 红 · 1.08 | `LV_02 (14,10)`、`LV_03 (7,8)`、`LV_04 (8,22)`、`LV_06 (22,22)`、`LV_07 (14,20)`、`LV_08 (20,14)` |

### 6.4 `SO_FruitConfig`（水果类型，功能扩展 v6）

资产：`Assets/_Project/Config/FR_Static.asset`、`FR_Moving.asset`、`FR_Leap.asset`、`FR_Knight.asset`、`FR_IceHop.asset`。字段：`fruitId`（唯一）、`displayName`、`behavior`（`Static` 原地不动 / `Roam` 四向走一格 / `Leap` 跃进一格 / `Knight` 马走日 / `IceHop` 遇冰墙跳到对面）、`moveInterval`（每隔多少秒动一次；非 `Static` 必须 > 0；当前 1.0 = 一秒一格）、`moveDuration`（每步补间秒，默认 0.2；须 ≤ `moveInterval`）、`color` / `scale`（占位外观）。

| 资产 | 行为 | 节奏 | 外观 | 关卡摆放 |
| --- | --- | --- | --- | --- |
| `FR_Static` | Static 原地不动 | — | 红 · 1.0x | 8 关地图 `'F'`（默认水果，第 1 波） |
| `FR_Moving` | Roam 随机四向移动 | moveInterval 1.0s · moveDuration 0.2s | 绿 · 0.95x | `LV_02 (15,25)`、`LV_03 (26,14)`、`LV_04 (26,14)`、`LV_06 (4,14)`、`LV_08 (25,14)`（`fruitSpawns`） |
| `FR_Leap` | Leap 跃进一格（跨过中间 1 格落 2 格外） | 1.0s / 0.2s | 橙 · 1.0x | `LV_05 (27,14)`、`LV_07 (26,14)`、`LV_08 (8,14)` |
| `FR_Knight` | Knight 马走日（8 个「2+1」L 形落点） | 1.0s / 0.2s | 紫 · 1.0x | `LV_06 (26,14)`、`LV_08 (14,8)` |
| `FR_IceHop` | IceHop 遇冰墙跳到对面（否则 Roam） | 1.0s / 0.2s | 青 · 1.0x | `LV_07 (14,10)`、`LV_08 (14,21)` |

**移动规则（`FruitRules`）**：每 `moveInterval` 秒掷一次骰，按行为分派选落点——
- `Roam`（`PickNextCell`）：从 上→下→左→右 的 roll 号方向开始依次尝试，走第一个「可通行（不是墙/冰/越界）且没被其它水果或敌人占据」的邻格；四向都不行原地等；
- `Leap`（`PickLeapCell`）：沿 4 个方向尝试 2 格外的落点；**中间格不检查**（墙/冰/角色都能越过），落点须可走且未被占据；
- `Knight`（`PickKnightCell`）：从 8 个「2+1」L 形落点里按 roll 顺序挑第一个可落脚格；与国际象棋马一致，不蹩马腿；
- `IceHop`（`PickIceHopCell`）：掷骰方向若紧贴冰墙（`IsIce`）且冰墙对面（2 格外）可落脚，就跳过冰墙落到对面；否则回退 `Roam` 规则，普通墙 `#` 不触发跃冰。
- 所有移动都是补间（`moveDuration`）过去，起点即更新格子；后三种带 `0.55` 单位跳跃弧线；到达后若玩家在该格则被吃掉；冰封时停止计时与补间。

**校验规则（`LevelValidator`）**：
- 数值：见 6.1 表
- 键位表（v7）：`playerKeyMaps` 非空、元素非空；每个键不能是 `None`；同一玩家不同动作不能绑同一键；不同玩家不能共用同一键（否则两人同时响应）
- 敌人类型：`defaultEnemy` 非空且在 `enemies` 表内；`enemies` 非空、元素非空、`enemyId` 非空不重复；`stepInterval/moveDuration ≥ 0`（0 回退全局默认）且 `moveDuration ≤ stepInterval`；`aggroRange/viewRange ≥ 0`；`chargeCells ≥ 1`；`chargeStepDuration ≥ 0`；`chargeCooldown ≥ 0`；`scale > 0`
- 水果类型：`defaultFruit` 非空且在 `fruits` 表内；`fruits` 非空、元素非空、`fruitId` 非空不重复；`moveInterval/moveDuration ≥ 0`；`Roam` 时 `moveInterval > 0` 且实际 `moveDuration ≤ moveInterval`；`scale > 0`
- 关卡：`grid` 非空；行数/宽度在 5–30（8 关配置均为 30×30 正方形）；每行长度与第 1 行一致；**最外圈必须全是 `#`**；恰好 1 个 `P`；`Q` 最多 1 个（可没有）；至少 1 个 `F`、至少 1 个 `E`；只允许 `. # B F P E Q`，非法字符报出「第 x 行第 y 列」；`levelId` 非空且不重复；`parSteps` ≥ 0；`enemySpawns` 元素非空且指定了 `enemy`、坐标在界内、落点必须是空地 `.`、不重复；`fruitSpawns` 同样校验（指定 `fruit`、界内、空地、不重复）且**不能与 `enemySpawns` 同格**
- 失败行为：Console 逐条 `Debug.LogError("[Config] …")`，画面直接停在「**配置校验失败**」面板（最多列 12 条，其余看 Console），不生成棋盘与实体、不进主菜单

---

## 7. 测试策略

框架：Unity Test Framework（NUnit）。程序集隔离：`Game.Runtime`（`Scripts/Game.Runtime.asmdef`）、`Game.Tests.EditMode`（仅 Editor）、`Game.Tests.PlayMode`。

**怎么跑**
- 编辑器：`Window > General > Test Runner` → EditMode / PlayMode → `Run All`
- 命令行：`Unity.exe -batchmode -runTests -testPlatform EditMode -projectPath <项目目录> -testResults Logs/editmode-results.xml`（PlayMode 把 `EditMode` 换成 `PlayMode`，建议去掉 `-nographics`）

**当前 271 个用例全部通过**（2027-01-02 批处理实测：EditMode 229/229，PlayMode 42/42）

| 测试类 | 类型 | 覆盖内容 | 用例数 |
| --- | --- | --- | --- |
| `ScoreRulesTests` | 核心数值 | 吃果得分读配置、过关总分公式（3 果=500、0 果=200、线性缩放） | 4 |
| `LevelValidatorTests` | 边界条件 / 配置校验 | 合法配置放行；地图各类坏数据（行长/缺 P/多 P/边界非墙/非法字符/无水果/无敌人/空 grid 等）；**敌人**：缺默认敌人、不在表内、空表、id 重复、move>step、负范围/缩放、冲锋参数；**enemySpawns**：非空落点/越界/空项/重复、**与地图 `'E'` 重叠（v9）、deathCrushDuration 过小（v10）**；**水果**：缺默认水果、不在表内、空表、id 重复、Roam 缺间隔、补间>间隔、负值/缩放；**fruitSpawns**：空地通过、非空落点/越界/空项/重复、与 enemySpawns 重叠、**类型不在 `SO_GameConfig.fruits` 表中（v11）**；**Q 第二出生点**：合法通过 / 超过 1 个报错；**键位表**：空表 / 空项 / 同玩家重复键 / 跨玩家冲突 / None 键；**v12 三种新行为**：Leap/Knight/IceHop 缺间隔或补间>间隔报错、合法配置放行；**v13 30×30 正方形放行、31 行/列超上限报错** | 60 |
| `GameStateMachineTests` | 状态切换 | 9 条合法迁移成功（含 MainMenu→LevelSelect、LevelSelect→Playing）；24 条非法迁移被拒且状态不变（含 MainMenu→Playing 被禁、Result→LevelSelect 被禁）；完整通关路径；Result 无出口 | 36 |
| `GameEventBusTests` | 事件总线 | 发布送达、退订生效、多订阅者、无订阅者不抛、异常订阅者隔离、流水含事件/载荷/发布方法、流水容量裁剪 | 7 |
| `LevelGridTests` | 边界条件 | 地图解析（尺寸/出生点/水果/敌人）、可通行规则（墙/冰砖/越界）、**运行时冰层 SetIce 阻挡/恢复/IsWall/越界忽略**、格子↔世界坐标、坏地图抛异常；**v7：Q 解析入 `PlayerStarts`（顺序 P→Q）且可通行、无 Q 的图只有 1 个出生点**；**v13：30×30 四角坐标关于原点对称** | 8 |
| `LogicClockTests` | 固定 tick（v7） | 不足一 tick 不推进 / 累积到 1 或多个 tick / `NextTick` 编号递增 / 零与负时间忽略 / 大卡顿单帧最多 8 步且丢弃积压 / Reset 清空 | 5 |
| `InputCommandTests` | 输入命令化（v7） | P1 默认键位（WASD+空格）/ P2 默认键位（方向键+右 Shift）/ 多键同时按的上→下→左→右优先级 / 命令带 tick 与玩家号 / 冰键只在按下边沿触发一次（按住不重复、松开再按可再触发）/ 两个玩家的输入源互不串扰 / 无输入产出 Idle | 7 |
| `SaveServiceTests` | 存档 | 缺档默认值、读写往返（含多关进度字段）、覆盖写、**v1→v2 迁移保留最高分/通关次数**、旧版本忽略、损坏 JSON 回退、负值钳制（含进度字段）、空数据保护、写出的 JSON 含当前版本与进度字段 | 10 |
| `ProgressRulesTests` | 多关推进（功能扩展） | 修整对齐/裁剪/越界钳制、新档只解锁第 1 关、首通记录+解锁下一关、低分不算新纪录但计通关、高分刷新全局与本关纪录、最后一关不越界解锁、`HasNextLevel` 边界、空存档安全 | 10 |
| `IceRulesTests` | 冰技能规则（功能扩展 / v8.1） | 造冰延伸到边界墙；遇已有冰停止不覆盖；遇玩家/敌人停在它前面；**v8.1 水果不挡路：经过水果格照常生成冰墙并继续向前延伸**（紧贴水果 / 前方有水果 / 敌人挡在角色前则停、后方水果不冻）；贴紧冰 → **破坏一整路连续冰**；中间缺口不隔空打；到边界墙停止；对墙/越界/零方向无动作；竖向造冰 / 竖向破整列冰；空网格安全 | 13 |
| `PatrolRulesTests` | 敌人巡逻（功能扩展） | 双轴都通时优先左右；单侧堵死时取可走侧方向；水平不通自动改上下；沿通道来回掉头（横/竖）；前方新冰会掉头；当前轴封死换另一轴；四面封死停在原地；Reset 后可重新巡逻；空网格安全 | 9 |
| `FruitRulesTests` | 水果移动规则（功能扩展 v6） | roll 0–3 对应上/下/左/右、越界 roll 归一化；遇到墙顺延下一方向；跳过被其它角色占据格；跳过冰格；四向全堵返回 null（原地等）；空网格安全 | 6 |
| `EnemyBrainTests` | 敌人 Brain（功能扩展 v4/v5/v5.1） | 范围追击：范围内追、范围外巡逻、aggroRange=0 不限距、封路转巡逻；纯巡逻不追人；哨兵：**前/后/左/右四向看见玩家均触发冲锋**、冲锋 2 格（步进/补间改为 0.08s）→ 冷却期间只能巡逻（节奏回默认）→ 冷却结束（Tick）可再次冲锋、超距不冲、被冰挡视线不冲、冲锋中被封路 → 中断并进入冷却、**冲锋结束后沿冲锋方向继续巡逻（横向向左/纵向向上回归）**；工厂按 behavior 创建、空配置降级不崩；**v7 多玩家**：范围追击追最近玩家、最近者不在范围则巡逻、哨兵只冲看得见的玩家（另一人在斜向不触发）、两人都可见时冲最近者 | 16 |
| `LevelSolverTests` | 关卡可解性（L4 / v6 / v11 / v13） | 两水果最少 6 步且路线逐步合法、同输入结果确定、不可解上报、状态上限如实上报、路过水果自动收集、冰砖视为墙、非法输入说明、**配置里的全部 8 关可解**、**关卡 fruitSpawns 水果计入求解（4 步→8 步）**、**v13 分波求解不重复计入地图 `'F'`** | 10 |
| `BootFlowTests` | 对局流程（PlayMode） | 启动进主菜单；开始游戏进选关→点第 1 关开局；暂停/继续（含暂停中重复暂停）；吃完水果过关写档（含 `highestUnlocked` / 本关最高分）+ 重来重置；**过关→下一关加载第 2 关**；**最后一关过关标记「全部通关」且下一关不重载**；锁定/越界关卡被拒绝；被抓不写档；返回主菜单 / 回选关 | 10 |
| `SolverReplayTests` | 验证闭环（PlayMode） | 求解器最优路线交给真实 `PlayerController.TryStep` 逐格执行（无敌人）：**实测步数 = 理论最少步数、得分 = 满分**；配置里全部关卡可解 | 2 |
| `IceMechanicTests` | 冰块机制（PlayMode） | 初始 `B` 生成等量 `IceBlock` 实体且不可通行；空格造冰墙与规则判定一致、阻断玩家移动（更新面向）、再按**破坏整路冰**恢复通行；空格入口冷却生效、非游玩状态无效；**生成/破坏逐格动画**：第 i 格延迟 = i × 0.1s（从玩家向外），破坏时逻辑立即解除、实体收缩消失后销毁 | 4 |
| `EnemyAiTypesTests` | 多敌人类型（PlayMode） | 第 1 关：`'E'` 生成默认范围追击者（ChaserBrain）+ `enemySpawns` 生成巡逻者（PatrollerBrain），敌人数/坐标/配置/Brain 类型一致；预置解锁存档进第 2 关：含哨兵（SentryBrain） | 2 |
| `FruitBehaviorTests` | 水果行为（PlayMode / v6） | 第 1 关默认水果为静态（配置驱动、1.15s 内不移动）；预置解锁进第 2 关：存在 `Roam` 水果（`MoveInterval=1s`、`MoveDuration=0.2s`），0.4s 内未动、累计 1.5s 后已移动且格子变化，同关静态水果不动 | 2 |
| `LocalCoopTests` | 本地同屏双人（PlayMode / v7） | 双人会话从主菜单重载进入选关并生成 2 个槽位（P/Q、键位表从资产正确解析、`LevelStartedEvent.PlayerCount=2`、tick 推进）；注入假输入源后各玩家只响应自己的命令、互不带着动；冰键命令只触发该玩家且独立冷却；两人冷却互不阻塞；玩家互挡与冰射线停在另一玩家前；任一玩家被抓失败、P2 能吃到水果计分；暂停→重来保持双人会话 | 7 |
| `FrozenFruitTests` | 冰封水果（PlayMode / v8.1） | 造冰碰到水果 → 覆盖水果格生成 `IsFrozenFruit` 半透明冰壳、水果 `IsFrozen=true`、不计分不减剩余水果、玩家进入该格也吃不到，**且冰墙继续向前延伸到边界墙前（其余格为普通不透明冰）**；破整路冰 → 解冻、可收集且正常得分；第 2 关移动水果冰封期间 1.5s 内 `MoveCount=0`、破冰解冻后恢复游走 | 2 |
| `GridPathfinderTests` | 敌人寻路（L4.3） | 直走走廊、横墙绕行、不可达返回 null、同格/墙体/空网格返回 null、真实关卡上第一步让曼哈顿距离严格减小 | 5 |
| `EnemySeparationTests` | 敌人相互识别（EditMode / v9） | `EnemyBrainContext.IsBlockedByEnemy` 与旧构造兼容；`GridPathfinder` 绕开同伴且玩家终点仍可达、同伴围死时返回 null；`PatrolRules` 遇同伴掉头/换轴；`ChaserBrain` 追击与 `SentryBrain` 冲锋均避开同伴格 | 5 |
| `EnemySeparationPlayModeTests` | 敌人不重叠（PlayMode / v9 / v9.1 / v13） | **8 关均为 30×30** 且初始敌人出生格互不重叠；第 8 关 6 敌人跑 400 逻辑 tick 任意两敌人占格集合不交（v9.1 已移除冰墙视觉格判定用例） | 2 |
| `PlayerDeathTests` | 角色死亡状态 + 敌人自然踩过（PlayMode / v10 / v10.1） | 敌人碰到玩家 → `IsDead`、压扁成扁盘（缩放 y≤0.1、x/z≥0.9）留在原地、关输入，展示窗口结束后才进失败结算；敌人按 Brain 原本节奏走过，相邻起步间隔 ≥ 常规 `stepInterval`（无额外加速连迈两步）；死者停响应输入/tick、不再挡其他玩家与冰墙射线 | 3 |
| `FruitWaveRulesTests` | 水果波次纯逻辑（v11） | 按 `SO_GameConfig.fruits` 顺序分组（地图 `'F'` 归默认水果波，`fruitSpawns` 按类型归波）；单类型仅 1 波；空输入无波；首选格空闲直接用、被占位 BFS 找最近空格、被冰/墙占从邻格找、全堵返回 false | 7 |
| `FruitWaveSpawnTests` | 水果分波生成（PlayMode / v11） | 第 2 关开局仅第 1 波静态红果且 HUD 剩余数含第 2 波；吃干净第 1 波后立即生成移动绿果且不过关，全清才过关且得分含奖励；第 2 波出生格被冰占时挪到紧邻空格；第 1 关单波行为不变 | 3 |
| `FruitSpecialRulesTests` | 三种新水果步法纯逻辑（EditMode / v12） | Leap roll 0–3 落 2 格外、越过中间墙/冰/角色、落点被占顺延、全堵返回 null；Knight 8 个 L 形落点顺序、跳过冰/被占、全堵返回 null；IceHop 掷骰方向紧贴冰墙跳到对面、无冰回退 Roam、对面被占回退、普通墙不触发；`PickCellForBehavior` 分派 | 11 |
| `FruitSpecialBehaviorTests` | 三种新水果实体（PlayMode / v12） | 真实 `Fruit` + 固定 tick：Leap 每次沿单轴落 2 格外且带跳跃弧线；Knight 只落 8 个 L 形偏移；IceHop 四面冰笼下必跃过冰墙落到对面；新水果冰封停走解冻恢复；三个新 `FR_*.asset` 在 `config.fruits` 表中且第 1 关仍单波 | 5 |

> **跑测试时 Console 看到 1 条红 Error + 2 条黄 Warning 是正常现象**：分别是 `GameEventBusTests` 故意让订阅者抛异常（验证异常隔离，`LogAssert.Expect` 捕获）与 `SaveServiceTests` 的坏档 / 旧版本用例（验证回退默认值 + Warning）。Test Runner 仍全绿；正常 Play 游戏时不会出现。

---

## 8. 存档

- 位置：`Application.persistentDataPath/save.json`（JSON 文本，人可读）。PlayMode/EditMode 测试用 `SaveService.OverridePath` 指向临时文件，不碰真实存档
- 字段（**v2，功能扩展**）：`version`（当前 2）、`bestScore`（历史最高单局得分）、`clearCount`（累计通关次数）、`highestUnlocked`（已解锁的最高关卡下标，0 起）、`levelBestScores`（每关最高分，下标对应 `SO_GameConfig.levels`，0 = 未通关）
- 写入时机：**过关时**（`FinishLevel(true)` 调用 `ProgressRules.ApplyWin` 后写档）；失败不写档
- 读取时机：`LevelController.Awake()` 读档 → `ProgressRules.Normalize` 修整（数组对齐关卡数、负值归零、解锁下标钳制）→ 发 `SaveDataLoadedEvent`（主菜单最高分/通关数）与 `LevelProgressEvent`（选关列表：关卡名/每关最高分/已解锁到第几关）；过关写档后同样再发一次
- 容错与迁移：**v1 旧档自动迁移到 v2**（保留 `bestScore`/`clearCount`，解锁从第 1 关重新开始，不丢最高分）；无法识别的版本 / JSON 损坏 / 文件不存在 → 回退默认值并打 `[Save]` Warning；负值钳制为 0；写档失败只警告不阻断流程

---

## 9. 关卡可解性验证（L4.1 → L4.2 验证闭环）

**要回答的问题**：每关按当前规则能不能通？最少走多少步？设计目标 par 是否合理？（把「关卡设计」从手感猜测变成可量化验证）

**模型与口径（写结论前先声明）**
- 状态 = (玩家格, 剩余水果集合 bitmask)；走过水果即吃掉，自动计入收集
- 可通行 = 地图内且不是 `#`、不是 `B`（`B` 按不可通行障碍；不建模空格破冰/造冰技能）
- **不建模敌人** → 结果为「不使用冰技能、无敌人」的纯移动最短参考线；实际游玩为躲敌人只会更长
- **不建模水果移动**（v6）：`fruitSpawns` 的移动水果按**出生格**当作静态水果计入（实际会走开 → 含移动水果的关卡理论步数仅作参考线）
- 状态上限 2,000,000；超限如实报「未能在上限内求解」，不假装有结论
- 邻居固定顺序 上→下→左→右 → 同一张图永远得到同样的步数、状态数与路线（可复现）
- par = 设计目标（期望玩家大致步数）；容错 par−最优 4–6 步为「合理」，最优 > par 判「目标不可行」，最优 < par 的 60% 判「偏松」

**验证闭环**：策划假设（par）→ 实现（BFS 求解器）→ 模拟（`GenerateReport`）→ 结论（调整关卡/par）→ 复算

**怎么跑**
- 编辑器菜单：`Tools > Bad Ice-Cream > 关卡可解性校验（输出到 Console）` / `生成关卡可解性报告（写入 docs/reports）`
- 批处理：`Unity.exe -batchmode -nographics -quit -projectPath <项目> -executeMethod BadIceCream.EditorTools.LevelSolverMenu.GenerateReport -logFile Logs/solver.log`
- 自动回放对照：PlayMode `SolverReplayTests` 把最优路线交给真实的 `PlayerController.TryStep` 逐格执行（拿掉敌人），断言 **实测步数 = 理论 15 步（v6 后 LV_01 仍是 3 个静态水果）、得分 = 500**

**最终报告**：`docs/reports/level-solvability.md`（自动生成）+ `docs/reports/level-curve.svg`（步数 / 状态数柱状图）

| 关卡 | 名称 | 尺寸 | 水果 | 敌人（`'E'` / 含 `enemySpawns`） | 初始冰 | par | 理论最少步数 | 搜索状态 | 结论 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `LV_01` | 第一关 | 30×30 | 3 | 1 / 2 | 2 | 73 | 63 | 4896 | 合理（容错 10 步，86.3%） |
| `LV_02` | 第二关 | 30×30 | 5（4 静态+1 移动） | 2 / 3 | 2 | 129 | 111 | 11200 | 合理（容错 18 步，86.05%） |
| `LV_03` | 第三关 | 30×30 | 7（6 静态+1 移动） | 2 / 4 | 3 | 145 | 125 | 40564 | 合理（容错 20 步，86.21%） |
| `LV_04` | 第四关 | 30×30 | 8（7 静态+1 移动） | 3 / 4 | 3 | 145 | 125 | 87589 | 合理（容错 20 步，86.21%） |
| `LV_05` | 第五关 | 30×30 | 9（8 静态+1 Leap） | 3 / 4 | 4 | 148 | 128 | 160472 | 合理（容错 20 步，86.49%） |
| `LV_06` | 第六关 | 30×30 | 8（6 静态+移动+Knight） | 3 / 5 | 4 | 161 | 139 | 43758 | 合理（容错 22 步，86.34%） |
| `LV_07` | 第七关 | 30×30 | 9（7 静态+Leap+IceHop） | 4 / 5 | 5 | 164 | 141 | 78883 | 合理（容错 23 步，85.98%） |
| `LV_08` | 第八关 | 30×30 | 11（7 静态+四波特殊果） | 4 / 6 | 5 | 195 | 168 | 79539 | 合理（容错 27 步，86.15%） |

全部 8 关可解、par 全部「合理」。**（功能扩展 v13：8 关全部重排为 30×30 正方形并铺满全图；理论最少步数 63→111→125→125→128→139→141→168 单调递增）**

**模拟结论与调整记录**
1. **L4.2（13×9 四关版）**：首轮发现 3 关 par 偏松（最优只占 42–52%）、步数 26/26/27/28 不涨 → 补水果并收紧 par；复算步数收敛到 32，真正单调上升的是搜索状态数 321→596→1216→1826 → 得出「最少步数不是唯一难度指标」
2. **功能扩展 v2（放大地图 + 去内墙后）**：4 关重新设计为 15×11 / 17×11 / 19×13 / 21×13（仅保留边界墙），复算步数 **15→21→30→34**、状态数 **310→1398→3133→7333**（均单调），按约 1.15–1.18 倍设 par 18/25/35/40，全部「合理」
3. **功能扩展 v6（加移动水果后）**：LV_02/03/04 各通过 `fruitSpawns` 增加 1 个移动水果；求解器按出生格计入，复算步数 **15→23→38→44**、状态数 **310→2456→9532→22517**，par 收紧为 **18/27/44/51**（约 1.15–1.18 倍），全部「合理」
4. **功能扩展 v13（30×30 + 8 关）**：8 关重排铺满 30×30，P/Q 居中 `(13,14)/(14,14)`；同时修复 `SolveWaves` 的分波口径 bug（此前第 2 波及之后会重复把地图 `'F'` 计入目标集合，导致报告步数虚高、par 不可行）；修正后按每关理论最优 ×1.16（至少 +4 步容错）设定 par 73/129/145/145/148/161/164/195，8/8 全部「合理」

**偏差边界**：① 无敌人（回放测试证明无敌人时实测 = 理论步数）；② **冰技能不在模型内**：求解器把 `B` 当障碍、不计空格破冰/造冰，因此该步数是「不使用冰技能、无敌人」时的纯移动最短参考线（玩家可破冰走捷径或造冰封路，路线会变）；③ **水果移动不在模型内**（v6 / v12）：移动/跳跃水果（含 `FR_Moving` / `FR_Leap` / `FR_Knight` / `FR_IceHop`，v13 起已真实摆进 LV_02–LV_08）按出生格当静态水果计入，实际它会自己走/跳；④ par 是设计目标而非玩家实测均值

**复盘与佐证（L4.3）**
- 一页技术复盘（问题 → 方案 → 数据 → 收获 + **3 层追问速答**）：[docs/tech-review.md](docs/tech-review.md)
- 性能基准（第二佐证）：[docs/reports/perf-benchmark.md](docs/reports/perf-benchmark.md) —— 功能扩展 v6 加移动水果后重跑（4 关版）：4 关求解合计 ≈ 6–8 ms/轮（单轮 800 次求解均摊，LV_04 22517 状态最慢）；v13 扩为 30×30 / 8 关后基准数据待重跑（单次报告求解 8 关耗时见报告第 2 节，合计 < 0.5 s）；敌人寻路（`GridPathfinder`）平均约 19–31 µs/次（不同批次有波动），占 450 ms 步进间隔 < 0.01% → 仍不需要「玩家 BFS 距离场」优化；改配置复算 ≈ 7 s（含 Unity 启动）
- 注：`docs/tech-review.md` 是 L4.3 时 13×9 版本的快照（数据未回改），最新数值以本节和 `docs/reports/` 为准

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

- [ ] 被抓一次即失败（无命数）；v10.1 起被碰到会压扁成扁盘留在原地、敌人按正常节奏顺便走过再进结算；空格冰技能已实现（破整路冰/造冰墙/冰封水果），但没有冰技能音效/特效（仅生成弹出动画与半透明冰壳、扁盘静态压扁）
- [ ] 本地同屏双人已实现（v7），但**跨机联机尚未接入**：预留了 `IInputSource` / `PlayerInputCommand` / 玩家槽位 / 固定 tick，接下来还需网络传输（如 UDP + 中继）、权威模拟与快照/和解；水果随机仍用 `UnityEngine.Random`（未做固定种子，将来走帧同步/回放需换成可播种 PRNG）；同一键盘双人可能触发键盘 ghosting（按键冲突），P2 冰键默认右 Shift 避开回车以免误触 uGUI Submit
- [ ] 双人同屏时敌人规则简化为：范围追击取最近玩家、哨兵看见谁冲谁并锁定、任一玩家被抓即失败；可解性求解器与 par 仍按单人计算（2P 不在模型内）
- [ ] 移动水果不会寻路、不会躲玩家（走到玩家格反而会被吃）、没有推走等交互（冰封已实现 v8.1：冰墙碰到水果会冻住它并继续向前生成，破冰解冻）；v12 新增 Leap / Knight / IceHop 三种步法并已注册进 `SO_GameConfig.fruits` 表，v13 起已实际摆进 `LV_05`–`LV_08` 的 `fruitSpawns` 按波次生成；求解器不建模水果移动、新步法与冰封（按出生格当静态计入）；水果目前只用球体颜色/大小区分（红=静态、绿=Roam、橙=Leap、紫=Knight、青=IceHop，无贴图/动画；跳跃弧线仅为高度插值）
- [ ] 三个敌人类型目前只靠占位方块的颜色/大小区分（无贴图/动画）；哨兵「看见」是**前后左右同排/同列直线** + 无墙/冰遮挡（不是扇形/拐角视野）；范围追击者的范围是曼哈顿距离；纯巡逻不会主动追人；哨兵冷却期间只巡逻不冲锋（沿冲锋方向继续巡，遇障碍再按巡逻规则掉头/换轴）；冰墙逐格生成/破坏动画目前只有缩放，没有粒子/音效
- [ ] 关卡可解性求解器不建模敌人与冰技能（`B` 按障碍、不计破冰/造冰）；敌人与冰技能建模在后续版本再做
- [ ] 存档只记录最高分 / 通关次数 / 每关最高分 / 解锁进度（没有设置项）；选关界面按关卡数自动切换 2/3/4 列布局（当前 8 关为 4 列×2 行），超过 8 关需再调布局
- [ ] 界面全部用代码构建（无 Prefab），HUD 字体动态取系统字体（换到无中文字体的机器会变方块）
- [ ] 美术全部为占位图形，手感（移动/破冰节奏）尚未调

---

## 12. 版权声明

本项目为个人学习用途的玩法复刻，非商业用途；`Bad Ice-Cream` 原作版权归 Nitrome 所有。仓库不包含原作的贴图、音频、关卡数据等任何受版权保护的资源。
