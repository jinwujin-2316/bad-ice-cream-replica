using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 巡逻哨兵（敌人类型 3，功能扩展 v5 更新）：
    ///   · 平时像 PatrollerBrain 一样左右/上下巡逻；
    ///   · **四向视野**：每一步检查「前后左右」——玩家与哨兵在同一行或同一列（不要求是巡逻朝向），
    ///     距离 ≤ viewRange（0 = 不限）、中间没有墙或冰块挡视线 → 立刻发动**快速冲锋**；
    ///   · **冲锋**：朝玩家方向连续快速移动 chargeCells 格（每格补间/间隔取 chargeStepDuration，比平时快得多）；
    ///     中途追不到（BFS 无解）会中断冲锋；
    ///   · **技能冷却**：一次冲锋结束（走满 chargeCells 格或中断）后进入 chargeCooldown 秒冷却，
    ///     冷却期间不能再次冲锋，只能照常巡逻；冷却结束后若又看见玩家可再次冲锋。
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

        /// <summary>冷却计时（纯时间状态；由 EnemyAI 每帧调用）。</summary>
        public void Tick(float deltaTime)
        {
            if (_cooldownRemaining > 0f)
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - deltaTime);
        }

        public Vector2Int? Decide(EnemyBrainContext ctx)
        {
            if (ctx.Grid == null) return null;
            _chargingStep = false;

            // 1) 正在冲锋：继续快速冲向玩家；追不到则中断冲锋并进入冷却
            if (_chargeRemaining > 0)
            {
                Vector2Int? step = GridPathfinder.FindNextStep(ctx.Grid, ctx.Cell, ctx.PlayerCell);
                if (step != null)
                {
                    _chargeRemaining--;
                    _chargingStep = true;
                    if (_chargeRemaining == 0) _cooldownRemaining = _chargeCooldown;
                    return step;
                }
                _chargeRemaining = 0;
                _cooldownRemaining = _chargeCooldown;
            }

            // 2) 不在冲锋/冷却中，且四个方向任一方看见玩家 → 发动冲锋
            if (_cooldownRemaining <= 0f && SeesPlayer(ctx))
            {
                Vector2Int? step = GridPathfinder.FindNextStep(ctx.Grid, ctx.Cell, ctx.PlayerCell);
                if (step != null)
                {
                    _chargingStep = true;
                    _chargeRemaining = _chargeCells - 1;
                    if (_chargeRemaining == 0) _cooldownRemaining = _chargeCooldown;
                    _patrol.Reset();
                    return step;
                }
            }

            // 3) 其余情况巡逻（冷却期间也照常巡逻）
            if (!_patrol.Active && !PatrolRules.TryActivate(ctx.Grid, ctx.Cell, ref _patrol))
                return null;

            return PatrolRules.NextStep(ctx.Grid, ctx.Cell, ref _patrol);
        }

        public void Reset()
        {
            _chargeRemaining = 0;
            _cooldownRemaining = 0f;
            _chargingStep = false;
            _patrol.Reset();
        }

        /// <summary>
        /// 四向视线：玩家与哨兵在同一行或同一列（前后左右任一方向），
        /// 距离 ≤ viewRange（0 = 不限），中间无墙/无冰（水果/其它敌人不挡视线）。
        /// </summary>
        private bool SeesPlayer(EnemyBrainContext ctx)
        {
            Vector2Int d = ctx.PlayerCell - ctx.Cell;
            if (d.x != 0 && d.y != 0) return false;   // 必须同一行或同一列
            int distance = Mathf.Abs(d.x) + Mathf.Abs(d.y);
            if (distance == 0) return true;
            if (_viewRange > 0 && distance > _viewRange) return false;

            // 注意：Unity 的 Mathf.Sign(0) 返回 1，不能直接用来取方向，这里显式判断正负
            int sx = d.x > 0 ? 1 : (d.x < 0 ? -1 : 0);
            int sy = d.y > 0 ? 1 : (d.y < 0 ? -1 : 0);
            var dir = new Vector2Int(sx, sy);
            Vector2Int c = ctx.Cell + dir;
            while (c != ctx.PlayerCell)
            {
                if (ctx.Grid.IsWall(c) || ctx.Grid.IsIce(c)) return false;
                c += dir;
            }
            return true;
        }
    }
}
