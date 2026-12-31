using System;
using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>结算界面：过关 / 失败标题、最终得分、历史最高分（新纪录高亮）、重来 / 返回主菜单。</summary>
    public sealed class ResultView
    {
        private GameObject _root;
        private Text _title;
        private Text _scoreText;
        private Text _bestText;

        public void Build(Transform canvasRoot, Action onRestart, Action onBackToMenu)
        {
            _root = UiKit.CreateFullScreen("UI_Result", canvasRoot);
            UiKit.AddImage(_root, UiKit.Backdrop);

            GameObject card = UiKit.CreateCard(_root.transform, "UI_Card", new Vector2(780f, 620f));

            _title = UiKit.CreateText("UI_Title", card.transform, "过关！", 88, TextAnchor.MiddleCenter, UiKit.Positive,
                new Vector2(0f, 195f), new Vector2(700f, 120f), true);
            _scoreText = UiKit.CreateText("UI_Score", card.transform, "得分  0", 52, TextAnchor.MiddleCenter, UiKit.TextPrimary,
                new Vector2(0f, 95f), new Vector2(700f, 70f));
            _bestText = UiKit.CreateText("UI_BestScore", card.transform, "历史最高分  —", 28, TextAnchor.MiddleCenter, UiKit.TextSecondary,
                new Vector2(0f, 42f), new Vector2(700f, 40f));
            UiKit.CreateText("UI_Hint", card.transform, "按 R 也可以快速重来", 24, TextAnchor.MiddleCenter, UiKit.TextSecondary,
                new Vector2(0f, 2f), new Vector2(700f, 34f));

            UiKit.CreateButton("UI_BtnRestart", card.transform, "重来", new Vector2(0f, -80f), new Vector2(440f, 96f), onRestart, true);
            UiKit.CreateButton("UI_BtnBackToMenu", card.transform, "返回主菜单", new Vector2(0f, -195f), new Vector2(440f, 96f), onBackToMenu, false);

            _root.SetActive(false);
        }

        public void Show(bool win, int score, int bestScore, bool isNewRecord)
        {
            _title.text = win ? "过关！" : "被抓住了！";
            _title.color = win ? UiKit.Positive : UiKit.Negative;
            _scoreText.text = $"得分  {score}";

            if (isNewRecord)
            {
                _bestText.text = $"新纪录！历史最高分  {bestScore}";
                _bestText.color = UiKit.Positive;
            }
            else
            {
                _bestText.text = bestScore > 0 ? $"历史最高分  {bestScore}" : "历史最高分  —";
                _bestText.color = UiKit.TextSecondary;
            }

            _root.SetActive(true);
        }

        public void Hide() => _root.SetActive(false);
    }
}
