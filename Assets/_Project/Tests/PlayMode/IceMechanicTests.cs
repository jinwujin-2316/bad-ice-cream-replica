using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 功能扩展（冰块机制）PlayMode 测试：真实加载 Boot 场景——
    /// 地图初始 'B' 有可破坏的 IceBlock 实体；空格（输入入口）造冰墙到边界/障碍、贴紧冰块可破坏；
    /// 冷却生效；非游玩状态按空格无效。
    /// </summary>
    public class IceMechanicTests
    {
        private string _savePath;

        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(0, -1),
            new Vector2Int(0, 1),
            new Vector2Int(-1, 0),
            new Vector2Int(1, 0),
        };

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_ice_save_" + System.Guid.NewGuid().ToString("N") + ".json");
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
            yield return null;
            SaveService.OverridePath = null;
            if (File.Exists(_savePath)) File.Delete(_savePath);
            yield return null;
        }

        private static void EnterLevel(LevelController lc, int index)
        {
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", index));
            Assert.AreEqual(GameState.Playing, lc.CurrentState, "应进入游玩");
        }

        /// <summary>玩家 / 敌人占位（v8 起水果不再挡冰墙，而是被冰墙冻住并继续向前生成）。</summary>
        private static bool IsOccupied(LevelController lc, Vector2Int cell)
        {
            foreach (PlayerController player in lc.Players)
                if (player != null && player.Cell == cell) return true;
            foreach (EnemyAI enemy in lc.Enemies)
                if (enemy != null && enemy.VisualCell == cell) return true;
            return false;
        }

        /// <summary>与 LevelController.UseIceAction 完全一致的规则预判（含全部玩家槽位）。</summary>
        private static IceActionResult Plan(LevelController lc, Vector2Int from, Vector2Int dir)
        {
            return IceRules.Resolve(lc.Grid, from, dir, cell => IsOccupied(lc, cell));
        }

        private static Vector2Int FindBuildDirection(LevelController lc, out IceActionResult plan)
        {
            foreach (Vector2Int d in Dirs)
            {
                plan = Plan(lc, lc.Player.Cell, d);
                if (plan.Type == IceActionType.Build && plan.Cells.Count > 0) return d;
            }
            plan = IceActionResult.Empty;
            return Vector2Int.zero;
        }

        [UnityTest]
        public IEnumerator InitialMapIce_HasBreakableEntities_MatchingGrid()
        {
            var lc = LevelController.Instance;
            var iceCells = new List<Vector2Int>(lc.Grid.IceCells);
            Assert.GreaterOrEqual(iceCells.Count, 1, "LV_01 应含初始冰块 'B'");
            Assert.AreEqual(iceCells.Count, lc.IceBlockCount, "网格冰层与冰块实体数量应一致");

            foreach (Vector2Int cell in iceCells)
                Assert.IsFalse(lc.Grid.IsWalkable(cell), $"{cell} 有冰块时不可通行");

            var blocks = UnityEngine.Object.FindObjectsByType<IceBlock>(FindObjectsSortMode.None);
            Assert.AreEqual(iceCells.Count, blocks.Length, "每块初始冰都应有 IceBlock 实体");
            yield return null;
        }

        [UnityTest]
        public IEnumerator BuildWall_ExtendsToBoundaryOrIce_ThenBreakAdjacentBlock()
        {
            var lc = LevelController.Instance;
            EnterLevel(lc, 0);

            Vector2Int dir = FindBuildDirection(lc, out IceActionResult plan);
            Assert.AreNotEqual(Vector2Int.zero, dir, "LV_01 玩家周围应至少有一个方向能造冰");

            int before = lc.IceBlockCount;
            lc.Player.Face(dir);

            IceActionResult built = lc.UseIceAction(lc.Player.Cell, dir);

            Assert.AreEqual(IceActionType.Build, built.Type);
            CollectionAssert.AreEqual(plan.Cells, built.Cells, "实际生成的格子应与规则判定一致");
            Assert.AreEqual(before + built.Cells.Count, lc.IceBlockCount);

            foreach (Vector2Int cell in built.Cells)
            {
                Assert.IsTrue(lc.Grid.IsIce(cell), $"{cell} 应生成冰块");
                Assert.IsFalse(lc.Grid.IsWalkable(cell), $"{cell} 生成冰后应不可通行");
            }

            var blocks = UnityEngine.Object.FindObjectsByType<IceBlock>(FindObjectsSortMode.None);
            Assert.AreEqual(lc.IceBlockCount, blocks.Length, "每格冰墙都应有 IceBlock 实体");

            // 玩家现在走不进正前方格子（同时会把面向更新为该方向）
            Vector2Int front = lc.Player.Cell + dir;
            Assert.IsFalse(lc.Player.TryStep(dir), "生成的冰墙应挡住玩家移动");
            Assert.AreEqual(dir, lc.Player.Facing, "尝试移动应更新面向");

            // 再按一次：破坏面前一整路连续冰（刚造出的整排冰墙）
            IceActionResult broken = lc.UseIceAction(lc.Player.Cell, lc.Player.Facing);
            Assert.AreEqual(IceActionType.Break, broken.Type);
            CollectionAssert.AreEqual(built.Cells, broken.Cells, "应破坏面前整路连续冰块");
            foreach (Vector2Int cell in built.Cells)
            {
                Assert.IsFalse(lc.Grid.IsIce(cell), $"{cell} 的冰块应被破坏");
                Assert.IsTrue(lc.Grid.IsWalkable(cell), $"{cell} 破坏后应恢复可通行");
            }
            Assert.AreEqual(before, lc.IceBlockCount, "整路冰破坏后冰块数量应回到造冰前");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SpaceInput_HasCooldown_AndRespectsState()
        {
            var lc = LevelController.Instance;

            // 主菜单 / 选关界面：空格入口无效
            int initialCount = lc.IceBlockCount;
            lc.Player.Face(new Vector2Int(1, 0));
            lc.OnIceActionInput();
            Assert.AreEqual(initialCount, lc.IceBlockCount, "主菜单按空格不应生成冰");
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            lc.OnIceActionInput();
            Assert.AreEqual(initialCount, lc.IceBlockCount, "选关界面按空格不应生成冰");

            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", 0));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);

            Vector2Int dir = FindBuildDirection(lc, out IceActionResult plan);
            Assert.AreNotEqual(Vector2Int.zero, dir, "应存在可造冰方向");
            lc.Player.Face(dir);
            int before = lc.IceBlockCount;

            lc.OnIceActionInput();
            Assert.AreEqual(before + plan.Cells.Count, lc.IceBlockCount, "第一次按空格应生成冰墙");

            // 冷却内再按：不生效（否则会把刚造的第一块冰又破掉）
            lc.OnIceActionInput();
            Assert.AreEqual(before + plan.Cells.Count, lc.IceBlockCount, "冷却期间连按空格不应连续触发");

            yield return new WaitForSeconds(lc.Config.iceActionCooldown + 0.12f);

            lc.OnIceActionInput();
            Assert.AreEqual(before, lc.IceBlockCount, "冷却结束后再按应破坏面前整路冰（刚造的整排）");
        }

        [UnityTest]
        public IEnumerator BuildAndBreak_AreStaggeredFromPlayerOutward_AtPointOneSecondPerBlock()
        {
            var lc = LevelController.Instance;
            EnterLevel(lc, 0);

            // 选一个能造出最长冰墙的方向（至少 2 格，才能验证从玩家向外的节奏）
            Vector2Int bestDir = Vector2Int.zero;
            IceActionResult bestPlan = IceActionResult.Empty;
            foreach (Vector2Int d in Dirs)
            {
                IceActionResult plan = Plan(lc, lc.Player.Cell, d);
                if (plan.Type == IceActionType.Build && plan.Cells.Count > bestPlan.Cells.Count)
                {
                    bestDir = d;
                    bestPlan = plan;
                }
            }
            Assert.GreaterOrEqual(bestPlan.Cells.Count, 2, "需要一条至少 2 格的造冰方向来验证逐格节奏");
            Assert.AreEqual(0.1f, LevelController.IceStaggerSeconds, 1e-4f, "逐格节奏应为 0.1 秒/块");

            int mapIce = lc.Grid.IceCells.Count; // 地图初始 'B' 冰块数

            // 生成：逻辑冰层立即可通行判定生效，动画上第 i 格延迟 i × 0.1s 弹出
            IceActionResult built = lc.UseIceAction(lc.Player.Cell, bestDir);
            Assert.AreEqual(IceActionType.Build, built.Type);

            var blocksByCell = new Dictionary<Vector2Int, IceBlock>();
            foreach (IceBlock b in UnityEngine.Object.FindObjectsByType<IceBlock>(FindObjectsSortMode.None))
                if (!blocksByCell.ContainsKey(b.Cell)) blocksByCell[b.Cell] = b;

            for (int i = 0; i < built.Cells.Count; i++)
            {
                Assert.IsTrue(blocksByCell.TryGetValue(built.Cells[i], out IceBlock block), $"第 {i} 格应有 IceBlock 实体");
                Assert.AreEqual(i * LevelController.IceStaggerSeconds, block.AppearDelay, 1e-4f,
                    $"第 {i} 格生成延迟应为 {i} × 0.1s（从玩家位置向外逐格）");
                Assert.IsFalse(block.IsDisappearing);
            }

            // 破坏：逻辑立即解除；实体进入消失动画，延迟同样从玩家向外逐格 0.1s
            IceActionResult broken = lc.UseIceAction(lc.Player.Cell, bestDir);
            Assert.AreEqual(IceActionType.Break, broken.Type);
            CollectionAssert.AreEqual(built.Cells, broken.Cells);

            var dyingByCell = new Dictionary<Vector2Int, IceBlock>();
            foreach (IceBlock b in UnityEngine.Object.FindObjectsByType<IceBlock>(FindObjectsSortMode.None))
                if (!dyingByCell.ContainsKey(b.Cell)) dyingByCell[b.Cell] = b;

            for (int i = 0; i < broken.Cells.Count; i++)
            {
                Assert.IsTrue(dyingByCell.TryGetValue(broken.Cells[i], out IceBlock block), $"第 {i} 格应有消失中的冰块实体");
                Assert.IsTrue(block.IsDisappearing, $"第 {i} 格冰块应正在播放消失动画而不是瞬间消失");
                Assert.AreEqual(i * LevelController.IceStaggerSeconds, block.DisappearDelay, 1e-4f,
                    $"第 {i} 格破坏延迟应为 {i} × 0.1s");
                Assert.IsFalse(lc.Grid.IsIce(broken.Cells[i]), "逻辑冰层应立即解除（不等动画）");
            }

            // 等逐格消失动画全部播完：被破坏的冰块对象应全部销毁，只剩地图初始冰块
            yield return new WaitForSeconds(LevelController.IceStaggerSeconds * broken.Cells.Count + IceBlock.DisappearDuration + 0.2f);
            var remaining = UnityEngine.Object.FindObjectsByType<IceBlock>(FindObjectsSortMode.None);
            Assert.AreEqual(mapIce, remaining.Length, "动画结束后被破坏的冰块对象应全部销毁");
        }
    }
}
