using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 敌人实体外壳（功能扩展 v4 重构后只做通用外壳；v5 支持 Brain 改写节奏与冷却计时；v7 改为固定 tick + 多目标）：
    ///   1. 按自己的 SO_EnemyConfig 节奏（stepInterval / moveDuration，填 0 时回退到 SO_GameConfig 全局默认）走格；
    ///   2. 每个逻辑 tick 由 LevelController 调用 AdvanceTick：推进 Brain 的 Tick（冷却）、移动补间与步进计时；
    ///   3. 每步把「怎么走」委托给 IEnemyBrain，上下文带上**全部玩家**的格子（EnemyBrainContext.PlayerCells），
    ///      Brain 自己决定追谁 / 看见谁冲谁；加新敌人类型 = 新建配置资产 + 新建 Brain 类，不改这里；
    ///   4. 到达格子后通知 LevelController 判定是否抓到玩家。
    /// 表现层（位置插值）留在 Update，只读逻辑进度，不影响规则。
    /// </summary>
    public sealed class EnemyAI : MonoBehaviour
    {
        /// <summary>当前所在格子（开始移动时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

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

            var ctx = new EnemyBrainContext(_controller.Grid, Cell, playerCells, _enemyConfig);
            Vector2Int? next = _brain.Decide(ctx);

            // 本次决策允许 Brain 改写节奏（例如哨兵冲锋：步进/补间都变快；0 表示用默认）
            _activeStepInterval = _brain.StepIntervalOverride > 0f ? _brain.StepIntervalOverride : StepInterval;
            _activeMoveDuration = _brain.MoveDurationOverride > 0f ? _brain.MoveDurationOverride : MoveDuration;

            LogStateIfChanged();

            if (next == null) return;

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
