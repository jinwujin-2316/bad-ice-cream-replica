using UnityEngine;

namespace BadIceCream
{
    /// <summary>水果行为类型（功能扩展 v6 / v12）：决定水果是原地不动还是按哪种步法自主移动。</summary>
    public enum FruitBehavior
    {
        /// <summary>静态：原地不动（保留旋转/浮动表现）。</summary>
        Static,

        /// <summary>移动：每隔 moveInterval 秒随机向 上/下/左/右 试一个可走方向走一格（1 秒 1 格可由配置改）。</summary>
        Roam,

        /// <summary>跃进一格（v12）：跨过中间 1 格、落到 2 格外的直线上；中间格可以是墙/冰/角色。</summary>
        Leap,

        /// <summary>马走日（v12）：每隔 moveInterval 秒从 8 个「2+1」L 形落点里挑一个可落脚的格子跳过去。</summary>
        Knight,

        /// <summary>遇冰墙跳跃到冰墙对面（v12）：平时同 Roam 走相邻一格；掷骰方向紧贴冰墙且对面可落脚时，跳过冰墙落到对面。</summary>
        IceHop,
    }

    /// <summary>
    /// 单个水果类型的配置资产（功能扩展 v6，数据外置）：
    /// 资产位置：Assets/_Project/Config/FR_Static.asset、FR_Moving.asset 等；
    /// 由 SO_GameConfig.fruits（类型表）与 SO_GameConfig.defaultFruit（地图 'F' 用）引用；
    /// 关卡里额外摆放的水果写在 SO_LevelConfig.fruitSpawns。
    /// </summary>
    [CreateAssetMenu(fileName = "FR_New", menuName = "Bad Ice-Cream/Fruit Config")]
    public sealed class SO_FruitConfig : ScriptableObject
    {
        [Tooltip("水果类型唯一 ID（报错定位/日志用），例如 FR_Static / FR_Moving")]
        public string fruitId = "FR_New";

        [Tooltip("界面/日志显示名")]
        public string displayName = "新水果";

        [Tooltip("行为类型：Static 原地不动 / Roam 四向走一格 / Leap 跨一格落两格外 / Knight 马走日八向 / IceHop 遇冰墙跳到对面")]
        public FruitBehavior behavior = FruitBehavior.Static;

        [Header("移动节奏（Roam 生效）")]
        [Tooltip("每隔多少秒尝试走一格（例如 1 = 一秒一格）；Static 可为 0；Roam 必须 > 0")]
        [Min(0f)] public float moveInterval = 1f;

        [Tooltip("走一格补间用时（秒）；0 = 默认 0.2；Roam 时实际补间 ≤ moveInterval")]
        [Min(0f)] public float moveDuration = 0.2f;

        [Header("外观（占位球体）")]
        public Color color = new Color(1f, 0.32f, 0.42f, 1f);

        [Tooltip("占位球体缩放倍数（1 = 默认大小）")]
        [Min(0.1f)] public float scale = 1f;
    }
}
