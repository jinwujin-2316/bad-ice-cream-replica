using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 敌人实体：每隔 _controller.Config.enemyStepInterval 秒，用 BFS（GridPathfinder）找到朝玩家的最短路并走一格。
    /// 不依赖物理碰撞，和玩家一样按格子走；到达后通知 LevelController 判定是否抓到玩家。
    /// </summary>
    public sealed class EnemyAI : MonoBehaviour
    {
        /// <summary>当前所在格子（开始移动时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        private LevelController _controller;
        private bool _moving;
        private float _elapsed;
        private float _timer;
        private Vector3 _from;
        private Vector3 _to;

        public void Init(LevelController controller, Vector2Int startCell)
        {
            _controller = controller;
            Cell = startCell;
            transform.position = controller.Grid.CellToWorld(startCell, transform.position.y);
            _timer = 0f; // 先等一个步长间隔再动，进场不至于立刻贴脸
        }

        private void Update()
        {
            if (_controller == null || !_controller.IsPlaying) return;

            if (_moving)
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _controller.Config.enemyMoveDuration);
                transform.position = Vector3.Lerp(_from, _to, t);
                if (t >= 1f)
                {
                    _moving = false;
                    _controller.OnEnemyEnteredCell(Cell, this);
                }
                return;
            }

            _timer += Time.deltaTime;
            if (_timer < _controller.Config.enemyStepInterval) return;
            _timer = 0f;
            TryStep();
        }

        private void TryStep()
        {
            PlayerController player = _controller.Player;
            if (player == null) return;

            Vector2Int? next = GridPathfinder.FindNextStep(_controller.Grid, Cell, player.Cell);
            if (next == null) return;

            Cell = next.Value;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(Cell, _from.y);
            _elapsed = 0f;
            _moving = true;
        }
    }
}
