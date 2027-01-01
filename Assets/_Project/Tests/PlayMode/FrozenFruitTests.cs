using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 功能扩展 v8（冰封水果）PlayMode 测试：真实加载 Boot 场景——
    /// 冰墙生成碰到水果时覆盖水果格、冻住水果（不可吃、移动水果停止游走）；
    /// 破掉该格冰墙后水果解冻，可再次收集 / 继续游走。
    /// </summary>
    public class FrozenFruitTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_frozen_fruit_save_" + System.Guid.NewGuid().ToString("N") + ".json");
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

        [UnityTest]
        public IEnumerator BuildWall_TouchesFruit_FreezesIt_UntilIceBroken()
        {
            var lc = LevelController.Instance;
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", 0));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);

            var dir = new Vector2Int(1, 0);
            Fruit target = lc.Fruits[0];
            Vector2Int fromCell = target.Cell - dir;
            Assert.IsTrue(lc.Grid.IsWalkable(fromCell), "测试起点应是空地");
            int remaining = lc.RemainingFruits;
            int score = lc.Score;

            // 造冰：射线碰到水果 → 冻住水果、停在水果格
            IceActionResult built = lc.UseIceAction(fromCell, dir);
            Assert.AreEqual(IceActionType.Build, built.Type);
            Assert.AreEqual(target.Cell, built.Cells[0], "冰墙第一格应就是水果格");
            Assert.IsTrue(target.IsFrozen, "碰到水果应把水果冻住");
            Assert.IsTrue(lc.Grid.IsIce(target.Cell), "水果格应生成冰块");
            Assert.AreEqual(remaining, lc.RemainingFruits, "冰封不算吃掉水果");
            Assert.AreEqual(score, lc.Score, "冰封不得分");

            IceBlock frozenBlock = null;
            foreach (IceBlock block in UnityEngine.Object.FindObjectsByType<IceBlock>(FindObjectsSortMode.None))
                if (block.Cell == target.Cell) frozenBlock = block;
            Assert.IsNotNull(frozenBlock, "水果格应有 IceBlock 实体");
            Assert.IsTrue(frozenBlock.IsFrozenFruit, "冰封水果的冰块应标记为半透明冰壳");

            // 玩家进入（或水果在冰里）：冻住时不能被收集
            lc.OnPlayerEnteredCell(target.Cell, lc.Player);
            Assert.AreEqual(remaining, lc.RemainingFruits, "冰封水果不能被收集");
            Assert.AreEqual(score, lc.Score, "冰封水果不能得分");

            // 破冰：解冻后可收集
            IceActionResult broken = lc.UseIceAction(fromCell, dir);
            Assert.AreEqual(IceActionType.Break, broken.Type);
            Assert.IsFalse(target.IsFrozen, "破掉冰墙后水果应解冻");
            Assert.IsFalse(lc.Grid.IsIce(target.Cell), "水果格冰层应解除");

            lc.OnPlayerEnteredCell(target.Cell, lc.Player);
            Assert.AreEqual(remaining - 1, lc.RemainingFruits, "解冻后水果应能被收集");
            Assert.AreEqual(score + ScoreRules.ScoreForFruit(lc.Config), lc.Score, "解冻后收集应正常得分");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FrozenMovingFruit_StopsRoaming_AndResumesAfterBreak()
        {
            SaveService.Save(new SaveData
            {
                highestUnlocked = 1,
                levelBestScores = new[] { 500, 0, 0, 0 },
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
            Assert.AreEqual(GameState.Playing, level2.CurrentState);

            Fruit moving = null;
            foreach (Fruit fruit in level2.Fruits)
                if (fruit != null && fruit.IsRoaming) moving = fruit;
            Assert.IsNotNull(moving, "第 2 关应有移动水果");

            var dir = new Vector2Int(1, 0);
            Vector2Int fromCell = moving.Cell - dir;
            Assert.IsTrue(level2.Grid.IsWalkable(fromCell), "移动水果左侧应是空地");

            IceActionResult built = level2.UseIceAction(fromCell, dir);
            Assert.AreEqual(IceActionType.Build, built.Type);
            Assert.AreEqual(moving.Cell, built.Cells[0], "冰墙应停在并覆盖移动水果格");
            Assert.IsTrue(moving.IsFrozen);

            // 超过一个移动间隔（1 秒）仍不游走、格子不变
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(0, moving.MoveCount, "冰封期间移动水果不应游走");
            Assert.IsTrue(moving.IsFrozen);

            level2.UseIceAction(fromCell, dir); // 破冰解冻
            Assert.IsFalse(moving.IsFrozen, "破冰后应解冻");

            yield return new WaitForSeconds(1.5f);
            Assert.GreaterOrEqual(moving.MoveCount, 1, "解冻后移动水果应恢复游走");
        }
    }
}
