using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BadIceCream
{
    /// <summary>
    /// UI 总管（运行时挂在 "Game" 对象上）：创建 Canvas 与 EventSystem，搭四个界面，并把按钮回调转给 LevelController。
    /// 负责的事只有「建界面 + 转回调」，不碰任何游戏规则。
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        public MainMenuView MainMenu { get; private set; }
        public HudView Hud { get; private set; }
        public PauseView Pause { get; private set; }
        public ResultView Result { get; private set; }
        public ErrorView Error { get; private set; }

        public void Build(Action onStart, Action onQuit, Action onPause, Action onResume, Action onRestart, Action onBackToMenu)
        {
            EnsureEventSystem();

            Canvas canvas = UiKit.CreateCanvas(transform);

            MainMenu = new MainMenuView();
            MainMenu.Build(canvas.transform, onStart, onQuit);

            Hud = new HudView(this);
            Hud.Build(canvas.transform, onPause);

            Pause = new PauseView();
            Pause.Build(canvas.transform, onResume, onRestart, onBackToMenu);

            Result = new ResultView();
            Result.Build(canvas.transform, onRestart, onBackToMenu);

            Error = new ErrorView();
            Error.Build(canvas.transform);

            MainMenu.Hide();
            Hud.Hide();
            Pause.Hide();
            Result.Hide();
            Error.Hide();
        }

        /// <summary>L3.1：配置校验失败时，清掉其它界面只留错误面板。</summary>
        public void ShowFatalError(string title, IReadOnlyList<string> errors)
        {
            MainMenu.Hide();
            Hud.Hide();
            Pause.Hide();
            Result.Hide();
            Error.Show(title, errors);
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
