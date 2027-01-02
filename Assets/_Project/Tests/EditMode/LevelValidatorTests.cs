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
        private SO_EnemyConfig _enemy;
        private SO_FruitConfig _fruit;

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

            _enemy = ScriptableObject.CreateInstance<SO_EnemyConfig>();
            _enemy.enemyId = "EN_Test";
            _enemy.behavior = EnemyBehavior.RangeChaser;
            _enemy.stepInterval = 0.45f;
            _enemy.moveDuration = 0.22f;
            _enemy.aggroRange = 6;
            _enemy.scale = 1f;
            _config.enemies = new[] { _enemy };
            _config.defaultEnemy = _enemy;

            _fruit = ScriptableObject.CreateInstance<SO_FruitConfig>();
            _fruit.fruitId = "FR_Test";
            _fruit.behavior = FruitBehavior.Static;
            _fruit.moveInterval = 0f;
            _fruit.moveDuration = 0f;
            _fruit.scale = 1f;
            _config.fruits = new[] { _fruit };
            _config.defaultFruit = _fruit;

            _level = ScriptableObject.CreateInstance<SO_LevelConfig>();
            _level.levelId = "T1";
            _level.grid = (string[])GoodGrid.Clone();
            _config.levels = new[] { _level };
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_level);
            UnityEngine.Object.DestroyImmediate(_enemy);
            UnityEngine.Object.DestroyImmediate(_fruit);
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

        [Test]
        public void MissingDefaultEnemy_Reports()
        {
            _config.defaultEnemy = null;
            AssertHasError(LevelValidator.Validate(_config), "defaultEnemy 未配置");
        }

        [Test]
        public void DefaultEnemyMustBeInEnemyList_Reports()
        {
            var other = ScriptableObject.CreateInstance<SO_EnemyConfig>();
            other.enemyId = "EN_Other";
            other.stepInterval = 0.5f;
            other.moveDuration = 0.2f;
            _config.defaultEnemy = other;

            AssertHasError(LevelValidator.Validate(_config), "defaultEnemy 必须是 enemies 列表里的某一个敌人类型");
            UnityEngine.Object.DestroyImmediate(other);
        }

        [Test]
        public void EmptyEnemyList_Reports()
        {
            _config.enemies = new SO_EnemyConfig[0];
            AssertHasError(LevelValidator.Validate(_config), "enemies 为空");
        }

        [Test]
        public void DuplicateEnemyId_Reports()
        {
            var second = ScriptableObject.CreateInstance<SO_EnemyConfig>();
            second.enemyId = "EN_Test";
            second.stepInterval = 0.45f;
            second.moveDuration = 0.22f;
            _config.enemies = new[] { _enemy, second };

            AssertHasError(LevelValidator.Validate(_config), "enemyId 重复");
            UnityEngine.Object.DestroyImmediate(second);
        }

        [Test]
        public void EnemyMoveDurationGreaterThanInterval_Reports()
        {
            _enemy.stepInterval = 0.2f;
            _enemy.moveDuration = 0.3f;
            AssertHasError(LevelValidator.Validate(_config), "moveDuration（0.3）不能大于 stepInterval（0.2）");
        }

        [Test]
        public void EnemyConfig_NegativeRangesOrScale_Reports()
        {
            _enemy.aggroRange = -1;
            _enemy.viewRange = -2;
            _enemy.scale = 0f;
            var errors = LevelValidator.Validate(_config);
            AssertHasError(errors, "aggroRange 不能为负");
            AssertHasError(errors, "viewRange 不能为负");
            AssertHasError(errors, "scale 必须大于 0");
        }

        [Test]
        public void EnemySpawn_OnEmptyCell_Passes()
        {
            _level.enemySpawns = new[] { new EnemySpawn { enemy = _enemy, x = 3, y = 1 } };
            Assert.IsEmpty(LevelValidator.Validate(_config));
        }

        [Test]
        public void EnemySpawn_OnNonEmptyCell_Reports()
        {
            _level.enemySpawns = new[] { new EnemySpawn { enemy = _enemy, x = 1, y = 1 } }; // 'P' 格
            AssertHasError(LevelValidator.Validate(_config), "必须是空地 '.'");
        }

        [Test]
        public void EnemySpawn_OutOfBounds_Reports()
        {
            _level.enemySpawns = new[] { new EnemySpawn { enemy = _enemy, x = 99, y = 0 } };
            AssertHasError(LevelValidator.Validate(_config), "超出地图范围");
        }

        [Test]
        public void EnemySpawn_NullEnemyOrNullEntry_Reports()
        {
            _level.enemySpawns = new EnemySpawn[] { null, new EnemySpawn { enemy = null, x = 3, y = 1 } };
            var errors = LevelValidator.Validate(_config);
            AssertHasError(errors, "enemySpawns[0] 是空引用");
            AssertHasError(errors, "enemySpawns[1] 未指定敌人类型");
        }

        [Test]
        public void EnemySpawn_DuplicateCell_Reports()
        {
            _level.enemySpawns = new[]
            {
                new EnemySpawn { enemy = _enemy, x = 3, y = 1 },
                new EnemySpawn { enemy = _enemy, x = 3, y = 1 },
            };
            AssertHasError(LevelValidator.Validate(_config), "与其它 enemySpawns 重复");
        }

        [Test]
        public void EnemySpawn_OverlapsMapE_Reports()
        {
            // GoodGrid 的 'E' 在 (5,3)（第 4 行第 6 列）
            _level.enemySpawns = new[] { new EnemySpawn { enemy = _enemy, x = 5, y = 3 } };
            AssertHasError(LevelValidator.Validate(_config), "与地图 'E' 敌人出生点重叠");
        }

        [Test]
        public void EnemyConfig_ChargeParams_Reports()
        {
            _enemy.chargeCells = 0;
            _enemy.chargeStepDuration = -0.1f;
            _enemy.chargeCooldown = -1f;
            var errors = LevelValidator.Validate(_config);
            AssertHasError(errors, "chargeCells 必须 ≥ 1");
            AssertHasError(errors, "chargeStepDuration 不能为负");
            AssertHasError(errors, "chargeCooldown 不能为负");
        }

        [Test]
        public void DeathCrushDuration_TooSmall_Reports()
        {
            _config.deathCrushDuration = 0.01f;
            AssertHasError(LevelValidator.Validate(_config), "deathCrushDuration 不能小于 0.05");
        }

        [Test]
        public void MissingDefaultFruit_Reports()
        {
            _config.defaultFruit = null;
            AssertHasError(LevelValidator.Validate(_config), "defaultFruit 未配置");
        }

        [Test]
        public void DefaultFruitMustBeInFruitList_Reports()
        {
            var other = ScriptableObject.CreateInstance<SO_FruitConfig>();
            other.fruitId = "FR_Other";
            _config.defaultFruit = other;
            AssertHasError(LevelValidator.Validate(_config), "defaultFruit 必须是 fruits 列表里的某一个水果类型");
            UnityEngine.Object.DestroyImmediate(other);
        }

        [Test]
        public void EmptyFruitList_Reports()
        {
            _config.fruits = new SO_FruitConfig[0];
            AssertHasError(LevelValidator.Validate(_config), "fruits 为空");
        }

        [Test]
        public void DuplicateFruitId_Reports()
        {
            var second = ScriptableObject.CreateInstance<SO_FruitConfig>();
            second.fruitId = "FR_Test";
            _config.fruits = new[] { _fruit, second };
            AssertHasError(LevelValidator.Validate(_config), "fruitId 重复");
            UnityEngine.Object.DestroyImmediate(second);
        }

        [Test]
        public void RoamFruit_WithoutInterval_Reports()
        {
            _fruit.behavior = FruitBehavior.Roam;
            _fruit.moveInterval = 0f;
            AssertHasError(LevelValidator.Validate(_config), "moveInterval 必须大于 0");
        }

        [Test]
        public void RoamFruit_MoveDurationGreaterThanInterval_Reports()
        {
            _fruit.behavior = FruitBehavior.Roam;
            _fruit.moveInterval = 0.5f;
            _fruit.moveDuration = 0.6f;
            AssertHasError(LevelValidator.Validate(_config), "moveDuration（0.6）不能大于 moveInterval（0.5）");
        }

        [TestCase(FruitBehavior.Leap)]
        [TestCase(FruitBehavior.Knight)]
        [TestCase(FruitBehavior.IceHop)]
        public void SpecialMovingFruit_WithoutInterval_Reports(FruitBehavior behavior)
        {
            _fruit.behavior = behavior;
            _fruit.moveInterval = 0f;
            _fruit.moveDuration = 0.2f;
            AssertHasError(LevelValidator.Validate(_config), "moveInterval 必须大于 0");
        }

        [TestCase(FruitBehavior.Leap)]
        [TestCase(FruitBehavior.Knight)]
        [TestCase(FruitBehavior.IceHop)]
        public void SpecialMovingFruit_MoveDurationGreaterThanInterval_Reports(FruitBehavior behavior)
        {
            _fruit.behavior = behavior;
            _fruit.moveInterval = 0.5f;
            _fruit.moveDuration = 0.6f;
            AssertHasError(LevelValidator.Validate(_config), "moveDuration（0.6）不能大于 moveInterval（0.5）");
        }

        [TestCase(FruitBehavior.Leap)]
        [TestCase(FruitBehavior.Knight)]
        [TestCase(FruitBehavior.IceHop)]
        public void SpecialMovingFruit_ValidConfig_Passes(FruitBehavior behavior)
        {
            _fruit.behavior = behavior;
            _fruit.moveInterval = 1f;
            _fruit.moveDuration = 0.2f;
            Assert.IsEmpty(LevelValidator.Validate(_config));
        }

        [Test]
        public void FruitConfig_NegativeOrZeroValues_Report()
        {
            _fruit.moveInterval = -1f;
            _fruit.moveDuration = -0.5f;
            _fruit.scale = 0f;
            var errors = LevelValidator.Validate(_config);
            AssertHasError(errors, "moveInterval 不能为负");
            AssertHasError(errors, "moveDuration 不能为负");
            AssertHasError(errors, "scale 必须大于 0");
        }

        [Test]
        public void FruitSpawn_OnEmptyCell_Passes()
        {
            _fruit.behavior = FruitBehavior.Roam; // 移动水果摆在空地上
            _fruit.moveInterval = 1f;
            _fruit.moveDuration = 0.2f;
            _level.fruitSpawns = new[] { new FruitSpawn { fruit = _fruit, x = 3, y = 1 } };
            Assert.IsEmpty(LevelValidator.Validate(_config));
        }

        [Test]
        public void FruitSpawn_OnNonEmptyCell_Reports()
        {
            _level.fruitSpawns = new[] { new FruitSpawn { fruit = _fruit, x = 1, y = 1 } }; // 'P' 格
            AssertHasError(LevelValidator.Validate(_config), "fruitSpawns[0]");
            AssertHasError(LevelValidator.Validate(_config), "必须是空地 '.'");
        }

        [Test]
        public void FruitSpawn_OutOfBounds_Reports()
        {
            _level.fruitSpawns = new[] { new FruitSpawn { fruit = _fruit, x = -1, y = 0 } };
            AssertHasError(LevelValidator.Validate(_config), "fruitSpawns[0] 坐标（x=-1, y=0）超出地图范围");
        }

        [Test]
        public void FruitSpawn_NullEntryOrNullFruit_Reports()
        {
            _level.fruitSpawns = new FruitSpawn[] { null, new FruitSpawn { fruit = null, x = 3, y = 1 } };
            var errors = LevelValidator.Validate(_config);
            AssertHasError(errors, "fruitSpawns[0] 是空引用");
            AssertHasError(errors, "fruitSpawns[1] 未指定水果类型");
        }

        [Test]
        public void FruitSpawn_DuplicateCell_Reports()
        {
            _level.fruitSpawns = new[]
            {
                new FruitSpawn { fruit = _fruit, x = 3, y = 1 },
                new FruitSpawn { fruit = _fruit, x = 3, y = 1 },
            };
            AssertHasError(LevelValidator.Validate(_config), "与其它 fruitSpawns 重复");
        }

        [Test]
        public void FruitSpawn_TypeNotInGameConfig_Reports()
        {
            var unknown = ScriptableObject.CreateInstance<SO_FruitConfig>();
            unknown.fruitId = "FR_Unknown";
            try
            {
                _level.fruitSpawns = new[] { new FruitSpawn { fruit = unknown, x = 3, y = 1 } };
                AssertHasError(LevelValidator.Validate(_config), "不在 SO_GameConfig.fruits 表中");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(unknown);
            }
        }

        [Test]
        public void FruitSpawn_OverlapsEnemySpawn_Reports()
        {
            _level.enemySpawns = new[] { new EnemySpawn { enemy = _enemy, x = 3, y = 1 } };
            _level.fruitSpawns = new[] { new FruitSpawn { fruit = _fruit, x = 3, y = 1 } };
            AssertHasError(LevelValidator.Validate(_config), "fruitSpawns[0] 坐标（x=3, y=1）与 enemySpawns 重叠");
        }

        [Test]
        public void SecondPlayerSpawn_Q_Passes()
        {
            _level.grid = new[]
            {
                "#######",
                "#PQ..F#",
                "#.....#",
                "#....E#",
                "#######",
            };
            Assert.IsEmpty(LevelValidator.Validate(_config), "Q 是合法的第二玩家出生点，最多 1 个");
        }

        [Test]
        public void DuplicateSecondPlayerSpawn_Reports()
        {
            _level.grid = new[]
            {
                "#######",
                "#PQ.QF#",
                "#.....#",
                "#....E#",
                "#######",
            };
            AssertHasError(LevelValidator.Validate(_config), "第二玩家出生点 Q 最多 1 个");
        }

        [Test]
        public void PlayerKeyMaps_EmptyOrNullEntry_Reports()
        {
            _config.playerKeyMaps = new PlayerKeyMap[0];
            AssertHasError(LevelValidator.Validate(_config), "playerKeyMaps 为空");

            _config.playerKeyMaps = new PlayerKeyMap[] { null };
            AssertHasError(LevelValidator.Validate(_config), "playerKeyMaps[0] 是空引用");
        }

        [Test]
        public void PlayerKeyMap_SameKeyTwiceWithinOnePlayer_Reports()
        {
            PlayerKeyMap p1 = PlayerKeyMap.CreateDefault(0);
            p1.down = KeyCode.W; // 与 up 冲突
            _config.playerKeyMaps = new[] { p1 };
            AssertHasError(LevelValidator.Validate(_config), "键位 down 与 up 绑定同一按键 W");
        }

        [Test]
        public void PlayerKeyMaps_SameKeyAcrossPlayers_Reports()
        {
            PlayerKeyMap p1 = PlayerKeyMap.CreateDefault(0);
            PlayerKeyMap p2 = PlayerKeyMap.CreateDefault(1);
            p2.ice = KeyCode.Space; // 与 P1 的冰键冲突
            _config.playerKeyMaps = new[] { p1, p2 };
            AssertHasError(LevelValidator.Validate(_config), "键位冲突：按键 Space 同时被 P1.ice 与 P2.ice 占用");
        }

        [Test]
        public void PlayerKeyMap_NoneKey_Reports()
        {
            PlayerKeyMap p1 = PlayerKeyMap.CreateDefault(0);
            p1.up = KeyCode.None;
            _config.playerKeyMaps = new[] { p1 };
            AssertHasError(LevelValidator.Validate(_config), "键位 up 未绑定按键（KeyCode.None）");
        }

        [Test]
        public void Grid_30x30Square_IsAllowed()
        {
            var rows = new string[30];
            for (int r = 0; r < 30; r++)
            {
                char[] line = new string('.', 30).ToCharArray();
                line[0] = '#'; line[29] = '#';
                if (r == 0 || r == 29) rows[r] = new string('#', 30);
                else rows[r] = new string(line);
            }
            char[] top = rows[1].ToCharArray();
            top[14] = 'P'; top[15] = 'Q'; top[4] = 'F';
            rows[1] = new string(top);
            char[] lower = rows[20].ToCharArray();
            lower[20] = 'E';
            rows[20] = new string(lower);
            _level.grid = rows;

            Assert.AreEqual(30, LevelValidator.MaxWidth);
            Assert.AreEqual(30, LevelValidator.MaxHeight);
            Assert.IsEmpty(LevelValidator.Validate(_config), "30×30 正方形地图应通过校验");
        }

        [Test]
        public void Grid_Over30Dimension_Reports()
        {
            var tall = new string[31];
            for (int r = 0; r < 31; r++) tall[r] = new string('#', 30);
            _level.grid = tall;
            AssertHasError(LevelValidator.Validate(_config), "行数 31 不在允许范围 5–30");

            _level.grid = new[]
            {
                new string('#', 31), new string('#', 31), new string('#', 31),
                new string('#', 31), new string('#', 31),
            };
            AssertHasError(LevelValidator.Validate(_config), "宽度 31 不在允许范围 5–30");
        }

    }
}
