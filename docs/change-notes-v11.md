# 变更说明 · v11 水果按类型分波生成

| 项 | 内容 |
| --- | --- |
| 提交 | `a7d15e1`（2027-01-02） |
| 范围 | 水果生成 / HUD 计数 / 过关判定 / 关卡可解性求解器 |
| 状态 | 代码与自动化测试已交付；待手动 Play 验收 |
| 用途 | 个人学习项目的单页变更说明模板，可直接作为团队同步材料 |

## 1. 背景与问题

v6–v10 在开局把地图 `'F'`（默认静态红果 `FR_Static`）和关卡 `fruitSpawns`（移动绿果 `FR_Moving`）**同时生成**，两种水果混在一关里，玩家从第一秒就要同时应付静态与游走目标。需求是「一种水果被吃干净后，再生成第二种水果」。

## 2. 目标与验收口径

- 开局只出现第 1 种水果；当前波次吃干净后才生成下一种；**全部波次清空才过关**。
- 波次顺序由 `SO_GameConfig.fruits` 表顺序决定（不新增配置字段），后续要加第三种水果只需加资产进表。
- 计划出生格此时被玩家 / 敌人 / 已有水果 / 冰占用时，自动挪到最近可走空格。
- HUD 剩余水果数开局即含后续波次，波次切换时不跳变。
- 求解器报告与自动回放沿用同一波次规则（理论最少步数 = 真实规则）。

## 3. 核心改动

| 文件 | 改动 |
| --- | --- |
| `Core/FruitWaveRules.cs`（新） | `FruitWave` 数据结构；`BuildWaves` 按类型表分组 `'F'` 与 `fruitSpawns`、剔除空波；`TryFindFreeCell` 用 BFS 从首选格找最近空格 |
| `Gameplay/LevelController.cs` | 新增 `_fruitWaves` / `_currentFruitWave` / `_unspawnedFruits`；开局只 `TrySpawnNextFruitWave()` 一次；`RemainingFruits = _fruits.Count + _unspawnedFruits`；`CollectFruitAt` 在 `_fruits.Count == 0` 时先尝试生成下一波，没有后续波才 `FinishLevel(true)` |
| `Config/LevelValidator.cs` | `fruitSpawns[i].fruit` 必须在 `SO_GameConfig.fruits` 表中，否则报「无法确定波次顺序」 |
| `Core/LevelSolver.cs`、`Editor/LevelSolverMenu.cs` | 新增 `SolveWaves(level, config)` 分阶段 BFS（以上一阶段结束玩家格接续并拼接路线）；报告改用之；旧单阶段 `Solve` 保留给既有单测 |
| 测试 | 新增 `FruitWaveRulesTests` 7 例、`FruitWaveSpawnTests` 3 例、校验 +1；同步 `BootFlowTests` / `FruitBehaviorTests` / `FrozenFruitTests` / `SolverReplayTests` 的波次语义 |

关键逻辑（职责边界不变：`LevelController` 唯一改战斗数据，纯规则留在 `Core`）：

```csharp
public int RemainingFruits => _fruits.Count + _unspawnedFruits;

// CollectFruitAt：
if (_fruits.Count == 0)
{
    if (TrySpawnNextFruitWave()) return;   // 吃光本波 → 生成下一种
    Score += ScoreRules.ClearBonus(config);
    FinishLevel(true);                      // 无后续波才过关
}
```

## 4. 兼容性与影响

- **第 1 关无 `fruitSpawns`，只有 1 波，行为完全不变**；第 2/3/4 关变为「先红后绿」。
- 既有玩法（冰封水果、死亡扁盘、敌人识别、双人同屏）不受影响；冰封水果在波次切换的落点避让里同样被视为障碍。
- 求解器口径不变：不建模敌人、冰技能与水果游走，移动水果按出生格当静态计入；`SolveWaves` 只把「分波生成」补进模型。

## 5. 验证

```bash
bash "$TEMP/bic_check.sh"                                    # Roslyn 编译：exit 0（0 error / 0 warning）
Unity.exe -batchmode -runTests -testPlatform EditMode -projectPath <项目> -testResults Logs/editmode-results.xml
Unity.exe -batchmode -runTests -testPlatform PlayMode -projectPath <项目> -testResults Logs/playmode-results.xml
```

> 批处理**不要加 `-quit`**，否则会在测试执行前退出并留下旧 XML。

结果：EditMode **205/205**、PlayMode **37/37**，合计 **242 全绿**；`SolverReplayTests` 与 4 关分波可解性均通过。

## 6. 待验收与下一步

- **手动 Play 验收**：第 2 关开局只见红色静态红果 → 吃光红果后绿果立即出现并游走 → 吃光绿果才过关；绿果出生格被冰封时在旁边空格出现。
- **联机接口**：波次由静态配置决定，权威端在 `RunTick` 内按同一 `CollectFruitAt → TrySpawnNextFruitWave` 顺序执行即可；快照同步 `CurrentFruitWave`、`_unspawnedFruits` 与 `Fruits` 列表。
- **扩展方式**：新增 `SO_FruitConfig` 资产 → 加入 `SO_GameConfig.fruits` 表 → 在关卡 `fruitSpawns` 摆放，即可自动生成新一波，无需改代码。
