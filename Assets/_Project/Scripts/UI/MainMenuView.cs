using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>主菜单界面：标题、操作提示、开始游戏 / 退出游戏。</summary>
    public sealed class MainMenuView
    {
        private GameObject _root;

        public void Build(Transform canvasRoot, Action onStart, Action onQuit)
        {
            _root = UiKit.CreateFullScreen("UI_MainMenu", canvasRoot);
            UiKit.AddImage(_root, UiKit.Backdrop);

            GameObject card = UiKit.CreateCard(_root.transform, "UI_Card", new Vector2(860f, 620f));

            UiKit.CreateText("UI_Title", card.transform, "坏蛋冰淇淋 · 复刻", 78, TextAnchor.MiddleCenter, UiKit.TextPrimary,
                new Vector2(0f, 180f), new Vector2(780f, 120f), true);
            UiKit.CreateText("UI_Subtitle", card.transform, "WASD / 方向键 移动 · 收集全部水果 · 躲开敌人", 30, TextAnchor.MiddleCenter,
                UiKit.TextSecondary, new Vector2(0f, 84f), new Vector2(780f, 50f));

            UiKit.CreateButton("UI_BtnStart", card.transform, "开始游戏", new Vector2(0f, -36f), new Vector2(440f, 96f), onStart, true);
            UiKit.CreateButton("UI_BtnQuit", card.transform, "退出游戏", new Vector2(0f, -156f), new Vector2(440f, 96f), onQuit, false);

            UiKit.CreateText("UI_Version", card.transform, "Unity 6 · URP · 学习用复刻项目", 24, TextAnchor.MiddleCenter,
                UiKit.TextSecondary, new Vector2(0f, -260f), new Vector2(780f, 40f));

            _root.SetActive(false);
        }

        public void Show() => _root.SetActive(true);

        public void Hide() => _root.SetActive(false);
    }
}
