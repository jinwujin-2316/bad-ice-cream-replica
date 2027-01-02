using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// 本地同屏双人 PlayMode 测试（功能扩展 v7：输入命令化 + 玩家槽位化 + 固定 tick）：
    ///   · 主菜单选「双人同屏」→ 重载场景生成 2 个玩家槽位（P / Q），进选关；
    ///   · 注入假输入源：每个玩家的命令只驱动自己的角色（互不串扰）；
    ///   · 冰技能冷却每人一份；玩家之间互相挡路、造冰射线停在另一名玩家前；
    ///   · 任一玩家被抓即失败；第二名玩家也能吃水果；
    ///   · 暂停后重新开始/切换关卡保持双人会话。
    /// </summary>
    public class LocalCoopTests
    {
        private sealed class FakeInputSource : IInputSource
        {
            public Vector2Int Dir;
            public bool Ice;

            public PlayerInputCommand Poll(int tick, int playerIndex)
            {
                return new PlayerInputCommand(tick, playerIndex, (sbyte)Dir.x, (sbyte)Dir.y, Ice);
            }
        }

        private sealed class Holder
        {
            public LevelController Lc;
        }

        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_coop_save_" + System.Guid.NewGuid().ToString("N") + ".json");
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

        /// <summary>主菜单发「双人同屏」请求：切人数会重载场景，等新场景加载完并断言停在选关界面。</summary>
        private static IEnumerator EnterCoopLevelSelect(Holder holder)
        {
            LevelController old = LevelController.Instance;
            old.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test", -1, 2));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, old); i++)
                yield return null;
            yield return null;

            holder.Lc = LevelController.Instance;
            Assert.IsNotNull(holder.Lc);
            Assert.AreNotSame(old, holder.Lc, "切换双人应重载场景以生成两个玩家槽位");
            Assert.AreEqual(GameState.LevelSelect, holder.Lc.CurrentState, "双人会话先进入选关界面");
        }

        private static void StartLevel(LevelController lc, int index)
        {
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", index));
        }

        [UnityTest]
        public IEnumerator CoopSession_SpawnsTwoPlayers_AtPAndQ_AndStartsAtLevelSelect()
        {
            // 普通启动：单人会话，只有 1 个玩家
            Assert.AreEqual(1, LevelController.Instance.ActivePlayerCount, "默认启动为单人");

            var holder = new Holder();
            yield return EnterCoopLevelSelect(holder);
            LevelController lc = holder.Lc;

            Assert.AreEqual(2, lc.ActivePlayerCount, "双人会话应生成 2 个玩家");
            Assert.AreEqual(2, lc.SessionPlayerCount);
            Assert.AreEqual(2, lc.Players.Count);

            Assert.AreEqual(0, lc.Players[0].PlayerIndex, "槽位 0 = P1");
            Assert.AreEqual(1, lc.Players[1].PlayerIndex, "槽位 1 = P2");
            Assert.AreEqual(lc.Grid.PlayerStart, lc.Players[0].Cell, "P1 出生在 'P'");
            Assert.AreEqual(lc.Grid.SecondPlayerStart, lc.Players[1].Cell, "P2 出生在 'Q'");
            Assert.AreNotEqual(lc.Players[0].Cell, lc.Players[1].Cell, "两个玩家不能重叠在同一格");
            Assert.AreEqual("Player_1", lc.Players[0].name);
            Assert.AreEqual("Player_2", lc.Players[1].name);

            // 键位表来自 SO_GameConfig.asset（资产里的数字枚举必须解析回正确按键）
            Assert.AreEqual(2, lc.Config.playerKeyMaps.Length, "默认应配置 2 个玩家的键位表");
            Assert.AreEqual(KeyCode.W, lc.Config.playerKeyMaps[0].up, "P1 上 = W");
            Assert.AreEqual(KeyCode.Space, lc.Config.playerKeyMaps[0].ice, "P1 冰键 = 空格");
            Assert.AreEqual(KeyCode.UpArrow, lc.Config.playerKeyMaps[1].up, "P2 上 = ↑");
            Assert.AreEqual(KeyCode.RightShift, lc.Config.playerKeyMaps[1].ice, "P2 冰键 = 右 Shift");

            bool started = false;
            LevelStartedEvent startedEvent = default(LevelStartedEvent);
            lc.Events.Subscribe<LevelStartedEvent>(e => { started = true; startedEvent = e; });

            StartLevel(lc, 0);
            Assert.AreEqual(GameState.Playing, lc.CurrentState, "双人会话进入第 1 关");
            Assert.IsTrue(started, "进入游玩应发布 LevelStartedEvent");
            Assert.AreEqual(2, startedEvent.PlayerCount, "关卡开始事件应携带玩家数 = 2");

            yield return null;
            Assert.Greater(lc.Clock.Tick, 0, "游玩中固定 tick 时钟应在推进");
        }

        [UnityTest]
        public IEnumerator InputSources_AreIsolated_EachPlayerMovesWithOwnCommands()
        {
            var holder = new Holder();
            yield return EnterCoopLevelSelect(holder);
            LevelController lc = holder.Lc;
            StartLevel(lc, 0);
            Assert.AreEqual(GameState.Playing, lc.CurrentState);

            var p1Source = new FakeInputSource { Dir = new Vector2Int(-1, 0) }; // P1 一直想往左
            var p2Source = new FakeInputSource();                                 // P2 无输入
            lc.SetInputSource(0, p1Source);
            lc.SetInputSource(1, p2Source);

            Vector2Int p1Start = lc.Players[0].Cell;
            Vector2Int p2Start = lc.Players[1].Cell;
            Assert.AreEqual(lc.Grid.PlayerStart, p1Start, "P1 出生在 'P'");
            Assert.AreEqual(lc.Grid.SecondPlayerStart, p2Start, "P2 出生在 'Q'");
            Assert.AreEqual(p1Start + new Vector2Int(1, 0), p2Start, "P/Q 相邻（P 在左、Q 在右）");

            yield return new WaitForSeconds(0.32f);

            // P1 只收到自己的命令：向左移动（0.32s 约 2–3 格）——P2 原地不动
            Assert.Less(lc.Players[0].Cell.x, p1Start.x, "P1 应按自己输入源的命令向左移动");
            Assert.Greater(lc.Players[0].Cell.x, 1, "P1 仍在地图内");
            Assert.AreEqual(p1Start.y, lc.Players[0].Cell.y);
            Assert.AreEqual(p2Start, lc.Players[1].Cell, "P2 没有输入，不应被 P1 的输入带着动");
            int p1StoppedX = lc.Players[0].Cell.x;

            // 换过来：只给 P2 向下命令
            p1Source.Dir = Vector2Int.zero;
            p2Source.Dir = new Vector2Int(0, 1);
            yield return new WaitForSeconds(0.30f);

            Assert.AreEqual(p1StoppedX, lc.Players[0].Cell.x, "P1 停住");
            Assert.AreEqual(p1Start.y, lc.Players[0].Cell.y);
            Assert.AreEqual(p2Start.x, lc.Players[1].Cell.x, "P2 沿同一列向下");
            Assert.Greater(lc.Players[1].Cell.y, p2Start.y, "P2 应已向下移动");

            p2Source.Dir = Vector2Int.zero;
            yield return null;
        }

        [UnityTest]
        public IEnumerator IceCommand_FromInputSource_TriggersOnlyThatPlayersIceAndCooldown()
        {
            var holder = new Holder();
            yield return EnterCoopLevelSelect(holder);
            LevelController lc = holder.Lc;
            StartLevel(lc, 0);

            var p1Source = new FakeInputSource();
            var p2Source = new FakeInputSource(); // 下一 tick 起带 IcePressed 命令
            lc.SetInputSource(0, p1Source);
            lc.SetInputSource(1, p2Source);

            lc.Players[1].Face(new Vector2Int(0, 1)); // 朝下：LV_01 第 2 列/第 4 列下方是空地，可造冰墙
            int before = lc.IceBlockCount;

            p2Source.Ice = true;
            yield return new WaitForSeconds(0.06f);
            p2Source.Ice = false;
            yield return null;

            Assert.Greater(lc.IceBlockCount, before, "P2 的冰键命令应触发造冰墙");
            Assert.IsTrue(lc.Players[1].IsIceOnCooldown, "P2 应进入自己的冰技能冷却");
            Assert.IsFalse(lc.Players[0].IsIceOnCooldown, "P1 不应因为 P2 用技能而进入冷却");

            yield return new WaitForSeconds(lc.Config.iceActionCooldown + 0.12f);
            Assert.IsFalse(lc.Players[1].IsIceOnCooldown, "冷却结束后 P2 应能再次使用冰技能");
        }

        [UnityTest]
        public IEnumerator IceCooldown_IsPerPlayer_SecondPlayerCanBuildWhileFirstCoolsDown()
        {
            var holder = new Holder();
            yield return EnterCoopLevelSelect(holder);
            LevelController lc = holder.Lc;
            StartLevel(lc, 0);

            lc.Players[0].Face(new Vector2Int(0, 1));
            lc.Players[1].Face(new Vector2Int(0, 1));
            int before = lc.IceBlockCount;

            lc.OnIceActionInput(lc.Players[0]);
            int afterP1 = lc.IceBlockCount;
            Assert.Greater(afterP1, before, "P1 应造出冰墙");
            Assert.IsTrue(lc.Players[0].IsIceOnCooldown);
            Assert.IsFalse(lc.Players[1].IsIceOnCooldown, "P2 的冷却应仍是 0");

            // 立刻让 P2 也放冰：不应被 P1 的冷却挡住
            lc.OnIceActionInput(lc.Players[1]);
            Assert.Greater(lc.IceBlockCount, afterP1, "P1 冷却中不应阻止 P2 使用冰技能");
            Assert.IsTrue(lc.Players[1].IsIceOnCooldown);
        }

        [UnityTest]
        public IEnumerator Players_BlockEachOther_AndIceStopsBeforePlayer()
        {
            var holder = new Holder();
            yield return EnterCoopLevelSelect(holder);
            LevelController lc = holder.Lc;
            StartLevel(lc, 0);

            PlayerController p1 = lc.Players[0];
            PlayerController p2 = lc.Players[1];
            Vector2Int p1Cell = p1.Cell;
            Vector2Int p2Cell = p2.Cell;
            Assert.AreEqual(p1Cell + new Vector2Int(1, 0), p2Cell, "P 与 Q 相邻（P 在左、Q 在右）");

            // 玩家互相挡路：P1 想往右走进 P2 的格子 → 走不动，但面向会更新
            Assert.IsFalse(p1.TryStep(new Vector2Int(1, 0)), "P1 不能走进 P2 所在格");
            Assert.AreEqual(p1Cell, p1.Cell, "被挡住时位置不变");
            Assert.AreEqual(new Vector2Int(1, 0), p1.Facing, "被挡住也会更新面向");

            Assert.IsFalse(p2.TryStep(new Vector2Int(-1, 0)), "P2 不能走进 P1 所在格");
            Assert.AreEqual(p2Cell, p2.Cell);

            // 造冰射线遇到另一名玩家停在它前面：P1 朝右（紧邻 P2）→ 不在 P2 格子造冰
            lc.UseIceAction(p1.Cell, new Vector2Int(1, 0));
            Assert.IsFalse(lc.Grid.IsIce(p2Cell), "不能把冰造到另一名玩家所在格");
            Assert.AreEqual(p2Cell, p2.Cell, "P2 不应被冰影响");

            // P2 朝左（紧邻 P1）同理
            lc.UseIceAction(p2.Cell, new Vector2Int(-1, 0));
            Assert.IsFalse(lc.Grid.IsIce(p1Cell), "反向同理");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AnyPlayerCaught_FailsLevel_AndSecondPlayerCanCollectFruit()
        {
            var holder = new Holder();
            yield return EnterCoopLevelSelect(holder);
            LevelController lc = holder.Lc;
            StartLevel(lc, 0);

            bool finished = false;
            LevelFinishedEvent captured = default(LevelFinishedEvent);
            lc.Events.Subscribe<LevelFinishedEvent>(e => { finished = true; captured = e; });

            // 第二名玩家走到水果格：应正常计分（水果/得分是两人共享的）
            int total = lc.TotalFruits;
            Fruit fruit = lc.Fruits[0];
            lc.OnPlayerEnteredCell(fruit.Cell, lc.Players[1]);

            Assert.AreEqual(total - 1, lc.RemainingFruits, "P2 应能吃到水果");
            Assert.AreEqual(100, lc.Score, "吃到 1 个水果得 100 分");

            // 敌人到达 P2 所在格：玩家被踩扁（死亡状态），展示窗口过后才进入结算
            PlayerController p2 = lc.Players[1];
            Vector3 deathPos = p2.LogicPosition;
            lc.OnEnemyEnteredCell(p2.Cell, lc.Enemies[0]);

            Assert.IsTrue(p2.IsDead, "P2 被碰到应进入死亡状态");
            Assert.LessOrEqual(p2.transform.localScale.y, 0.1f, "死亡后应被压扁成扁盘");
            Assert.IsTrue(lc.IsDefeatPending, "应先播放死亡展示窗口");
            Assert.IsFalse(finished, "展示窗口期间不应立即结算");

            for (int i = 0; i < 90 && lc.CurrentState == GameState.Playing; i++)
                lc.RunTick(i);

            Assert.AreEqual(GameState.Result, lc.CurrentState, "展示窗口结束后应进入结算");
            Assert.AreEqual(deathPos.x, p2.transform.localPosition.x, 0.001f, "扁盘应留在原地（x）");
            Assert.AreEqual(deathPos.z, p2.transform.localPosition.z, 0.001f, "扁盘应留在原地（z）");
            Assert.LessOrEqual(p2.transform.localPosition.y, 0.1f, "扁盘应贴地");
            Assert.IsTrue(finished);
            Assert.IsFalse(captured.Win, "被抓结算应为失败");
            Assert.IsFalse(File.Exists(_savePath), "失败不应写存档");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Restart_InCoopSession_ReloadsWithTwoPlayers()
        {
            var holder = new Holder();
            yield return EnterCoopLevelSelect(holder);
            LevelController lc = holder.Lc;
            StartLevel(lc, 0);
            Assert.AreEqual(GameState.Playing, lc.CurrentState);

            lc.Events.Publish(new GameRequestEvent(GameRequestType.Pause, "test"));
            Assert.AreEqual(GameState.Paused, lc.CurrentState);

            lc.Events.Publish(new GameRequestEvent(GameRequestType.Restart, "test"));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            LevelController fresh = LevelController.Instance;
            Assert.IsNotNull(fresh);
            Assert.AreNotSame(lc, fresh, "重新开始应重载场景");
            Assert.AreEqual(GameState.Playing, fresh.CurrentState, "重来后直接开局");
            Assert.AreEqual(2, fresh.SessionPlayerCount, "重来应保持双人会话");
            Assert.AreEqual(2, fresh.ActivePlayerCount, "重来后仍应生成 2 个玩家");
            Assert.AreEqual(fresh.Grid.SecondPlayerStart, fresh.Players[1].Cell, "P2 回到 'Q' 出生点");
        }
    }
}
