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
    /// </summary>
    public interface IEnemyBrain
    {
        Vector2Int? Decide(EnemyBrainContext ctx);

        /// <summary>给调试/日志用的一行状态（例如「追击中」「范围外·左右巡逻」），EnemyAI 在变化时打日志。</summary>
        string StateLabel { get; }

        void Reset();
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
