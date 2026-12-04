using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingsCourt.UnityLayer
{
    /// <summary>Small helpers so screens can be built in code (no hand-made prefabs needed).</summary>
    public static class UiKit
    {
        private static Palette palette;
        private static Palette Colors
        {
            get
            {
                if (palette == null) palette = Resources.Load<Palette>("Palette");
                if (palette == null) palette = ScriptableObject.CreateInstance<Palette>();   // same values as the asset
                return palette;
            }
        }
        public static Color Paper { get { return Colors.Paper; } }
        public static Color Ink { get { return Colors.Ink; } }
        public static Color Dominant { get { return Colors.Dominant; } }
        public static Color Secondary { get { return Colors.Secondary; } }
        public static Color Accent { get { return Colors.Accent; } }

        /// <summary>The only way to make a variant of a palette colour: change its alpha.</summary>
        public static Color Fade(Color c, float alpha) { c.a = alpha; return c; }

        public const int Small = 20, Body = 26, Title = 44;
        public const string FontFolder = "Fonts/";
        public const string RegularName = "AtkinsonHyperlegible-Regular SDF", BoldName = "AtkinsonHyperlegible-Bold SDF";

        private static TMP_FontAsset regular;
        /// <summary>Atkinson Hyperlegible; Bold comes from this asset's weight table. Built by StyleSetup.</summary>
        public static TMP_FontAsset Regular
        {
            get
            {
                if (regular == null) regular = Resources.Load<TMP_FontAsset>(FontFolder + RegularName);
                return regular;
            }
        }

        /// <summary>The TTF behind Regular, for the legacy InputField.</summary>
        private static Font InputFont
        {
            get { return Regular != null && Regular.sourceFontFile != null ? Regular.sourceFontFile : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        }

        /// <summary>State tints that only change alpha, so no new hue appears.</summary>
        public static void Tints(Selectable s)
        {
            var colors = s.colors;
            colors.normalColor = colors.selectedColor = Color.white;
            colors.highlightedColor = Fade(Color.white, .85f);
            colors.pressedColor = Fade(Color.white, .7f);
            colors.disabledColor = Fade(Color.white, .45f);
            s.colors = colors;
        }

        /// <summary>Lets a box grow downward (from its pivot) to fit the wrapped text inside it.</summary>
        public static void AutoHeight(RectTransform rt, int padX, int padY)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(padX, padX, padY, padY);
            v.childControlWidth = true; v.childControlHeight = true; v.childForceExpandHeight = false;
            rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static TextAlignmentOptions Align(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                default: return TextAlignmentOptions.Center;
            }
        }

        /// <summary>Destroy that also works when not in Play mode (screenshot tool).</summary>
        public static void Kill(UnityEngine.Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o);
        }

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Box(Transform parent, string name, Color color)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return rt;
        }

        public static void Stretch(RectTransform rt, float l = 0, float b = 0, float r = 0, float t = 0)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }

        /// <summary>Place by anchor point + size.</summary>
        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static TMP_Text Label(Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Regular != null) t.font = Regular;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = Align(anchor);
            t.fontStyle = style == FontStyle.Bold ? FontStyles.Bold : FontStyles.Normal;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static Text LegacyText(Transform parent, string text, int size, Color color)
        {
            var rt = Rect(parent, "Text");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = InputFont;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            Stretch(rt, 12, 6, 12, 6);
            return t;
        }

        public static Button MakeButton(Transform parent, string text, Color bg, Action onClick, int fontSize = Body, Vector2? size = null)
        {
            var rt = Box(parent, "Button " + text, bg);
            if (size.HasValue) rt.sizeDelta = size.Value;
            var btn = rt.gameObject.AddComponent<Button>();
            Tints(btn);
            btn.targetGraphic = rt.GetComponent<Image>();
            var label = Label(rt, text, fontSize, Paper, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch((RectTransform)label.transform, 8, 4, 8, 4);
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var le = rt.gameObject.AddComponent<LayoutElement>();
            if (size.HasValue) { le.preferredWidth = size.Value.x; le.preferredHeight = size.Value.y; }
            return btn;
        }

        public static void SetButtonText(Button b, string text)
        {
            var t = b.GetComponentInChildren<TMP_Text>();
            if (t != null) t.text = text;
        }

        public static VerticalLayoutGroup VStack(Transform parent, string name, float spacing, TextAnchor align = TextAnchor.UpperCenter)
        {
            var rt = Rect(parent, name);
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HStack(Transform parent, string name, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(parent, name);
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            return h;
        }

        public static void Size(Component c, float w, float h)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
        }

        public static InputField Input(Transform parent, string placeholder, int fontSize, int maxChars)
        {
            var rt = Box(parent, "Input", Fade(Paper, .95f));
            var field = rt.gameObject.AddComponent<InputField>();
            rt.gameObject.AddComponent<Outline>().effectColor = Ink;
            var text = LegacyText(rt, "", fontSize, Ink);
            text.supportRichText = false;
            var ph = LegacyText(rt, placeholder, fontSize, Fade(Ink, .6f));
            Tints(field);
            field.selectionColor = Fade(Secondary, .35f);
            field.customCaretColor = true;
            field.caretColor = Ink;
            field.textComponent = text;
            field.placeholder = ph;
            field.characterLimit = maxChars;
            field.targetGraphic = rt.GetComponent<Image>();
            return field;
        }

        public static Toggle MakeToggle(Transform parent, string label, bool on, Action<bool> changed)
        {
            var row = HStack(parent, "Toggle " + label, 16, TextAnchor.MiddleLeft);
            Size(row, 900, 64);
            var boxRt = Box(row.transform, "Box", Ink);
            Size(boxRt, 56, 56);
            var check = Box(boxRt, "Check", Accent);
            Stretch(check, 8, 8, 8, 8);
            var toggle = row.gameObject.AddComponent<Toggle>();
            Tints(toggle);
            toggle.targetGraphic = boxRt.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.isOn = on;
            toggle.onValueChanged.AddListener(v => { if (changed != null) changed(v); });
            var t = Label(row.transform, label, Body, Ink, TextAnchor.MiddleLeft);
            Size(t, 780, 56);
            return toggle;
        }
    }
}
