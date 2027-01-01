using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 范围追击（敌人类型 1，从原 EnemyAI 逻辑迁移而来；v7 支持多玩家）：
    ///   · 目标 = 离自己最近的玩家（多人时取曼哈顿距离最小的那个）——最近的不在范围内，其它玩家只会更远；
    ///   · 与目标玩家的曼哈顿距离 ≤ aggroRange（0 = 不限距离）→ 用 GridPathfinder BFS 追它；
    ///   · 范围外，或范围内但通往玩家的路被封死（BFS 无解）→ 原地左右/上下巡逻（PatrolRules）；
    ///   · 玩家一旦进入范围且路通，立刻恢复追击。
    /// 状态全在实例字段里，每个敌人一个实例；纯 C#，可直接 EditMode 测试。
    /// </summary>
    public sealed class ChaserBrain : IEnemyBrain
    {
        private readonly int _aggroRange;
        private PatrolState _patrol;
        private bool _chasing;

        public ChaserBrain(SO_EnemyConfig config)
        {
            _aggroRange = config != null ? config.aggroRange : 0;
            _patrol.Reset();
        }

        public string StateLabel
        {
            get
            {
                if (_chasing) return "追击中";
                if (_patrol.Active) return $"范围外或封路 · {(_patrol.Axis == PatrolAxis.Horizontal ? "左右" : "上下")}巡逻";
                return "待机";
            }
        }

        public Vector2Int? Decide(EnemyBrainContext ctx)
        {
            if (ctx.Grid == null) return null;

            if (ctx.HasPlayers)
            {
                // v7：上下文里的 PlayerCell 已是「最近玩家」；最近者够不到，其它玩家只会更远
                Vector2Int target = ctx.PlayerCell;
                bool inRange = _aggroRange <= 0 || Manhattan(ctx.Cell, target) <= _aggroRange;
                if (inRange)
                {
                    Vector2Int? chase = GridPathfinder.FindNextStep(ctx.Grid, ctx.Cell, target, ctx.IsBlockedByEnemy);
                    if (chase != null)
                    {
                        _chasing = true;
                        _patrol.Reset();
                        return chase;
                    }
                }
            }

            _chasing = false;
            return PatrolRules.NextStep(ctx.Grid, ctx.Cell, ref _patrol, ctx.IsBlockedByEnemy);
        }

        public void Reset()
        {
            _chasing = false;
            _patrol.Reset();
        }

        public void Tick(float deltaTime) { }

        public float StepIntervalOverride => 0f;

        public float MoveDurationOverride => 0f;

        private static int Manhattan(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }
    }
}
