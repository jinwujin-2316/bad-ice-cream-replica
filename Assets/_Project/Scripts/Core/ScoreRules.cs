namespace BadIceCream
{
    /// <summary>
    /// 得分规则（L3.3 抽出为纯函数）：把「数值计算」从流程里分离出来，方便 EditMode 单元测试。
    /// 数值本身来自 SO_GameConfig（L3.1）。
    /// </summary>
    public static class ScoreRules
    {
        public static int ScoreForFruit(SO_GameConfig config) => config.scorePerFruit;

        public static int ClearBonus(SO_GameConfig config) => config.clearBonus;

        /// <summary>吃完 totalFruits 个水果并过关时的理论总分。</summary>
        public static int TotalScoreIfCleared(int totalFruits, SO_GameConfig config)
        {
            return totalFruits * ScoreForFruit(config) + ClearBonus(config);
        }
    }
}
