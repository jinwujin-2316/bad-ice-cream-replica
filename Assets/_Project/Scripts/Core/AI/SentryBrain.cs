using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 巡逻哨兵（敌人类型 3）：平时像 PatrollerBrain 一样左右/上下巡逻；
    /// 每一步先检查「面前有没有玩家」——玩家正好在它当前朝向的那条直线上、距离 ≤ viewRange（0 = 不限）、
    /// 且中间没有墙或冰块阻挡视线 → 立刻锁定进入冲锋追击（BFS 追玩家）；
    /// 锁定后持续追击，直到通往玩家的路被堵死 / 追不到（BFS 无解）才回到巡逻。
    /// 「面前」= 当前巡逻朝向（会随着走到尽头掉头而改变）。
    /// </summary>
    public sealed class SentryBrain : IEnemyBrain
    {
        private readonly int _viewRange;
        private PatrolState _patrol;
        private bool _alerted;

        public SentryBrain(SO_EnemyConfig config)
        {
            _viewRange = config != null ? config.viewRange : 0;
            _patrol.Reset();
        }

        public string StateLabel
        {
            get
            {
                if (_alerted) return "看见玩家 · 冲锋追击";
                if (_patrol.Active) return $"巡逻中 · {(_patrol.Axis == PatrolAxis.Horizontal ? "左右" : "上下")}";
                return "待机";
            }
        }

        public Vector2Int? Decide(EnemyBrainContext ctx)
        {
            if (ctx.Grid == null) return null;

            if (_alerted)
            {
                Vector2Int? chase = GridPathfinder.FindNextStep(ctx.Grid, ctx.Cell, ctx.PlayerCell);
                if (chase != null) return chase;
                // 路被堵死/追不到：结束冲锋，回到巡逻
                _alerted = false;
                return PatrolRules.NextStep(ctx.Grid, ctx.Cell, ref _patrol);
            }

            // 先确保巡逻朝向已确定（左右优先 → 上下），「面前」就取这个朝向
            if (!_patrol.Active && !PatrolRules.TryActivate(ctx.Grid, ctx.Cell, ref _patrol))
                return null;

            if (SeesPlayerInFront(ctx))
            {
                Vector2Int? chase = GridPathfinder.FindNextStep(ctx.Grid, ctx.Cell, ctx.PlayerCell);
                if (chase != null)
                {
                    _alerted = true;
                    _patrol.Reset();
                    return chase;
                }
            }

            return PatrolRules.NextStep(ctx.Grid, ctx.Cell, ref _patrol);
        }

        public void Reset()
        {
            _alerted = false;
            _patrol.Reset();
        }

        /// <summary>玩家是否在「面前」：同轴同向、距离在视野内、中间无墙/冰挡视线（水果/其它敌人不挡视线）。</summary>
        private bool SeesPlayerInFront(EnemyBrainContext ctx)
        {
            Vector2Int d = ctx.PlayerCell - ctx.Cell;
            Vector2Int facing = _patrol.Axis == PatrolAxis.Horizontal
                ? new Vector2Int(_patrol.Direction, 0)
                : new Vector2Int(0, _patrol.Direction);

            if (facing.x != 0)
            {
                if (d.y != 0 || d.x == 0) return false;
                if ((d.x > 0 ? 1 : -1) != facing.x) return false;
            }
            else
            {
                if (d.x != 0 || d.y == 0) return false;
                if ((d.y > 0 ? 1 : -1) != facing.y) return false;
            }

            int distance = Mathf.Abs(d.x) + Mathf.Abs(d.y);
            if (_viewRange > 0 && distance > _viewRange) return false;

            Vector2Int c = ctx.Cell + facing;
            while (c != ctx.PlayerCell)
            {
                if (ctx.Grid.IsWall(c) || ctx.Grid.IsIce(c)) return false;
                c += facing;
            }
            return true;
        }
    }
}
