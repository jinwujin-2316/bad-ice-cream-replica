using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// L4.2 对照验证：把 LevelSolver 算出的最优路线交给「真实规则」下的玩家逐格执行（拿掉敌人），
    /// 验证求解器模型与游戏移动/吃果规则一致：实测步数 == 理论步数，得分 == 过关总分。
    /// </summary>
    public class SolverReplayTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_replay_save_" + System.Guid.NewGuid().ToString("N") + ".json");
            SaveService.OverridePath = _savePath;

            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;

            Assert.IsNotNull(LevelController.Instance, "Boot 场景应加载出 LevelController");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            SaveService.OverridePath = null;
            if (File.Exists(_savePath)) File.Delete(_savePath);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Replay_SolverPath_OnRealRules_MatchesTheory()
        {
            var lc = LevelController.Instance;
            SO_LevelConfig level = lc.Config.levels[0];
            SolveResult solved = LevelSolver.SolveWaves(level, lc.Config);
            Assert.IsTrue(solved.Solved, "LV_01 应可解");
            Assert.Greater(solved.Moves, 0);

            // 拿掉敌人：对照的是「求解器模型（无敌人）」与真实规则的一致性；有敌人的偏差另行说明
            foreach (EnemyAI enemy in lc.Enemies)
                if (enemy != null) Object.Destroy(enemy.gameObject);

            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "replay-test"));
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "replay-test", 0));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);

            int moves = 0;
            foreach (char m in solved.MoveSequence)
            {
                // 等上一步补间走完（回放走的是真实的 TryStep + 逐格补间，不是瞬移）
                float waitUntil = Time.realtimeSinceStartup + 5f;
                while (lc.Player.IsMoving && Time.realtimeSinceStartup < waitUntil) yield return null;
                Assert.IsFalse(lc.Player.IsMoving, "等待玩家停稳超时");

                if (lc.CurrentState != GameState.Playing) break;

                bool moved = lc.Player.TryStep(DirFromChar(m));
                Assert.IsTrue(moved, $"最优路线第 {moves + 1} 步在真实规则下走不通：{m}");
                moves++;
                yield return null;
            }

            // 等最后一步到达并触发结算
            float untilResult = Time.realtimeSinceStartup + 2f;
            while (lc.Player.IsMoving && Time.realtimeSinceStartup < untilResult) yield return null;
            yield return null;

            Assert.AreEqual(GameState.Result, lc.CurrentState, "沿最优路线走完应过关");
            Assert.AreEqual(solved.Moves, moves, "实测步数应等于理论最少步数");
            Assert.AreEqual(0, lc.RemainingFruits, "应吃完所有水果");
            Assert.AreEqual(ScoreRules.TotalScoreIfCleared(lc.TotalFruits, lc.Config), lc.Score, "得分应与理论总分一致");
        }

        [UnityTest]
        public IEnumerator ConfiguredLevels_AreAllSolvable()
        {
            var lc = LevelController.Instance;
            Assert.GreaterOrEqual(lc.Config.levels.Length, 4, "L4.2 起应至少配置 4 关");

            foreach (SO_LevelConfig level in lc.Config.levels)
            {
                SolveResult r = LevelSolver.SolveWaves(level, lc.Config);
                Assert.IsTrue(r.Solved, $"{level.levelId}（{level.displayName}）应可解，实际：{r.Note}");
                Assert.Greater(r.Moves, 0, $"{level.levelId} 的最少步数应 > 0");
            }
            yield return null;
        }

        private static Vector2Int DirFromChar(char c)
        {
            switch (c)
            {
                case 'U': return new Vector2Int(0, -1);
                case 'D': return new Vector2Int(0, 1);
                case 'L': return new Vector2Int(-1, 0);
                default: return new Vector2Int(1, 0); // 'R'
            }
        }
    }
}
