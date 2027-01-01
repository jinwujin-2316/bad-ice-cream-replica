using System;
using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>
    /// 主菜单界面：标题、操作提示（含 P1 / P2 键位）、历史最高分与通关进度、
    /// 单人游戏 / 双人同屏 / 退出游戏。按钮点击只上报玩家数（1 或 2），由 UIRoot 翻成 StartGame 请求。
    /// </summary>
    public sealed class MainMenuView
    {
        private GameObject _root;
        private Text _bestScoreText;

        public void Build(Transform canvasRoot, Action<int> onStart, Action onQuit)
        {
            _root = UiKit.CreateFullScreen("UI_MainMenu", canvasRoot);
            UiKit.AddImage(_root, UiKit.Backdrop);

            GameObject card = UiKit.CreateCard(_root.transform, "UI_Card", new Vector2(900f, 720f));

            UiKit.CreateText("UI_Title", card.transform, "坏蛋冰淇淋 · 复刻", 78, TextAnchor.MiddleCenter, UiKit.TextPrimary,
                new Vector2(0f, 222f), new Vector2(820f, 110f), true);

            // 功能扩展 v7：双人同屏操作提示（键位表在 SO_GameConfig.playerKeyMaps 里可改）
            UiKit.CreateText("UI_SubtitleP1", card.transform, "P1：WASD 移动 · 空格 造冰 / 破冰", 27, TextAnchor.MiddleCenter,
                UiKit.TextSecondary, new Vector2(0f, 128f), new Vector2(820f, 42f));
            UiKit.CreateText("UI_SubtitleP2", card.transform, "P2：方向键 移动 · 右 Shift 造冰 / 破冰", 27, TextAnchor.MiddleCenter,
                UiKit.TextSecondary, new Vector2(0f, 86f), new Vector2(820f, 42f));

            _bestScoreText = UiKit.CreateText("UI_BestScore", card.transform, "", 28, TextAnchor.MiddleCenter, UiKit.Accent,
                new Vector2(0f, 26f), new Vector2(820f, 44f));

            UiKit.CreateButton("UI_BtnStart", card.transform, "单人游戏", new Vector2(0f, -56f), new Vector2(460f, 90f),
                () => onStart?.Invoke(1), true);
            UiKit.CreateButton("UI_BtnCoop", card.transform, "双人同屏", new Vector2(0f, -152f), new Vector2(460f, 90f),
                () => onStart?.Invoke(2), false);
            UiKit.CreateButton("UI_BtnQuit", card.transform, "退出游戏", new Vector2(0f, -248f), new Vector2(460f, 90f),
                onQuit, false);

            UiKit.CreateText("UI_Version", card.transform, "Unity 6 · URP · 学习用复刻项目", 24, TextAnchor.MiddleCenter,
                UiKit.TextSecondary, new Vector2(0f, -318f), new Vector2(820f, 36f));

            _root.SetActive(false);
        }

        /// <summary>显示历史最高分与通关进度（total ≤ 0 表示还不知道关卡数，只显示最高分）。</summary>
        public void SetProgress(int bestScore, int cleared, int total)
        {
            string best = bestScore > 0 ? bestScore.ToString() : "—";
            _bestScoreText.text = total > 0
                ? $"历史最高分  {best}    已通关  {cleared} / {total}"
                : $"历史最高分  {best}";
        }

        public void Show() => _root.SetActive(true);

        public void Hide() => _root.SetActive(false);
    }
}
