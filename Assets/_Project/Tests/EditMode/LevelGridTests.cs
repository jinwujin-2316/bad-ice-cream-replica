using System;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>网格解析与坐标换算测试：地图解析、可通行规则、格子↔世界坐标、坏输入抛异常。</summary>
    public class LevelGridTests
    {
        private static readonly string[] Map =
        {
            "#############",
            "#P.........F#",
            "#..##..#....#",
            "#..#B..#.F..#",
            "#..#...#....#",
            "#......#..E.#",
            "#..###.#....#",
            "#F.....#....#",
            "#############",
        };

        [Test]
        public void Parses_Size_And_EntityPositions()
        {
            var grid = new LevelGrid(Map);

            Assert.AreEqual(13, grid.Width);
            Assert.AreEqual(9, grid.Height);
            Assert.AreEqual(new Vector2Int(1, 1), grid.PlayerStart);
            CollectionAssert.AreEqual(
                new[] { new Vector2Int(11, 1), new Vector2Int(9, 3), new Vector2Int(1, 7) },
                grid.FruitCells);
            CollectionAssert.AreEqual(new[] { new Vector2Int(10, 5) }, grid.EnemyStarts);
        }

        [Test]
        public void WalkableRules_Wall_Ice_And_OutOfBounds_AreBlocked()
        {
            var grid = new LevelGrid(Map);

            Assert.IsFalse(grid.IsWalkable(new Vector2Int(0, 0)), "边界墙不可走");
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(3, 2)), "内部墙不可走");
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(4, 3)), "冰砖 B 当前不可走");
            Assert.IsTrue(grid.IsWalkable(new Vector2Int(1, 1)), "玩家出生点可走");
            Assert.IsTrue(grid.IsWalkable(new Vector2Int(11, 1)), "水果格可走");
            Assert.IsTrue(grid.IsWalkable(new Vector2Int(10, 5)), "敌人出生点可走");
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(-1, 0)), "越界（左）不可走");
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(13, 4)), "越界（右）不可走");
            Assert.IsFalse(grid.IsWalkable(new Vector2Int(5, 9)), "越界（下）不可走");
        }

        [Test]
        public void RuntimeIceLayer_BlocksAndUnblocks()
        {
            var grid = new LevelGrid(Map);
            var cell = new Vector2Int(1, 1); // 玩家出生点，初始可走

            Assert.AreEqual(1, grid.IceCells.Count, "该测试地图有 1 块 'B'");
            Assert.IsTrue(grid.IsIce(new Vector2Int(4, 3)), "地图里的 'B' 应初始化进运行时冰层");
            Assert.IsTrue(grid.IsWalkable(cell));
            Assert.IsFalse(grid.IsWall(cell));

            grid.SetIce(cell, true);
            Assert.IsTrue(grid.IsIce(cell));
            Assert.IsFalse(grid.IsWalkable(cell), "运行时生成的冰块应阻挡通行");
            Assert.AreEqual(2, grid.IceCells.Count);

            grid.SetIce(cell, false);
            Assert.IsFalse(grid.IsIce(cell));
            Assert.IsTrue(grid.IsWalkable(cell), "破坏冰块后应恢复通行");

            // 边界墙判断：'#' 与越界都算墙，冰格不算墙
            Assert.IsTrue(grid.IsWall(new Vector2Int(0, 0)));
            Assert.IsTrue(grid.IsWall(new Vector2Int(-1, 0)));
            Assert.IsFalse(grid.IsWall(new Vector2Int(1, 1)));
            grid.SetIce(cell, true);
            Assert.IsFalse(grid.IsWall(cell), "冰格是障碍但不是墙");
            grid.SetIce(new Vector2Int(-5, -5), true); // 越界应被忽略，不抛异常
            Assert.IsFalse(grid.IsIce(new Vector2Int(-5, -5)));
        }

        [Test]
        public void CellToWorld_CornersAndCenter_AreSymmetric()
        {
            var grid = new LevelGrid(Map);

            Assert.AreEqual(new Vector3(-6f, 0f, 4f), grid.CellToWorld(new Vector2Int(0, 0)), "左上角");
            Assert.AreEqual(new Vector3(6f, 0f, -4f), grid.CellToWorld(new Vector2Int(12, 8)), "右下角");
            Assert.AreEqual(Vector3.zero, grid.CellToWorld(new Vector2Int(6, 4)), "13×9 的正中格在原点");
            Assert.AreEqual(new Vector3(0f, 2f, 0f), grid.CellToWorld(new Vector2Int(6, 4), 2f), "y 参数透传");
        }

        [Test]
        public void InvalidMaps_ThrowArgumentException()
        {
            Assert.Throws<ArgumentException>(() => { new LevelGrid(new string[0]); }, "空地图应抛异常");
            Assert.Throws<ArgumentException>(() => { new LevelGrid(null); }, "null 地图应抛异常");
            Assert.Throws<ArgumentException>(() => { new LevelGrid(new[] { "####", "###" }); }, "行长不一致应抛异常");
        }

        [Test]
        public void SecondPlayerSpawn_Q_Parsed_InSlotOrder_AndWalkable()
        {
            var grid = new LevelGrid(new[]
            {
                "#######",
                "#P.Q..#",
                "#..F.E#",
                "#######",
            });

            Assert.AreEqual(new Vector2Int(1, 1), grid.PlayerStart, "P 仍是槽位 0");
            Assert.IsTrue(grid.HasSecondPlayerStart, "含 Q 时应标记有第二出生点");
            Assert.AreEqual(new Vector2Int(3, 1), grid.SecondPlayerStart, "Q 是槽位 1");
            Assert.AreEqual(2, grid.PlayerStarts.Count, "PlayerStarts = [P, Q]");
            Assert.AreEqual(new Vector2Int(1, 1), grid.PlayerStarts[0]);
            Assert.AreEqual(new Vector2Int(3, 1), grid.PlayerStarts[1]);
            Assert.IsTrue(grid.IsWalkable(new Vector2Int(3, 1)), "Q 所在格可通行");
        }

        [Test]
        public void MapWithoutQ_HasOnlyFirstPlayerStart()
        {
            var grid = new LevelGrid(Map);
            Assert.IsFalse(grid.HasSecondPlayerStart);
            Assert.AreEqual(1, grid.PlayerStarts.Count);
            Assert.AreEqual(grid.PlayerStart, grid.PlayerStarts[0]);
        }

        [Test]
        public void Grid_30x30Square_MapsCornersSymmetricallyAroundOrigin()
        {
            var rows = new string[30];
            for (int r = 0; r < 30; r++) rows[r] = new string('#', 30);
            var grid = new LevelGrid(rows);

            Assert.AreEqual(30, grid.Width);
            Assert.AreEqual(30, grid.Height);
            Assert.AreEqual(new Vector3(-14.5f, 0f, 14.5f), grid.CellToWorld(new Vector2Int(0, 0)));
            Assert.AreEqual(new Vector3(14.5f, 0f, -14.5f), grid.CellToWorld(new Vector2Int(29, 29)));
            Assert.AreEqual(new Vector3(-0.5f, 0f, 0.5f), grid.CellToWorld(new Vector2Int(14, 14)));
        }

    }
}
