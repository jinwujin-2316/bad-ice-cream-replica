using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 三种新水果步法的纯逻辑测试（功能扩展 v12）：
    /// Leap 跨过中间 1 格落 2 格外 / Knight 马走日 8 向 / IceHop 遇冰墙跳到对面（否则回退 Roam）。
    /// </summary>
    public class FruitSpecialRulesTests
    {
        private static readonly string[] OpenMap =
        {
            "#########",
            "#.......#",
            "#.......#",
            "#.......#",
            "#.......#",
            "#.......#",
            "#.......#",
            "#.......#",
            "#########",
        };

        private static readonly Vector2Int Center = new Vector2Int(4, 4);

        [Test]
        public void Leap_RollSelectsDirection_TwoCellsAway()
        {
            var grid = new LevelGrid(OpenMap);
            Assert.AreEqual(new Vector2Int(4, 2), FruitRules.PickLeapCell(grid, Center, 0), "roll 0 → 上 2 格");
            Assert.AreEqual(new Vector2Int(4, 6), FruitRules.PickLeapCell(grid, Center, 1), "roll 1 → 下 2 格");
            Assert.AreEqual(new Vector2Int(2, 4), FruitRules.PickLeapCell(grid, Center, 2), "roll 2 → 左 2 格");
            Assert.AreEqual(new Vector2Int(6, 4), FruitRules.PickLeapCell(grid, Center, 3), "roll 3 → 右 2 格");
            Assert.AreEqual(new Vector2Int(4, 2), FruitRules.PickLeapCell(grid, Center, 4), "roll 4 取模回到上");
            Assert.AreEqual(new Vector2Int(6, 4), FruitRules.PickLeapCell(grid, Center, -1), "负 roll 归一化为右");
        }

        [Test]
        public void Leap_JumpsOverWallIceAndActor_OnlyLandingMustBeFree()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(4, 3), true); // 中间格是冰
            var blocked = new HashSet<Vector2Int> { new Vector2Int(3, 4) }; // 中间格有角色

            Assert.AreEqual(new Vector2Int(4, 2), FruitRules.PickLeapCell(grid, Center, 0, c => blocked.Contains(c)),
                "中间是冰也能越过");
            Assert.AreEqual(new Vector2Int(2, 4), FruitRules.PickLeapCell(grid, Center, 2, c => blocked.Contains(c)),
                "中间有角色也能越过");
        }

        [Test]
        public void Leap_SkipsBlockedOrIcyLanding_Cyclically()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(4, 2), true); // 上方落点是冰
            var blocked = new HashSet<Vector2Int> { new Vector2Int(4, 6) }; // 下方落点被占

            // roll 0：上(冰落点) → 下(被占) → 左(2,4) 可落脚
            Assert.AreEqual(new Vector2Int(2, 4),
                FruitRules.PickLeapCell(grid, Center, 0, c => blocked.Contains(c)));
        }

        [Test]
        public void Leap_AllLandingsUnavailable_ReturnsNull()
        {
            var grid = new LevelGrid(OpenMap);
            var blocked = new HashSet<Vector2Int>
            {
                new Vector2Int(4, 2), new Vector2Int(4, 6), new Vector2Int(2, 4), new Vector2Int(6, 4),
            };
            for (int roll = 0; roll < FruitRules.DirectionCount; roll++)
                Assert.IsNull(FruitRules.PickLeapCell(grid, Center, roll, c => blocked.Contains(c)));
            Assert.IsNull(FruitRules.PickLeapCell(null, Center, 0));
        }

        [Test]
        public void Knight_RollSelectsEightOffsets_InOrder()
        {
            var grid = new LevelGrid(OpenMap);
            Vector2Int[] expected =
            {
                new Vector2Int(3, 2), new Vector2Int(5, 2),
                new Vector2Int(6, 3), new Vector2Int(6, 5),
                new Vector2Int(5, 6), new Vector2Int(3, 6),
                new Vector2Int(2, 5), new Vector2Int(2, 3),
            };
            for (int roll = 0; roll < FruitRules.KnightDirectionCount; roll++)
                Assert.AreEqual(expected[roll], FruitRules.PickKnightCell(grid, Center, roll), $"roll {roll} → 马走日第 {roll} 个落点");
            Assert.AreEqual(expected[0], FruitRules.PickKnightCell(grid, Center, 8), "roll 8 取模回到第 0 个");
            Assert.AreEqual(expected[7], FruitRules.PickKnightCell(grid, Center, -1), "负 roll 归一化为第 7 个");
        }

        [Test]
        public void Knight_SkipsWallIceAndActorLandings_AllBlockedReturnsNull()
        {
            var grid = new LevelGrid(OpenMap);
            var blocked = new HashSet<Vector2Int>();
            foreach (Vector2Int offset in FruitRules.KnightOffsets)
                blocked.Add(Center + offset);
            blocked.Remove(new Vector2Int(5, 2));
            grid.SetIce(new Vector2Int(5, 2), true);

            var occupied = new HashSet<Vector2Int>(blocked);
            occupied.Remove(new Vector2Int(3, 2));

            Assert.AreEqual(new Vector2Int(3, 2),
                FruitRules.PickKnightCell(grid, Center, 0, c => occupied.Contains(c)),
                "冰落点与被占落点都跳过，取第一个可用落点");

            foreach (Vector2Int offset in FruitRules.KnightOffsets)
                occupied.Add(Center + offset);
            Assert.IsNull(FruitRules.PickKnightCell(grid, Center, 0, c => occupied.Contains(c)), "8 个落点全被占时返回 null");
            Assert.IsNull(FruitRules.PickKnightCell(null, Center, 0));
        }

        [Test]
        public void IceHop_AdjacentIceInRolledDirection_HopsToOppositeSide()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(4, 3), true); // 正上方一格冰墙

            Assert.AreEqual(new Vector2Int(4, 2), FruitRules.PickIceHopCell(grid, Center, 0),
                "掷骰方向紧贴冰墙且对面可落脚 → 跳到冰墙对面");
            Assert.AreEqual(new Vector2Int(3, 4), FruitRules.PickIceHopCell(grid, Center, 2),
                "掷骰朝左（无冰）时按 Roam 走一格");
        }

        [Test]
        public void IceHop_NoIce_FallsBackToRoamOneCell()
        {
            var grid = new LevelGrid(OpenMap);
            Assert.AreEqual(new Vector2Int(4, 3), FruitRules.PickIceHopCell(grid, Center, 0),
                "掷骰方向不是冰墙时按 Roam 走相邻一格");
            Assert.AreEqual(new Vector2Int(5, 4), FruitRules.PickIceHopCell(grid, Center, 3));
        }

        [Test]
        public void IceHop_IceButOppositeBlocked_FallsBackToRoam()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(4, 3), true);
            var blocked = new HashSet<Vector2Int> { new Vector2Int(4, 2) }; // 冰墙对面被占

            Assert.AreEqual(new Vector2Int(4, 5),
                FruitRules.PickIceHopCell(grid, Center, 0, c => blocked.Contains(c)),
                "冰墙对面不能落脚时回退 Roam，跳过冰格走下方");
        }

        [Test]
        public void IceHop_AdjacentSolidWall_IsNotIce_NoHop()
        {
            var grid = new LevelGrid(new[]
            {
                "#######",
                "#.....#",
                "#..#..#",
                "#.....#",
                "#.....#",
                "#.....#",
                "#######",
            });
            // (3,2) 是不可破坏墙 '#'，不是冰；从 (3,3) 向上应顺延走 (3,4)
            Assert.AreEqual(new Vector2Int(3, 4), FruitRules.PickIceHopCell(grid, new Vector2Int(3, 3), 0),
                "普通冰墙 '#' 不触发跃冰，按 Roam 顺延");
        }

        [Test]
        public void PickCellForBehavior_DispatchesByBehavior()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(4, 3), true);

            Assert.IsNull(FruitRules.PickCellForBehavior(FruitBehavior.Static, grid, Center, 0));
            Assert.AreEqual(new Vector2Int(4, 5), FruitRules.PickCellForBehavior(FruitBehavior.Roam, grid, Center, 0));
            Assert.AreEqual(new Vector2Int(4, 2), FruitRules.PickCellForBehavior(FruitBehavior.Leap, grid, Center, 0));
            Assert.AreEqual(new Vector2Int(3, 2), FruitRules.PickCellForBehavior(FruitBehavior.Knight, grid, Center, 0));
            Assert.AreEqual(new Vector2Int(4, 2), FruitRules.PickCellForBehavior(FruitBehavior.IceHop, grid, Center, 0));
        }
    }
}
