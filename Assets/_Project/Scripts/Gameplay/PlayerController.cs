using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 玩家实体（功能扩展 v7：玩家槽位化 + 输入命令化 + 逻辑固定 tick；v10：被敌人碾死的死亡状态）。
    ///   · 不再自己读键盘：LevelController 每个逻辑 tick 把「该玩家槽位对应输入源」产出的
    ///     PlayerInputCommand 交给 ConsumeCommand；空格/冰键命令也由 LevelController 处理；
    ///   · 只负责执行：按 tick 推进移动补间与自己的冰技能冷却，到达后通知 LevelController；
    ///   · 位置表现（Lerp 到 Transform）留在 Update，只读逻辑进度，不影响规则；
    ///   · 死亡（Die）：被敌人碰到后压扁成扁盘留在接触位置，不再移动/输入/吃水果，也不再挡活角色。
    /// 以后接联机时，本类完全不用改：命令来自键盘还是网络，它并不知道。
    /// </summary>
    public sealed class PlayerController : MonoBehaviour
    {
        /// <summary>存活时的胶囊缩放（由 LevelController.SpawnPlayer 设定）。</summary>
        private static readonly Vector3 LiveScale = new Vector3(0.62f, 0.56f, 0.62f);

        /// <summary>死亡后的扁盘缩放：横向摊开、高度压到 0.06（胶囊实际高度 0.12，半高 0.06 贴地）。</summary>
        private static readonly Vector3 DeadDiscScale = new Vector3(0.95f, 0.06f, 0.95f);

        /// <summary>是否已被敌人碾死（死后变成扁盘留在原地，不再参与玩法）。</summary>
        public bool IsDead { get; private set; }

        /// <summary>玩家槽位号：0 = P1，1 = P2。</summary>
        public int PlayerIndex { get; private set; }

        /// <summary>当前所在格子（移动开始时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>
        /// 玩家当前面向（上一次移动/尝试移动的方向，默认朝下）。
        /// 空格冰技能按 Facing 决定破哪块冰 / 往哪造冰墙：即使前面是墙走不动，Facing 也会更新为该方向，
        /// 所以「对着冰块走过去被挡住 → 按空格」就能破掉它。
        /// </summary>
        public Vector2Int Facing { get; private set; } = new Vector2Int(0, 1);

        /// <summary>设置面向（供输入与测试使用；零向量忽略；死亡后不再改变）。</summary>
        public void Face(Vector2Int dir)
        {
            if (IsDead || dir == Vector2Int.zero) return;
            Facing = dir;
        }

        /// <summary>失败/过关/菜单/暂停时由 LevelController 关掉（关掉后命令不再生效）。</summary>
        public bool InputEnabled { get; set; } = true;

        /// <summary>是否正在两格之间补间（L4.2 自动回放测试用来等一步走完）。</summary>
        public bool IsMoving => _moving;

        /// <summary>是否还在冰技能冷却中（每个玩家各一份冷却，互不影响）。</summary>
        public bool IsIceOnCooldown => _iceCooldownRemaining > 0f;

        /// <summary>
        /// 逻辑位置（供抓人距离等规则使用）：移动中按 tick 进度插值，静止时取格子中心。
        /// 与渲染帧无关，所以规则判定不受帧率/画面插值影响。
        /// </summary>
        public Vector3 LogicPosition
        {
            get
            {
                if (IsDead) return transform.localPosition;
                if (_controller == null) return transform.position;
                if (_moving)
                {
                    float duration = MoveSecondsPerCell;
                    float t = duration > 0f ? Mathf.Clamp01(_elapsed / duration) : 1f;
                    return Vector3.Lerp(_from, _to, t);
                }
                return _controller.Grid.CellToWorld(Cell);
            }
        }

        /// <summary>走一格用时（秒），来自 SO_GameConfig.playerMoveSecondsPerCell。</summary>
        public float MoveSecondsPerCell => _controller != null ? _controller.Config.playerMoveSecondsPerCell : 0.12f;

        private LevelController _controller;
        private bool _moving;
        private float _elapsed;
        private float _iceCooldownRemaining;
        private Vector3 _from;
        private Vector3 _to;

        public void Init(LevelController controller, Vector2Int startCell, int playerIndex = 0)
        {
            _controller = controller;
            PlayerIndex = playerIndex;
            Cell = startCell;
            _moving = false;
            _elapsed = 0f;
            _iceCooldownRemaining = 0f;
            IsDead = false;
            transform.localScale = LiveScale;
            transform.position = controller.Grid.CellToWorld(startCell, transform.position.y);
        }

        /// <summary>
        /// 被敌人碾死：在当前接触位置压扁成扁盘并留在原地，停止移动、输入与冷却。
        /// 扁盘只是留在场景里的死亡表现，不参与占位、抓人、吃水果与冰墙判定。
        /// </summary>
        public void Die()
        {
            if (IsDead) return;
            Vector3 pos = LogicPosition;
            IsDead = true;
            InputEnabled = false;
            _moving = false;
            _elapsed = 0f;
            _iceCooldownRemaining = 0f;
            transform.localPosition = new Vector3(pos.x, DeadDiscScale.y, pos.z);
            transform.localScale = DeadDiscScale;
            Debug.Log($"[Player] P{PlayerIndex + 1} 被碾扁，留在原地 ({pos.x:F2}, {pos.z:F2})");
        }

        /// <summary>开始冰技能冷却（真正的触发在 LevelController.UseIceAction 成功之后）。</summary>
        public void StartIceCooldown(float seconds)
        {
            if (IsDead) return;
            _iceCooldownRemaining = seconds > 0f ? seconds : 0f;
        }

        /// <summary>
        /// 每个逻辑 tick 由 LevelController 调一次：推进移动补间与冰技能冷却（纯逻辑，读取的是 tick 步长而不是渲染帧时间）。
        /// </summary>
        public void AdvanceTick(float dt)
        {
            if (IsDead) return;

            if (_iceCooldownRemaining > 0f)
                _iceCooldownRemaining = Mathf.Max(0f, _iceCooldownRemaining - dt);

            if (!_moving) return;

            _elapsed += dt;
            if (_elapsed < MoveSecondsPerCell) return;

            _elapsed = MoveSecondsPerCell;
            _moving = false;
            transform.position = _to;   // 落格对齐，避免视觉停在补间中途
            if (_controller != null) _controller.OnPlayerEnteredCell(Cell, this);
        }

        /// <summary>消费一个逻辑 tick 的输入命令：有方向就尝试走一格（冰键命令在 LevelController 里先处理）。</summary>
        public void ConsumeCommand(in PlayerInputCommand cmd)
        {
            if (IsDead || (cmd.MoveX == 0 && cmd.MoveY == 0)) return;
            TryStep(new Vector2Int(cmd.MoveX, cmd.MoveY));
        }

        /// <summary>
        /// 朝 dir 尝试走一格：空闲、可操作、目标格可通行且没有另一名玩家才起步。返回是否真的开始移动。
        /// 输入（命令）与 L4.2 自动回放走的是同一个入口，所以回放验证的就是真实移动规则。
        /// </summary>
        public bool TryStep(Vector2Int dir)
        {
            if (_controller == null || IsDead || _moving || !_controller.IsPlaying) return false;
            if (dir == Vector2Int.zero) return false;

            // 先记面向：即使被墙/冰/另一名玩家挡住走不动，面向也已经指向那个方向（按空格即可破面前那块冰）
            Facing = dir;

            Vector2Int next = Cell + dir;
            if (!_controller.Grid.IsWalkable(next)) return false;
            if (_controller.IsCellOccupiedByOtherPlayer(next, this)) return false;   // v7：玩家之间互相挡路

            Cell = next;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(next, _from.y);
            _elapsed = 0f;
            _moving = true;
            return true;
        }

        /// <summary>表现层：按逻辑进度把位置插值到 Transform（渲染帧驱动，不影响规则）。</summary>
        private void Update()
        {
            if (_controller == null || !_moving) return;

            float duration = MoveSecondsPerCell;
            float t = duration > 0f ? Mathf.Clamp01(_elapsed / duration) : 1f;
            transform.position = Vector3.Lerp(_from, _to, t);
        }
    }
}
