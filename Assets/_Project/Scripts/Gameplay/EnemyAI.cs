using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 敌人实体：每隔 stepInterval 秒，用 BFS 找到朝玩家的最短路并走一格。
    /// 不依赖物理碰撞，和玩家一样按格子走；到达后通知 LevelController 判定是否抓到玩家。
    /// </summary>
    public sealed class EnemyAI : MonoBehaviour
    {
        public float stepInterval = 0.45f;
        public float moveDuration = 0.22f;

        /// <summary>当前所在格子（开始移动时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(0, -1),
            new Vector2Int(0, 1),
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0),
        };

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
            _timer = 0f; // 先等一个 stepInterval 再动，进场不至于立刻贴脸
        }

        private void Update()
        {
            if (_controller == null || !_controller.IsPlaying) return;

            if (_moving)
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / moveDuration);
                transform.position = Vector3.Lerp(_from, _to, t);
                if (t >= 1f)
                {
                    _moving = false;
                    _controller.OnEnemyEnteredCell(Cell, this);
                }
                return;
            }

            _timer += Time.deltaTime;
            if (_timer < stepInterval) return;
            _timer = 0f;
            TryStep();
        }

        private void TryStep()
        {
            PlayerController player = _controller.Player;
            if (player == null) return;

            Vector2Int? next = FindNextStep(Cell, player.Cell);
            if (next == null) return;

            Cell = next.Value;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(Cell, _from.y);
            _elapsed = 0f;
            _moving = true;
        }

        /// <summary>BFS 求最短路，返回从 from 出发的第一步；不可达返回 null。</summary>
        private Vector2Int? FindNextStep(Vector2Int from, Vector2Int to)
        {
            if (from == to) return null;

            LevelGrid grid = _controller.Grid;
            var cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(from);
            cameFrom[from] = from;

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                if (cur == to)
                {
                    // 从终点沿 cameFrom 回溯到起点的第一步
                    Vector2Int step = cur;
                    while (cameFrom[step] != from) step = cameFrom[step];
                    return step;
                }

                foreach (Vector2Int d in Dirs)
                {
                    Vector2Int nb = cur + d;
                    if (!grid.IsWalkable(nb) || cameFrom.ContainsKey(nb)) continue;
                    cameFrom[nb] = cur;
                    queue.Enqueue(nb);
                }
            }

            return null;
        }
    }
}
