using System.Collections.Generic;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 敌人实体外壳（功能扩展 v4 重构后只做通用外壳；v5 支持 Brain 改写节奏与冷却计时；v7 改为固定 tick + 多目标；
    /// v9 敌人之间互相识别不重叠 + 冰墙占位按视觉格判定）：
    ///   1. 按自己的 SO_EnemyConfig 节奏（stepInterval / moveDuration，填 0 时回退到 SO_GameConfig 全局默认）走格；
    ///   2. 每个逻辑 tick 由 LevelController 调用 AdvanceTick：推进 Brain 的 Tick（冷却）、移动补间与步进计时；
    ///   3. 每步把「怎么走」委托给 IEnemyBrain，上下文带上**全部玩家**的格子（EnemyBrainContext.PlayerCells）
    ///      与**其它敌人占据的格子**（EnemyBrainContext.EnemyCells）——Brain 决定追谁 / 看见谁冲谁，但都绕开同伴；
    ///   4. 到达格子后通知 LevelController 判定是否抓到玩家。
    ///   5. v9：Cell 在「开始移动」时更新为目标格（逻辑预定），VisualCell 是按补间进度算出的视觉所在格；
    ///      冰墙占位看 VisualCell（与眼睛一致），若冰墙盖住了正在进入的目标格则 BlockByIce 把敌人挡回起点格。
    /// 表现层（位置插值）留在 Update，只读逻辑进度，不影响规则。
    /// </summary>
    public sealed class EnemyAI : MonoBehaviour
    {
        /// <summary>当前逻辑格（开始移动时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>本次移动的起点格（静止时等于 Cell）。</summary>
        public Vector2Int OriginCell { get; private set; }

        /// <summary>是否处于走格补间中（含被冰墙挡回起点的补间）。</summary>
        public bool IsMoving => _moving;

        /// <summary>
        /// 视觉上所在的格（补间不足一半算起点格，过半算目标格）——
        /// 冰墙占位用这个格，与玩家看到的敌人位置一致，避免「刚要动 / 刚动完」瞬间莫名造不出冰。
        /// </summary>
        public Vector2Int VisualCell
        {
            get
            {
                if (!_moving) return Cell;
                float t = _activeMoveDuration > 0f ? _elapsed / _activeMoveDuration : 1f;
                return t < 0.5f ? OriginCell : Cell;
            }
        }

        /// <summary>该格是否被这个敌人占据（移动期间同时占起点格与目标格，敌人之间绝不重叠）。</summary>
        public bool Occupies(Vector2Int cell)
        {
            return cell == Cell || (_moving && cell == OriginCell);
        }

        /// <summary>这个敌人的类型配置（校验/测试/日志用）。</summary>
        public SO_EnemyConfig EnemyConfig => _enemyConfig;

        /// <summary>当前决策器（测试可直接判断类型，如 Assert.IsInstanceOf&lt;PatrollerBrain&gt;）。</summary>
        public IEnemyBrain Brain => _brain;

        /// <summary>外部可读的一行行为状态（如「追击中」「发现玩家 · 快速冲锋」）。</summary>
        public string StateLabel => _brain != null ? _brain.StateLabel : "待机";

        /// <summary>实际使用的步进间隔：敌人资产优先，填 0 回退到全局默认。</summary>
        public float StepInterval => _enemyConfig != null && _enemyConfig.stepInterval > 0f
            ? _enemyConfig.stepInterval
            : _controller.Config.enemyStepInterval;

        /// <summary>实际使用的走一格耗时：敌人资产优先，填 0 回退到全局默认。</summary>
        public float MoveDuration => _enemyConfig != null && _enemyConfig.moveDuration > 0f
            ? _enemyConfig.moveDuration
            : _controller.Config.enemyMoveDuration;

        /// <summary>逻辑位置（供抓人距离判定使用，与渲染帧无关）。</summary>
        public Vector3 LogicPosition
        {
            get
            {
                if (_controller == null) return transform.position;
                if (_moving)
                {
                    float t = _activeMoveDuration > 0f ? Mathf.Clamp01(_elapsed / _activeMoveDuration) : 1f;
                    return Vector3.Lerp(_from, _to, t);
                }
                return _controller.Grid.CellToWorld(Cell);
            }
        }

        private LevelController _controller;
        private SO_EnemyConfig _enemyConfig;
        private IEnemyBrain _brain;
        private string _lastStateLabel = "";
        private bool _moving;
        private float _elapsed;
        private float _timer;
        private float _activeStepInterval;
        private float _activeMoveDuration;
        private Vector3 _from;
        private Vector3 _to;

        public void Init(LevelController controller, Vector2Int startCell, SO_EnemyConfig enemyConfig = null)
        {
            _controller = controller;
            _enemyConfig = enemyConfig;
            _brain = EnemyBrainFactory.Create(enemyConfig);
            Cell = startCell;
            OriginCell = startCell;
            transform.position = controller.Grid.CellToWorld(startCell, transform.position.y);
            _timer = 0f; // 先等一个步长间隔再动，进场不至于立刻贴脸
            _moving = false;
            _elapsed = 0f;
            _activeStepInterval = StepInterval;
            _activeMoveDuration = MoveDuration;
            _lastStateLabel = _brain.StateLabel;
        }

        /// <summary>每个逻辑 tick 由 LevelController 调用一次：推进 Brain 冷却、移动补间与步进计时。</summary>
        public void AdvanceTick(float dt)
        {
            if (_controller == null || !_controller.IsPlaying) return;

            if (_brain != null) _brain.Tick(dt);

            if (_moving)
            {
                _elapsed += dt;
                if (_elapsed < _activeMoveDuration) return;

                _elapsed = _activeMoveDuration;
                _moving = false;
                transform.position = _to;
                _controller.OnEnemyEnteredCell(Cell, this);
                return;
            }

            _timer += dt;
            if (_timer < _activeStepInterval) return;
            _timer = 0f;
            TryStep();
        }

        /// <summary>
        /// 冰墙生成在「正在进入的目标格」时调用：取消进入、平滑退回起点格（视觉最多半格），
        /// 避免敌人被新冰盖住或穿模；冰墙仍按原计划生成，玩家操作不被移动瞬间打断。
        /// </summary>
        public void BlockByIce()
        {
            if (!_moving || _controller == null || OriginCell == Cell) return;
            Vector2Int origin = OriginCell;
            Cell = origin;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(origin, _from.y);
            _elapsed = 0f;
            _activeMoveDuration = Mathf.Max(MoveDuration, 0.12f);
            _timer = 0f;
        }

        /// <summary>表现层：按逻辑进度插值位置（渲染帧驱动，不影响规则）。</summary>
        private void Update()
        {
            if (!_moving) return;

            float t = _activeMoveDuration > 0f ? Mathf.Clamp01(_elapsed / _activeMoveDuration) : 1f;
            transform.position = Vector3.Lerp(_from, _to, t);
        }

        private void TryStep()
        {
            if (_brain == null || _controller == null) return;

            var players = _controller.Players;
            if (players == null || players.Count == 0) return;

            // v7：上下文带全部玩家的格子（顺序 = 玩家槽位顺序，稳定），Brain 自己选择目标
            var playerCells = new Vector2Int[players.Count];
            for (int i = 0; i < players.Count; i++)
                playerCells[i] = players[i] != null ? players[i].Cell : new Vector2Int(-999, -999);

            // v9：上下文带其它敌人占据的格（移动中同时占起点与目标格），Brain 寻路/巡逻绕开同伴
            var enemyCells = new List<Vector2Int>();
            if (_controller.Enemies != null)
            {
                foreach (EnemyAI other in _controller.Enemies)
                {
                    if (other == null || ReferenceEquals(other, this)) continue;
                    enemyCells.Add(other.Cell);
                    if (other.IsMoving && other.OriginCell != other.Cell)
                        enemyCells.Add(other.OriginCell);
                }
            }

            var ctx = new EnemyBrainContext(_controller.Grid, Cell, playerCells, _enemyConfig, enemyCells.ToArray());
            Vector2Int? next = _brain.Decide(ctx);

            // 本次决策允许 Brain 改写节奏（例如哨兵冲锋：步进/补间都变快；0 表示用默认）
            _activeStepInterval = _brain.StepIntervalOverride > 0f ? _brain.StepIntervalOverride : StepInterval;
            _activeMoveDuration = _brain.MoveDurationOverride > 0f ? _brain.MoveDurationOverride : MoveDuration;

            LogStateIfChanged();

            if (next == null) return;

            OriginCell = Cell;
            Cell = next.Value;
            _from = transform.position;
            _to = _controller.Grid.CellToWorld(Cell, _from.y);
            _elapsed = 0f;
            _moving = true;
        }

        private void LogStateIfChanged()
        {
            string label = _brain.StateLabel;
            if (label == _lastStateLabel) return;
            _lastStateLabel = label;
            string name = _enemyConfig != null && !string.IsNullOrEmpty(_enemyConfig.displayName) ? _enemyConfig.displayName : "敌人";
            Debug.Log($"[Enemy] {name}：{label}");
        }
    }
}
