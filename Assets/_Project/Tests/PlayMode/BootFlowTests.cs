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
    /// PlayMode 流程测试：真实加载 Boot 场景，走一遍 主菜单 → 选关 → 开始 → 暂停/继续 → 过关/被抓 → 重来/下一关。
    /// 存档用临时文件（SaveService.OverridePath），不会污染真实玩家存档。
    /// 功能扩展后：开局必须先经选关（MainMenu → LevelSelect → Playing），过关解锁下一关并可「下一关」。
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

            yield return ReloadBoot();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            // 先让可能挂起的场景重载跑完（此时 OverridePath 仍指向临时存档），再恢复默认路径，避免读到真实存档
            yield return null;
            SaveService.OverridePath = null;
            if (File.Exists(_savePath)) File.Delete(_savePath);
            yield return null;
        }

        private static IEnumerator ReloadBoot()
        {
            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;
            Assert.IsNotNull(LevelController.Instance, "Boot 场景应加载出 LevelController");
        }

        private static void OpenLevelSelect(LevelController lc)
        {
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartGame, "test"));
            Assert.AreEqual(GameState.LevelSelect, lc.CurrentState, "主菜单开始游戏应进入选关");
        }

        private static void StartLevel(LevelController lc, int index)
        {
            lc.Events.Publish(new GameRequestEvent(GameRequestType.StartLevel, "test", index));
        }

        private static void ClearAllFruits(LevelController lc)
        {
            // v11：按波次生成——上一波吃干净会生成下一波，循环吃完所有波次
            for (int wave = 0; wave < 20 && lc.CurrentState == GameState.Playing; wave++)
            {
                var snapshot = new List<Fruit>(lc.Fruits);
                if (snapshot.Count == 0) break;
                foreach (Fruit fruit in snapshot)
                {
                    if (fruit != null && lc.CurrentState == GameState.Playing)
                        lc.OnPlayerEnteredCell(fruit.Cell, lc.Player);
                }
            }
        }

        private static int CountFruits(SO_LevelConfig level)
        {
            int count = 0;
            foreach (string row in level.grid)
                foreach (char ch in row)
                    if (ch == 'F') count++;
            if (level.fruitSpawns != null)
                foreach (FruitSpawn spawn in level.fruitSpawns)
                    if (spawn != null) count++;
            return count;
        }

        [UnityTest]
        public IEnumerator Boot_StartsAtMainMenu_NotPlaying()
        {
            var lc = LevelController.Instance;
            Assert.AreEqual(GameState.MainMenu, lc.CurrentState);
            Assert.IsFalse(lc.IsPlaying);
            Assert.AreEqual(0, lc.CurrentLevelIndex);
            yield return null;
        }

        [UnityTest]
        public IEnumerator StartGame_OpensLevelSelect_ThenStartLevelBeginsPlaying()
        {
            var lc = LevelController.Instance;

            OpenLevelSelect(lc);
            Assert.IsFalse(lc.IsPlaying, "选关界面时不应在游玩");
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(0, lc.CurrentLevelIndex);

            StartLevel(lc, 0);
            Assert.AreEqual(GameState.Playing, lc.CurrentState);
            Assert.AreEqual(0, lc.CurrentLevelIndex);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LockedLevel_IsRejected_AndStaysInLevelSelect()
        {
            var lc = LevelController.Instance;
            OpenLevelSelect(lc);

            // 新存档只解锁第 1 关：第 3 关 / 越界下标都应被拒绝，状态保持选关
            StartLevel(lc, 2);
            Assert.AreEqual(GameState.LevelSelect, lc.CurrentState, "未解锁关卡不应能进入");
            StartLevel(lc, 99);
            Assert.AreEqual(GameState.LevelSelect, lc.CurrentState, "越界关卡下标应被忽略");
            StartLevel(lc, -1);
            Assert.AreEqual(GameState.LevelSelect, lc.CurrentState, "无效关卡下标应被忽略");

            StartLevel(lc, 0);
            Assert.AreEqual(GameState.Playing, lc.CurrentState, "第 1 关始终可进入");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Start_Pause_Resume_ControlsStateAndTimeScale()
        {
            var lc = LevelController.Instance;
            OpenLevelSelect(lc);
            StartLevel(lc, 0);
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
        public IEnumerator ClearingAllFruits_Wins_SavesProgress_AndRestartResetsEverything()
        {
            var lc = LevelController.Instance;
            OpenLevelSelect(lc);
            StartLevel(lc, 0);

            int total = lc.TotalFruits;
            Assert.GreaterOrEqual(total, 1);

            // 依次触发每个水果所在格（含 fruitSpawns 摆的水果）：等价于玩家依次走到水果上
            ClearAllFruits(lc);

            Assert.AreEqual(GameState.Result, lc.CurrentState, "吃完水果应进入结算");
            Assert.AreEqual(0, lc.RemainingFruits);
            int expectedScore = total * 100 + 200;
            Assert.AreEqual(expectedScore, lc.Score, "过关总分 = 水果数×100 + 200");

            var saved = SaveService.Load(_savePath);
            Assert.AreEqual(lc.Score, saved.bestScore, "过关成绩应写入存档（全局最高分）");
            Assert.AreEqual(1, saved.clearCount, "通关次数应 +1");
            Assert.AreEqual(1, saved.highestUnlocked, "过关应解锁第 2 关");
            Assert.AreEqual(expectedScore, saved.levelBestScores[0], "本关最高分应记录");

            // 重来：重载场景并直接开局同一关，数据全部重置
            lc.Events.Publish(new GameRequestEvent(GameRequestType.Restart, "test"));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            var fresh = LevelController.Instance;
            Assert.IsNotNull(fresh);
            Assert.AreNotSame(lc, fresh, "重来应重载场景产生新的 LevelController");
            Assert.AreEqual(GameState.Playing, fresh.CurrentState, "重来后应直接进入游玩，不回主菜单");
            Assert.AreEqual(0, fresh.CurrentLevelIndex, "重来应仍在同一关");
            Assert.AreEqual(fresh.TotalFruits, fresh.RemainingFruits, "重来后水果应全部重置");
            Assert.AreEqual(0, fresh.Score, "重来后得分应清零");
        }

        [UnityTest]
        public IEnumerator ClearingLevel_UnlocksNext_AndNextLevelRequest_LoadsNextLevel()
        {
            var lc = LevelController.Instance;
            bool finished = false;
            LevelFinishedEvent captured = default(LevelFinishedEvent);
            lc.Events.Subscribe<LevelFinishedEvent>(e => { finished = true; captured = e; });

            OpenLevelSelect(lc);
            StartLevel(lc, 0);
            ClearAllFruits(lc);

            Assert.IsTrue(finished, "过关应发布结算事件");
            Assert.IsTrue(captured.Win);
            Assert.IsTrue(captured.HasNextLevel, "第 1 关过关后应有下一关");
            Assert.IsFalse(captured.AllCleared);
            Assert.IsTrue(captured.IsNewRecord);
            Assert.AreEqual(captured.Score, captured.BestScore, "首次过关本关最高分 = 本局得分");

            // 「下一关」
            lc.Events.Publish(new GameRequestEvent(GameRequestType.NextLevel, "test"));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            var fresh = LevelController.Instance;
            Assert.IsNotNull(fresh);
            Assert.AreNotSame(lc, fresh, "下一关应重载场景");
            Assert.AreEqual(GameState.Playing, fresh.CurrentState, "下一关应直接开局");
            Assert.AreEqual(1, fresh.CurrentLevelIndex, "应加载第 2 关");
            Assert.AreEqual(fresh.Config.levels[1].grid[0].Length, fresh.Grid.Width, "棋盘应对应第 2 关的地图");
            Assert.AreEqual(CountFruits(fresh.Config.levels[1]), fresh.TotalFruits, "水果数应对应第 2 关");
        }

        [UnityTest]
        public IEnumerator LastLevelClear_MarksAllCleared_AndNextLevelDoesNothing()
        {
            // 预置一个「已解锁到最后一关」的存档，再重新加载场景
            SaveService.Save(new SaveData
            {
                highestUnlocked = 7,
                levelBestScores = new[] { 500, 600, 700, 800, 900, 1000, 1100, 0 },
            }, _savePath);
            yield return ReloadBoot();

            var lc = LevelController.Instance;
            bool finished = false;
            LevelFinishedEvent captured = default(LevelFinishedEvent);

            OpenLevelSelect(lc);
            int last = lc.Config.levels.Length - 1;
            StartLevel(lc, last);
            // 选的是最后一关（当前加载的是第 1 关）→ 走重载换关，等新场景加载完再断言
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            var lastLevel = LevelController.Instance;
            Assert.IsNotNull(lastLevel);
            Assert.AreNotSame(lc, lastLevel, "选非当前关应重载场景");
            Assert.AreEqual(GameState.Playing, lastLevel.CurrentState, "已解锁的最后一关应可进入");
            Assert.AreEqual(last, lastLevel.CurrentLevelIndex);
            Assert.AreEqual(CountFruits(lastLevel.Config.levels[last]), lastLevel.TotalFruits, "水果数应对应最后一关");

            lastLevel.Events.Subscribe<LevelFinishedEvent>(e => { finished = true; captured = e; });
            ClearAllFruits(lastLevel);

            Assert.IsTrue(finished);
            Assert.IsTrue(captured.Win);
            Assert.IsTrue(captured.AllCleared, "最后一关过关应标记全部通关");
            Assert.IsFalse(captured.HasNextLevel);

            // 最后一关没有下一关：再发 NextLevel 不应重载
            lastLevel.Events.Publish(new GameRequestEvent(GameRequestType.NextLevel, "test"));
            yield return null;
            Assert.AreSame(lastLevel, LevelController.Instance, "最后一关点下一关不应重载场景");
            Assert.AreEqual(GameState.Result, lastLevel.CurrentState);
        }

        [UnityTest]
        public IEnumerator Caught_EndsInResult_WithoutWritingSave()
        {
            var lc = LevelController.Instance;
            OpenLevelSelect(lc);
            StartLevel(lc, 0);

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
            OpenLevelSelect(lc);
            StartLevel(lc, 0);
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

        [UnityTest]
        public IEnumerator BackToLevelSelect_FromResult_ReloadsIntoLevelSelect()
        {
            var lc = LevelController.Instance;
            OpenLevelSelect(lc);
            StartLevel(lc, 0);
            lc.OnPlayerCaught();
            Assert.AreEqual(GameState.Result, lc.CurrentState);

            lc.Events.Publish(new GameRequestEvent(GameRequestType.BackToLevelSelect, "test"));
            for (int i = 0; i < 10 && ReferenceEquals(LevelController.Instance, lc); i++)
                yield return null;
            yield return null;

            var fresh = LevelController.Instance;
            Assert.IsNotNull(fresh);
            Assert.AreNotSame(lc, fresh, "回选关应重载场景");
            Assert.AreEqual(GameState.LevelSelect, fresh.CurrentState, "应直接回到选关界面（不回主菜单、不开局）");
        }
    }
}
