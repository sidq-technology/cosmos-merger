using CosmosMerge.Core;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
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

        public static float GetTextScaleFactor()
            => SaveService.Instance != null && SaveService.Instance.Data.largeText ? 1.12f : 1f;

        public static TextMeshProUGUI CreateTmp(RectTransform parent, string name, string text, float fontSize, FontStyles style, Color color, Vector2 pos, Vector2 size, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            float clamped = (fontSize > 2f && fontSize < 22f) ? 22f : fontSize;
            tmp.text = text;
            tmp.fontSize = clamped;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;

            if (fontSize > 2f)
            {
                var scaler = go.AddComponent<UiScaledText>();
                scaler.Configure(tmp, clamped);
            }
            return tmp;
        }

        public static void RefreshAllScaledTexts()
        {
            float factor = GetTextScaleFactor();
            var all = UnityEngine.Object.FindObjectsByType<UiScaledText>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
                all[i].ApplyScale(factor);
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
            AttachSpringPress(rt.gameObject, 0.95f);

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

        public static RectTransform CreateGlassPanel(
            RectTransform parent, string name, Vector2 anchor, Vector2 size,
            Color topCol, Color botCol, Color borderCol, Color specularTop, int cornerPx = 28,
            bool withShadow = false, float shadowAlpha = 0.44f)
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
            string key = $"glass_{cornerPx}_{ColorUtility.ToHtmlStringRGBA(topCol)}_{ColorUtility.ToHtmlStringRGBA(botCol)}_{ColorUtility.ToHtmlStringRGBA(borderCol)}_{ColorUtility.ToHtmlStringRGBA(specularTop)}";
            img.sprite = SpriteFactory.GetGlassPanelSprite(key, topCol, botCol, borderCol, specularTop, cornerPx);
            img.type = Image.Type.Sliced;
            img.color = Color.white;

            if (withShadow && parent != null && parent.GetComponent<LayoutGroup>() == null)
            {
                var sh = go.AddComponent<UiDropShadow>();
                sh.Init(Mathf.Clamp(cornerPx, 12, 40), shadowAlpha);
            }

            return rt;
        }

        public static Button CreateGlassCircleButton(
            RectTransform parent, string name, Vector2 pos, float diameter,
            Sprite icon, Color iconTint, Vector2 iconSize, UnityAction onClick)
        {
            int r = Mathf.RoundToInt(Mathf.Clamp(diameter * 0.45f, 16f, 54f));
            var rt = CreateGlassPanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(diameter, diameter),
                new Color(0.11f, 0.16f, 0.33f, 0.88f),
                new Color(0.04f, 0.07f, 0.17f, 0.94f),
                Palette.GlassStrokeSubtle,
                Palette.GlassSpecularSubtle,
                r, withShadow: true, shadowAlpha: 0.36f);
            rt.anchoredPosition = pos;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            AttachSpringPress(rt.gameObject, 0.92f);

            var ico = CreateIconImage(rt, "Icon", icon, Vector2.zero, iconSize, iconTint);
            ico.raycastTarget = false;
            return btn;
        }

        public static Button CreateGlassButton(
            RectTransform parent, string name, string label,
            Color topCol, Color botCol, Color borderCol, Color textCol,
            Vector2 pos, Vector2 size, UnityAction onClick, float fontSize = 26f, int cornerPx = 24)
        {
            var rt = CreateGlassPanel(parent, name, new Vector2(0.5f, 0.5f), size,
                topCol, botCol, borderCol, Palette.GlassSpecularSubtle,
                cornerPx, withShadow: true, shadowAlpha: 0.36f);
            rt.anchoredPosition = pos;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();
            btn.onClick.AddListener(onClick);
            AttachSpringPress(rt.gameObject, 0.95f);

            var tmp = CreateTmp(rt, "Label", label, fontSize, FontStyles.Bold, textCol,
                Vector2.zero, new Vector2(size.x - 28f, size.y - 10f));
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return btn;
        }

        public static Button CreateTactile3DButton(
            RectTransform parent, string name, string label,
            Color topCol, Color botCol, Color lipCol, Color borderCol, Color textCol,
            Vector2 pos, Vector2 size, UnityAction onClick, float fontSize = 30f,
            bool withSheen = true, System.Action<RectTransform> onSheenCreated = null)
        {
            var wrapper = CreateEmptyRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            wrapper.pivot = new Vector2(0.5f, 0.5f);
            wrapper.sizeDelta = new Vector2(size.x, size.y + 10f);
            wrapper.anchoredPosition = pos;

            // Soft floating shadow beneath the extruded 3D lip
            var shadowGo = new GameObject("SoftShadow");
            shadowGo.transform.SetParent(wrapper, false);
            var sRt = shadowGo.AddComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            sRt.sizeDelta = new Vector2(size.x + 28f, size.y + 28f);
            sRt.anchoredPosition = new Vector2(0f, -12f);
            var sImg = shadowGo.AddComponent<Image>();
            sImg.sprite = SpriteFactory.GetSoftShadowSprite(28);
            sImg.type = Image.Type.Sliced;
            sImg.color = new Color(0f, 0.02f, 0.05f, 0.52f);
            sImg.raycastTarget = false;

            // 3D Bottom Lip Shadow
            var lip = CreateRoundedPanel(wrapper, "DepthLip", new Vector2(0.5f, 0.5f), size, lipCol, 28);
            lip.anchoredPosition = new Vector2(0f, -6f);
            lip.GetComponent<Image>().raycastTarget = false;

            // Top Tactile Glossy Face
            var face = CreateGlassPanel(wrapper, "Face", new Vector2(0.5f, 0.5f), size,
                topCol, botCol, borderCol, new Color(1f, 1f, 1f, 0.56f), 28);
            face.anchoredPosition = new Vector2(0f, 4f);

            if (withSheen)
            {
                var maskGo = CreateEmptyRect(face, "SheenMask", Vector2.zero, Vector2.one);
                maskGo.gameObject.AddComponent<RectMask2D>();
                var sheenImg = CreateIconImage(maskGo, "Sheen", SpriteFactory.GetSheenStripSprite(),
                    new Vector2(-size.x, 0f), new Vector2(size.y * 1.9f, size.y * 1.9f), new Color(1f, 1f, 1f, 0.65f));
                onSheenCreated?.Invoke(sheenImg.rectTransform);
            }

            var tmp = CreateTmp(face, "Label", label, fontSize, FontStyles.Bold, textCol,
                Vector2.zero, new Vector2(size.x - 40f, size.y - 12f));
            tmp.textWrappingMode = TextWrappingModes.Normal;

            var btn = face.gameObject.AddComponent<Button>();
            btn.targetGraphic = face.GetComponent<Image>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);
            AttachSpringPress(wrapper.gameObject, 0.97f);

            var trigger = face.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => face.anchoredPosition = new Vector2(0f, -2f));
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => face.anchoredPosition = new Vector2(0f, 4f));
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => face.anchoredPosition = new Vector2(0f, 4f));
            trigger.triggers.Add(down);
            trigger.triggers.Add(up);
            trigger.triggers.Add(exit);

            return btn;
        }

        public static void AttachSpringPress(GameObject target, float pressedScale = 0.94f)
        {
            if (target == null) return;
            var sp = target.GetComponent<UiSpringPress>();
            if (sp == null) sp = target.AddComponent<UiSpringPress>();
            sp.pressedScale = pressedScale;
        }

        public static Button CreateToggleSwitch(
            RectTransform parent, string name, Vector2 pos, float width, float height,
            Color activeColor, UnityAction onClick, out Image trackImg, out RectTransform knobRt)
        {
            var rt = CreateRoundedPanel(parent, name, new Vector2(0.5f, 0.5f), new Vector2(width, height),
                activeColor, Mathf.RoundToInt(height * 0.48f));
            rt.anchoredPosition = pos;
            trackImg = rt.GetComponent<Image>();

            float knobSize = height - 14f;
            knobRt = CreateRoundedPanel(rt, "Knob", new Vector2(0.5f, 0.5f), new Vector2(knobSize, knobSize),
                Color.white, Mathf.RoundToInt(knobSize * 0.48f));
            knobRt.anchoredPosition = new Vector2((width - height) * 0.5f, 0f);
            knobRt.GetComponent<Image>().raycastTarget = false;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = trackImg;
            btn.onClick.AddListener(onClick);
            AttachSpringPress(rt.gameObject, 0.94f);
            return btn;
        }
    }

    /// <summary>Silky unscaled-time spring scale feedback on pointer press/release.</summary>
    public class UiSpringPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public float pressedScale = 0.94f;
        private float _target = 1f;
        private float _current = 1f;

        public void OnPointerDown(PointerEventData eventData) => _target = pressedScale;
        public void OnPointerUp(PointerEventData eventData) => _target = 1f;
        public void OnPointerExit(PointerEventData eventData) => _target = 1f;

        private void OnDisable()
        {
            _target = 1f;
            _current = 1f;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (Mathf.Approximately(_current, _target)) return;
            _current = Mathf.Lerp(_current, _target, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime));
            if (Mathf.Abs(_current - _target) < 0.002f) _current = _target;
            transform.localScale = new Vector3(_current, _current, 1f);
        }
    }

    /// <summary>Maintains a feathered sibling drop shadow immediately behind the target glass panel.</summary>
    public class UiDropShadow : MonoBehaviour
    {
        private RectTransform _self;
        private RectTransform _shadow;

        public void Init(int cornerPx, float alpha)
        {
            _self = GetComponent<RectTransform>();
            if (_self == null || _self.parent == null) return;

            var go = new GameObject(name + "_Shadow");
            go.transform.SetParent(_self.parent, false);
            go.transform.SetSiblingIndex(_self.GetSiblingIndex());
            _shadow = go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.sprite = SpriteFactory.GetSoftShadowSprite(cornerPx);
            img.type = Image.Type.Sliced;
            img.color = new Color(0f, 0.01f, 0.04f, alpha);
            img.raycastTarget = false;
            Sync();
        }

        private void OnEnable()
        {
            if (_shadow != null) _shadow.gameObject.SetActive(true);
            Sync();
        }

        private void OnDisable()
        {
            if (_shadow != null) _shadow.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_shadow != null) Destroy(_shadow.gameObject);
        }

        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (_shadow == null || _self == null) return;
            _shadow.anchorMin = _self.anchorMin;
            _shadow.anchorMax = _self.anchorMax;
            _shadow.pivot = _self.pivot;
            _shadow.sizeDelta = _self.sizeDelta + new Vector2(36f, 36f);
            _shadow.anchoredPosition = _self.anchoredPosition + new Vector2(0f, -8f);
            _shadow.localScale = _self.localScale;
        }
    }

    /// <summary>Supports live accessibility font-size scaling across all created UI labels.</summary>
    public class UiScaledText : MonoBehaviour
    {
        private TextMeshProUGUI _tmp;
        private float _baseSize;

        public void Configure(TextMeshProUGUI tmp, float baseSize)
        {
            _tmp = tmp;
            _baseSize = baseSize;
            ApplyScale(UiKit.GetTextScaleFactor());
        }

        public void ApplyScale(float factor)
        {
            if (_tmp == null || _baseSize <= 2f) return;
            if (_tmp.enableAutoSizing)
            {
                _tmp.fontSizeMax = Mathf.Round(_baseSize * factor);
            }
            else
            {
                _tmp.fontSize = Mathf.Round(_baseSize * factor);
            }
        }
    }
}
