using System;
using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>结算界面：过关 / 被抓住 / 全部通关 标题、最终得分、本关最高分（新纪录高亮）、下一关 / 重来 / 选择关卡 / 返回主菜单。</summary>
    public sealed class ResultView
    {
        private GameObject _root;
        private Text _title;
        private Text _scoreText;
        private Text _bestText;
        private Text _hintText;
        private Button _primaryButton;
        private Text _primaryLabel;
        private Button _middleButton;
        private Text _middleLabel;

        private Action _onNext;
        private Action _onRestart;
        private Action _onSelectLevel;

        public void Build(Transform canvasRoot, Action onNext, Action onRestart, Action onSelectLevel, Action onBackToMenu)
        {
            _onNext = onNext;
            _onRestart = onRestart;
            _onSelectLevel = onSelectLevel;

            _root = UiKit.CreateFullScreen("UI_Result", canvasRoot);
            UiKit.AddImage(_root, UiKit.Backdrop);

            GameObject card = UiKit.CreateCard(_root.transform, "UI_Card", new Vector2(780f, 720f));

            _title = UiKit.CreateText("UI_Title", card.transform, "过关！", 84, TextAnchor.MiddleCenter, UiKit.Positive,
                new Vector2(0f, 240f), new Vector2(700f, 116f), true);
            _scoreText = UiKit.CreateText("UI_Score", card.transform, "得分  0", 52, TextAnchor.MiddleCenter, UiKit.TextPrimary,
                new Vector2(0f, 150f), new Vector2(700f, 70f));
            _bestText = UiKit.CreateText("UI_BestScore", card.transform, "本关最高分  —", 28, TextAnchor.MiddleCenter, UiKit.TextSecondary,
                new Vector2(0f, 100f), new Vector2(700f, 40f));
            _hintText = UiKit.CreateText("UI_Hint", card.transform, "按 R 快速重来", 24, TextAnchor.MiddleCenter, UiKit.TextSecondary,
                new Vector2(0f, 58f), new Vector2(700f, 34f));

            _primaryButton = UiKit.CreateButton("UI_BtnPrimary", card.transform, "", new Vector2(0f, -30f), new Vector2(440f, 96f), null, true);
            _primaryLabel = _primaryButton.GetComponentInChildren<Text>();
            _middleButton = UiKit.CreateButton("UI_BtnMiddle", card.transform, "", new Vector2(0f, -140f), new Vector2(440f, 96f), null, false);
            _middleLabel = _middleButton.GetComponentInChildren<Text>();
            UiKit.CreateButton("UI_BtnBackToMenu", card.transform, "返回主菜单", new Vector2(0f, -250f), new Vector2(440f, 96f), onBackToMenu, false);

            _root.SetActive(false);
        }

        public void Show(bool win, int score, int bestScore, bool isNewRecord, bool hasNextLevel, bool allCleared)
        {
            if (win && allCleared) _title.text = "全部通关！";
            else if (win) _title.text = "过关！";
            else _title.text = "被抓住了！";
            _title.color = win ? UiKit.Positive : UiKit.Negative;
            _scoreText.text = $"得分  {score}";

            if (isNewRecord)
            {
                _bestText.text = $"新纪录！本关最高分  {bestScore}";
                _bestText.color = UiKit.Positive;
            }
            else
            {
                _bestText.text = bestScore > 0 ? $"本关最高分  {bestScore}" : "本关最高分  —";
                _bestText.color = UiKit.TextSecondary;
            }

            if (win && hasNextLevel)
            {
                _hintText.text = "按 N 进入下一关 · 按 R 重来";
                ConfigureButton(_primaryButton, _primaryLabel, "下一关", _onNext);
                ConfigureButton(_middleButton, _middleLabel, "重来", _onRestart);
            }
            else
            {
                _hintText.text = "按 R 快速重来";
                ConfigureButton(_primaryButton, _primaryLabel, "重来", _onRestart);
                ConfigureButton(_middleButton, _middleLabel, "选择关卡", _onSelectLevel);
            }

            _root.SetActive(true);
        }

        public void Hide() => _root.SetActive(false);

        private static void ConfigureButton(Button button, Text label, string text, Action onClick)
        {
            button.onClick.RemoveAllListeners();
            if (onClick != null) button.onClick.AddListener(() => onClick());
            label.text = text;
            button.gameObject.SetActive(true);
        }
    }
}
