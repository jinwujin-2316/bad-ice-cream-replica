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
    /// 功能扩展 v9（敌人相互识别不重叠 + 冰墙按视觉格判定）PlayMode 测试：
    ///   · 各关初始敌人生成互不重叠；
    ///   · 多敌人跑大量逻辑 tick 始终不占同一格（移动期间起点+目标都算占）；
    ///   · 敌人刚起步、视觉还在旧格时造冰：冰墙可以正常生成并穿过敌人预定目标格，敌人被挡回起点格不穿模。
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
                highestUnlocked = 3,
                levelBestScores = new[] { 500, 500, 500, 0 },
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
            for (int level = 0; level < 4; level++)
            {
                yield return EnterLevel(level);
                var lc = LevelController.Instance;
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
            yield return EnterLevel(3); // 第 4 关：4 个敌人（3 个 'E' + 1 个 enemySpawns）
            var lc = LevelController.Instance;
            Assert.AreEqual(4, lc.Enemies.Length, "第 4 关应有 4 个敌人参与压力验证");
            AssertNoEnemyOverlap(lc.Enemies, "开局");

            int ticks = 0;
            for (; ticks < 400 && lc.IsPlaying; ticks++)
            {
                lc.RunTick(ticks);
                AssertNoEnemyOverlap(lc.Enemies, $"第 {ticks} tick");
            }
            Assert.GreaterOrEqual(ticks, 30, "应在被抓前至少推进 30 个逻辑 tick 进行验证");
        }

        [UnityTest]
        public IEnumerator IceWall_DuringEnemyMove_BuildsAndBlocksEnemyBack()
        {
            yield return EnterLevel(0);
            var lc = LevelController.Instance;

            EnemyAI moving = null;
            Vector2Int dir = Vector2Int.zero;       // 敌人移动方向 origin → target
            Vector2Int from = Vector2Int.zero;      // 玩家造冰起点（target 前进方向那一格）
            Vector2Int origin = Vector2Int.zero;

            // 推进直到某个敌人刚开始移动（视觉还在起点格、目标格已预定），且目标格前方有空地可从正面造冰
            for (int tick = 0; tick < 300 && moving == null; tick++)
            {
                lc.RunTick(tick);
                if (!lc.IsPlaying) break;
                foreach (EnemyAI e in lc.Enemies)
                {
                    if (e == null || !e.IsMoving || e.VisualCell != e.OriginCell || e.Cell == e.OriginCell) continue;
                    Vector2Int d = e.Cell - e.OriginCell;
                    Vector2Int f = e.Cell + d;
                    bool occupied = false;
                    foreach (PlayerController p in lc.Players)
                        if (p != null && (p.Cell == f || p.Cell == e.Cell)) occupied = true;
                    foreach (EnemyAI other in lc.Enemies)
                        if (other != null && !ReferenceEquals(other, e) && other.VisualCell == e.Cell) occupied = true;
                    if (!lc.Grid.IsWalkable(f) || lc.Grid.IsIce(e.Cell) || occupied) continue;

                    moving = e;
                    dir = d;
                    origin = e.OriginCell;
                    from = f;
                    break;
                }
            }

            Assert.IsNotNull(moving, "应能找到刚起步、视觉仍在起点格的敌人");
            Vector2Int target = moving.Cell;
            Assert.AreEqual(origin + dir, target);
            Assert.AreEqual(origin, moving.VisualCell, "起步瞬间视觉格应是起点格");

            // 旧规则把 target 当占位 → 从正面朝敌人造冰会停在 target 前（front 被占 → None）；
            // 新规则按视觉格判定 → target 尚空，冰墙正常生成并把敌人挡回起点格
            IceActionResult built = lc.UseIceAction(from, -dir);
            Assert.AreEqual(IceActionType.Build, built.Type, "敌人移动瞬间从正面也应能造冰");
            Assert.AreEqual(target, built.Cells[0], "冰墙第一格应是敌人正在进入的目标格");
            Assert.IsTrue(lc.Grid.IsIce(target), "目标格应生成冰层");
            Assert.IsFalse(built.Cells.Contains(origin), "冰墙不应盖住敌人视觉所在的起点格");
            Assert.AreEqual(origin, moving.Cell, "被冰挡住的敌人应退回起点格，不能卡进冰里");
            Assert.AreEqual(origin, moving.VisualCell);
            AssertNoEnemyOverlap(lc.Enemies, "被冰挡回后");
        }
    }
}
