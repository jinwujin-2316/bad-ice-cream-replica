using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 敌人走一步时能看到的只读上下文。
    /// 功能扩展 v7：除单个 PlayerCell 外，新增 PlayerCells（全部玩家槽位的格子，顺序稳定）——
    /// 敌人由「只知道一个玩家」变成「知道所有玩家」，由 Brain 决定追谁 / 看见谁冲谁。
    /// 功能扩展 v9：新增 EnemyCells（其它敌人当前占据的格子，含移动中的起点与目标格）——
    /// 敌人之间互相识别，寻路/巡逻绕开同伴，不叠在同一格。
    /// </summary>
    public readonly struct EnemyBrainContext
    {
        public readonly LevelGrid Grid;
        public readonly Vector2Int Cell;

        /// <summary>最近的玩家格（单玩家时就是唯一玩家；没有玩家时等于 Cell）。</summary>
        public readonly Vector2Int PlayerCell;

        /// <summary>全部玩家的格子（按玩家槽位顺序）。</summary>
        public readonly Vector2Int[] PlayerCells;

        /// <summary>其它敌人占据的格子（v9；可为空，空表示没有其它敌人）。</summary>
        public readonly Vector2Int[] EnemyCells;

        public readonly SO_EnemyConfig Config;

        /// <summary>单玩家构造（兼容旧调用 / 旧测试）：PlayerCells 只有这一个玩家，无其它敌人。</summary>
        public EnemyBrainContext(LevelGrid grid, Vector2Int cell, Vector2Int playerCell, SO_EnemyConfig config)
            : this(grid, cell, new[] { playerCell }, config, null)
        {
        }

        /// <summary>多玩家构造（功能扩展 v7）：PlayerCell 自动取离敌人最近的那一个（曼哈顿距离）。</summary>
        public EnemyBrainContext(LevelGrid grid, Vector2Int cell, Vector2Int[] playerCells, SO_EnemyConfig config)
            : this(grid, cell, playerCells, config, null)
        {
        }

        /// <summary>v9 完整构造：带其它敌人的占位格，敌人之间不再重叠。</summary>
        public EnemyBrainContext(LevelGrid grid, Vector2Int cell, Vector2Int[] playerCells, SO_EnemyConfig config,
            Vector2Int[] enemyCells)
        {
            Grid = grid;
            Cell = cell;
            Config = config;
            PlayerCells = playerCells ?? Array.Empty<Vector2Int>();
            EnemyCells = enemyCells ?? Array.Empty<Vector2Int>();
            PlayerCell = cell;

            int best = int.MaxValue;
            for (int i = 0; i < PlayerCells.Length; i++)
            {
                int d = Mathf.Abs(PlayerCells[i].x - cell.x) + Mathf.Abs(PlayerCells[i].y - cell.y);
                if (d < best)
                {
                    best = d;
                    PlayerCell = PlayerCells[i];
                }
            }
        }

        public bool HasPlayers => PlayerCells != null && PlayerCells.Length > 0;

        /// <summary>该格是否被其它敌人占据（同伴互相识别，寻路/巡逻要绕开）。</summary>
        public bool IsBlockedByEnemy(Vector2Int cell)
        {
            if (EnemyCells == null) return false;
            for (int i = 0; i < EnemyCells.Length; i++)
                if (EnemyCells[i] == cell) return true;
            return false;
        }
    }

    /// <summary>
    /// 敌人决策接口（功能扩展 v4，纯 C# 可单测）：每步返回下一格；null 表示原地不动。
    /// EnemyAI 只是外壳（计时/补间/抓人通知），具体「怎么走」全部交给实现类。
    /// 功能扩展 v5：Brain 可通过 StepIntervalOverride / MoveDurationOverride 临时改写节奏（哨兵快速冲锋），
    /// 并通过 Tick(deltaTime) 驱动纯时间状态（冲锋冷却）；v7 起 Tick 的 deltaTime 来自固定 tick。
    /// </summary>
    public interface IEnemyBrain
    {
        Vector2Int? Decide(EnemyBrainContext ctx);

        /// <summary>给调试/日志用的一行状态（例如「追击中」「技能冷却 · 巡逻」），EnemyAI 在变化时打日志。</summary>
        string StateLabel { get; }

        void Reset();

        /// <summary>每个逻辑 tick 驱动一次，用于冷却等纯时间状态；无时间状态的 Brain 留空即可。</summary>
        void Tick(float deltaTime);

        /// <summary>本次决策后到下一步决策的间隔（秒）；返回 0 表示使用 EnemyAI 的默认 StepInterval。</summary>
        float StepIntervalOverride { get; }

        /// <summary>本次移动补间用时（秒）；返回 0 表示使用 EnemyAI 的默认 MoveDuration。</summary>
        float MoveDurationOverride { get; }
    }

    /// <summary>按配置里的行为类型创建对应 Brain（新增敌人类型时：加枚举值 + 新建 Brain 类 + 改这里）。</summary>
    public static class EnemyBrainFactory
    {
        public static IEnemyBrain Create(SO_EnemyConfig config)
        {
            if (config == null) return new PatrollerBrain();
            switch (config.behavior)
            {
                case EnemyBehavior.Patroller:
                    return new PatrollerBrain();
                case EnemyBehavior.Sentry:
                    return new SentryBrain(config);
                case EnemyBehavior.RangeChaser:
                default:
                    return new ChaserBrain(config);
            }
        }
    }
}
