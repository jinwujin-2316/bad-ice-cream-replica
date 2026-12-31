using System;

namespace BadIceCream
{
    /// <summary>
    /// 多关推进规则（功能扩展）：解锁 / 每关最高分 / 通关推进，全部是纯函数，不依赖 Unity 运行时，
    /// 方便 EditMode 直接测；LevelController 只负责在合适时机调用它并写档。
    /// </summary>
    public static class ProgressRules
    {
        /// <summary>
        /// 把存档里的进度字段修整成和当前关卡表一致：
        /// levelBestScores 长度对齐、负分归零、highestUnlocked 限制在 [0, levelCount-1]。
        /// 旧档 / 改关卡数量后都靠它兜底，避免越界。
        /// </summary>
        public static void Normalize(SaveData save, int levelCount)
        {
            if (save == null) return;
            if (levelCount < 0) levelCount = 0;

            if (save.bestScore < 0) save.bestScore = 0;
            if (save.clearCount < 0) save.clearCount = 0;

            if (save.levelBestScores == null) save.levelBestScores = new int[0];
            if (save.levelBestScores.Length != levelCount)
                Array.Resize(ref save.levelBestScores, levelCount);
            for (int i = 0; i < save.levelBestScores.Length; i++)
                if (save.levelBestScores[i] < 0) save.levelBestScores[i] = 0;

            int maxUnlocked = levelCount > 0 ? levelCount - 1 : 0;
            if (save.highestUnlocked < 0) save.highestUnlocked = 0;
            if (save.highestUnlocked > maxUnlocked) save.highestUnlocked = maxUnlocked;
        }

        /// <summary>该关是否已解锁（第 1 关永远解锁；过关会解锁下一关）。</summary>
        public static bool IsUnlocked(SaveData save, int levelIndex)
        {
            if (save == null || levelIndex < 0) return false;
            return levelIndex <= save.highestUnlocked;
        }

        /// <summary>该关是否有通关记录（每关最高分 > 0 即视为通关过）。</summary>
        public static bool IsCleared(SaveData save, int levelIndex)
        {
            if (save == null || save.levelBestScores == null) return false;
            if (levelIndex < 0 || levelIndex >= save.levelBestScores.Length) return false;
            return save.levelBestScores[levelIndex] > 0;
        }

        public static int ClearedCount(SaveData save)
        {
            if (save == null || save.levelBestScores == null) return 0;
            int count = 0;
            for (int i = 0; i < save.levelBestScores.Length; i++)
                if (save.levelBestScores[i] > 0) count++;
            return count;
        }

        public static int LevelBest(SaveData save, int levelIndex)
        {
            if (save == null || save.levelBestScores == null) return 0;
            if (levelIndex < 0 || levelIndex >= save.levelBestScores.Length) return 0;
            return save.levelBestScores[levelIndex];
        }

        /// <summary>配置里是否还有下一关。</summary>
        public static bool HasNextLevel(int levelIndex, int levelCount)
        {
            return levelIndex >= 0 && levelIndex + 1 < levelCount;
        }

        /// <summary>
        /// 记录一次过关：通关次数 +1、更新全局最高分与**本关**最高分、解锁下一关（如果有）。
        /// 返回的数据由 out 参数给出，方便 UI 展示「新纪录」「解锁新关卡」。
        /// </summary>
        public static void ApplyWin(SaveData save, int levelIndex, int score, int levelCount,
            out bool isNewLevelRecord, out bool unlockedNextLevel)
        {
            isNewLevelRecord = false;
            unlockedNextLevel = false;
            if (save == null || levelIndex < 0 || levelCount <= 0) return;
            if (score < 0) score = 0;

            // 先保证数组至少覆盖这关（正常流程已 Normalize，这里兜底防止越界）
            if (save.levelBestScores == null) save.levelBestScores = new int[0];
            if (save.levelBestScores.Length <= levelIndex)
                Array.Resize(ref save.levelBestScores, levelIndex + 1);
            for (int i = 0; i < save.levelBestScores.Length; i++)
                if (save.levelBestScores[i] < 0) save.levelBestScores[i] = 0;

            if (save.bestScore < 0) save.bestScore = 0;
            if (save.clearCount < 0) save.clearCount = 0;

            save.clearCount++;
            if (score > save.bestScore) save.bestScore = score;

            if (levelIndex < levelCount && score > save.levelBestScores[levelIndex])
            {
                save.levelBestScores[levelIndex] = score;
                isNewLevelRecord = true;
            }

            if (HasNextLevel(levelIndex, levelCount) && save.highestUnlocked < levelIndex + 1)
            {
                save.highestUnlocked = levelIndex + 1;
                unlockedNextLevel = true;
            }
        }
    }
}
