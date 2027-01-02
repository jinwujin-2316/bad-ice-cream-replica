using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 功能扩展 v11（水果按类型分波生成）PlayMode 测试：
    ///   · 开局只生成第 1 种水果，吃干净后才生成第 2 种，全部吃完才过关；
    ///   · 第 2 波计划出生格被冰占用时自动挪到最近空格，不叠进冰里；
    ///   · 单波关卡（第 1 关）行为不变。
    /// </summary>
    public class FruitWaveSpawnTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_wave_" + System.Guid.NewGuid().ToString("N") + ".json");
            SaveService.OverridePath = _savePath;

            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;
            Assert.IsNotNull(LevelController.Instance);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            yield return null;
            SaveService.OverridePath = null;
            if (File.Exists(_savePath)) File.Delete(_savePath);
            yield return null;
        }

        private static IEnumerator EnterLevel(int index, string savePath)
        {
            if (index > 0)
            {
                SaveService.Save(new SaveData
                {
                    highestUnlocked = index,
                    levelBestScores = new[] { 500, 0, 0, 0, 0, 0, 0, 0 },
                }, savePath);
                SceneManager.LoadScene("Boot");
                yield return null;
                yield return null;
            }

            LevelController old = LevelController.Instance;
            old.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            old.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", index));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, old); i++)
                yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, LevelController.Instance.CurrentState);
        }

        private static void EatOne(LevelController lc, Fruit fruit)
        {
            lc.OnPlayerEnteredCell(fruit.Cell, lc.Player);
        }

        [UnityTest]
        public IEnumerator Level2_FirstTypeEatenClean_ThenSpawnsSecondType_ThenWins()
        {
            yield return EnterLevel(1, _savePath);
            var lc = LevelController.Instance;

            Assert.AreEqual(1, lc.CurrentFruitWave, "开局应是第 1 波");
            Assert.AreEqual(2, lc.FruitWaveCount, "第 2 关应配置 2 波水果");
            int total = lc.TotalFruits;
            Assert.AreEqual(total, lc.RemainingFruits, "开局 HUD 剩余数应包含尚未生成的后续波次");
            Assert.AreEqual(5, total, "第 2 关 4 个 F + 1 个 fruitSpawns");
            foreach (Fruit f in lc.Fruits)
            {
                Assert.AreEqual("FR_Static", f.Config.fruitId, "第 1 波应只有静态水果");
                Assert.IsFalse(f.IsRoaming);
            }
            Assert.IsFalse(lc.Fruits.Any(f => f.IsRoaming), "开局不应生成移动水果");

            // 吃完前 3 个静态水果：仍在第 1 波，未过关
            for (int i = 0; i < 3; i++)
            {
                var f = lc.Fruits[0];
                EatOne(lc, f);
                Assert.AreEqual(1, lc.CurrentFruitWave);
                Assert.AreEqual(total - (i + 1), lc.RemainingFruits);
                Assert.AreEqual(GameState.Playing, lc.CurrentState);
            }

            // 吃掉第 1 波最后一个：立即生成第 2 波移动水果，但不判过关
            EatOne(lc, lc.Fruits[0]);
            Assert.AreEqual(2, lc.CurrentFruitWave, "第 1 种吃干净后应进入第 2 波");
            Assert.AreEqual(1, lc.Fruits.Count, "第 2 波应有 1 个移动水果");
            Assert.AreEqual("FR_Moving", lc.Fruits[0].Config.fruitId);
            Assert.IsTrue(lc.Fruits[0].IsRoaming);
            Assert.AreEqual(1, lc.RemainingFruits);
            Assert.AreEqual(4 * ScoreRules.ScoreForFruit(lc.Config), lc.Score, "第 1 波 4 个水果计分不变");
            Assert.AreEqual(GameState.Playing, lc.CurrentState, "还有第 2 波时不应过关");

            // 吃掉第 2 波：全部波次清空才过关，得分含通关奖励
            EatOne(lc, lc.Fruits[0]);
            Assert.AreEqual(0, lc.RemainingFruits);
            Assert.AreEqual(GameState.Result, lc.CurrentState);
            Assert.AreEqual(ScoreRules.TotalScoreIfCleared(total, lc.Config), lc.Score);
        }

        [UnityTest]
        public IEnumerator Level2_Wave2SpawnCellOccupiedByIce_RelocatesToNearestFreeCell()
        {
            yield return EnterLevel(1, _savePath);
            var lc = LevelController.Instance;

            // 在第 2 波计划出生格 (15,25) 提前造冰墙（从 (15,26) 向上）
            Vector2Int preferred = new Vector2Int(15, 25);
            IceActionResult iced = lc.UseIceAction(new Vector2Int(15, 26), new Vector2Int(0, -1));
            Assert.AreEqual(IceActionType.Build, iced.Type);
            Assert.IsTrue(lc.Grid.IsIce(preferred));

            var wave1 = new List<Fruit>(lc.Fruits);
            foreach (Fruit f in wave1) EatOne(lc, f);

            Assert.AreEqual(2, lc.CurrentFruitWave);
            Assert.AreEqual(1, lc.Fruits.Count);
            Fruit spawned = lc.Fruits[0];
            Assert.IsTrue(spawned.IsRoaming, "第 2 波应生成移动水果");
            Assert.AreNotEqual(preferred, spawned.Cell, "计划格被冰占用时应挪到最近空格");
            Assert.IsTrue(lc.Grid.IsWalkable(spawned.Cell), "生成格必须可走且无冰");
            Assert.LessOrEqual(Mathf.Abs(spawned.Cell.x - preferred.x) + Mathf.Abs(spawned.Cell.y - preferred.y), 1,
                "应挪到紧邻的最近空格");
        }

        [UnityTest]
        public IEnumerator Level1_SingleWave_ClearingAllFruits_Wins()
        {
            yield return EnterLevel(0, _savePath);
            var lc = LevelController.Instance;

            Assert.AreEqual(1, lc.FruitWaveCount, "第 1 关无 fruitSpawns，只有 1 波");
            Assert.AreEqual(1, lc.CurrentFruitWave);
            int total = lc.TotalFruits;
            while (lc.Fruits.Count > 0 && lc.CurrentState == GameState.Playing)
                EatOne(lc, lc.Fruits[0]);

            Assert.AreEqual(GameState.Result, lc.CurrentState);
            Assert.AreEqual(0, lc.RemainingFruits);
            Assert.AreEqual(ScoreRules.TotalScoreIfCleared(total, lc.Config), lc.Score);
        }
    }
}
