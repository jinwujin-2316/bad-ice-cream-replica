using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 水果行为 PlayMode 测试（功能扩展 v6）：
    /// 第 1 关默认水果为静态（配置驱动、不会动）；解锁后进第 2 关含移动水果（1 秒 1 格、0.2s 补间），
    /// 不到间隔不动、过了间隔会走一格，同关静态水果保持不动。
    /// </summary>
    public class FruitBehaviorTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_fruit_save_" + System.Guid.NewGuid().ToString("N") + ".json");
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

        private static void EnterLevel(LevelController lc, int index)
        {
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", index));
            Assert.AreEqual(GameState.Playing, lc.CurrentState, "应进入游玩");
        }

        [UnityTest]
        public IEnumerator Level1_Fruits_AreStatic_FromDefaultFruitConfig()
        {
            var lc = LevelController.Instance;
            EnterLevel(lc, 0);

            Assert.Greater(lc.Fruits.Count, 0, "第 1 关应有水果");
            foreach (Fruit fruit in lc.Fruits)
            {
                Assert.IsNotNull(fruit.Config, "水果应带类型配置");
                Assert.AreEqual(FruitBehavior.Static, fruit.Behavior, "第 1 关默认水果应为静态");
                Assert.IsFalse(fruit.IsRoaming);
                Assert.AreEqual(0f, fruit.MoveInterval, 1e-4f);
            }

            yield return new WaitForSeconds(1.15f); // 超过移动水果的 1 秒间隔也不应移动

            foreach (Fruit fruit in lc.Fruits)
                Assert.AreEqual(0, fruit.MoveCount, "静态水果不应移动");
        }

        [UnityTest]
        public IEnumerator Level2_MovingFruit_MovesOncePerSecond_RoamConfigured()
        {
            SaveService.Save(new SaveData
            {
                highestUnlocked = 1,
                levelBestScores = new[] { 500, 0, 0, 0, 0, 0, 0, 0 },
            }, _savePath);
            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;

            var lc = LevelController.Instance;
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", 1));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            var level2 = LevelController.Instance;
            Assert.AreNotEqual(lc, level2, "选非当前关应重载场景");
            Assert.AreEqual(1, level2.CurrentLevelIndex);
            Assert.AreEqual(GameState.Playing, level2.CurrentState);

            // v11：开局只生成第 1 波静态水果；吃干净后才生成第 2 波移动水果
            Assert.AreEqual(1, level2.CurrentFruitWave);
            Assert.AreEqual(2, level2.FruitWaveCount);
            int staticCount = 0;
            foreach (Fruit fruit in level2.Fruits)
            {
                if (fruit == null) continue;
                Assert.AreEqual(FruitBehavior.Static, fruit.Behavior, "第 1 波应只有默认静态水果");
                staticCount++;
            }
            Assert.GreaterOrEqual(staticCount, 1, "第 2 关第 1 波应有默认静态水果");

            var wave1 = new List<Fruit>(level2.Fruits);
            foreach (Fruit fruit in wave1)
                if (fruit != null) level2.OnPlayerEnteredCell(fruit.Cell, level2.Player);
            Assert.AreEqual(2, level2.CurrentFruitWave, "第 1 波吃干净后应进入第 2 波");

            Fruit moving = null;
            foreach (Fruit fruit in level2.Fruits)
                if (fruit != null && fruit.IsRoaming) moving = fruit;
            Assert.IsNotNull(moving, "第 2 关第 2 波应生成移动水果（fruitSpawns）");
            Assert.AreEqual(1f, moving.MoveInterval, 1e-4f, "移动间隔应为配置的 1 秒/格");
            Assert.AreEqual(0.2f, moving.MoveDuration, 1e-4f, "移动补间应为配置的 0.2 秒");

            Vector2Int startCell = moving.Cell;

            // 不到 1 秒间隔：还没动
            yield return new WaitForSeconds(0.4f);
            Assert.AreEqual(0, moving.MoveCount, "不到 1 秒间隔时移动水果不应移动");

            // 累计超过 1 秒：应至少走了一格
            yield return new WaitForSeconds(1.1f);
            Assert.GreaterOrEqual(moving.MoveCount, 1, "过了 1 秒间隔后移动水果应开始移动");
            Assert.AreNotEqual(startCell, moving.Cell, "移动后所在格子应变化");

            foreach (Fruit fruit in level2.Fruits)
                if (fruit != null && fruit.Behavior == FruitBehavior.Static)
                    Assert.AreEqual(0, fruit.MoveCount, "静态水果不应移动");
        }
    }
}
