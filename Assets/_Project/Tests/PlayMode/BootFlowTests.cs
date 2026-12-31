using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace BadIceCream.Tests
{
    /// <summary>
    /// PlayMode 流程测试：真实加载 Boot 场景，走一遍 主菜单 → 开始 → 暂停/继续 → 过关/被抓 → 重来。
    /// 存档用临时文件（SaveService.OverridePath），不会污染真实玩家存档。
    /// </summary>
    public class BootFlowTests
    {
        private string _savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            _savePath = Path.Combine(Path.GetTempPath(), "bic_playmode_save_" + System.Guid.NewGuid().ToString("N") + ".json");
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
            SaveService.OverridePath = null;
            if (File.Exists(_savePath)) File.Delete(_savePath);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Boot_StartsAtMainMenu_NotPlaying()
        {
            var lc = LevelController.Instance;
            Assert.AreEqual(GameState.MainMenu, lc.CurrentState);
            Assert.IsFalse(lc.IsPlaying);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Start_Pause_Resume_ControlsStateAndTimeScale()
        {
            var lc = LevelController.Instance;

            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);

            lc.Events.Publish(new GameRequestEvent(GameRequestType.Pause, "test"));
            Assert.AreEqual(GameState.Paused, lc.CurrentState);
            Assert.AreEqual(0f, Time.timeScale, "暂停应冻结时间");

            // 暂停中重复暂停：状态不变，也不应跳回 Playing
            lc.Events.Publish(new GameRequestEvent(GameRequestType.Pause, "test"));
            Assert.AreEqual(GameState.Paused, lc.CurrentState);

            lc.Events.Publish(new GameRequestEvent(GameRequestType.Resume, "test"));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);
            Assert.AreEqual(1f, Time.timeScale);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ClearingAllFruits_Wins_SavesRecord_AndRestartResetsEverything()
        {
            var lc = LevelController.Instance;
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));

            int total = lc.TotalFruits;
            Assert.GreaterOrEqual(total, 1);

            // 依次触发每个水果格：等价于玩家依次走到水果上
            foreach (Vector2Int cell in lc.Grid.FruitCells)
                lc.OnPlayerEnteredCell(cell, lc.Player);

            Assert.AreEqual(GameState.Result, lc.CurrentState, "吃完水果应进入结算");
            Assert.AreEqual(0, lc.RemainingFruits);
            Assert.AreEqual(total * 100 + 200, lc.Score, "过关总分 = 水果数×100 + 200");

            var saved = SaveService.Load(_savePath);
            Assert.AreEqual(lc.Score, saved.bestScore, "过关成绩应写入存档");
            Assert.AreEqual(1, saved.clearCount, "通关次数应 +1");

            // 重来：重载场景并直接开局，数据全部重置
            lc.Events.Publish(new GameRequestEvent(GameRequestType.Restart, "test"));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            var fresh = LevelController.Instance;
            Assert.IsNotNull(fresh);
            Assert.AreNotSame(lc, fresh, "重来应重载场景产生新的 LevelController");
            Assert.AreEqual(GameState.Playing, fresh.CurrentState, "重来后应直接进入游玩，不回主菜单");
            Assert.AreEqual(fresh.TotalFruits, fresh.RemainingFruits, "重来后水果应全部重置");
            Assert.AreEqual(0, fresh.Score, "重来后得分应清零");
        }

        [UnityTest]
        public IEnumerator Caught_EndsInResult_WithoutWritingSave()
        {
            var lc = LevelController.Instance;
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));

            lc.OnPlayerCaught();

            Assert.AreEqual(GameState.Result, lc.CurrentState);
            Assert.AreEqual(0, lc.Score);
            Assert.IsFalse(File.Exists(_savePath), "失败不应写存档");

            // 失败的结算里继续操作应被状态机挡住：直接再发 Pause 请求不会改变状态
            lc.Events.Publish(new GameRequestEvent(GameRequestType.Pause, "test"));
            Assert.AreEqual(GameState.Result, lc.CurrentState);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BackToMainMenu_ReloadsIntoMainMenu()
        {
            var lc = LevelController.Instance;
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            Assert.AreEqual(GameState.Playing, lc.CurrentState);

            lc.Events.Publish(new GameRequestEvent(GameRequestType.BackToMainMenu, "test"));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            var fresh = LevelController.Instance;
            Assert.IsNotNull(fresh);
            Assert.AreNotSame(lc, fresh, "返回主菜单应重载场景");
            Assert.AreEqual(GameState.MainMenu, fresh.CurrentState, "返回主菜单后不应自动开局");
        }
    }
}
