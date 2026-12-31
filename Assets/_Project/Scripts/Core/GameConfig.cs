namespace BadIceCream
{
    /// <summary>
    /// L2.3 数值集中管理：所有可调的玩法数值只在这里改，不再散落在各个脚本里。
    /// 现状：静态常量类（改完需要重新编译）。
    /// 下一步（L3.1）：升级为 ScriptableObject 资产（SO_GameConfig / SO_LevelConfig），
    /// 支持进 Inspector 改、带校验与报错，不改代码。
    /// </summary>
    public static class GameConfig
    {
        // ---- 玩家 ----
        /// <summary>玩家走一格用时（秒）。越小手感越轻快。</summary>
        public const float PlayerMoveSecondsPerCell = 0.12f;

        // ---- 敌人 ----
        /// <summary>敌人每一步之间的间隔（秒）；越小追得越紧。</summary>
        public const float EnemyStepInterval = 0.45f;

        /// <summary>敌人走一格用时（秒），必须 ≤ EnemyStepInterval，否则上一步没走完就计时要乱。</summary>
        public const float EnemyMoveDuration = 0.22f;

        // ---- 得分 ----
        /// <summary>吃到 1 个水果的得分。</summary>
        public const int ScorePerFruit = 100;

        /// <summary>全部水果收集完成后的过关奖励分。</summary>
        public const int ClearBonus = 200;
    }
}
