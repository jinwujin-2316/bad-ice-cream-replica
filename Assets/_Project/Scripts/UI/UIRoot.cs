using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BadIceCream
{
    /// <summary>
    /// UI 总管（运行时挂在 "Game" 对象上）。L3.2 起它只做两件事：
    ///   1. 订阅事件总线：状态变化 → 显示/隐藏对应界面；数据事件 → 刷新 HUD / 选关 / 结算 / 错误面板 / 主菜单进度；
    ///   2. 把按钮点击翻译成「请求事件」发回总线。
    /// 它不持有 LevelController、不读战斗数据、不改 Time.timeScale——完全通过事件通信。
    /// 注意：销毁时必须退订所有事件（OnDestroy），否则重载场景后会重复触发。
    /// 功能扩展：新增选关视图与选关数据快照（LevelProgressEvent）、关卡开始事件（LevelStartedEvent）。
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        public MainMenuView MainMenu { get; private set; }
        public LevelSelectView LevelSelect { get; private set; }
        public HudView Hud { get; private set; }
        public PauseView Pause { get; private set; }
        public ResultView Result { get; private set; }
        public ErrorView Error { get; private set; }

        private GameEventBus _events;
        private int _bestScore;
        private bool _hasProgress;
        private LevelProgressEvent _progress;

        /// <summary>建界面并订阅事件。必须在任何事件发布之前调用。</summary>
        public void Bind(GameEventBus events)
        {
            _events = events;
            EnsureEventSystem();

            Canvas canvas = UiKit.CreateCanvas(transform);

            MainMenu = new MainMenuView();
            MainMenu.Build(canvas.transform,
                playerCount => Request(GameRequestType.StartGame,
                    playerCount >= 2 ? "主菜单/双人同屏" : "主菜单/单人游戏", -1, playerCount),
                () => Request(GameRequestType.Quit, "主菜单/退出游戏"));

            LevelSelect = new LevelSelectView();
            LevelSelect.Build(canvas.transform,
                index => Request(GameRequestType.StartLevel, $"选关/第{index + 1}关", index),
                () => Request(GameRequestType.BackToMainMenu, "选关/返回主菜单"));

            Hud = new HudView(this);
            Hud.Build(canvas.transform, () => Request(GameRequestType.Pause, "HUD/暂停按钮"));

            Pause = new PauseView();
            Pause.Build(canvas.transform,
                () => Request(GameRequestType.Resume, "暂停面板/继续游戏"),
                () => Request(GameRequestType.Restart, "暂停面板/重新开始"),
                () => Request(GameRequestType.BackToMainMenu, "暂停面板/返回主菜单"));

            Result = new ResultView();
            Result.Build(canvas.transform,
                () => Request(GameRequestType.NextLevel, "结算面板/下一关"),
                () => Request(GameRequestType.Restart, "结算面板/重来"),
                () => Request(GameRequestType.BackToLevelSelect, "结算面板/选择关卡"),
                () => Request(GameRequestType.BackToMainMenu, "结算面板/返回主菜单"));

            Error = new ErrorView();
            Error.Build(canvas.transform);

            _events.Subscribe<GameStateChangedEvent>(OnStateChanged);
            _events.Subscribe<LevelStartedEvent>(OnLevelStarted);
            _events.Subscribe<LevelProgressEvent>(OnLevelProgress);
            _events.Subscribe<FruitCountChangedEvent>(OnFruitCountChanged);
            _events.Subscribe<ScoreChangedEvent>(OnScoreChanged);
            _events.Subscribe<LevelFinishedEvent>(OnLevelFinished);
            _events.Subscribe<ConfigValidationFailedEvent>(OnConfigValidationFailed);
            _events.Subscribe<SaveDataLoadedEvent>(OnSaveDataLoaded);

            HideAll();
        }

        private void OnDestroy()
        {
            if (_events == null) return;

            _events.Unsubscribe<GameStateChangedEvent>(OnStateChanged);
            _events.Unsubscribe<LevelStartedEvent>(OnLevelStarted);
            _events.Unsubscribe<LevelProgressEvent>(OnLevelProgress);
            _events.Unsubscribe<FruitCountChangedEvent>(OnFruitCountChanged);
            _events.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
            _events.Unsubscribe<LevelFinishedEvent>(OnLevelFinished);
            _events.Unsubscribe<ConfigValidationFailedEvent>(OnConfigValidationFailed);
            _events.Unsubscribe<SaveDataLoadedEvent>(OnSaveDataLoaded);
        }

        private void Request(GameRequestType type, string source)
        {
            _events.Publish(new GameRequestEvent(type, source));
        }

        private void Request(GameRequestType type, string source, int levelIndex)
        {
            _events.Publish(new GameRequestEvent(type, source, levelIndex));
        }

        private void Request(GameRequestType type, string source, int levelIndex, int playerCount)
        {
            _events.Publish(new GameRequestEvent(type, source, levelIndex, playerCount));
        }

        // ---------- 事件处理 ----------

        private void OnStateChanged(GameStateChangedEvent e)
        {
            switch (e.Current)
            {
                case GameState.Boot:
                    HideAll();
                    break;

                case GameState.MainMenu:
                    LevelSelect.Hide();
                    Hud.Hide();
                    Pause.Hide();
                    Result.Hide();
                    Error.Hide();
                    MainMenu.Show();
                    break;

                case GameState.LevelSelect:
                    MainMenu.Hide();
                    Hud.Hide();
                    Pause.Hide();
                    Result.Hide();
                    Error.Hide();
                    LevelSelect.Show();
                    break;

                case GameState.Playing:
                    MainMenu.Hide();
                    LevelSelect.Hide();
                    Pause.Hide();
                    Result.Hide();
                    Error.Hide();
                    Hud.Show();
                    break;

                case GameState.Paused:
                    Pause.Show();
                    break;

                case GameState.Result:
                    Pause.Hide();
                    break;

                case GameState.Error:
                    MainMenu.Hide();
                    LevelSelect.Hide();
                    Hud.Hide();
                    Pause.Hide();
                    Result.Hide();
                    break;
            }
        }

        private void OnLevelStarted(LevelStartedEvent e)
        {
            Hud.SetLevel(e.DisplayName, e.LevelIndex, e.LevelCount, e.PlayerCount);
        }

        private void OnLevelProgress(LevelProgressEvent e)
        {
            _progress = e;
            _hasProgress = true;
            LevelSelect.SetData(e.DisplayNames, e.BestScores, e.HighestUnlocked);
            RefreshMainMenuProgress();
        }

        private void OnFruitCountChanged(FruitCountChangedEvent e)
        {
            Hud.SetFruitCount(e.Remaining, e.Total, e.Animate);
        }

        private void OnScoreChanged(ScoreChangedEvent e)
        {
            Hud.SetScore(e.Score, e.Animate);
        }

        private void OnLevelFinished(LevelFinishedEvent e)
        {
            Result.Show(e.Win, e.Score, e.BestScore, e.IsNewRecord, e.HasNextLevel, e.AllCleared);
        }

        private void OnSaveDataLoaded(SaveDataLoadedEvent e)
        {
            _bestScore = e.BestScore;
            RefreshMainMenuProgress();
        }

        private void RefreshMainMenuProgress()
        {
            if (!_hasProgress)
            {
                MainMenu.SetProgress(_bestScore, 0, 0);
                return;
            }

            int[] bests = _progress.BestScores ?? new int[0];
            int cleared = 0;
            for (int i = 0; i < bests.Length; i++)
                if (bests[i] > 0) cleared++;
            MainMenu.SetProgress(_bestScore, cleared, bests.Length);
        }

        private void OnConfigValidationFailed(ConfigValidationFailedEvent e)
        {
            Error.Show("配置校验失败", e.Errors);
        }

        private void HideAll()
        {
            MainMenu.Hide();
            LevelSelect.Hide();
            Hud.Hide();
            Pause.Hide();
            Result.Hide();
            Error.Hide();
        }

        private static void EnsureEventSystem()
        {
            // 按钮点击依赖 EventSystem；场景里没有就建一个（旧输入模块，工程输入设置为 Both 所以可用）
            if (FindFirstObjectByType<EventSystem>() != null) return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<StandaloneInputModule>();
        }
    }
}
