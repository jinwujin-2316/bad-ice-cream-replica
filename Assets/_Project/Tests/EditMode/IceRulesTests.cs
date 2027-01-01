using System;
using NUnit.Framework;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>功能扩展：空格冰技能规则（造冰墙 / 破一整路冰）的纯逻辑测试。</summary>
    public class IceRulesTests
    {
        // 7×5 测试地图：内部全空，方便算射线
        private static readonly string[] OpenMap =
        {
            "#######",
            "#P....#",
            "#.....#",
            "#.....#",
            "#######",
        };

        [Test]
        public void Build_ExtendsToBoundaryWall()
        {
            var grid = new LevelGrid(OpenMap);

            // 玩家在 (1,1)，面向右：应生成 (2,1)(3,1)(4,1)(5,1) 共 4 格，到右侧边界墙 (6,1) 前停止
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(1, 0));

            Assert.AreEqual(IceActionType.Build, r.Type);
            CollectionAssert.AreEqual(
                new[] { new Vector2Int(2, 1), new Vector2Int(3, 1), new Vector2Int(4, 1), new Vector2Int(5, 1) },
                r.Cells);
        }

        [Test]
        public void Build_StopsBeforeExistingIce_WithoutOverwriting()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(4, 2), true);

            // 玩家 (1,2) 面向右：到已有冰 (4,2) 前停止 → 只生成 (2,2)(3,2)
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 2), new Vector2Int(1, 0));

            Assert.AreEqual(IceActionType.Build, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 2), new Vector2Int(3, 2) }, r.Cells);
        }

        [Test]
        public void Build_StopsBeforeActorOccupiedCell()
        {
            var grid = new LevelGrid(OpenMap);
            var enemyCell = new Vector2Int(3, 3);
            Func<Vector2Int, bool> occupied = c => c == enemyCell;

            // 玩家 (1,3) 向右，敌人在 (3,3)：只生成 (2,3)，不覆盖敌人格
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 3), new Vector2Int(1, 0), occupied);

            Assert.AreEqual(IceActionType.Build, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 3) }, r.Cells);
        }

        [Test]
        public void Build_IncludesFruitCell_ThenStops_FreezingFruit()
        {
            var grid = new LevelGrid(OpenMap);
            var fruitCell = new Vector2Int(3, 3);
            Func<Vector2Int, bool> fruit = c => c == fruitCell;

            // v8：玩家 (1,3) 向右，水果在 (3,3)：冰墙覆盖水果格并停在那里 → (2,3)(3,3)
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 3), new Vector2Int(1, 0), null, fruit);

            Assert.AreEqual(IceActionType.Build, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 3), new Vector2Int(3, 3) }, r.Cells);
        }

        [Test]
        public void Build_FrontFruit_FreezesSingleCell()
        {
            var grid = new LevelGrid(OpenMap);
            var fruitCell = new Vector2Int(2, 1);
            Func<Vector2Int, bool> fruit = c => c == fruitCell;

            // 紧贴正前方就是水果 → 只在该格生成 1 块冰（把水果冻住），不继续往后延伸
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(1, 0), null, fruit);

            Assert.AreEqual(IceActionType.Build, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 1) }, r.Cells);
        }

        [Test]
        public void Build_ActorBlocksBeforeFruit_FruitNotFrozen()
        {
            var grid = new LevelGrid(OpenMap);
            var enemyCell = new Vector2Int(3, 3);
            var fruitCell = new Vector2Int(5, 3);

            // 玩家 (1,3) 向右：敌人挡在水果前面 → 只生成 (2,3)，射线停在敌人前，水果不被冻住
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 3), new Vector2Int(1, 0),
                c => c == enemyCell, c => c == fruitCell);

            Assert.AreEqual(IceActionType.Build, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 3) }, r.Cells);
        }

        [Test]
        public void AdjacentIce_BreaksEntireConsecutiveLine()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(2, 1), true);
            grid.SetIce(new Vector2Int(3, 1), true);
            grid.SetIce(new Vector2Int(4, 1), true);

            // 玩家 (1,1) 面向右，紧贴的 (2,1) 是冰块 → 破坏面前一整路连续冰：(2,1)(3,1)(4,1)
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(1, 0));

            Assert.AreEqual(IceActionType.Break, r.Type);
            CollectionAssert.AreEqual(
                new[] { new Vector2Int(2, 1), new Vector2Int(3, 1), new Vector2Int(4, 1) },
                r.Cells);
            Assert.AreEqual(3, r.Cells.Count);
        }

        [Test]
        public void Break_StopsAtGap_DoesNotReachIceBehindIt()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(2, 2), true);
            grid.SetIce(new Vector2Int(3, 2), true);
            // (4,2) 是空地（缺口）
            grid.SetIce(new Vector2Int(5, 2), true);

            // 玩家 (1,2) 面向右：只破坏连续的两格 (2,2)(3,2)，不隔空打到 (5,2)
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 2), new Vector2Int(1, 0));

            Assert.AreEqual(IceActionType.Break, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(2, 2), new Vector2Int(3, 2) }, r.Cells);
        }

        [Test]
        public void Break_StopsAtBoundaryWall()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(4, 1), true);
            grid.SetIce(new Vector2Int(5, 1), true);

            // 玩家 (1,1) 面向右：连续冰到边界墙 (6,1) 前停止 → 破坏 (4,1)(5,1) 两格（中间 (2,1)(3,1) 是空地）
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(1, 0));
            Assert.AreEqual(IceActionType.Build, r.Type, "贴紧格 (2,1) 是空地 → 应该走造冰分支，在已有冰 (4,1) 前停止");

            // 换成玩家站在 (3,1) 紧贴 (4,1)
            r = IceRules.Resolve(grid, new Vector2Int(3, 1), new Vector2Int(1, 0));
            Assert.AreEqual(IceActionType.Break, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(4, 1), new Vector2Int(5, 1) }, r.Cells);
        }

        [Test]
        public void FacingWall_OrOutOfBounds_DoesNothing()
        {
            var grid = new LevelGrid(OpenMap);

            // 玩家 (1,1) 面向左：正前方 (0,1) 是边界墙
            Assert.AreEqual(IceActionType.None, IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(-1, 0)).Type);
            // 玩家 (1,1) 面向上：正前方 (1,0) 是边界墙
            Assert.AreEqual(IceActionType.None, IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(0, -1)).Type);
            // 零方向 / 空网格：安全返回 None
            Assert.AreEqual(IceActionType.None, IceRules.Resolve(grid, new Vector2Int(1, 1), Vector2Int.zero).Type);
            Assert.AreEqual(IceActionType.None, IceRules.Resolve(null, new Vector2Int(1, 1), new Vector2Int(1, 0)).Type);
        }

        [Test]
        public void FrontOccupied_ByActor_DoesNothing()
        {
            var grid = new LevelGrid(OpenMap);
            var enemyCell = new Vector2Int(2, 1);

            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(1, 0), c => c == enemyCell);

            Assert.AreEqual(IceActionType.None, r.Type);
        }

        [Test]
        public void VerticalFacing_BuildsAlongColumn()
        {
            var grid = new LevelGrid(OpenMap);

            // 玩家 (1,1) 面向下：生成 (1,2)(1,3)，到 (1,4) 边界墙停止
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(1, 1), new Vector2Int(0, 1));

            Assert.AreEqual(IceActionType.Build, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(1, 2), new Vector2Int(1, 3) }, r.Cells);
        }

        [Test]
        public void VerticalFacing_BreaksEntireHorizontalWallAlongColumn()
        {
            var grid = new LevelGrid(OpenMap);
            grid.SetIce(new Vector2Int(3, 2), true);
            grid.SetIce(new Vector2Int(3, 3), true);

            // 玩家 (3,1) 面向下：破坏竖直方向连续的两块冰
            IceActionResult r = IceRules.Resolve(grid, new Vector2Int(3, 1), new Vector2Int(0, 1));

            Assert.AreEqual(IceActionType.Break, r.Type);
            CollectionAssert.AreEqual(new[] { new Vector2Int(3, 2), new Vector2Int(3, 3) }, r.Cells);
        }
    }
}
