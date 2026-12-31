using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>
    /// L1.2 简易 HUD：运行时用 uGUI 搭出来（Canvas + Text），不依赖场景里的预制体。
    /// 负责：左上角剩余水果、右上角得分、屏幕中央的过关/失败横幅。
    /// 说明：目前由 LevelController 直接调用（L1–L2 允许直连）；L3.2 重构后改为只订阅事件。
    /// 字体：动态取系统字体（Windows 微软雅黑 / macOS 苹方），保证中文能显示；L2.1 再换成打包字体。
    /// </summary>
    public sealed class HudController : MonoBehaviour
    {
        private Text _fruitText;
        private Text _scoreText;
        private GameObject _bannerRoot;
        private Text _bannerTitle;
        private Text _bannerSub;

        private void Awake()
        {
            Font font = LoadFont();
            Canvas canvas = CreateCanvas();

            _fruitText = CreateText("FruitCount", canvas.transform, font, 44, TextAnchor.UpperLeft, Color.white);
            SetAnchored(_fruitText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -28f), new Vector2(600f, 70f));

            _scoreText = CreateText("Score", canvas.transform, font, 44, TextAnchor.UpperRight, Color.white);
            SetAnchored(_scoreText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -28f), new Vector2(600f, 70f));

            BuildBanner(canvas.transform, font);
        }

        // ---------- 给 LevelController 调的接口 ----------

        public void SetFruitCount(int remaining, int total, bool punch = false)
        {
            _fruitText.text = $"剩余水果  {remaining} / {total}";
            if (punch) StartCoroutine(PunchRoutine(_fruitText.transform));
        }

        public void SetScore(int score, bool punch = false)
        {
            _scoreText.text = $"得分  {score}";
            if (punch) StartCoroutine(PunchRoutine(_scoreText.transform));
        }

        public void ShowBanner(string title, string sub = "按 R 重来")
        {
            _bannerTitle.text = title;
            _bannerSub.text = sub;
            _bannerRoot.SetActive(true);
        }

        // ---------- 搭 UI ----------

        private Canvas CreateCanvas()
        {
            var go = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        private void BuildBanner(Transform canvasRoot, Font font)
        {
            var rootGo = new GameObject("Banner", typeof(RectTransform));
            rootGo.transform.SetParent(canvasRoot, false);

            var rootRt = rootGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            var backdrop = rootGo.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.05f, 0.1f, 0.62f);
            backdrop.raycastTarget = false;

            _bannerTitle = CreateText("Title", rootGo.transform, font, 110, TextAnchor.MiddleCenter, Color.white);
            SetAnchored(_bannerTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 60f), new Vector2(1400f, 180f));

            _bannerSub = CreateText("Sub", rootGo.transform, font, 46, TextAnchor.MiddleCenter, new Color(0.8f, 0.92f, 1f));
            SetAnchored(_bannerSub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -80f), new Vector2(1400f, 80f));

            _bannerRoot = rootGo;
            _bannerRoot.SetActive(false);
        }

        private static Text CreateText(string name, Transform parent, Font font, int fontSize, TextAnchor alignment, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.55f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        private static void SetAnchored(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;
        }

        private static Font LoadFont()
        {
            // 动态取系统字体，避免中文变方块；列表里没有的字体系统会自动跳过
            Font font = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei", "Microsoft YaHei UI", "PingFang SC", "Heiti SC", "Noto Sans CJK SC", "SimHei", "Arial"
            }, 32);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }

        // ---------- 吃到水果时数字弹一下 ----------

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
