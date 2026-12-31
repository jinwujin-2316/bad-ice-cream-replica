using UnityEngine;

namespace BadIceCream
{
    /// <summary>
    /// 敌人实体外壳（功能扩展 v4 重构后只做通用外壳）：
    ///   1. 按自己的 SO_EnemyConfig 节奏（stepInterval / moveDuration，填 0 时回退到 SO_GameConfig 全局默认）走格；
    ///   2. 每步把「怎么走」委托给 IEnemyBrain（ChaserBrain 范围追击 / PatrollerBrain 纯巡逻 / SentryBrain 巡逻+看见冲锋）；
    ///   3. 到达格子后通知 LevelController 判定是否抓到玩家。
    /// 不再包含任何具体 AI 逻辑；加新敌人类型 = 新建配置资产 + 新建 Brain 类，不改这里。
    /// 状态变化时会打一条 [Enemy] 日志（如「范围追击者：追击中」），方便 Console 核对行为。
    /// </summary>
    public sealed class EnemyAI : MonoBehaviour
    {
        /// <summary>当前所在格子（开始移动时就更新为目标格）。</summary>
        public Vector2Int Cell { get; private set; }

        /// <summary>这个敌人的类型配置（校验/测试/日志用）。</summary>
        public SO_EnemyConfig EnemyConfig => _enemyConfig;

        /// <summary>当前决策器（测试可直接判断类型，如 Assert.IsInstanceOf&lt;PatrollerBrain&gt;）。</summary>
        public IEnemyBrain Brain => _brain;

        /// <summary>外部可读的一行行为状态（如「追击中」「巡逻中 · 左右」）。</summary>
        public string StateLabel => _brain != null ? _brain.StateLabel : "待机";

        /// <summary>实际使用的步进间隔：敌人资产优先，填 0 回退到全局默认。</summary>
        public float StepInterval => _enemyConfig != null && _enemyConfig.stepInterval > 0f
            ? _enemyConfig.stepInterval
            : _controller.Config.enemyStepInterval;

        /// <summary>实际使用的走一格耗时：敌人资产优先，填 0 回退到全局默认。</summary>
        public float MoveDuration => _enemyConfig != null && _enemyConfig.moveDuration > 0f
            ? _enemyConfig.moveDuration
            : _controller.Config.enemyMoveDuration;

        private LevelController _controller;
        private SO_EnemyConfig _enemyConfig;
        private IEnemyBrain _brain;
        private string _lastStateLabel = "";
        private bool _moving;
        private float _elapsed;
        private float _timer;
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
            _lastStateLabel = _brain.StateLabel;
        }

        private void Update()
        {
            if (_controller == null || !_controller.IsPlaying) return;

            if (_moving)
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / MoveDuration);
                transform.position = Vector3.Lerp(_from, _to, t);
                if (t >= 1f)
                {
                    _moving = false;
                    _controller.OnEnemyEnteredCell(Cell, this);
                }
                return;
            }

            _timer += Time.deltaTime;
            if (_timer < StepInterval) return;
            _timer = 0f;
            TryStep();
        }

        private void TryStep()
        {
            PlayerController player = _controller.Player;
            if (player == null || _brain == null) return;

            var ctx = new EnemyBrainContext(_controller.Grid, Cell, player.Cell, _enemyConfig);
            Vector2Int? next = _brain.Decide(ctx);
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
