using UnityEngine;

namespace BadIceCream
{
    /// <summary>敌人走一步时能看到的只读上下文。</summary>
    public readonly struct EnemyBrainContext
    {
        public readonly LevelGrid Grid;
        public readonly Vector2Int Cell;
        public readonly Vector2Int PlayerCell;
        public readonly SO_EnemyConfig Config;

        public EnemyBrainContext(LevelGrid grid, Vector2Int cell, Vector2Int playerCell, SO_EnemyConfig config)
        {
            Grid = grid;
            Cell = cell;
            PlayerCell = playerCell;
            Config = config;
        }
    }

    /// <summary>
    /// 敌人决策接口（功能扩展 v4，纯 C# 可单测）：每步返回下一格；null 表示原地不动。
    /// EnemyAI 只是外壳（计时/补间/抓人通知），具体「怎么走」全部交给实现类。
    /// 功能扩展 v5：Brain 可通过 StepIntervalOverride / MoveDurationOverride 临时改写节奏（哨兵快速冲锋），
    /// 并通过 Tick(deltaTime) 驱动纯时间状态（冲锋冷却）。
    /// </summary>
    public interface IEnemyBrain
    {
        Vector2Int? Decide(EnemyBrainContext ctx);

        /// <summary>给调试/日志用的一行状态（例如「追击中」「技能冷却 · 巡逻」），EnemyAI 在变化时打日志。</summary>
        string StateLabel { get; }

        void Reset();

        /// <summary>每帧驱动（仅游玩中调用），用于冷却等纯时间状态；无时间状态的 Brain 留空即可。</summary>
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
