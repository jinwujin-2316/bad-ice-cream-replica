using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 功能扩展 v10 / v10.1（角色死亡状态 + 敌人踩死不加速）PlayMode 测试：
    ///   · 敌人碰到玩家 → 玩家压扁成扁盘留在原地、停止输入与移动；
    ///   · 敌人不做额外加速/强制迈步，仍按 Brain 原本节奏自然走过，展示窗口结束后才进入失败结算；
    ///   · 死者不再挡住其他玩家与冰墙射线。
    /// </summary>
    public class PlayerDeathTests
    {
        private string _savePath;

        private sealed class ChaseInputSource : IInputSource
        {
            public PlayerInputCommand Poll(int tick, int playerIndex)
            {
                LevelController lc = LevelController.Instance;
                PlayerController player = lc != null && lc.Players.Count > playerIndex ? lc.Players[playerIndex] : null;
                if (player == null || player.IsDead || lc.Enemies == null)
                    return new PlayerInputCommand(tick, playerIndex, 0, 0, false);

                Vector2Int best = Vector2Int.zero;
                int bestDist = int.MaxValue;
                foreach (EnemyAI e in lc.Enemies)
                {
                    if (e == null) continue;
                    int d = Mathf.Abs(e.Cell.x - player.Cell.x) + Mathf.Abs(e.Cell.y - player.Cell.y);
                    if (d < bestDist) { bestDist = d; best = e.Cell - player.Cell; }
                }

                int mx = 0, my = 0;
                if (Mathf.Abs(best.x) >= Mathf.Abs(best.y))
                    mx = best.x != 0 ? (int)Mathf.Sign(best.x) : 0;
                else
                    my = best.y != 0 ? (int)Mathf.Sign(best.y) : 0;
                return new PlayerInputCommand(tick, playerIndex, (sbyte)mx, (sbyte)my, false);
            }
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_death_" + System.Guid.NewGuid().ToString("N") + ".json");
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
            yield return null;
            SaveService.OverridePath = null;
            if (File.Exists(_savePath)) File.Delete(_savePath);
            yield return null;
        }

        private static IEnumerator EnterLevel(int index)
        {
            LevelController old = LevelController.Instance;
            old.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            old.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", index));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, old); i++)
                yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, LevelController.Instance.CurrentState);
        }

        private static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static EnemyAI NearestEnemy(LevelController lc, Vector3 pos)
        {
            EnemyAI best = null;
            float bestDist = float.MaxValue;
            if (lc.Enemies == null) return null;
            foreach (EnemyAI e in lc.Enemies)
            {
                if (e == null) continue;
                float d = (e.LogicPosition - pos).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = e; }
            }
            return best;
        }

        /// <summary>驱动玩家主动靠近敌人，直到自然触碰触发死亡状态。</summary>
        private static void DriveUntilDefeat(LevelController lc, out PlayerController victim, out EnemyAI crusher)
        {
            lc.SetInputSource(0, new ChaseInputSource());
            victim = lc.Player;
            for (int tick = 0; tick < 900 && lc.IsPlaying && !lc.IsDefeatPending; tick++)
                lc.RunTick(tick);
            Assert.IsTrue(lc.IsDefeatPending, "应在限定 tick 内被敌人碰到并碾扁");
            Assert.IsTrue(victim.IsDead, "被碰到的玩家应进入死亡状态");

            // 抓人可能来自 CheckCatchDistance（距离 < 0.6）或 OnEnemyEnteredCell（踏入死者格）；
            // 多敌人 30×30 布局下优先锁定真正触发抓人的敌人，避免选到路过的其他敌人
            crusher = null;
            float bestDist = float.MaxValue;
            foreach (EnemyAI e in lc.Enemies)
            {
                if (e == null) continue;
                Vector3 ep = e.LogicPosition;
                float dx = ep.x - victim.LogicPosition.x;
                float dz = ep.z - victim.LogicPosition.z;
                float d2 = dx * dx + dz * dz;
                if (d2 < 0.36f && d2 < bestDist) { bestDist = d2; crusher = e; }
            }
            if (crusher == null)
                foreach (EnemyAI e in lc.Enemies)
                    if (e != null && e.Cell == victim.Cell) { crusher = e; break; }
            if (crusher == null) crusher = NearestEnemy(lc, victim.LogicPosition);
            Assert.IsNotNull(crusher);
        }

        [UnityTest]
        public IEnumerator EnemyTouchesPlayer_PlayerBecomesFlatDisc_AndResultAfterCrush()
        {
            yield return EnterLevel(0);
            var lc = LevelController.Instance;

            bool finished = false;
            LevelFinishedEvent captured = default(LevelFinishedEvent);
            lc.Events.Subscribe<LevelFinishedEvent>(e => { finished = true; captured = e; });

            DriveUntilDefeat(lc, out PlayerController victim, out EnemyAI crusher);

            Assert.IsFalse(victim.InputEnabled, "死亡后应关掉输入");
            Assert.LessOrEqual(victim.transform.localScale.y, 0.1f, "死亡后应压扁成扁盘");
            Assert.GreaterOrEqual(victim.transform.localScale.x, 0.9f, "扁盘应摊开（横向）");
            Assert.GreaterOrEqual(victim.transform.localScale.z, 0.9f, "扁盘应摊开（纵向）");
            Vector3 deadPos = victim.transform.localPosition;
            Assert.AreEqual(GameState.Playing, lc.CurrentState, "死亡展示窗口内仍在游玩态，给玩家看到扁盘");
            Assert.IsFalse(finished, "死亡展示窗口内不应立即弹结算");
            Assert.IsNotNull(crusher);

            for (int i = 0; i < 120 && lc.CurrentState == GameState.Playing; i++)
                lc.RunTick(1000 + i);

            Assert.AreEqual(GameState.Result, lc.CurrentState, "死亡展示窗口结束应进入失败结算");
            Assert.IsTrue(finished);
            Assert.IsFalse(captured.Win, "被碾死应为失败结算");
            Assert.AreEqual(deadPos, victim.transform.localPosition, "扁盘应留在原地不被移动");
            Assert.IsTrue(victim.IsDead);
        }

        [UnityTest]
        public IEnumerator Enemy_WalksPastFlattenedPlayer_AtNaturalPace()
        {
            yield return EnterLevel(0);
            var lc = LevelController.Instance;
            DriveUntilDefeat(lc, out PlayerController victim, out EnemyAI crusher);

            Vector3 deadPos = victim.LogicPosition;
            float dt = lc.Clock.TickSeconds;
            int minStepGapTicks = int.MaxValue;
            int lastStepTick = -1;
            Vector2Int lastCell = crusher.Cell;
            int steps = 0;
            float minDist = HorizontalDistance(crusher.LogicPosition, deadPos);

            for (int i = 0; i < 120 && lc.IsPlaying; i++)
            {
                int tick = 2000 + i;
                lc.RunTick(tick);
                if (crusher.Cell != lastCell)
                {
                    if (lastStepTick >= 0) minStepGapTicks = Mathf.Min(minStepGapTicks, tick - lastStepTick);
                    lastStepTick = tick;
                    lastCell = crusher.Cell;
                    steps++;
                }
                minDist = Mathf.Min(minDist, HorizontalDistance(crusher.LogicPosition, deadPos));
            }

            // 抓人既可能来自连续距离判定（< 0.6），也可能来自格子进入判定（敌人补间中点与死者 xz 距离可到 0.707），
            // 因此按 xz 平面接触范围（< 1.05 格）确认这就是踩到死者的那只敌人
            Assert.Less(minDist, 1.05f, "敌人应是在碰到玩家时将其踩扁");
            int naturalMinGap = Mathf.FloorToInt(crusher.StepInterval / dt) - 2;
            Assert.IsTrue(minStepGapTicks == int.MaxValue || minStepGapTicks >= naturalMinGap,
                "敌人不得额外加速连迈两步（相邻起步间隔应不小于常规 stepInterval）");
            Assert.LessOrEqual(steps, 2, "死亡展示窗口内敌人最多按自然节奏走 1~2 步");
            Assert.AreEqual(deadPos, victim.transform.localPosition, "扁盘不应被推移");
            Assert.AreEqual(GameState.Result, lc.CurrentState, "展示窗口结束应进入失败结算");
        }

        [UnityTest]
        public IEnumerator DeadPlayer_StopsMoving_AndNoLongerBlocksActorsOrIce()
        {
            yield return EnterLevel(0);
            var lc = LevelController.Instance;
            PlayerController player = lc.Player;

            // 直接让离得最远的敌人触发抓人：此时敌人不在死者格，便于确定性验证死亡状态与占位语义
            lc.OnEnemyEnteredCell(player.Cell, lc.Enemies[0]);
            Assert.IsTrue(player.IsDead);

            Vector3 deadPos = player.transform.localPosition;
            Assert.IsFalse(player.TryStep(new Vector2Int(1, 0)), "死者不能迈步");
            Assert.IsFalse(player.TryStep(new Vector2Int(0, 1)), "死者不能迈步（任意方向）");
            player.ConsumeCommand(new PlayerInputCommand(999, 0, 1, 0, false));
            player.AdvanceTick(1f);
            Assert.AreEqual(deadPos, player.transform.localPosition, "死者停在原地不受输入/tick 影响");
            Assert.IsFalse(lc.IsCellOccupiedByOtherPlayer(player.Cell, null), "死者不再当作活角色挡其他玩家");

            // 死者不再挡冰墙射线：从相邻可走格朝死者格造冰
            Vector2Int from = Vector2Int.zero;
            Vector2Int dir = Vector2Int.zero;
            foreach (Vector2Int d in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
            {
                Vector2Int candidate = player.Cell - d;
                if (!lc.Grid.IsWalkable(candidate) || lc.Grid.IsIce(candidate)) continue;
                bool enemyThere = false;
                foreach (EnemyAI e in lc.Enemies)
                    if (e != null && e.Occupies(candidate)) enemyThere = true;
                if (enemyThere) continue;
                from = candidate;
                dir = d;
                break;
            }
            Assert.AreNotEqual(Vector2Int.zero, dir, "死者格周围应找到可造冰的相邻格");
            IceActionResult built = lc.UseIceAction(from, dir);
            Assert.AreEqual(IceActionType.Build, built.Type, "死者不再挡冰墙射线");
            Assert.IsTrue(built.Cells.Contains(player.Cell), "冰墙应能覆盖死者所在格");
            Assert.IsTrue(lc.Grid.IsIce(player.Cell));
            yield return null;
        }
    }
}
