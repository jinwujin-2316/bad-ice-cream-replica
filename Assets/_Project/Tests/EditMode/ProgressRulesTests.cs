using NUnit.Framework;

namespace BadIceCream.Tests
{
    /// <summary>多关推进规则测试（功能扩展）：修整、解锁判断、过关写进度与解锁下一关。</summary>
    public class ProgressRulesTests
    {
        [Test]
        public void Normalize_AlignsArrayToLevelCount_AndClampsValues()
        {
            var save = new SaveData
            {
                bestScore = -10,
                clearCount = -3,
                highestUnlocked = 99,
                levelBestScores = new[] { -5, 300 },
            };

            ProgressRules.Normalize(save, 4);

            Assert.AreEqual(0, save.bestScore);
            Assert.AreEqual(0, save.clearCount);
            Assert.AreEqual(3, save.highestUnlocked, "highestUnlocked 应被限制到最后一关下标");
            Assert.AreEqual(4, save.levelBestScores.Length, "每关最高分数组长度应对齐关卡数量");
            Assert.AreEqual(0, save.levelBestScores[0], "负分应归零");
            Assert.AreEqual(300, save.levelBestScores[1]);
            Assert.AreEqual(0, save.levelBestScores[3]);
        }

        [Test]
        public void Normalize_ShrinksArray_WhenLevelsRemoved()
        {
            var save = new SaveData { highestUnlocked = 3, levelBestScores = new[] { 500, 600, 700, 800 } };

            ProgressRules.Normalize(save, 2);

            Assert.AreEqual(2, save.levelBestScores.Length);
            Assert.AreEqual(1, save.highestUnlocked, "关卡变少后解锁进度不应越界");
        }

        [Test]
        public void Normalize_NullSaveOrZeroLevels_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => ProgressRules.Normalize(null, 4));

            var save = new SaveData();
            Assert.DoesNotThrow(() => ProgressRules.Normalize(save, 0));
            Assert.AreEqual(0, save.levelBestScores.Length);
            Assert.AreEqual(0, save.highestUnlocked);
        }

        [Test]
        public void NewSave_OnlyFirstLevelUnlocked()
        {
            var save = new SaveData();
            ProgressRules.Normalize(save, 4);

            Assert.IsTrue(ProgressRules.IsUnlocked(save, 0));
            Assert.IsFalse(ProgressRules.IsUnlocked(save, 1));
            Assert.IsFalse(ProgressRules.IsUnlocked(save, 2));
            Assert.IsFalse(ProgressRules.IsUnlocked(save, -1), "负下标不应视为已解锁");
            Assert.AreEqual(0, ProgressRules.ClearedCount(save));
        }

        [Test]
        public void ApplyWin_FirstClear_RecordsScore_UnlocksNextLevel_AndCounts()
        {
            var save = new SaveData();
            ProgressRules.Normalize(save, 4);

            ProgressRules.ApplyWin(save, 0, 500, 4, out bool isNewRecord, out bool unlockedNext);

            Assert.AreEqual(1, save.clearCount);
            Assert.AreEqual(500, save.bestScore);
            Assert.AreEqual(500, save.levelBestScores[0]);
            Assert.IsTrue(isNewRecord);
            Assert.IsTrue(unlockedNext);
            Assert.AreEqual(1, save.highestUnlocked);
            Assert.IsTrue(ProgressRules.IsUnlocked(save, 1));
            Assert.IsTrue(ProgressRules.IsCleared(save, 0));
            Assert.AreEqual(1, ProgressRules.ClearedCount(save));
        }

        [Test]
        public void ApplyWin_LowerScore_IsNotNewRecord_ButStillCountsClear()
        {
            var save = new SaveData { clearCount = 1, bestScore = 500, highestUnlocked = 1, levelBestScores = new[] { 500, 0, 0, 0 } };

            ProgressRules.ApplyWin(save, 0, 300, 4, out bool isNewRecord, out bool unlockedNext);

            Assert.IsFalse(isNewRecord, "低于本关最高分不算新纪录");
            Assert.IsFalse(unlockedNext, "第 2 关已解锁，不重复解锁");
            Assert.AreEqual(500, save.levelBestScores[0], "本关最高分保留较大值");
            Assert.AreEqual(500, save.bestScore);
            Assert.AreEqual(2, save.clearCount, "过关次数照常 +1");
        }

        [Test]
        public void ApplyWin_HigherScore_BeatsGlobalAndLevelRecord()
        {
            var save = new SaveData { clearCount = 2, bestScore = 500, highestUnlocked = 1, levelBestScores = new[] { 500, 0, 0, 0 } };

            ProgressRules.ApplyWin(save, 1, 600, 4, out bool isNewRecord, out bool unlockedNext);

            Assert.IsTrue(isNewRecord);
            Assert.IsTrue(unlockedNext);
            Assert.AreEqual(600, save.levelBestScores[1]);
            Assert.AreEqual(600, save.bestScore);
            Assert.AreEqual(2, save.highestUnlocked, "第 2 关过关应解锁第 3 关");
        }

        [Test]
        public void ApplyWin_OnLastLevel_DoesNotUnlockBeyondRange()
        {
            var save = new SaveData { highestUnlocked = 3, levelBestScores = new[] { 500, 600, 700, 0 } };

            ProgressRules.ApplyWin(save, 3, 800, 4, out bool isNewRecord, out bool unlockedNext);

            Assert.IsTrue(isNewRecord);
            Assert.IsFalse(unlockedNext, "最后一关没有下一关可解锁");
            Assert.AreEqual(3, save.highestUnlocked);
            Assert.AreEqual(800, save.levelBestScores[3]);
            Assert.AreEqual(4, ProgressRules.ClearedCount(save));
        }

        [Test]
        public void HasNextLevel_MatchesLevelCount()
        {
            Assert.IsTrue(ProgressRules.HasNextLevel(0, 4));
            Assert.IsTrue(ProgressRules.HasNextLevel(2, 4));
            Assert.IsFalse(ProgressRules.HasNextLevel(3, 4));
            Assert.IsFalse(ProgressRules.HasNextLevel(0, 1));
            Assert.IsFalse(ProgressRules.HasNextLevel(-1, 4));
        }

        [Test]
        public void ApplyWin_WithNullSave_IsSafe()
        {
            Assert.DoesNotThrow(() => ProgressRules.ApplyWin(null, 0, 500, 4, out bool isNewRecord, out bool unlockedNext));
            Assert.IsFalse(ProgressRules.IsUnlocked(null, 0));
            Assert.AreEqual(0, ProgressRules.LevelBest(null, 0));
        }
    }
}
