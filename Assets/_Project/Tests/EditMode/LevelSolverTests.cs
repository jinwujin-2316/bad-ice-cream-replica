using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>L4.1 求解器测试：最少步数正确、路线合法、不可解与状态上限如实上报、结果可复现。</summary>
    public class LevelSolverTests
    {
        // 5×5：P(1,1)，F(3,1) 与 F(1,3)。先吃哪个都是 2 步 + 4 步 = 6 步
        private static readonly string[] TwoFruitMap =
        {
            "#####",
            "#P.F#",
            "#...#",
            "#F..#",
            "#####",
        };

        // 5×6：右侧水果被墙完全封死，不可达
        private static readonly string[] BlockedMap =
        {
            "#####",
            "#P#F#",
            "#.#.#",
            "#.###",
            "#####",
        };

        // 5×5：水果就在必经之路上，经过即吃掉，不应多绕路
        private static readonly string[] OnPathFruitMap =
        {
            "#####",
            "#P..#",
            "#.#.#",
            "#..F#",
            "#####",
        };

        [Test]
        public void TwoFruits_MinimumMovesIsSix_AndPathIsValid()
        {
            SolveResult r = LevelSolver.Solve(TwoFruitMap);

            Assert.IsTrue(r.Solved);
            Assert.AreEqual(6, r.Moves);
            Assert.AreEqual(6, r.MoveSequence.Length);
            Assert.AreEqual(r.Moves + 1, r.Path.Count, "路径格数应为 步数+1");
            Assert.Greater(r.StatesExplored, 0);

            // 路径逐步检查：每一步都走一格、不穿墙、最终停在水果上，且经过所有水果
            var visitedFruits = new HashSet<Vector2Int>();
            for (int i = 1; i < r.Path.Count; i++)
            {
                Vector2Int prev = r.Path[i - 1];
                Vector2Int cur = r.Path[i];
                int manhattan = Mathf.Abs(cur.x - prev.x) + Mathf.Abs(cur.y - prev.y);
                Assert.AreEqual(1, manhattan, $"第 {i} 步不是相邻格：{prev} → {cur}");

                char ch = TwoFruitMap[cur.y][cur.x];
                Assert.AreNotEqual('#', ch, $"第 {i} 步走到墙上：{cur}");
                if (ch == 'F') visitedFruits.Add(cur);
            }
            Assert.AreEqual(2, visitedFruits.Count, "最优路线应恰好经过全部 2 个水果");
        }

        [Test]
        public void SameMap_SolvesIdentically_EveryTime()
        {
            SolveResult a = LevelSolver.Solve(TwoFruitMap);
            SolveResult b = LevelSolver.Solve(TwoFruitMap);

            Assert.AreEqual(a.Moves, b.Moves);
            Assert.AreEqual(a.MoveSequence, b.MoveSequence, "同输入应得到同路线（确定性）");
        }

        [Test]
        public void UnreachableFruit_ReportsUnsolvable_WithFullStateCount()
        {
            SolveResult r = LevelSolver.Solve(BlockedMap);

            Assert.IsFalse(r.Solved);
            Assert.AreEqual(-1, r.Moves);
            Assert.IsTrue(r.Note.Contains("不可解"), $"应说明不可解，实际：{r.Note}");
            Assert.Greater(r.StatesExplored, 0, "不可解时也要报告搜索过的状态数");
        }

        [Test]
        public void StateLimitExceeded_ReportsHonestly_InsteadOfFakeResult()
        {
            SolveResult r = LevelSolver.Solve(TwoFruitMap, maxStates: 2);

            Assert.IsFalse(r.Solved);
            Assert.IsTrue(r.Note.Contains("超过上限"), $"应说明超限，实际：{r.Note}");
            Assert.LessOrEqual(r.StatesExplored, 2);
        }

        [Test]
        public void FruitOnTheWay_IsCollectedWithoutDetour()
        {
            SolveResult r = LevelSolver.Solve(OnPathFruitMap);

            Assert.IsTrue(r.Solved);
            // P(1,1) → F(3,3)：曼哈顿距离 4；只要 4 步就够
            Assert.AreEqual(4, r.Moves);
        }

        [Test]
        public void IceBlock_IsTreatedAsWall()
        {
            // P(1,1) 与 F(4,1) 之间隔着冰砖 B(2,1)：只能从下面绕，最少 5 步（直走只要 3 步）
            var map = new[]
            {
                "######",
                "#PB.F#",
                "#....#",
                "######",
            };
            SolveResult r = LevelSolver.Solve(map);

            Assert.IsTrue(r.Solved);
            Assert.AreEqual(5, r.Moves);
        }

        [Test]
        public void InvalidInputs_ReturnUnsolvedWithReason()
        {
            Assert.IsFalse(LevelSolver.Solve((string[])null).Solved);
            Assert.IsFalse(LevelSolver.Solve(new string[0]).Solved);
            Assert.IsTrue(LevelSolver.Solve(new[] { "#####", "#...#", "#####" }).Note.Contains("没有玩家"));
            Assert.IsTrue(LevelSolver.Solve(new[] { "#####", "#P..#", "#####" }).Note.Contains("没有水果"));
        }

        [Test]
        public void ConfiguredLevels_AreAllSolvable()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<SO_GameConfig>("Assets/_Project/Config/SO_GameConfig.asset");
            Assert.IsNotNull(config, "应能找到 SO_GameConfig.asset");
            Assert.AreEqual(8, config.levels.Length, "功能扩展 v13 应配置 8 关");

            foreach (SO_LevelConfig level in config.levels)
            {
                SolveResult r = LevelSolver.Solve(level);
                Assert.IsTrue(r.Solved, $"{level.levelId}（{level.displayName}）应可解，实际：{r.Note}");
                Assert.Greater(r.Moves, 0, $"{level.levelId} 的最少步数应 > 0");
            }
        }

        [Test]
        public void Solve_LevelConfig_IncludesFruitSpawns_AsFruits()
        {
            var level = ScriptableObject.CreateInstance<SO_LevelConfig>();
            level.grid = new[]
            {
                "#######",
                "#P...F#",
                "#.....#",
                "#.....#",
                "#######",
            };

            int gridOnly = LevelSolver.Solve(level.grid).Moves;
            Assert.AreEqual(4, gridOnly, "只算地图 'F' 时：从 (1,1) 直走到 (5,1) 共 4 步");

            level.fruitSpawns = new[] { new FruitSpawn { x = 1, y = 3 } }; // 额外水果摆在左下角 (1,3)
            SolveResult withSpawn = LevelSolver.Solve(level);

            Assert.IsTrue(withSpawn.Solved);
            Assert.AreEqual(8, withSpawn.Moves, "把 fruitSpawns 的水果计入后，两个水果的最短路线为 8 步");

            UnityEngine.Object.DestroyImmediate(level);
        }

        [Test]
        public void SolveWaves_LaterWaves_DoNotRecountMapFruits()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<SO_GameConfig>("Assets/_Project/Config/SO_GameConfig.asset");
            Assert.IsNotNull(config);

            var level = ScriptableObject.CreateInstance<SO_LevelConfig>();
            level.levelId = "T_Wave";
            level.grid = new[]
            {
                "########",
                "#PF....#",
                "#......#",
                "#.....F#",
                "#......#",
                "########",
            };
            // 第 1 波：地图 2 个 'F'，从 (1,1) → (2,1) → (6,3) = 7 步；
            // 第 2 波：只吃该波 fruitSpawns (6,1)，从 (6,3) → (6,1) = 2 步；合计 9 步。
            // 若后续波错误地重复计入地图 'F'，则第 2 波还要折返 (2,1)，步数会变成 13。
            level.fruitSpawns = new[] { new FruitSpawn { fruit = config.fruits[1], x = 6, y = 1 } };

            SolveResult r = LevelSolver.SolveWaves(level, config);
            Assert.IsTrue(r.Solved, "分波求解应可解，实际：" + r.Note);
            Assert.AreEqual(9, r.Moves, "后续波只求解本波水果，不得重复计入地图 'F'");

            UnityEngine.Object.DestroyImmediate(level);
        }
    }
}
