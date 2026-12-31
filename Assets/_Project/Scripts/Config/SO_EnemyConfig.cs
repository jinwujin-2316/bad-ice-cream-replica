using UnityEngine;

namespace BadIceCream
{
    /// <summary>敌人行为类型（功能扩展 v4）：决定这一种敌人在每一步怎么选下一格。</summary>
    public enum EnemyBehavior
    {
        /// <summary>范围追击：玩家在 aggroRange 内用 BFS 追；范围外或被冰墙堵死时原地左右/上下巡逻。</summary>
        RangeChaser,

        /// <summary>纯巡逻：只沿左右或上下来回巡逻，不主动追人（玩家撞上来会被抓住）。</summary>
        Patroller,

        /// <summary>巡逻哨兵：巡逻时如果玩家正好在它「面前」（当前朝向的直线上且视线无墙/冰阻挡）→ 锁定冲锋追击，追不到再回巡逻。</summary>
        Sentry,
    }

    /// <summary>
    /// 单个敌人类型的配置资产（功能扩展 v4，数据外置）：
    /// 资产位置：Assets/_Project/Config/EN_Chaser.asset、EN_Patroller.asset、EN_Sentry.asset 等；
    /// 由 SO_GameConfig.enemies（类型表）与 SO_GameConfig.defaultEnemy（地图 'E' 用）引用，
    /// 关卡里额外摆放的敌人写在 SO_LevelConfig.enemySpawns。
    /// </summary>
    [CreateAssetMenu(fileName = "EN_New", menuName = "Bad Ice-Cream/Enemy Config")]
    public sealed class SO_EnemyConfig : ScriptableObject
    {
        [Tooltip("敌人类型唯一 ID（报错定位/日志用），例如 EN_Chaser")]
        public string enemyId = "EN_New";

        [Tooltip("界面/日志显示名")]
        public string displayName = "新敌人";

        [Tooltip("行为类型：RangeChaser 范围追击 / Patroller 纯巡逻 / Sentry 巡逻+看见玩家冲锋")]
        public EnemyBehavior behavior = EnemyBehavior.RangeChaser;

        [Header("移动节奏")]
        [Tooltip("每一步之间的间隔（秒）；0 = 使用 SO_GameConfig.enemyStepInterval 全局默认")]
        [Min(0f)] public float stepInterval = 0f;

        [Tooltip("走一格用时（秒）；0 = 使用 SO_GameConfig.enemyMoveDuration 全局默认；必须 ≤ 实际使用的 stepInterval")]
        [Min(0f)] public float moveDuration = 0f;

        [Header("行为参数")]
        [Tooltip("RangeChaser 生效：与玩家的曼哈顿距离 ≤ 此值才追击；0 = 不限距离（始终追击）")]
        [Min(0)] public int aggroRange = 0;

        [Tooltip("Sentry 生效：前后左右直视的最大距离（格）；0 = 整条直线直到被墙/冰挡住")]
        [Min(0)] public int viewRange = 0;

        [Header("哨兵冲锋（Sentry）")]
        [Tooltip("一次冲锋连续快速移动的格数（≥1）；冲锋结束后进入技能冷却")]
        [Min(1)] public int chargeCells = 2;

        [Tooltip("冲锋时每格的补间与间隔（秒），越小冲得越快；0 = 用 0.08")]
        [Min(0f)] public float chargeStepDuration = 0.08f;

        [Tooltip("一次冲锋结束后的技能冷却（秒），冷却期间不能再次冲锋（照常巡逻）")]
        [Min(0f)] public float chargeCooldown = 2.5f;

        [Header("外观（占位方块）")]
        public Color color = new Color(0.55f, 0.26f, 0.86f, 1f);

        [Tooltip("占位方块缩放倍数（1 = 与玩家同量级）")]
        [Min(0.1f)] public float scale = 1f;
    }
}
