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
    /// 多敌人类型 PlayMode 测试（功能扩展 v4）：
    /// 关卡里 'E' 生成默认敌人（范围追击），enemySpawns 生成指定类型（第 1 关放巡逻者）；
    /// 各敌人拿到自己的 SO_EnemyConfig 与对应 Brain；解锁后进入第 2 关可验证哨兵（SentryBrain）。
    /// </summary>
    public class EnemyAiTypesTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_enemy_save_" + System.Guid.NewGuid().ToString("N") + ".json");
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
        public IEnumerator Level1_SpawnsDefaultChasers_AndConfiguredPatroller()
        {
            var lc = LevelController.Instance;
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", 0));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);

            SO_LevelConfig level = lc.CurrentLevel;
            int spawnCount = level.enemySpawns != null ? level.enemySpawns.Length : 0;
            Assert.GreaterOrEqual(spawnCount, 1, "第 1 关应配置至少 1 个额外敌人");
            Assert.AreEqual(lc.Grid.EnemyStarts.Count + spawnCount, lc.Enemies.Length,
                "敌人数 = 地图 'E' 默认敌人 + enemySpawns 指定敌人");

            int chasers = 0, patrollers = 0;
            foreach (EnemyAI enemy in lc.Enemies)
            {
                Assert.IsNotNull(enemy.EnemyConfig, "每个敌人都应带自己的敌人类型配置");
                Assert.IsNotNull(enemy.Brain);
                if (enemy.Brain is ChaserBrain) chasers++;
                if (enemy.Brain is PatrollerBrain) patrollers++;
            }
            Assert.AreEqual(lc.Grid.EnemyStarts.Count, chasers, "'E' 应生成默认类型（范围追击）");
            Assert.AreEqual(spawnCount, patrollers, "第 1 关的 enemySpawns 应生成巡逻者");

            foreach (EnemySpawn spawn in level.enemySpawns)
            {
                bool found = false;
                foreach (EnemyAI enemy in lc.Enemies)
                {
                    if (enemy.Cell != new Vector2Int(spawn.x, spawn.y)) continue;
                    found = true;
                    Assert.AreSame(spawn.enemy, enemy.EnemyConfig, "spawn 坐标上的敌人应使用指定配置");
                    Assert.IsTrue(enemy.StepInterval > 0f && enemy.MoveDuration > 0f, "节奏应解析出有效值");
                }
                Assert.IsTrue(found, $"({spawn.x},{spawn.y}) 应生成敌人");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Level2_ContainsSentryBrain_AfterUnlock()
        {
            // 预置存档解锁第 2 关，重新加载场景后进入第 2 关（非当前关 → 重载换关）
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
            Assert.AreNotSame(lc, level2, "选非当前关应重载场景");
            Assert.AreEqual(1, level2.CurrentLevelIndex);
            Assert.AreEqual(GameState.Playing, level2.CurrentState);

            bool hasSentry = false;
            var kinds = new List<string>();
            foreach (EnemyAI enemy in level2.Enemies)
            {
                if (enemy.Brain is SentryBrain) hasSentry = true;
                kinds.Add(enemy.Brain != null ? enemy.Brain.GetType().Name : "null");
            }
            Assert.IsTrue(hasSentry, "第 2 关应配置哨兵（SentryBrain），实际：" + string.Join(",", kinds));
        }
    }
}
