using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 水果实体（功能扩展 v6：配置驱动 + 可自主移动）：
    ///   · 行为来自 SO_FruitConfig：Static 原地不动；Roam 每隔 moveInterval 秒（例如 1 秒=1 格）
    ///     按 FruitRules 随机向 上/下/左/右 试一个可走方向移动一格（墙/冰/其它水果/敌人会挡路，被围住就原地等）；
    ///   · 移动是一格补间过去（moveDuration），起点即更新 Cell，到达后通知 LevelController（若踩到玩家则被吃掉）；
    ///   · 保留旋转 + 上下浮动表现；暂停/非游玩状态冻结移动。
    /// </summary>
    public sealed class Fruit : MonoBehaviour
    {
        /// <summary>当前所在格子（移动开始时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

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
        }

        private void Update()
        {
            transform.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            bool playing = _controller == null || _controller.IsPlaying;

            if (_moving)
            {
                if (!playing) return;
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / MoveDuration);
                transform.position = Vector3.Lerp(_from, _to, t);
                if (t >= 1f)
                {
                    _moving = false;
                    if (_controller != null) _controller.OnFruitEnteredCell(Cell, this);
                }
                return;
            }

            if (playing && IsRoaming)
            {
                _timer += Time.deltaTime;
                float interval = MoveInterval;
                if (interval > 0f && _timer >= interval)
                {
                    _timer -= interval;
                    TryMoveRandom();
                    if (_moving) return;
                }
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
