using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 水果实体（功能扩展 v6：配置驱动 + 可自主移动；v7：逻辑改由固定 tick 推进；v8：可被冰墙冻住）：
    ///   · 行为来自 SO_FruitConfig：Static 原地不动；Roam 每隔 moveInterval 秒（例如 1 秒=1 格）
    ///     按 FruitRules 随机向 上/下/左/右 试一个可走方向移动一格（墙/冰/其它水果/敌人会挡路，被围住就原地等）；
    ///   · AdvanceTick 由 LevelController 每个逻辑 tick 调用（计时、移动完成通知）；Update 只做旋转/浮动/位置插值表现；
    ///   · 冰封（Freeze）：停止移动计时与补间、停止旋转浮动，且不可被收集；破掉所在格的冰后 Unfreeze 恢复。
    /// </summary>
    public sealed class Fruit : MonoBehaviour
    {
        /// <summary>当前所在格子（移动开始时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>功能扩展 v8：是否正被冰墙封住（冰封期间不能移动、不能被吃）。</summary>
        public bool IsFrozen { get; private set; }

        /// <summary>水果类型配置（校验/测试/日志用）。</summary>
        public SO_FruitConfig Config { get; private set; }

        public FruitBehavior Behavior => Config != null ? Config.behavior : FruitBehavior.Static;

        public bool IsRoaming => Behavior == FruitBehavior.Roam;

        /// <summary>移动间隔（秒）；Static 配置为 0。</summary>
        public float MoveInterval => Config != null && Config.moveInterval > 0f ? Config.moveInterval : 0f;

        /// <summary>移动补间用时（秒）；未配置时默认 0.2。</summary>
        public float MoveDuration => Config != null && Config.moveDuration > 0f ? Config.moveDuration : 0.2f;

        /// <summary>成功开始移动的次数（测试/调试用，静态水果恒为 0）。</summary>
        public int MoveCount { get; private set; }

        public bool IsMoving => _moving;

        private LevelController _controller;
        private bool _moving;
        private float _elapsed;
        private float _timer;
        private Vector3 _from;
        private Vector3 _to;
        private float _baseY;
        private float _phase;

        public void Init(LevelController controller, Vector2Int cell, SO_FruitConfig fruitConfig = null)
        {
            _controller = controller;
            Config = fruitConfig;
            Cell = cell;
            _baseY = transform.position.y;
            _phase = cell.x * 0.7f + cell.y * 0.5f;
            _timer = 0f;
            _moving = false;
            _elapsed = 0f;
            IsFrozen = false;
        }

        /// <summary>冰封：冻结在逻辑格上（若正在补间则对齐到 Cell），停止移动计时与表现动画。</summary>
        public void Freeze()
        {
            if (IsFrozen) return;
            IsFrozen = true;
            _moving = false;
            _elapsed = 0f;
            _timer = 0f;
            if (_controller != null)
                transform.position = _controller.Grid.CellToWorld(Cell, _baseY);
        }

        /// <summary>破冰后解冻：位置与计时归零重新起步，避免解冻瞬间立刻走一格。</summary>
        public void Unfreeze()
        {
            if (!IsFrozen) return;
            IsFrozen = false;
            _timer = 0f;
        }

        /// <summary>每个逻辑 tick 由 LevelController 调用一次：推进随机移动计时与补间进度。</summary>
        public void AdvanceTick(float dt)
        {
            if (IsFrozen) return;

            if (_moving)
            {
                _elapsed += dt;
                if (_elapsed < MoveDuration) return;

                _elapsed = MoveDuration;
                _moving = false;
                transform.position = _to;
                if (_controller != null) _controller.OnFruitEnteredCell(Cell, this);
                return;
            }

            if (_controller == null || !IsRoaming) return;

            _timer += dt;
            float interval = MoveInterval;
            if (interval > 0f && _timer >= interval)
            {
                _timer -= interval;
                TryMoveRandom();
            }
        }

        /// <summary>表现层（渲染帧）：旋转、上下浮动、移动中的位置插值。只读逻辑状态。</summary>
        private void Update()
        {
            if (IsFrozen) return; // 冰封期间连旋转/浮动也停住，肉眼可见「冻住了」

            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);

            if (_moving)
            {
                float duration = MoveDuration;
                float t = duration > 0f ? Mathf.Clamp01(_elapsed / duration) : 1f;
                transform.position = Vector3.Lerp(_from, _to, t);
                return;
            }

            Vector3 p = transform.position;
            p.y = _baseY + Mathf.Sin(Time.time * 3f + _phase) * 0.06f;
            transform.position = p;
        }

        /// <summary>随机向四边试走一格；方向由 FruitRules 决定（可走且没被角色占据才走）。</summary>
        private void TryMoveRandom()
        {
            if (_controller == null) return;

            int roll = Random.Range(0, FruitRules.DirectionCount);
            Vector2Int? next = FruitRules.PickNextCell(_controller.Grid, Cell, roll, c => _controller.IsBlockedByActorForFruit(c, this));
            if (next == null) return;

            Cell = next.Value;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(next.Value, _baseY);
            _elapsed = 0f;
            _moving = true;
            MoveCount++;
        }
    }
}
