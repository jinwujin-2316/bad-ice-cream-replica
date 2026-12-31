using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace BadIceCream
{
    /// <summary>L3.1 配置错误界面：校验失败时明确告诉用户哪条规则、哪个位置错了，而不是进游戏后静默异常。</summary>
    public sealed class ErrorView
    {
        private GameObject _root;
        private Text _title;
        private Text _body;

        public void Build(Transform canvasRoot)
        {
            _root = UiKit.CreateFullScreen("UI_ConfigError", canvasRoot);
            UiKit.AddImage(_root, new Color(0.02f, 0.05f, 0.10f, 0.92f));

            GameObject card = UiKit.CreateCard(_root.transform, "UI_Card", new Vector2(1280f, 780f));

            _title = UiKit.CreateText("UI_Title", card.transform, "配置校验失败", 64, TextAnchor.MiddleCenter, UiKit.Negative,
                new Vector2(0f, 300f), new Vector2(1160f, 90f), true);
            UiKit.CreateText("UI_Hint", card.transform, "修好 Assets/_Project/Config 下的配置资产后重新运行", 28, TextAnchor.MiddleCenter,
                UiKit.TextSecondary, new Vector2(0f, 232f), new Vector2(1160f, 44f));

            _body = UiKit.CreateText("UI_Body", card.transform, "", 26, TextAnchor.UpperLeft, UiKit.TextPrimary,
                new Vector2(0f, -52f), new Vector2(1160f, 520f));
            _body.horizontalOverflow = HorizontalWrapMode.Wrap;
            _body.verticalOverflow = VerticalWrapMode.Truncate;
            _body.lineSpacing = 1.25f;

            _root.SetActive(false);
        }

        public void Show(string title, IReadOnlyList<string> errors)
        {
            _title.text = title;

            var sb = new StringBuilder();
            sb.Append("共 ").Append(errors.Count).Append(" 条问题：\n");
            int shown = 0;
            foreach (string error in errors)
            {
                if (shown >= 12)
                {
                    sb.Append($"…… 还有 {errors.Count - shown} 条（详见 Console）");
                    break;
                }
                sb.Append("· ").Append(error).Append('\n');
                shown++;
            }
            _body.text = sb.ToString();
            _root.SetActive(true);
        }

        public void Hide() => _root.SetActive(false);
    }
}
