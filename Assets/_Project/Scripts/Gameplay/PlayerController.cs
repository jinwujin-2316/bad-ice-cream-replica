using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 玩家实体：方向键 / WASD 在格子间移动，目标格不可走就不动。
    /// 移动是一格一格补间过去的（每格用时取 _controller.Config.playerMoveSecondsPerCell），到达后通知 LevelController。
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        // 格子坐标里 row 越小越靠屏幕上方，所以“上”是 (0,-1)
        private static readonly Vector2Int Up = new Vector2Int(0, -1);
        private static readonly Vector2Int Down = new Vector2Int(0, 1);
        private static readonly Vector2Int Left = new Vector2Int(-1, 0);
        private static readonly Vector2Int Right = new Vector2Int(1, 0);

        /// <summary>当前所在格子（移动开始时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>
        /// 玩家当前面向（上一次移动/尝试移动的方向，默认朝下）。
        /// 空格冰技能按 Facing 决定破哪块冰 / 往哪造冰墙：即使前面是墙走不动，Facing 也会更新为该方向，
        /// 所以「对着冰块走过去被挡住 → 按空格」就能破掉它。
        /// </summary>
        public Vector2Int Facing { get; private set; } = new Vector2Int(0, 1);

        /// <summary>设置面向（供输入与测试使用；零向量忽略）。</summary>
        public void Face(Vector2Int dir)
        {
            if (dir != Vector2Int.zero) Facing = dir;
        }

        /// <summary>失败/过关后由 LevelController 关掉。</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>是否正在两格之间补间（L4.2 自动回放测试用来等一步走完）。</summary>
        public bool IsMoving => _moving;

        private LevelController _controller;
        private bool _moving;
        private float _elapsed;
        private Vector3 _from;
        private Vector3 _to;

        public void Init(LevelController controller, Vector2Int startCell)
        {
            _controller = controller;
            Cell = startCell;
            transform.position = controller.Grid.CellToWorld(startCell, transform.position.y);
        }

        private void Update()
        {
            if (_controller == null) return;

            if (_moving)
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _controller.Config.playerMoveSecondsPerCell);
                transform.position = Vector3.Lerp(_from, _to, t);
                if (t >= 1f)
                {
                    _moving = false;
                    _controller.OnPlayerEnteredCell(Cell, this);
                }
                return;
            }

            if (!InputEnabled || !_controller.IsPlaying) return;

            // 空格：破冰 / 造冰墙（方向取 Facing；冷却与状态守卫在 LevelController 里）
            if (Input.GetKeyDown(KeyCode.Space))
                _controller.OnIceActionInput();

            TryStep(ReadDirection());
        }

        /// <summary>
        /// 朝 dir 尝试走一格：空闲、可操作、目标格可通行才起步。返回是否真的开始移动。
        /// 输入（Update）与 L4.2 自动回放走的是同一个入口，所以回放验证的就是真实移动规则。
        /// </summary>
        public bool TryStep(Vector2Int dir)
        {
            if (_controller == null || _moving || !_controller.IsPlaying) return false;
            if (dir == Vector2Int.zero) return false;

            // 先记面向：即使被墙/冰挡住走不动，面向也已经指向那个方向（按空格即可破面前那块冰）
            Facing = dir;

            Vector2Int next = Cell + dir;
            if (!_controller.Grid.IsWalkable(next)) return false;

            Cell = next;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(next, _from.y);
            _elapsed = 0f;
            _moving = true;
            return true;
        }

        private static Vector2Int ReadDirection()
        {
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) return Up;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) return Down;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) return Left;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) return Right;
            return Vector2Int.zero;
        }
    }
}
