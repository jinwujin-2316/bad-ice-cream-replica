using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 纯巡逻（敌人类型 2）：只沿当前轴（左右优先，走不动再上下）来回巡逻，不追玩家。
    /// 玩家如果站在它的巡逻路线上会被撞到（EnemyAI 到达格子后由 LevelController 判抓人）。
    /// </summary>
    public sealed class PatrollerBrain : IEnemyBrain
    {
        private PatrolState _patrol;

        public PatrollerBrain()
        {
            _patrol.Reset();
        }

        public string StateLabel
        {
            get
            {
                if (_patrol.Active) return $"巡逻中 · {(_patrol.Axis == PatrolAxis.Horizontal ? "左右" : "上下")}";
                return "待机";
            }
        }

        public Vector2Int? Decide(EnemyBrainContext ctx)
        {
            if (ctx.Grid == null) return null;
            return PatrolRules.NextStep(ctx.Grid, ctx.Cell, ref _patrol, ctx.IsBlockedByEnemy);
        }

        public void Reset()
        {
            _patrol.Reset();
        }

        public void Tick(float deltaTime) { }

        public float StepIntervalOverride => 0f;

        public float MoveDurationOverride => 0f;
    }
}
