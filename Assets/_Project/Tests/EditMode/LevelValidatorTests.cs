using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>校验器测试：好配置放行；各类坏配置要报出「哪一行哪一列、错在哪」。</summary>
    public class LevelValidatorTests
    {
        private SO_GameConfig _config;
        private SO_LevelConfig _level;

        private static readonly string[] GoodGrid =
        {
            "#######",
            "#P...F#",
            "#..#..#",
            "#....E#",
            "#######",
        };

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SO_GameConfig>();
            _config.playerMoveSecondsPerCell = 0.12f;
            _config.enemyStepInterval = 0.45f;
            _config.enemyMoveDuration = 0.22f;
            _config.scorePerFruit = 100;
            _config.clearBonus = 200;

            _level = ScriptableObject.CreateInstance<SO_LevelConfig>();
            _level.levelId = "T1";
            _level.grid = (string[])GoodGrid.Clone();
            _config.levels = new[] { _level };
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_level);
            UnityEngine.Object.DestroyImmediate(_config);
        }

        private static void AssertHasError(List<string> errors, string fragment)
        {
            Assert.IsTrue(errors.Exists(e => e.Contains(fragment)),
                $"期望出现包含「{fragment}」的错误，实际错误：\n{string.Join("\n", errors)}");
        }

        [Test]
        public void ValidConfig_Passes()
        {
            Assert.IsEmpty(LevelValidator.Validate(_config));
        }

        [Test]
        public void NullConfig_ReportsMissingAsset()
        {
            AssertHasError(LevelValidator.Validate(null), "找不到 SO_GameConfig");
        }

        [Test]
        public void ShortRow_ReportsRowNumberAndBothLengths()
        {
            _level.grid[1] = "#P..F#";   // 去掉一个点：6 ≠ 7
            var errors = LevelValidator.Validate(_config);
            AssertHasError(errors, "第 2 行长度 6 ≠ 第 1 行宽度 7");
        }

        [Test]
        public void MissingPlayer_ReportsCountZero()
        {
            _level.grid[1] = "#....F#";
            AssertHasError(LevelValidator.Validate(_config), "玩家出生点 P 必须恰好 1 个（当前 0 个）");
        }

        [Test]
        public void TwoPlayers_ReportsCountTwo()
        {
            _level.grid[1] = "#P.P.F#";
            AssertHasError(LevelValidator.Validate(_config), "玩家出生点 P 必须恰好 1 个（当前 2 个）");
        }

        [Test]
        public void OpenBorder_ReportsRowAndColumn()
        {
            _level.grid[2] = "...#..#";   // 第 3 行第 1 列不是 #
            AssertHasError(LevelValidator.Validate(_config), "第 3 行第 1 列：地图最外圈必须是冰墙 '#'");
        }

        [Test]
        public void InvalidCharacter_ReportsRowAndColumn()
        {
            _level.grid[2] = "#..X..#";   // 第 3 行第 4 列非法字符 X
            AssertHasError(LevelValidator.Validate(_config), "第 3 行第 4 列：非法字符 'X'");
        }

        [Test]
        public void NoFruit_Reports()
        {
            _level.grid[1] = "#P....#";
            AssertHasError(LevelValidator.Validate(_config), "至少要有 1 个水果 F");
        }

        [Test]
        public void NoEnemy_Reports()
        {
            _level.grid[3] = "#.....#";
            AssertHasError(LevelValidator.Validate(_config), "至少要有 1 个敌人 E");
        }

        [Test]
        public void EmptyGrid_Reports()
        {
            _level.grid = new string[0];
            AssertHasError(LevelValidator.Validate(_config), "grid 未配置");
        }

        [Test]
        public void EnemyMoveDurationGreaterThanStepInterval_Reports()
        {
            _config.enemyMoveDuration = 0.6f;
            AssertHasError(LevelValidator.Validate(_config), "不能大于 enemyStepInterval");
        }

        [Test]
        public void NegativeScore_Reports()
        {
            _config.scorePerFruit = -1;
            AssertHasError(LevelValidator.Validate(_config), "scorePerFruit 不能为负");
        }

        [Test]
        public void EmptyLevels_Reports()
        {
            _config.levels = new SO_LevelConfig[0];
            AssertHasError(LevelValidator.Validate(_config), "levels 为空");
        }

        [Test]
        public void NullLevelEntry_Reports()
        {
            _config.levels = new SO_LevelConfig[] { null };
            AssertHasError(LevelValidator.Validate(_config), "levels[0] 是空引用");
        }

        [Test]
        public void DuplicateLevelId_Reports()
        {
            var second = ScriptableObject.CreateInstance<SO_LevelConfig>();
            second.levelId = "T1";
            second.grid = (string[])GoodGrid.Clone();
            _config.levels = new[] { _level, second };

            AssertHasError(LevelValidator.Validate(_config), "levelId 重复");

            UnityEngine.Object.DestroyImmediate(second);
        }
    }
}
