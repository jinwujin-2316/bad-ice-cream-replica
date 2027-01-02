using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>水果波次纯逻辑测试（功能扩展 v11）：按类型表顺序分组、空波剔除、最近空格避让。</summary>
    public class FruitWaveRulesTests
    {
        private static readonly string[] Map =
        {
            // 10x6 空地图，内部全空地
            "##########",
            "#........#",
            "#........#",
            "#........#",
            "#........#",
            "##########",
        };

        private SO_GameConfig _config;
        private SO_FruitConfig _static;
        private SO_FruitConfig _moving;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SO_GameConfig>();
            _static = ScriptableObject.CreateInstance<SO_FruitConfig>();
            _static.fruitId = "FR_Static";
            _moving = ScriptableObject.CreateInstance<SO_FruitConfig>();
            _moving.fruitId = "FR_Moving";
            _config.fruits = new[] { _static, _moving };
            _config.defaultFruit = _static;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
            Object.DestroyImmediate(_static);
            Object.DestroyImmediate(_moving);
        }

        [Test]
        public void BuildWaves_OrderFollowsGameConfigFruits()
        {
            var mapCells = new List<Vector2Int> { new Vector2Int(2, 2), new Vector2Int(3, 3) };
            var spawns = new[]
            {
                new FruitSpawn { fruit = _moving, x = 5, y = 1 },
                new FruitSpawn { fruit = _static, x = 6, y = 2 },
            };

            List<FruitWave> waves = FruitWaveRules.BuildWaves(mapCells, spawns, _config);

            Assert.AreEqual(2, waves.Count);
            Assert.AreSame(_static, waves[0].Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 2), new Vector2Int(3, 3), new Vector2Int(6, 2) }, waves[0].SpawnCells);
            Assert.AreSame(_moving, waves[1].Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(5, 1) }, waves[1].SpawnCells);
        }

        [Test]
        public void BuildWaves_OnlyOneType_ProducesOneWave()
        {
            var mapCells = new List<Vector2Int> { new Vector2Int(2, 2) };
            List<FruitWave> waves = FruitWaveRules.BuildWaves(mapCells, null, _config);

            Assert.AreEqual(1, waves.Count);
            Assert.AreSame(_static, waves[0].Type);
            Assert.AreEqual(1, waves[0].Count);
        }

        [Test]
        public void BuildWaves_EmptyInputs_ProducesNoWaves()
        {
            Assert.IsEmpty(FruitWaveRules.BuildWaves(null, null, _config));
            Assert.IsEmpty(FruitWaveRules.BuildWaves(null, null, null));
        }

        [Test]
        public void TryFindFreeCell_PreferredFree_ReturnsPreferred()
        {
            var grid = new LevelGrid(Map);
            Assert.IsTrue(FruitWaveRules.TryFindFreeCell(grid, new Vector2Int(4, 2), c => false, out Vector2Int free));
            Assert.AreEqual(new Vector2Int(4, 2), free);
        }

        [Test]
        public void TryFindFreeCell_PreferredOccupied_ReturnsNearestFree()
        {
            var grid = new LevelGrid(Map);
            var occupied = new HashSet<Vector2Int> { new Vector2Int(4, 2), new Vector2Int(4, 1), new Vector2Int(4, 3) };

            Assert.IsTrue(FruitWaveRules.TryFindFreeCell(grid, new Vector2Int(4, 2), c => occupied.Contains(c), out Vector2Int free));
            Assert.AreEqual(new Vector2Int(3, 2), free, "BFS 按上/下/左/右顺序找最近空格，左侧最近");
        }

        [Test]
        public void TryFindFreeCell_WallOrIcePreferred_SearchesAround()
        {
            var grid = new LevelGrid(Map);
            grid.SetIce(new Vector2Int(4, 2), true);

            Assert.IsTrue(FruitWaveRules.TryFindFreeCell(grid, new Vector2Int(4, 2), null, out Vector2Int free));
            Assert.AreEqual(new Vector2Int(4, 1), free, "冰格被跳过，找到相邻空格");
        }

        [Test]
        public void TryFindFreeCell_NoFreeCell_ReturnsFalse()
        {
            var grid = new LevelGrid(Map);
            Assert.IsFalse(FruitWaveRules.TryFindFreeCell(grid, new Vector2Int(0, 0), null, out _), "边界墙不是可走格");
            Assert.IsFalse(FruitWaveRules.TryFindFreeCell(grid, new Vector2Int(4, 2), c => true, out _), "全被占时找不到空格");
        }
    }
}
