using System;
using UnityEngine;

namespace BadIceCream
{
    /// <summary>暂停界面：继续游戏 / 重新开始 / 返回主菜单。</summary>
    public sealed class PauseView
    {
        private GameObject _root;

        public void Build(Transform canvasRoot, Action onResume, Action onRestart, Action onBackToMenu)
        {
            _root = UiKit.CreateFullScreen("UI_Pause", canvasRoot);
            UiKit.AddImage(_root, UiKit.Backdrop);

            GameObject card = UiKit.CreateCard(_root.transform, "UI_Card", new Vector2(620f, 500f));

            UiKit.CreateText("UI_Title", card.transform, "已暂停", 72, TextAnchor.MiddleCenter, UiKit.TextPrimary,
                new Vector2(0f, 160f), new Vector2(560f, 110f), true);

            UiKit.CreateButton("UI_BtnResume", card.transform, "继续游戏", new Vector2(0f, 36f), new Vector2(420f, 86f), onResume, true);
            UiKit.CreateButton("UI_BtnRestart", card.transform, "重新开始", new Vector2(0f, -72f), new Vector2(420f, 86f), onRestart, false);
            UiKit.CreateButton("UI_BtnBackToMenu", card.transform, "返回主菜单", new Vector2(0f, -180f), new Vector2(420f, 86f), onBackToMenu, false);

            _root.SetActive(false);
        }

        public void Show() => _root.SetActive(true);

        public void Hide() => _root.SetActive(false);
    }
}
