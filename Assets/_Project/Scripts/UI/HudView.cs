using System.Collections;
using System;
using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>战斗界面（HUD）：顶部信息条显示剩余水果 / 得分，右上角暂停按钮。</summary>
    public sealed class HudView
    {
        private readonly MonoBehaviour _runner;
        private GameObject _root;
        private Text _fruitText;
        private Text _scoreText;
        private Text _levelText;

        /// <param name="runner">用来跑数字弹动协程的 MonoBehaviour（UIRoot）</param>
        public HudView(MonoBehaviour runner)
        {
            _runner = runner;
        }

        public void Build(Transform canvasRoot, Action onPause)
        {
            _root = UiKit.CreateFullScreen("UI_Hud", canvasRoot);

            // 顶部信息条：横向铺满、贴屏幕顶端
            var bar = new GameObject("UI_TopBar", typeof(RectTransform));
            bar.transform.SetParent(_root.transform, false);
            var barRt = (RectTransform)bar.transform;
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.offsetMin = new Vector2(0f, -96f);
            barRt.offsetMax = Vector2.zero;
            UiKit.AddImage(bar, new Color(0.03f, 0.07f, 0.13f, 0.55f));

            _fruitText = UiKit.CreateText("UI_FruitCount", bar.transform, "剩余水果 0 / 0", 38, TextAnchor.MiddleLeft,
                UiKit.TextPrimary, Vector2.zero, new Vector2(560f, 64f));
            var fruitRt = _fruitText.rectTransform;
            fruitRt.anchorMin = new Vector2(0f, 0.5f);
            fruitRt.anchorMax = new Vector2(0f, 0.5f);
            fruitRt.pivot = new Vector2(0f, 0.5f);
            fruitRt.anchoredPosition = new Vector2(36f, 0f);

            // 功能扩展（多关推进）：顶部正中显示当前关卡名与进度
            _levelText = UiKit.CreateText("UI_LevelName", bar.transform, "", 34, TextAnchor.MiddleCenter,
                UiKit.Accent, Vector2.zero, new Vector2(460f, 64f));
            var levelRt = _levelText.rectTransform;
            levelRt.anchorMin = new Vector2(0.5f, 0.5f);
            levelRt.anchorMax = new Vector2(0.5f, 0.5f);
            levelRt.pivot = new Vector2(0.5f, 0.5f);
            levelRt.anchoredPosition = Vector2.zero;

            _scoreText = UiKit.CreateText("UI_Score", bar.transform, "得分 0", 38, TextAnchor.MiddleRight,
                UiKit.TextPrimary, Vector2.zero, new Vector2(360f, 64f));
            var scoreRt = _scoreText.rectTransform;
            scoreRt.anchorMin = new Vector2(1f, 0.5f);
            scoreRt.anchorMax = new Vector2(1f, 0.5f);
            scoreRt.pivot = new Vector2(1f, 0.5f);
            scoreRt.anchoredPosition = new Vector2(-196f, 0f);

            Button pauseButton = UiKit.CreateButton("UI_BtnPause", bar.transform, "暂停", Vector2.zero, new Vector2(140f, 56f), onPause, false);
            var pauseRt = (RectTransform)pauseButton.transform;
            pauseRt.anchorMin = new Vector2(1f, 0.5f);
            pauseRt.anchorMax = new Vector2(1f, 0.5f);
            pauseRt.pivot = new Vector2(1f, 0.5f);
            pauseRt.anchoredPosition = new Vector2(-28f, 0f);

            _root.SetActive(false);
        }

        public void Show() => _root.SetActive(true);

        public void Hide() => _root.SetActive(false);

        public void SetLevel(string displayName, int levelIndex, int levelCount, int playerCount = 1)
        {
            string name = string.IsNullOrEmpty(displayName) ? $"第 {levelIndex + 1} 关" : displayName;
            string mode = playerCount >= 2 ? " · 双人同屏" : "";
            _levelText.text = $"{name}  {levelIndex + 1} / {levelCount}{mode}";
        }

        public void SetFruitCount(int remaining, int total, bool punch = false)
        {
            _fruitText.text = $"剩余水果  {remaining} / {total}";
            if (punch) _runner.StartCoroutine(PunchRoutine(_fruitText.transform));
        }

        public void SetScore(int score, bool punch = false)
        {
            _scoreText.text = $"得分  {score}";
            if (punch) _runner.StartCoroutine(PunchRoutine(_scoreText.transform));
        }

        private static IEnumerator PunchRoutine(Transform target)
        {
            const float duration = 0.22f;
            const float amount = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI); // 0 → 1 → 0
                target.localScale = Vector3.one * (1f + amount * k);
                yield return null;
            }
            target.localScale = Vector3.one;
        }
    }
}
