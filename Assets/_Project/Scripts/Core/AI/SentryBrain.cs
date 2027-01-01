using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 巡逻哨兵（敌人类型 3，功能扩展 v5 更新；v7 支持多玩家目标）：
    ///   · 平时像 PatrollerBrain 一样左右/上下巡逻；
    ///   · **四向视野**：每一步检查「前后左右」——任一玩家与哨兵在同一行或同一列（不要求是巡逻朝向），
    ///     距离 ≤ viewRange（0 = 不限）、中间没有墙或冰块挡视线 → 选最近的「看得见」的玩家发动**快速冲锋**；
    ///   · **冲锋**：锁定这次冲的玩家（记录其在玩家列表里的下标，追它当前所在格），连续快速移动
    ///     chargeCells 格（每格补间/间隔取 chargeStepDuration，比平时快得多）；中途追不到（BFS 无解）会中断冲锋；
    ///   · **技能冷却**：一次冲锋结束（走满 chargeCells 格或中断）后进入 chargeCooldown 秒冷却，
    ///     冷却期间不能再次冲锋，只能照常巡逻；冷却结束后若又看见玩家可再次冲锋；
    ///   · **冲锋后沿冲锋方向继续巡逻**（v5.1 修正）：冲锋结束回到巡逻时，巡逻轴/朝向取「最后一步冲锋的方向」，
    ///     不会因为之前默认左右巡逻而立刻掉头往回走。
    /// </summary>
    public sealed class SentryBrain : IEnemyBrain
    {
        private const float DefaultChargeStepDuration = 0.08f;

        private readonly int _viewRange;
        private readonly int _chargeCells;
        private readonly float _chargeStepDuration;
        private readonly float _chargeCooldown;

        private PatrolState _patrol;
        private int _chargeRemaining;
        private float _cooldownRemaining;
        private bool _chargingStep;
        /// <summary>最近一次冲锋的移动方向（单位轴向量，如 (1,0)/(-1,0)/(0,1)/(0,-1)）。</summary>
        private Vector2Int _lastChargeDir;
        /// <summary>本次冲锋锁定的目标玩家下标（对应 EnemyBrainContext.PlayerCells；-1 = 未锁定）。</summary>
        private int _chargeTargetIndex = -1;

        public SentryBrain(SO_EnemyConfig config)
        {
            _viewRange = config != null ? config.viewRange : 0;
            _chargeCells = config != null && config.chargeCells > 0 ? config.chargeCells : 1;
            _chargeStepDuration = config != null && config.chargeStepDuration > 0f ? config.chargeStepDuration : DefaultChargeStepDuration;
            _chargeCooldown = config != null && config.chargeCooldown > 0f ? config.chargeCooldown : 0f;
            _patrol.Reset();
        }

        public string StateLabel
        {
            get
            {
                if (_chargingStep || _chargeRemaining > 0) return "发现玩家 · 快速冲锋";
                if (_cooldownRemaining > 0f) return "技能冷却 · 巡逻";
                if (_patrol.Active) return $"巡逻中 · {(_patrol.Axis == PatrolAxis.Horizontal ? "左右" : "上下")}";
                return "待机";
            }
        }

        public float StepIntervalOverride => _chargingStep ? _chargeStepDuration : 0f;

        public float MoveDurationOverride => _chargingStep ? _chargeStepDuration : 0f;

        /// <summary>冷却计时（纯时间状态；由 EnemyAI 每个逻辑 tick 调用）。</summary>
        public void Tick(float deltaTime)
        {
            if (_cooldownRemaining > 0f)
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - deltaTime);
        }

        public Vector2Int? Decide(EnemyBrainContext ctx)
        {
            if (ctx.Grid == null) return null;
            _chargingStep = false;

            // 1) 正在冲锋：继续快速冲向锁定的玩家；追不到则中断冲锋并进入冷却
            if (_chargeRemaining > 0)
            {
                Vector2Int targetCell = ChargeTargetCell(ctx);
                Vector2Int? step = GridPathfinder.FindNextStep(ctx.Grid, ctx.Cell, targetCell, ctx.IsBlockedByEnemy);
                if (step != null)
                {
                    RememberChargeDirection(ctx.Cell, step.Value);
                    _chargeRemaining--;
                    _chargingStep = true;
                    if (_chargeRemaining == 0) FinishCharge();
                    return step;
                }
                // 冲锋被打断：记住的方向继续巡逻（遇到障碍自然掉头），并进入冷却
                _chargeRemaining = 0;
                _cooldownRemaining = _chargeCooldown;
                PatrolAlongChargeDirection();
            }

            // 2) 不在冲锋/冷却中，且四个方向任一方看见某个玩家 → 选最近的那个发动冲锋
            if (_cooldownRemaining <= 0f && ctx.HasPlayers)
            {
                int seenIndex = FindVisiblePlayerIndex(ctx);
                if (seenIndex >= 0)
                {
                    Vector2Int targetCell = ctx.PlayerCells[seenIndex];
                    Vector2Int? step = GridPathfinder.FindNextStep(ctx.Grid, ctx.Cell, targetCell, ctx.IsBlockedByEnemy);
                    if (step != null)
                    {
                        RememberChargeDirection(ctx.Cell, step.Value);
                        _chargeTargetIndex = seenIndex;
                        _chargingStep = true;
                        _chargeRemaining = _chargeCells - 1;
                        _patrol.Reset();
                        if (_chargeRemaining == 0) FinishCharge();
                        return step;
                    }
                }
            }

            // 3) 其余情况巡逻（冷却期间也照常巡逻）
            if (!_patrol.Active && !PatrolRules.TryActivate(ctx.Grid, ctx.Cell, ref _patrol, ctx.IsBlockedByEnemy))
                return null;

            return PatrolRules.NextStep(ctx.Grid, ctx.Cell, ref _patrol, ctx.IsBlockedByEnemy);
        }

        public void Reset()
        {
            _chargeRemaining = 0;
            _cooldownRemaining = 0f;
            _chargingStep = false;
            _lastChargeDir = Vector2Int.zero;
            _chargeTargetIndex = -1;
            _patrol.Reset();
        }

        /// <summary>冲锋目标格：优先用锁定玩家当前所在格（玩家会移动）；下标失效时退回最近玩家格。</summary>
        private Vector2Int ChargeTargetCell(EnemyBrainContext ctx)
        {
            if (ctx.PlayerCells != null && _chargeTargetIndex >= 0 && _chargeTargetIndex < ctx.PlayerCells.Length)
                return ctx.PlayerCells[_chargeTargetIndex];
            return ctx.PlayerCell;
        }

        /// <summary>找出「看得见」的玩家中最近的一个（同距取槽位下标小者，保证确定性）；没有返回 -1。</summary>
        private int FindVisiblePlayerIndex(EnemyBrainContext ctx)
        {
            int bestIndex = -1;
            int bestDistance = int.MaxValue;
            for (int i = 0; i < ctx.PlayerCells.Length; i++)
            {
                if (!SeesPlayer(ctx, ctx.PlayerCells[i])) continue;
                Vector2Int d = ctx.PlayerCells[i] - ctx.Cell;
                int distance = Mathf.Abs(d.x) + Mathf.Abs(d.y);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }

        /// <summary>记录这一步冲锋的移动方向（取单位轴向；BFS 走的是直线，但只取符号更稳）。</summary>
        private void RememberChargeDirection(Vector2Int from, Vector2Int to)
        {
            Vector2Int d = to - from;
            _lastChargeDir = new Vector2Int(d.x > 0 ? 1 : (d.x < 0 ? -1 : 0), d.y > 0 ? 1 : (d.y < 0 ? -1 : 0));
        }

        /// <summary>冲锋结束：进入冷却，并把巡逻初始化为沿刚才冲锋的方向继续走。</summary>
        private void FinishCharge()
        {
            _cooldownRemaining = _chargeCooldown;
            _chargeTargetIndex = -1;
            PatrolAlongChargeDirection();
        }

        /// <summary>把巡逻状态设成「沿最近一次冲锋方向」：横向冲锋 → 水平走同向；纵向冲锋 → 竖直走同向。</summary>
        private void PatrolAlongChargeDirection()
        {
            if (_lastChargeDir.x != 0)
            {
                _patrol.Axis = PatrolAxis.Horizontal;
                _patrol.Direction = _lastChargeDir.x > 0 ? 1 : -1;
                _patrol.Active = true;
            }
            else if (_lastChargeDir.y != 0)
            {
                _patrol.Axis = PatrolAxis.Vertical;
                _patrol.Direction = _lastChargeDir.y > 0 ? 1 : -1;
                _patrol.Active = true;
            }
            else
            {
                _patrol.Reset();
            }
        }

        /// <summary>
        /// 四向视线：目标玩家与哨兵在同一行或同一列（前后左右任一方向），
        /// 距离 ≤ viewRange（0 = 不限），中间无墙/无冰（水果/其它敌人不挡视线）。
        /// </summary>
        private bool SeesPlayer(EnemyBrainContext ctx, Vector2Int playerCell)
        {
            Vector2Int d = playerCell - ctx.Cell;
            if (d.x != 0 && d.y != 0) return false;   // 必须同一行或同一列
            int distance = Mathf.Abs(d.x) + Mathf.Abs(d.y);
            if (distance == 0) return true;
            if (_viewRange > 0 && distance > _viewRange) return false;

            // 注意：Unity 的 Mathf.Sign(0) 返回 1，不能直接用来取方向，这里显式判断正负
            int sx = d.x > 0 ? 1 : (d.x < 0 ? -1 : 0);
            int sy = d.y > 0 ? 1 : (d.y < 0 ? -1 : 0);
            var dir = new Vector2Int(sx, sy);
            Vector2Int c = ctx.Cell + dir;
            while (c != playerCell)
            {
                if (ctx.Grid.IsWall(c) || ctx.Grid.IsIce(c)) return false;
                c += dir;
            }
            return true;
        }
    }
}
