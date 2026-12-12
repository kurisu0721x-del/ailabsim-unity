using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AILabSim
{
    /// <summary>
    /// 纯代码 UGUI 搭建工具：深色液态玻璃风配色（半透明深蓝卡片 + 青色高亮），
    /// 近似 HTML 版 iOS 27 Liquid Glass 观感。无任何场景/Prefab 依赖。
    /// </summary>
    public static class UIBuilder
    {
        public static readonly Color Bg = new Color(0.04f, 0.06f, 0.11f, 1f);
        public static readonly Color Card = new Color(0.10f, 0.14f, 0.22f, 0.92f);
        public static readonly Color CardLight = new Color(0.16f, 0.21f, 0.32f, 0.95f);
        public static readonly Color Accent = new Color(0.20f, 0.85f, 0.95f, 1f);
        public static readonly Color Accent2 = new Color(0.55f, 0.45f, 1.00f, 1f);
        public static readonly Color TextMain = new Color(0.93f, 0.96f, 1f, 1f);
        public static readonly Color TextSub = new Color(0.62f, 0.70f, 0.84f, 1f);
        public static readonly Color Good = new Color(0.30f, 0.90f, 0.55f, 1f);
        public static readonly Color Bad = new Color(1.00f, 0.42f, 0.42f, 1f);
        public static readonly Color Warn = new Color(1.00f, 0.78f, 0.30f, 1f);

        static Font _font;
        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    // Unity 2022.3+ 内置字体；Android 上缺失的 CJK 字形由系统字体回退
                    _font = Resources.Load<Font>("Fonts/NotoSansSC-subset");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_font == null) _font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                return _font;
            }
        }

        public static GameObject Panel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        public static Text Label(Transform parent, string text, int size = 30,
            Color? color = null, TextAnchor anchor = TextAnchor.MiddleLeft, bool bold = false)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Font;
            t.fontSize = size;
            t.color = color ?? TextMain;
            t.alignment = anchor;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static Button Btn(Transform parent, string text, UnityAction onClick,
            Color? bg = null, int fontSize = 30, float height = 84f)
        {
            var go = new GameObject("Btn_" + text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = bg ?? CardLight;
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height;
            var btn = go.GetComponent<Button>();
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
            colors.pressedColor = new Color(0.7f, 0.85f, 0.95f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);
            var label = Label(go.transform, text, fontSize, TextMain, TextAnchor.MiddleCenter, true);
            Stretch(label.rectTransform, 8, 4);
            return btn;
        }

        /// <summary>横向行容器（子元素自动等分/按 LayoutElement）。</summary>
        public static RectTransform Row(Transform parent, float height = 84f, float spacing = 14f)
        {
            var go = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var h = go.GetComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childForceExpandWidth = true;
            h.childForceExpandHeight = true;
            h.childControlWidth = true;
            h.childControlHeight = true;
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = height; le.preferredHeight = height;
            return go.GetComponent<RectTransform>();
        }

        /// <summary>纵向卡片：标题 + 内容由调用方往返回的容器里加。</summary>
        public static RectTransform CardBox(Transform parent, string title)
        {
            var card = Panel(parent, "Card_" + title, Card);
            var v = card.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(26, 26, 20, 20);
            v.spacing = 12;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            v.childControlWidth = true;
            v.childControlHeight = true;
            card.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            if (!string.IsNullOrEmpty(title))
            {
                var t = Label(card.transform, title, 34, Accent, TextAnchor.MiddleLeft, true);
                t.gameObject.AddComponent<LayoutElement>().preferredHeight = 48;
            }
            return card.GetComponent<RectTransform>();
        }

        public static void Spacer(Transform parent, float height)
        {
            var go = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredHeight = height;
        }

        public static void Stretch(RectTransform rt, float padX = 0, float padY = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        public static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        }

        /// <summary>进度条（背景 + 填充），返回填充 Image 以便更新 fillAmount。</summary>
        public static Image ProgressBar(Transform parent, float height = 26f)
        {
            var bg = Panel(parent, "ProgressBg", new Color(0.06f, 0.09f, 0.15f, 1f));
            bg.AddComponent<LayoutElement>().preferredHeight = height;
            var fill = Panel(bg.transform, "ProgressFill", Accent);
            var img = fill.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 0f;
            Stretch(fill.GetComponent<RectTransform>());
            return img;
        }
    }
}
