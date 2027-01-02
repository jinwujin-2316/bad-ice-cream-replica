using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>
    /// 选关界面（功能扩展）：列出配置里的全部关卡。
    /// 已解锁：可点，显示「可挑战」或「已通关 · 最高分 x」；未解锁：按钮不可点，灰显「未解锁」。
    /// 只负责展示数据 + 上报点击（回调由 UIRoot 翻成 StartLevel 请求），不认识 LevelController。
    /// </summary>
    public sealed class LevelSelectView
    {
        private const float ButtonWidthTwoCols = 480f;
        private const float ButtonHeightTwoCols = 140f;
        private const float ButtonWidthThreeCols = 320f;
        private const float ButtonHeightThreeCols = 132f;
        private const float ButtonWidthFourCols = 240f;
        private const float ButtonHeightFourCols = 150f;
        private const float GapX = 56f;
        private const float GapXFourCols = 20f;
        private const float GapY = 34f;

        private GameObject _root;
        private Text _summaryText;
        private Transform _gridRoot;
        private Action<int> _onSelectLevel;

        private readonly List<GameObject> _buttonObjects = new List<GameObject>();
        private readonly List<Button> _buttons = new List<Button>();
        private readonly List<Text> _labels = new List<Text>();

        private string[] _names = new string[0];
        private int[] _bestScores = new int[0];
        private int _highestUnlocked;
        private int _builtCount = -1;

        public void Build(Transform canvasRoot, Action<int> onSelectLevel, Action onBack)
        {
            _onSelectLevel = onSelectLevel;

            _root = UiKit.CreateFullScreen("UI_LevelSelect", canvasRoot);
            UiKit.AddImage(_root, UiKit.Backdrop);

            GameObject card = UiKit.CreateCard(_root.transform, "UI_Card", new Vector2(1240f, 800f));

            UiKit.CreateText("UI_Title", card.transform, "选择关卡", 68, TextAnchor.MiddleCenter, UiKit.TextPrimary,
                new Vector2(0f, 308f), new Vector2(1100f, 96f), true);
            _summaryText = UiKit.CreateText("UI_Summary", card.transform, "", 28, TextAnchor.MiddleCenter, UiKit.TextSecondary,
                new Vector2(0f, 232f), new Vector2(1100f, 44f));

            var gridGo = new GameObject("UI_LevelGrid", typeof(RectTransform));
            gridGo.transform.SetParent(card.transform, false);
            var gridRt = (RectTransform)gridGo.transform;
            gridRt.anchorMin = new Vector2(0.5f, 0.5f);
            gridRt.anchorMax = new Vector2(0.5f, 0.5f);
            gridRt.pivot = new Vector2(0.5f, 0.5f);
            gridRt.anchoredPosition = new Vector2(0f, 20f);
            gridRt.sizeDelta = new Vector2(1100f, 420f);
            _gridRoot = gridGo.transform;

            UiKit.CreateButton("UI_BtnBack", card.transform, "返回主菜单", new Vector2(0f, -300f), new Vector2(380f, 84f), onBack, false);

            _root.SetActive(false);
        }

        /// <summary>收到新的进度快照时调用：关卡数量变了就重建按钮，否则只刷新文字与可点状态。</summary>
        public void SetData(string[] names, int[] bestScores, int highestUnlocked)
        {
            _names = names ?? new string[0];
            _bestScores = bestScores ?? new int[0];
            _highestUnlocked = highestUnlocked;

            EnsureButtons(_names.Length);
            RefreshButtons();
        }

        public void Show() => _root.SetActive(true);

        public void Hide() => _root.SetActive(false);

        private void EnsureButtons(int count)
        {
            if (_builtCount == count) return;

            foreach (GameObject go in _buttonObjects)
                if (go != null) UnityEngine.Object.Destroy(go);
            _buttonObjects.Clear();
            _buttons.Clear();
            _labels.Clear();
            _builtCount = count;

            if (count <= 0) return;

            // 4 关以内 2 列，5–6 关 3 列，7 关以上 4 列（8 关 = 4×2，完整落在 1100×420 的网格区内）
            int columns = count <= 4 ? 2 : (count <= 6 ? 3 : 4);
            int rows = (count + columns - 1) / columns;
            float buttonWidth = columns == 2 ? ButtonWidthTwoCols : (columns == 3 ? ButtonWidthThreeCols : ButtonWidthFourCols);
            float buttonHeight = columns == 2 ? ButtonHeightTwoCols : (columns == 3 ? ButtonHeightThreeCols : ButtonHeightFourCols);
            float gapX = columns == 4 ? GapXFourCols : GapX;

            for (int i = 0; i < count; i++)
            {
                int col = i % columns;
                int row = i / columns;
                float x = (col - (columns - 1) * 0.5f) * (buttonWidth + gapX);
                float y = ((rows - 1) * 0.5f - row) * (buttonHeight + GapY);

                int captured = i;
                Button button = UiKit.CreateButton($"UI_BtnLevel_{i + 1}", _gridRoot, "", new Vector2(x, y),
                    new Vector2(buttonWidth, buttonHeight), () => _onSelectLevel?.Invoke(captured), true);

                Text label = button.GetComponentInChildren<Text>();
                label.fontSize = columns == 2 ? 30 : (columns == 3 ? 26 : 22);
                label.lineSpacing = 1.08f;

                _buttons.Add(button);
                _labels.Add(label);
                _buttonObjects.Add(button.gameObject);
            }
        }

        private void RefreshButtons()
        {
            int count = _names.Length;
            if (count == 0)
            {
                _summaryText.text = "尚未配置关卡";
                return;
            }

            int unlockedCount = 0;
            int clearedCount = 0;
            for (int i = 0; i < count; i++)
            {
                bool unlocked = i <= _highestUnlocked;
                bool cleared = BestAt(i) > 0;
                if (unlocked) unlockedCount++;
                if (cleared) clearedCount++;
            }
            _summaryText.text = $"已解锁  {unlockedCount} / {count}    已通关  {clearedCount} / {count}";

            for (int i = 0; i < _buttons.Count && i < count; i++)
            {
                bool unlocked = i <= _highestUnlocked;
                int best = BestAt(i);
                string name = string.IsNullOrEmpty(_names[i]) ? $"第 {i + 1} 关" : _names[i];

                string status;
                if (!unlocked) status = "未解锁";
                else if (best > 0) status = $"已通关 · 最高分 {best}";
                else status = "可挑战";

                _labels[i].text = $"<size={_labels[i].fontSize + 8}><b>{name}</b></size>\n{status}";
                _labels[i].color = !unlocked ? UiKit.TextSecondary : (best > 0 ? UiKit.Positive : UiKit.TextPrimary);
                _buttons[i].interactable = unlocked;
            }
        }

        private int BestAt(int index)
        {
            return index >= 0 && index < _bestScores.Length ? _bestScores[index] : 0;
        }
    }
}
