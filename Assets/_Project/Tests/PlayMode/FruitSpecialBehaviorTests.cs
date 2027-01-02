using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 功能扩展 v12（三种新水果步法）PlayMode 测试：
    /// 用真实 Fruit 实体 + LevelController 固定 tick 驱动，验证 Leap / Knight / IceHop 的落点、
    /// 跳跃弧线、冰封解冻，以及三个新配置资产能正确加载进 SO_GameConfig.fruits 表。
    /// 现有关卡摆放（第 5–8 关按 v11 波次实际使用三种新水果）不影响本测试对单个步法的确定性验证。
    /// </summary>
    public class FruitSpecialBehaviorTests
    {
        private string _savePath;
        private readonly System.Collections.Generic.List<SO_FruitConfig> _tempConfigs = new System.Collections.Generic.List<SO_FruitConfig>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_special_fruit_" + System.Guid.NewGuid().ToString("N") + ".json");
            SaveService.OverridePath = _savePath;

            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;
            Assert.IsNotNull(LevelController.Instance);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            foreach (SO_FruitConfig cfg in _tempConfigs)
                if (cfg != null) Object.DestroyImmediate(cfg);
            _tempConfigs.Clear();
            yield return null;
            SaveService.OverridePath = null;
            if (File.Exists(_savePath)) File.Delete(_savePath);
            yield return null;
        }

        private static void EnterPlaying(LevelController lc)
        {
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", 0));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);
        }

        /// <summary>测试里屏蔽敌人，避免自然抓捕打断对水果步法的确定性观察。</summary>
        private static void DisableEnemies(LevelController lc)
        {
            typeof(LevelController).GetProperty("Enemies").SetValue(lc, new EnemyAI[0]);
        }

        private static void DriveTicks(LevelController lc, int count)
        {
            for (int i = 0; i < count; i++)
                lc.RunTick(i + 1);
        }

        private SO_FruitConfig MakeConfig(FruitBehavior behavior, float interval = 0.2f)
        {
            var cfg = ScriptableObject.CreateInstance<SO_FruitConfig>();
            cfg.fruitId = "FR_Test_" + behavior;
            cfg.displayName = cfg.fruitId;
            cfg.behavior = behavior;
            cfg.moveInterval = interval;
            cfg.moveDuration = 0.05f;
            cfg.scale = 1f;
            _tempConfigs.Add(cfg);
            return cfg;
        }

        private static Vector2Int StepDelta(Vector2Int from, Vector2Int to) => to - from;

        [UnityTest]
        public IEnumerator LeapFruit_LandsTwoCellsAway_InStraightLine_WithJumpArc()
        {
            var lc = LevelController.Instance;
            EnterPlaying(lc);
            DisableEnemies(lc);

            Fruit fruit = lc.SpawnFruit(new Vector2Int(6, 5), MakeConfig(FruitBehavior.Leap));
            Assert.AreEqual(FruitBehavior.Leap, fruit.Behavior);
            Assert.IsTrue(fruit.IsRoaming);
            Assert.IsFalse(fruit.IsJumping);

            // 0.2s 间隔（12 tick）后才迈出第一步
            DriveTicks(lc, 11);
            Assert.AreEqual(0, fruit.MoveCount, "不到间隔时不应移动");
            DriveTicks(lc, 1);
            Assert.AreEqual(1, fruit.MoveCount, "到达间隔后应跃进一次");
            Assert.IsTrue(fruit.IsJumping, "Leap 移动带跳跃弧线");

            // 连续推进 1 秒，每次落点都应沿单轴跨 2 格（跨过中间 1 格）
            for (int i = 0; i < 5; i++)
            {
                Vector2Int from = fruit.Cell;
                int before = fruit.MoveCount;
                DriveTicks(lc, 12);
                if (fruit.MoveCount == before) continue;
                Vector2Int delta = StepDelta(from, fruit.Cell);
                Assert.AreEqual(2, Mathf.Abs(delta.x) + Mathf.Abs(delta.y), "跃进落点距起点 2 格");
                Assert.IsTrue(delta.x == 0 || delta.y == 0, "跃进沿上/下/左/右直线");
                Assert.IsTrue(lc.Grid.IsWalkable(fruit.Cell), "落点必须可走");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator KnightFruit_MovesOnlyInLShape_WithJumpArc()
        {
            var lc = LevelController.Instance;
            EnterPlaying(lc);
            DisableEnemies(lc);

            Fruit fruit = lc.SpawnFruit(new Vector2Int(6, 5), MakeConfig(FruitBehavior.Knight));
            Assert.AreEqual(FruitBehavior.Knight, fruit.Behavior);

            Vector2Int from = fruit.Cell;
            DriveTicks(lc, 12);
            Assert.AreEqual(1, fruit.MoveCount);
            Assert.IsTrue(fruit.IsJumping, "Knight 移动带跳跃弧线");
            Vector2Int delta = StepDelta(from, fruit.Cell);
            Assert.IsTrue(System.Array.Exists(FruitRules.KnightOffsets, o => o == delta),
                $"马走日落点偏移应为 8 个 L 形之一，实际 {delta}");

            for (int i = 0; i < 4; i++)
            {
                from = fruit.Cell;
                int before = fruit.MoveCount;
                DriveTicks(lc, 12);
                if (fruit.MoveCount == before) continue;
                delta = StepDelta(from, fruit.Cell);
                Assert.IsTrue(System.Array.Exists(FruitRules.KnightOffsets, o => o == delta),
                    $"马走日落点偏移应为 8 个 L 形之一，实际 {delta}");
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator IceHopFruit_IceCage_AlwaysHopsOverIceToOppositeSide()
        {
            var lc = LevelController.Instance;
            EnterPlaying(lc);
            DisableEnemies(lc);

            var center = new Vector2Int(6, 5);
            // 四面紧贴冰墙、四个「冰墙对面」都空着：无论掷骰到哪个方向都必然跃冰 2 格
            Vector2Int[] iceCells =
            {
                new Vector2Int(6, 4), new Vector2Int(6, 6),
                new Vector2Int(5, 5), new Vector2Int(7, 5),
            };
            foreach (Vector2Int ice in iceCells) lc.Grid.SetIce(ice, true);

            Fruit fruit = lc.SpawnFruit(center, MakeConfig(FruitBehavior.IceHop));
            Assert.AreEqual(FruitBehavior.IceHop, fruit.Behavior);

            DriveTicks(lc, 12);
            Assert.AreEqual(1, fruit.MoveCount, "到间隔后应跃过冰墙一次");
            Assert.IsTrue(fruit.IsJumping, "IceHop 移动带跳跃弧线");
            Vector2Int delta = StepDelta(center, fruit.Cell);
            Assert.AreEqual(2, Mathf.Abs(delta.x) + Mathf.Abs(delta.y), "应落到冰墙对面（2 格外）");
            Assert.IsTrue(delta.x == 0 || delta.y == 0, "跃冰沿单轴直线");
            Vector2Int passed = center + new Vector2Int(delta.x / 2, delta.y / 2);
            Assert.IsTrue(lc.Grid.IsIce(passed), "跨过的中间格必须是冰墙");
            Assert.IsTrue(lc.Grid.IsWalkable(fruit.Cell), "落点必须可走");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewFruits_FreezeStopsMove_UnfreezeResumes()
        {
            var lc = LevelController.Instance;
            EnterPlaying(lc);
            DisableEnemies(lc);

            Fruit fruit = lc.SpawnFruit(new Vector2Int(6, 5), MakeConfig(FruitBehavior.Knight));
            DriveTicks(lc, 12);
            Assert.AreEqual(1, fruit.MoveCount);

            fruit.Freeze();
            DriveTicks(lc, 60);
            Assert.AreEqual(1, fruit.MoveCount, "冰封期间不应继续移动");
            Assert.IsFalse(fruit.IsJumping);

            fruit.Unfreeze();
            DriveTicks(lc, 12);
            Assert.AreEqual(2, fruit.MoveCount, "解冻后应恢复按间隔移动");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ConfigTable_ContainsThreeNewFruits_ExistingLevelsUnchanged()
        {
            var lc = LevelController.Instance;
            EnterPlaying(lc);

            Assert.IsNotNull(lc.Config.fruits);
            Assert.IsTrue(System.Array.Exists(lc.Config.fruits, f => f != null && f.fruitId == "FR_Leap" && f.behavior == FruitBehavior.Leap));
            Assert.IsTrue(System.Array.Exists(lc.Config.fruits, f => f != null && f.fruitId == "FR_Knight" && f.behavior == FruitBehavior.Knight));
            Assert.IsTrue(System.Array.Exists(lc.Config.fruits, f => f != null && f.fruitId == "FR_IceHop" && f.behavior == FruitBehavior.IceHop));
            Assert.AreEqual(1, lc.FruitWaveCount, "第 1 关仍只有 1 波，关卡摆放未改动");
            yield return null;
        }
    }
}
