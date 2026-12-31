using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 敌人实体：每隔 _controller.Config.enemyStepInterval 秒走一格。
    ///   1. 优先用 BFS（GridPathfinder）找朝玩家的最短路走一格；
    ///   2. 功能扩展：如果通往玩家的路被封死（BFS 无解，例如玩家用冰墙把路堵死 / 地图结构封住），
    ///      改为原地「左右或上下」巡逻（PatrolRules）；路一旦恢复（玩家破冰），立刻结束巡逻重新追击。
    /// 不依赖物理碰撞，和玩家一样按格子走；到达后通知 LevelController 判定是否抓到玩家。
    /// </summary>
    public sealed class EnemyAI : MonoBehaviour
    {
        /// <summary>当前所在格子（开始移动时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>当前是否处于巡逻状态（追击路被堵死时为 true，供测试/调试）。</summary>
        public bool IsPatrolling => _patrol.Active;

        private LevelController _controller;
        private bool _moving;
        private float _elapsed;
        private float _timer;
        private Vector3 _from;
        private Vector3 _to;
        private PatrolState _patrol;
        private bool _wasPatrolling;

        public void Init(LevelController controller, Vector2Int startCell)
        {
            _controller = controller;
            Cell = startCell;
            transform.position = controller.Grid.CellToWorld(startCell, transform.position.y);
            _timer = 0f; // 先等一个步长间隔再动，进场不至于立刻贴脸
            _patrol.Reset();
            _wasPatrolling = false;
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
            bool patrolling = false;

            if (next == null)
            {
                // 追不到玩家：原地巡逻（左右优先，走不动再上下；全堵死就停住）
                next = PatrolRules.NextStep(_controller.Grid, Cell, ref _patrol);
                if (next == null)
                {
                    if (_wasPatrolling)
                    {
                        _wasPatrolling = false;
                        _patrol.Reset();
                        Debug.Log("[Enemy] 巡逻路线也被堵死，原地等待");
                    }
                    return;
                }
                patrolling = true;
                if (!_wasPatrolling)
                    Debug.Log($"[Enemy] 追击路线被封死，改为{(_patrol.Axis == PatrolAxis.Horizontal ? "左右" : "上下")}巡逻");
            }
            else if (_wasPatrolling)
            {
                _patrol.Reset();
                Debug.Log("[Enemy] 通往玩家的路已恢复，结束巡逻重新追击");
            }

            _wasPatrolling = patrolling;

            Cell = next.Value;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(Cell, _from.y);
            _elapsed = 0f;
            _moving = true;
        }
    }
}
