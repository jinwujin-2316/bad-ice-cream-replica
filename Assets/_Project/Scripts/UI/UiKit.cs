using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>
    /// UI 统一风格 + 构件工厂：四个界面只用这里的配色、字号和锚点规则，保证观感一致、布局规整。
    /// 命名规范：界面根节点 UI_XxxMenu / UI_Hud / UI_Pause / UI_Result；子节点 UI_Title、UI_BtnXxx、UI_Card。
    /// </summary>
    public static class UiKit
    {
        // ---- 冰面主题配色 ----
        public static readonly Color Backdrop = new Color(0.02f, 0.05f, 0.10f, 0.66f);
        public static readonly Color Card = new Color(0.07f, 0.14f, 0.23f, 0.97f);
        public static readonly Color CardBorder = new Color(0.42f, 0.80f, 1.00f, 0.90f);
        public static readonly Color TextPrimary = Color.white;
        public static readonly Color TextSecondary = new Color(0.75f, 0.88f, 0.98f, 1f);
        public static readonly Color Positive = new Color(0.55f, 0.95f, 0.75f, 1f);
        public static readonly Color Negative = new Color(1.00f, 0.55f, 0.55f, 1f);
        public static readonly Color Accent = new Color(0.45f, 0.85f, 1.00f, 1f);

        private const float ReferenceWidth = 1920f;
        private const float ReferenceHeight = 1080f;

        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = LoadFont();
                return _font;
            }
        }

        // ---------- 画布与容器 ----------

        public static Canvas CreateCanvas(Transform parent)
        {
            var go = new GameObject("UI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);

            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>铺满父级的透明容器（界面根节点用）。</summary>
        public static GameObject CreateFullScreen(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        public static Image AddImage(GameObject go, Color color, bool raycastTarget = false)
        {
            var image = go.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycastTarget;
            return image;
        }

        /// <summary>居中卡片：外圈亮色描边 + 内层深色底；子元素直接挂在返回的根节点上（坐标相对卡片中心）。</summary>
        public static GameObject CreateCard(Transform parent, string name, Vector2 size)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rt = (RectTransform)root.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = size;
            AddImage(root, CardBorder);

            var inner = new GameObject("BG", typeof(RectTransform));
            inner.transform.SetParent(root.transform, false);
            var innerRt = (RectTransform)inner.transform;
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(5f, 5f);
            innerRt.offsetMax = new Vector2(-5f, -5f);
            AddImage(inner, Card);

            return root;
        }

        // ---------- 文本 ----------

        public static Text CreateText(string name, Transform parent, string content, int fontSize, TextAnchor alignment, Color color,
            Vector2 anchoredPosition, Vector2 size, bool bold = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;

            var text = go.GetComponent<Text>();
            text.font = Font;
            text.fontSize = fontSize;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = alignment;
            text.color = color;
            text.text = content;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        // ---------- 按钮 ----------

        public static Button CreateButton(string name, Transform parent, string label, Vector2 anchoredPosition, Vector2 size,
            System.Action onClick, bool primary = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPosition;
            rt.sizeDelta = size;

            var image = go.GetComponent<Image>();
            image.raycastTarget = true;

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.colors = new ColorBlock
            {
                normalColor = primary ? new Color(0.18f, 0.55f, 0.82f, 1f) : new Color(0.13f, 0.25f, 0.38f, 1f),
                highlightedColor = primary ? new Color(0.28f, 0.68f, 0.95f, 1f) : new Color(0.20f, 0.36f, 0.53f, 1f),
                pressedColor = primary ? new Color(0.12f, 0.42f, 0.66f, 1f) : new Color(0.09f, 0.18f, 0.29f, 1f),
                selectedColor = primary ? new Color(0.18f, 0.55f, 0.82f, 1f) : new Color(0.13f, 0.25f, 0.38f, 1f),
                disabledColor = new Color(0.3f, 0.3f, 0.3f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f,
            };

            var navigation = button.navigation;
            navigation.mode = Navigation.Mode.None;
            button.navigation = navigation;

            if (onClick != null) button.onClick.AddListener(() => onClick());

            var text = CreateText("Label", go.transform, label, Mathf.RoundToInt(size.y * 0.42f), TextAnchor.MiddleCenter, TextPrimary, Vector2.zero, size);
            var labelRt = text.rectTransform;
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            return button;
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
    }
}
