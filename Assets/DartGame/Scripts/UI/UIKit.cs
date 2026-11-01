using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace DartGame
{
    /// <summary>The DARTFORGE fonts (same as on the website): Anton, Space Grotesk and JetBrains Mono.</summary>
    public static class Fonts
    {
        static bool s_Loaded;
        static Font s_Display, s_Body, s_Bold, s_Mono;

        static void Load()
        {
            if (s_Loaded) return;
            s_Loaded = true;
            s_Display = Resources.Load<Font>("DartGame/Fonts/Anton-Regular");
            s_Body = Resources.Load<Font>("DartGame/Fonts/SpaceGrotesk-Regular");
            s_Bold = Resources.Load<Font>("DartGame/Fonts/SpaceGrotesk-Bold");
            s_Mono = Resources.Load<Font>("DartGame/Fonts/JetBrainsMono-Regular");
            if (s_Display == null || s_Body == null)
                Debug.LogWarning("DARTFORGE: Schriften nicht gefunden (Resources/DartGame/Fonts), es wird die Standardschrift benutzt.");
        }

        /// <summary>Headlines and big numbers.</summary>
        public static Font Display { get { Load(); return s_Display; } }
        public static Font Body { get { Load(); return s_Body; } }
        public static Font Bold { get { Load(); return s_Bold; } }
        /// <summary>Labels, kickers and small numbers.</summary>
        public static Font Mono { get { Load(); return s_Mono; } }

        /// <summary>Sets the font of an element (inherited by its children). Returns false if the font is missing.</summary>
        public static bool Apply(VisualElement e, Font font)
        {
            if (e == null || font == null) return false;
            e.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(font));
            return true;
        }
    }

    /// <summary>Small helper library to build a consistent UI Toolkit interface from code (DARTFORGE design).</summary>
    public static class UIKit
    {
        // Colours of the DARTFORGE website.
        public static readonly Color Background = Hex(0x070708);
        public static readonly Color PanelColor = Hex(0x0e0e11, 0.92f);
        public static readonly Color PanelLight = Hex(0x15151a, 0.95f);
        public static readonly Color Line = new Color(1f, 1f, 1f, 0.08f);
        public static readonly Color Accent = Hex(0xff3b3b);
        public static readonly Color AccentHover = Hex(0xff5f5f);
        public static readonly Color AccentDark = Hex(0xe3262f);
        public static readonly Color Green = Hex(0x16a35a);
        public static readonly Color Gold = Hex(0xffd84d);
        /// <summary>Main text colour (website "fg").</summary>
        public static readonly Color Cream = Hex(0xf4f1ea);
        /// <summary>The warm cream of the website (board colour, highlights).</summary>
        public static readonly Color Sand = Hex(0xefe3c4);
        public static readonly Color Muted = Hex(0x8d8b93);
        public static readonly Color Ink = Hex(0x0a0a0a);
        public static readonly Color ButtonColor = new Color(1f, 1f, 1f, 0.05f);
        public static readonly Color ButtonHover = new Color(1f, 1f, 1f, 0.11f);
        public static readonly Color GhostBorder = new Color(1f, 1f, 1f, 0.16f);

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, alpha);

        public static VisualElement Element(string name = null)
        {
            var e = new VisualElement();
            if (name != null) e.name = name;
            return e;
        }

        public static void Padding(VisualElement e, float v) => Padding(e, v, v);

        public static void Padding(VisualElement e, float vertical, float horizontal)
        {
            e.style.paddingTop = vertical;
            e.style.paddingBottom = vertical;
            e.style.paddingLeft = horizontal;
            e.style.paddingRight = horizontal;
        }

        public static void Margin(VisualElement e, float top, float right, float bottom, float left)
        {
            e.style.marginTop = top;
            e.style.marginRight = right;
            e.style.marginBottom = bottom;
            e.style.marginLeft = left;
        }

        public static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r;
            e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r;
            e.style.borderBottomRightRadius = r;
        }

        public static void Border(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = w;
            e.style.borderBottomWidth = w;
            e.style.borderLeftWidth = w;
            e.style.borderRightWidth = w;
            e.style.borderTopColor = c;
            e.style.borderBottomColor = c;
            e.style.borderLeftColor = c;
            e.style.borderRightColor = c;
        }

        public static VisualElement Fill(string name = null)
        {
            var e = Element(name);
            e.style.position = Position.Absolute;
            e.style.left = 0;
            e.style.right = 0;
            e.style.top = 0;
            e.style.bottom = 0;
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        public static VisualElement Panel(float padding = 22f)
        {
            var e = Element();
            e.style.backgroundColor = PanelColor;
            Radius(e, 18f);
            Border(e, 1f, Line);
            Padding(e, padding);
            return e;
        }

        public static VisualElement Row(float gap = 0f)
        {
            var e = Element();
            e.style.flexDirection = FlexDirection.Row;
            e.style.alignItems = Align.Center;
            return e;
        }

        public static VisualElement Column()
        {
            var e = Element();
            e.style.flexDirection = FlexDirection.Column;
            return e;
        }

        public static VisualElement Spacer(float size = 0f)
        {
            var e = Element();
            if (size > 0f)
            {
                e.style.height = size;
                e.style.width = size;
                e.style.flexShrink = 0f;
            }
            else
            {
                e.style.flexGrow = 1f;
            }
            e.pickingMode = PickingMode.Ignore;
            return e;
        }

        public static Label Text(string text, float size = 18f, bool bold = false, Color? color = null)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = color ?? Cream;
            bool hasFont = Fonts.Apply(l, bold ? Fonts.Bold : Fonts.Body);
            l.style.unityFontStyleAndWeight = bold && !hasFont ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.pickingMode = PickingMode.Ignore;
            return l;
        }

        /// <summary>Headline / big number in Anton (website display font).</summary>
        public static Label Display(string text, float size, Color? color = null)
        {
            var l = Text(text, size, true, color);
            if (Fonts.Apply(l, Fonts.Display)) l.style.unityFontStyleAndWeight = FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.NoWrap;
            return l;
        }

        /// <summary>Monospace label (JetBrains Mono), used for kickers, small numbers and hints.</summary>
        public static Label Mono(string text, float size = 13f, Color? color = null, float letterSpacing = 1.2f)
        {
            var l = Text(text, size, false, color ?? Muted);
            Fonts.Apply(l, Fonts.Mono);
            l.style.letterSpacing = letterSpacing;
            return l;
        }

        /// <summary>Red uppercase mono label above headlines ("01 · DER WURF" on the website).</summary>
        public static Label Kicker(string text, Color? color = null)
        {
            var l = Mono(text.ToUpperInvariant(), 13f, color ?? Accent, 2.2f);
            l.style.marginBottom = 4f;
            return l;
        }

        public static Button Button(string text, Action onClick, bool primary = false, float width = 0f, float fontSize = 19f)
        {
            var b = new Button(() =>
            {
                AudioManager.Ui(Sfx.Click, 0.7f);
                onClick?.Invoke();
            });
            b.text = text;
            Color normal = primary ? Accent : ButtonColor;
            Color hover = primary ? AccentHover : ButtonHover;
            b.style.backgroundColor = normal;
            b.style.color = primary ? Ink : Cream;
            b.style.fontSize = fontSize;
            bool hasFont = Fonts.Apply(b, Fonts.Bold);
            b.style.unityFontStyleAndWeight = hasFont ? FontStyle.Normal : FontStyle.Bold;
            b.style.height = fontSize * 2.5f;
            b.style.unityTextAlign = TextAnchor.MiddleCenter;
            Radius(b, 14f);
            Border(b, 1f, primary ? new Color(1f, 1f, 1f, 0.12f) : GhostBorder);
            Margin(b, 4f, 0f, 4f, 0f);
            Padding(b, 0f, 18f);
            if (width > 0f) b.style.width = width;
            b.RegisterCallback<PointerEnterEvent>(_ => b.style.backgroundColor = hover);
            b.RegisterCallback<PointerLeaveEvent>(_ => b.style.backgroundColor = normal);
            return b;
        }

        /// <summary>Button that can show a selected state (for option groups).</summary>
        public static Button Choice(string text, Action onClick, Func<bool> isSelected, float fontSize = 17f)
        {
            Button b = null;
            b = new Button(() =>
            {
                AudioManager.Ui(Sfx.Click, 0.6f);
                onClick?.Invoke();
            });
            b.text = text;
            b.style.fontSize = fontSize;
            b.style.color = Cream;
            bool hasFont = Fonts.Apply(b, Fonts.Bold);
            b.style.unityFontStyleAndWeight = hasFont ? FontStyle.Normal : FontStyle.Bold;
            b.style.height = fontSize * 2.2f;
            Radius(b, 10f);
            Border(b, 1f, Line);
            Margin(b, 3f, 6f, 3f, 0f);
            Padding(b, 0f, 14f);
            void Refresh()
            {
                bool sel = isSelected();
                b.style.backgroundColor = sel ? Accent : ButtonColor;
                b.style.color = sel ? Ink : Cream;
                Border(b, 1f, sel ? Accent : Line);
            }
            b.userData = (Action)Refresh;
            b.RegisterCallback<PointerEnterEvent>(_ => { if (!isSelected()) b.style.backgroundColor = ButtonHover; });
            b.RegisterCallback<PointerLeaveEvent>(_ => Refresh());
            Refresh();
            return b;
        }

        /// <summary>Makes an element and all its children transparent for the pointer (HUD overlays).</summary>
        public static void IgnorePicking(VisualElement e)
        {
            e.pickingMode = PickingMode.Ignore;
            e.Query<VisualElement>().ForEach(c => c.pickingMode = PickingMode.Ignore);
        }

        public static void RefreshChoices(VisualElement container)
        {
            container.Query<Button>().ForEach(b =>
            {
                if (b.userData is Action refresh) refresh();
            });
        }

        static void StyleFieldLabel(Label label, float width)
        {
            if (label == null) return;
            label.style.color = Cream;
            label.style.fontSize = 16f;
            label.style.minWidth = width;
            label.style.width = width;
            label.style.unityTextAlign = TextAnchor.MiddleLeft;
        }

        public static Slider Slider(string label, float min, float max, float value, Action<float> onChange, float labelWidth = 220f)
        {
            var s = new Slider(label, min, max);
            s.value = value;
            s.showInputField = false;
            s.style.marginTop = 6f;
            s.style.marginBottom = 6f;
            StyleFieldLabel(s.labelElement, labelWidth);
            s.RegisterValueChangedCallback(e => onChange?.Invoke(e.newValue));
            return s;
        }

        public static DropdownField Dropdown(string label, IList<string> choices, int index, Action<int> onChange, float labelWidth = 220f)
        {
            var d = new DropdownField(label, new List<string>(choices), Mathf.Clamp(index, 0, Mathf.Max(0, choices.Count - 1)));
            d.style.marginTop = 6f;
            d.style.marginBottom = 6f;
            d.style.fontSize = 16f;
            StyleFieldLabel(d.labelElement, labelWidth);
            d.RegisterValueChangedCallback(_ => onChange?.Invoke(d.index));
            return d;
        }

        public static Toggle Toggle(string label, bool value, Action<bool> onChange, float labelWidth = 220f)
        {
            var t = new Toggle(label);
            t.value = value;
            t.style.marginTop = 6f;
            t.style.marginBottom = 6f;
            StyleFieldLabel(t.labelElement, labelWidth);
            t.RegisterValueChangedCallback(e => onChange?.Invoke(e.newValue));
            return t;
        }

        public static TextField TextInput(string label, string value, int maxLength, Action<string> onChange, float labelWidth = 220f)
        {
            var t = new TextField(label);
            t.value = value;
            t.maxLength = maxLength;
            t.style.marginTop = 6f;
            t.style.marginBottom = 6f;
            t.style.fontSize = 16f;
            StyleFieldLabel(t.labelElement, labelWidth);
            t.RegisterValueChangedCallback(e => onChange?.Invoke(e.newValue));
            return t;
        }

        public static Label SectionTitle(string text)
        {
            var l = Kicker(text);
            Margin(l, 18f, 0f, 6f, 0f);
            return l;
        }

        /// <summary>Colour picker: a palette of swatches plus hue / saturation / brightness sliders.</summary>
        public static VisualElement ColorPicker(string label, Color value, Action<Color> onChange, float labelWidth = 220f)
        {
            var root = Column();
            root.style.marginTop = 6f;
            root.style.marginBottom = 6f;
            var header = Row();
            var title = Text(label, 16f);
            title.style.width = labelWidth;
            header.Add(title);
            var preview = Element();
            preview.style.width = 46f;
            preview.style.height = 22f;
            Radius(preview, 5f);
            Border(preview, 1f, new Color(1f, 1f, 1f, 0.3f));
            preview.style.backgroundColor = value;
            header.Add(preview);
            root.Add(header);

            Color.RGBToHSV(value, out float h, out float s, out float v);
            Slider hs = null, ss = null, vs = null;
            bool suppress = false;

            void Apply(Color c, bool updateSliders)
            {
                preview.style.backgroundColor = c;
                if (updateSliders)
                {
                    suppress = true;
                    Color.RGBToHSV(c, out h, out s, out v);
                    hs.value = h;
                    ss.value = s;
                    vs.value = v;
                    suppress = false;
                }
                onChange?.Invoke(c);
            }

            var swatches = Row();
            swatches.style.flexWrap = Wrap.Wrap;
            swatches.style.marginTop = 4f;
            swatches.style.marginLeft = labelWidth;
            foreach (var c in DartCatalog.Palette)
            {
                var col = c;
                var sw = new Button(() =>
                {
                    AudioManager.Ui(Sfx.Click, 0.4f);
                    Apply(col, true);
                });
                sw.text = string.Empty;
                sw.style.width = 24f;
                sw.style.height = 24f;
                sw.style.backgroundColor = col;
                Radius(sw, 12f);
                Border(sw, 1f, new Color(1f, 1f, 1f, 0.25f));
                Margin(sw, 2f, 4f, 2f, 0f);
                Padding(sw, 0f);
                swatches.Add(sw);
            }
            root.Add(swatches);

            void FromSliders()
            {
                if (suppress) return;
                Apply(Color.HSVToRGB(hs.value, ss.value, vs.value), false);
            }
            hs = Slider("   Farbton", 0f, 1f, h, _ => FromSliders(), labelWidth);
            ss = Slider("   Sättigung", 0f, 1f, s, _ => FromSliders(), labelWidth);
            vs = Slider("   Helligkeit", 0f, 1f, v, _ => FromSliders(), labelWidth);
            root.Add(hs);
            root.Add(ss);
            root.Add(vs);
            return root;
        }

        /// <summary>Horizontal bar (0..1) used for stats like weight distribution or stability.</summary>
        public static VisualElement Bar(float value, Color color, float width = 180f, float height = 8f)
        {
            var bg = Element();
            bg.style.width = width;
            bg.style.height = height;
            bg.style.backgroundColor = new Color(1f, 1f, 1f, 0.08f);
            Radius(bg, height * 0.5f);
            var fg = Element("fill");
            fg.style.height = height;
            fg.style.width = Length.Percent(Mathf.Clamp01(value) * 100f);
            fg.style.backgroundColor = color;
            Radius(fg, height * 0.5f);
            bg.Add(fg);
            return bg;
        }

        public static void SetBar(VisualElement bar, float value)
        {
            var fill = bar.Q("fill");
            if (fill != null) fill.style.width = Length.Percent(Mathf.Clamp01(value) * 100f);
        }
    }
}
