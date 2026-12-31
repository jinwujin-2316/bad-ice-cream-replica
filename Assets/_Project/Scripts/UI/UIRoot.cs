using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BadIceCream
{
    /// <summary>
    /// UI 总管（运行时挂在 "Game" 对象上）。L3.2 起它只做两件事：
    ///   1. 订阅事件总线：状态变化 → 显示/隐藏对应界面；数据事件 → 刷新 HUD / 结算 / 错误面板；
    ///   2. 把按钮点击翻译成「请求事件」发回总线。
    /// 它不持有 LevelController、不读战斗数据、不改 Time.timeScale——完全通过事件通信。
    /// 注意：销毁时必须退订所有事件（OnDestroy），否则重载场景后会重复触发。
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        public MainMenuView MainMenu { get; private set; }
        public HudView Hud { get; private set; }
        public PauseView Pause { get; private set; }
        public ResultView Result { get; private set; }
        public ErrorView Error { get; private set; }

        private GameEventBus _events;

        /// <summary>建界面并订阅事件。必须在任何事件发布之前调用。</summary>
        public void Bind(GameEventBus events)
        {
            _events = events;
            EnsureEventSystem();

            Canvas canvas = UiKit.CreateCanvas(transform);

            MainMenu = new MainMenuView();
            MainMenu.Build(canvas.transform,
                () => Request(GameRequestType.StartGame, "主菜单/开始游戏"),
                () => Request(GameRequestType.Quit, "主菜单/退出游戏"));

            Hud = new HudView(this);
            Hud.Build(canvas.transform, () => Request(GameRequestType.Pause, "HUD/暂停按钮"));

            Pause = new PauseView();
            Pause.Build(canvas.transform,
                () => Request(GameRequestType.Resume, "暂停面板/继续游戏"),
                () => Request(GameRequestType.Restart, "暂停面板/重新开始"),
                () => Request(GameRequestType.BackToMainMenu, "暂停面板/返回主菜单"));

            Result = new ResultView();
            Result.Build(canvas.transform,
                () => Request(GameRequestType.Restart, "结算面板/重来"),
                () => Request(GameRequestType.BackToMainMenu, "结算面板/返回主菜单"));

            Error = new ErrorView();
            Error.Build(canvas.transform);

            _events.Subscribe<GameStateChangedEvent>(OnStateChanged);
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

        // ---------- 事件处理 ----------

        private void OnStateChanged(GameStateChangedEvent e)
        {
            switch (e.Current)
            {
                case GameState.Boot:
                    HideAll();
                    break;

                case GameState.MainMenu:
                    Hud.Hide();
                    Pause.Hide();
                    Result.Hide();
                    Error.Hide();
                    MainMenu.Show();
                    break;

                case GameState.Playing:
                    MainMenu.Hide();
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
                    Hud.Hide();
                    Pause.Hide();
                    Result.Hide();
                    break;
            }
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
            Result.Show(e.Win, e.Score, e.BestScore, e.IsNewRecord);
        }

        private void OnSaveDataLoaded(SaveDataLoadedEvent e)
        {
            MainMenu.SetBestScore(e.BestScore);
        }

        private void OnConfigValidationFailed(ConfigValidationFailedEvent e)
        {
            Error.Show("配置校验失败", e.Errors);
        }

        private void HideAll()
        {
            MainMenu.Hide();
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
