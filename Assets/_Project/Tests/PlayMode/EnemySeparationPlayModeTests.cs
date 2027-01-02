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
    /// 功能扩展 v9（敌人相互识别不重叠）PlayMode 测试：
    ///   · 各关初始敌人生成互不重叠；
    ///   · 多敌人跑大量逻辑 tick 始终不占同一格（移动期间起点+目标都算占）。
    /// 注：v9.1 已回退冰墙按视觉格判定，冰墙仍按 EnemyAI.Cell 占位。
    /// </summary>
    public class EnemySeparationPlayModeTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_enemy_sep_" + System.Guid.NewGuid().ToString("N") + ".json");
            SaveService.OverridePath = _savePath;
            SaveService.Save(new SaveData
            {
                highestUnlocked = 7,
                levelBestScores = new[] { 500, 500, 500, 500, 500, 500, 500, 0 },
            }, _savePath);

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

        private static IEnumerator EnterLevel(int index)
        {
            LevelController old = LevelController.Instance;
            old.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            old.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", index));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, old); i++)
                yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, LevelController.Instance.CurrentState);
        }

        private static List<Vector2Int> OccupiedCells(EnemyAI e)
        {
            var cells = new List<Vector2Int> { e.Cell };
            if (e.IsMoving && e.OriginCell != e.Cell) cells.Add(e.OriginCell);
            return cells;
        }

        private static void AssertNoEnemyOverlap(EnemyAI[] enemies, string context)
        {
            Assert.IsNotNull(enemies);
            for (int i = 0; i < enemies.Length; i++)
            {
                if (enemies[i] == null) continue;
                List<Vector2Int> a = OccupiedCells(enemies[i]);
                for (int j = i + 1; j < enemies.Length; j++)
                {
                    if (enemies[j] == null) continue;
                    List<Vector2Int> b = OccupiedCells(enemies[j]);
                    for (int x = 0; x < a.Count; x++)
                        for (int y = 0; y < b.Count; y++)
                            Assert.AreNotEqual(a[x], b[y], $"{context}：敌人 {i} 与 {j} 重叠在 {a[x]}");
                }
            }
        }

        [UnityTest]
        public IEnumerator AllLevels_SpawnEnemies_WithoutOverlap()
        {
            int levelCount = LevelController.Instance.Config.levels.Length;
            Assert.AreEqual(8, levelCount, "应配置 8 关");
            for (int level = 0; level < levelCount; level++)
            {
                yield return EnterLevel(level);
                var lc = LevelController.Instance;
                Assert.AreEqual(30, lc.Grid.Width, $"第 {level + 1} 关宽度应为 30");
                Assert.AreEqual(30, lc.Grid.Height, $"第 {level + 1} 关高度应为 30");
                Assert.GreaterOrEqual(lc.Enemies.Length, 2, $"第 {level + 1} 关应至少 2 个敌人");
                var initial = new HashSet<Vector2Int>();
                foreach (EnemyAI e in lc.Enemies)
                    Assert.IsTrue(initial.Add(e.Cell), $"第 {level + 1} 关初始敌人重叠在 {e.Cell}");
                AssertNoEnemyOverlap(lc.Enemies, $"第 {level + 1} 关开局");
            }
        }

        [UnityTest]
        public IEnumerator ManyEnemies_StepManyTicks_NeverOccupySameCell()
        {
            yield return EnterLevel(7); // 第 8 关：6 个敌人（4 个 'E' + 2 个 enemySpawns）
            var lc = LevelController.Instance;
            Assert.AreEqual(6, lc.Enemies.Length, "第 8 关应有 6 个敌人参与压力验证");
            AssertNoEnemyOverlap(lc.Enemies, "开局");

            int ticks = 0;
            for (; ticks < 400 && lc.IsPlaying; ticks++)
            {
                lc.RunTick(ticks);
                AssertNoEnemyOverlap(lc.Enemies, $"第 {ticks} tick");
            }
            Assert.GreaterOrEqual(ticks, 30, "应在被抓前至少推进 30 个逻辑 tick 进行验证");
        }
    }
}
