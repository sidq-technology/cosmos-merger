using CosmosMerge.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CosmosMerge.UI
{
    /// <summary>
    /// Shared uGUI helper builders so GameShellUI and modals avoid duplicate boilerplate.
    /// </summary>
    public static class UiKit
    {
        public static RectTransform CreateEmptyRect(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform CreatePanel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color color)
        {
            var rt = CreateEmptyRect(parent, name, anchorMin, anchorMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        public static RectTransform CreateRoundedPanel(RectTransform parent, string name, Vector2 anchor, Vector2 size, Color color, int cornerPx = 28)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.sprite = SpriteFactory.GetRoundedPanelSprite($"ui_rounded_{cornerPx}", cornerPx);
            img.type = Image.Type.Sliced;
            img.color = color;
            return rt;
        }

        public static RectTransform CreateNeonBorderPanel(RectTransform parent, string name, Vector2 anchor, Vector2 size, Color bgColor, Color borderColor, int cornerPx = 28)
        {
            var outer = CreateRoundedPanel(parent, name, anchor, size, borderColor, cornerPx);
            var inner = CreateRoundedPanel(outer, "InnerBg", new Vector2(0.5f, 0.5f),
                new Vector2(size.x - 6f, size.y - 6f), bgColor, Mathf.Max(8, cornerPx - 3));
            inner.GetComponent<Image>().raycastTarget = false;
            return outer;
        }

        public static TextMeshProUGUI CreateTmp(RectTransform parent, string name, string text, float fontSize, FontStyles style, Color color, Vector2 pos, Vector2 size, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Image CreateIconImage(RectTransform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color? tint = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = tint ?? Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Button CreateActionButton(RectTransform parent, string name, string label, Color bgColor, Color textColor, Vector2 pos, Vector2 size, UnityAction onClick, float fontSize = 30f)
        {
            var rt = CreateRoundedPanel(parent, name, new Vector2(0.5f, 0.5f), size, bgColor);
            rt.anchoredPosition = pos;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);

            var tmp = CreateTmp(rt, "Label", label, fontSize, FontStyles.Bold, textColor, Vector2.zero, new Vector2(size.x - 22f, size.y - 10f));
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return btn;
        }

        public static Slider CreateSlider(RectTransform parent, string name, Vector2 pos, Vector2 size, UnityAction<float> onValueChanged)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var bg = CreateRoundedPanel(rt, "Background", new Vector2(0.5f, 0.5f), size, Palette.SpaceDeep, 14);
            bg.GetComponent<Image>().raycastTarget = false;

            var fillArea = CreateEmptyRect(rt, "Fill Area", Vector2.zero, Vector2.one);
            var fill = CreateRoundedPanel(fillArea, "Fill", Vector2.zero, Vector2.zero, Palette.NeonCyan, 14);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.pivot = new Vector2(0.5f, 0.5f);
            fill.sizeDelta = Vector2.zero;
            fill.anchoredPosition = Vector2.zero;
            fill.GetComponent<Image>().raycastTarget = false;

            var handleArea = CreateEmptyRect(rt, "Handle Slide Area", Vector2.zero, Vector2.one);
            handleArea.offsetMin = new Vector2(16f, 0f);
            handleArea.offsetMax = new Vector2(-16f, 0f);
            var handle = CreateRoundedPanel(handleArea, "Handle", new Vector2(0.5f, 0.5f), new Vector2(38f, 38f), Palette.UiTextPrimary, 19);

            var slider = go.AddComponent<Slider>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(onValueChanged);
            return slider;
        }
    }
}
