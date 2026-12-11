using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace GlowFlow.Game
{
    /// <summary>
    /// HUD için renkler, stil yardımcıları ve vektör ikonlar (UI Toolkit, tamamen kodla).
    /// Asset gerektirmez: ikonlar Painter2D ile çizilir, böylece fontta olmayan ★ gibi
    /// karakterlere ihtiyaç kalmaz ve her çözünürlükte keskin görünür.
    /// </summary>
    public static class Ui
    {
        // Salon paleti
        public static readonly Color Card = Hex("#3B2444");
        public static readonly Color CardDark = Hex("#2A1830");
        public static readonly Color Track = Hex("#24142A");
        public static readonly Color Pink = Hex("#FF7EB6");
        public static readonly Color PinkDark = Hex("#C9558A");
        public static readonly Color Gold = Hex("#F5C542");
        public static readonly Color GoldDark = Hex("#B98A14");
        public static readonly Color Plum = Hex("#5A3A66");
        public static readonly Color PlumDark = Hex("#3F2649");
        public static readonly Color Text = Color.white;
        public static readonly Color Muted = new Color(1f, 1f, 1f, 0.62f);
        public static readonly Color Danger = Hex("#E8364F");
        public static readonly Color Dim = new Color(0.08f, 0.04f, 0.1f, 0.72f);
        public static readonly Color EmptyStar = new Color(1f, 1f, 1f, 0.16f);

        private static Font _font;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = GrayboxArt.Font;
                return _font;
            }
        }

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }

        // ---------------------------------------------------------------- Stil kısayolları

        public static T Radius<T>(this T e, float r) where T : VisualElement
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
            return e;
        }

        public static T Pad<T>(this T e, float vertical, float horizontal) where T : VisualElement
        {
            e.style.paddingTop = vertical; e.style.paddingBottom = vertical;
            e.style.paddingLeft = horizontal; e.style.paddingRight = horizontal;
            return e;
        }

        public static T Margin<T>(this T e, float top, float right, float bottom, float left) where T : VisualElement
        {
            e.style.marginTop = top; e.style.marginRight = right;
            e.style.marginBottom = bottom; e.style.marginLeft = left;
            return e;
        }

        public static T Bg<T>(this T e, Color c) where T : VisualElement { e.style.backgroundColor = c; return e; }

        public static T Border<T>(this T e, float width, Color c) where T : VisualElement
        {
            e.style.borderTopWidth = width; e.style.borderBottomWidth = width;
            e.style.borderLeftWidth = width; e.style.borderRightWidth = width;
            e.style.borderTopColor = c; e.style.borderBottomColor = c;
            e.style.borderLeftColor = c; e.style.borderRightColor = c;
            return e;
        }

        public static T Row<T>(this T e) where T : VisualElement
        {
            e.style.flexDirection = FlexDirection.Row;
            e.style.alignItems = Align.Center;
            return e;
        }

        public static T Size<T>(this T e, float w, float h) where T : VisualElement
        {
            if (w >= 0) e.style.width = w;
            if (h >= 0) e.style.height = h;
            return e;
        }

        public static T Ignore<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }

        public static VisualElement Box(VisualElement parent, string name = null)
        {
            var e = new VisualElement { name = name };
            parent.Add(e);
            return e;
        }

        public static VisualElement Spacer(VisualElement parent)
        {
            var e = Box(parent).Ignore();
            e.style.flexGrow = 1;
            return e;
        }

        public static Label Label(VisualElement parent, string text, float size, Color color, bool bold = false)
        {
            var l = new Label(text);
            l.style.fontSize = size;
            l.style.color = color;
            l.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(Font));
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.unityTextAlign = TextAnchor.MiddleCenter;
            l.style.marginTop = 0; l.style.marginBottom = 0; l.style.marginLeft = 0; l.style.marginRight = 0;
            l.style.paddingTop = 0; l.style.paddingBottom = 0; l.style.paddingLeft = 0; l.style.paddingRight = 0;
            l.pickingMode = PickingMode.Ignore;
            parent.Add(l);
            return l;
        }

        /// <summary>Bütün düğmeler bununla yapılır (bkz. PressButton).</summary>
        public static PressButton Button(VisualElement parent, Color face, Color shade, Action onClick, float height = 120f)
        {
            var b = new PressButton(face, shade, onClick, height);
            parent.Add(b);
            return b;
        }

        public static void SetDisabledLook(VisualElement e, bool disabled)
        {
            e.SetEnabled(!disabled);
            e.style.opacity = disabled ? 0.45f : 1f;
        }

        public static IconElement Icon(VisualElement parent, IconKind kind, float size, Color color)
        {
            var i = new IconElement(kind, color);
            i.style.width = size;
            i.style.height = size;
            i.style.flexShrink = 0;
            parent.Add(i);
            return i;
        }
    }

    /// <summary>
    /// "Tok" mobil düğme: koyu gölge katmanının üstünde duran renkli yüz. Basınca yüz gölgeye doğru
    /// iner (fiziksel tuş hissi). Gölge ayrı bir katman olduğu için yuvarlak köşeler temiz kalır.
    /// Eklenen çocuklar yüze gider (contentContainer).
    /// </summary>
    public class PressButton : VisualElement
    {
        public readonly VisualElement Face;
        private readonly float _depth;
        public override VisualElement contentContainer { get { return Face; } }

        public PressButton(Color face, Color shade, Action onClick, float height)
        {
            _depth = Mathf.Round(height * 0.08f);
            float radius = height * 0.36f;
            style.height = height;
            style.flexShrink = 0;
            this.Radius(radius).Bg(shade);

            Face = new VisualElement { name = "Face" };
            hierarchy.Add(Face);
            Face.Radius(radius).Bg(face);
            Face.pickingMode = PickingMode.Ignore;
            Face.style.position = Position.Absolute;
            Face.style.left = 0; Face.style.right = 0; Face.style.top = 0; Face.style.bottom = _depth;
            Face.style.flexDirection = FlexDirection.Row;
            Face.style.justifyContent = Justify.Center;
            Face.style.alignItems = Align.Center;
            Face.style.paddingLeft = height * 0.3f; Face.style.paddingRight = height * 0.3f;
            // Yüzün üst kenarında ince parlak çizgi: hafif hacim hissi.
            Face.style.borderTopWidth = Mathf.Max(2f, height * 0.025f);
            Face.style.borderTopColor = new Color(1f, 1f, 1f, 0.22f);

            RegisterCallback<PointerDownEvent>(e => Press(true), TrickleDown.TrickleDown);
            RegisterCallback<PointerUpEvent>(e => Press(false));
            RegisterCallback<PointerLeaveEvent>(e => Press(false));
            this.AddManipulator(new Clickable(() => { if (enabledInHierarchy) onClick(); }));
        }

        private void Press(bool down)
        {
            Face.style.translate = new Translate(0, down ? _depth * 0.75f : 0f);
        }

        public void SetColors(Color face, Color shade)
        {
            Face.style.backgroundColor = face;
            style.backgroundColor = shade;
        }

        /// <summary>Sadece ikon taşıyan kare düğmeler için yan boşluğu kaldırır.</summary>
        public PressButton Compact()
        {
            Face.style.paddingLeft = 0; Face.style.paddingRight = 0;
            return this;
        }
    }

    public enum IconKind { Star, Menu, Restart, Sound, Mute, Speed, Lock, Bulb, Close, Play, Plus, Vibrate, VibrateOff, Check, Salon }

    /// <summary>Painter2D ile çizilen basit vektör ikon.</summary>
    public class IconElement : VisualElement
    {
        private IconKind _kind;
        private Color _color;

        public IconElement(IconKind kind, Color color)
        {
            _kind = kind;
            _color = color;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(IconKind kind, Color color)
        {
            if (kind == _kind && color == _color) return;
            _kind = kind;
            _color = color;
            MarkDirtyRepaint();
        }

        public Color IconColor { get { return _color; } set { Set(_kind, value); } }

        private void Draw(MeshGenerationContext mgc)
        {
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height);
            if (s <= 0) return;
            var c = new Vector2(r.x + r.width / 2f, r.y + r.height / 2f);
            var p = mgc.painter2D;
            p.fillColor = _color;
            p.strokeColor = _color;
            p.lineWidth = s * 0.11f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;

            switch (_kind)
            {
                case IconKind.Star:
                    p.BeginPath();
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Mathf.Deg2Rad * (-90f + i * 36f);
                        float rad = (i % 2 == 0 ? 0.5f : 0.22f) * s;
                        var pt = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad + new Vector2(0, s * 0.04f);
                        if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
                    }
                    p.ClosePath();
                    p.Fill();
                    break;

                case IconKind.Menu:
                    for (int i = -1; i <= 1; i++)
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(-0.32f * s, i * 0.24f * s));
                        p.LineTo(c + new Vector2(0.32f * s, i * 0.24f * s));
                        p.Stroke();
                    }
                    break;

                case IconKind.Restart:
                {
                    float rad = 0.3f * s;
                    p.BeginPath();
                    p.Arc(c, rad, Angle.Degrees(-60f), Angle.Degrees(230f), ArcDirection.Clockwise);
                    p.Stroke();
                    // Ok başı
                    float a = Mathf.Deg2Rad * -60f;
                    var tip = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
                    p.BeginPath();
                    p.MoveTo(tip + new Vector2(-0.2f * s, -0.04f * s));
                    p.LineTo(tip + new Vector2(0.03f * s, 0.03f * s));
                    p.LineTo(tip + new Vector2(0.06f * s, -0.2f * s));
                    p.Stroke();
                    break;
                }

                case IconKind.Sound:
                case IconKind.Mute:
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.38f * s, -0.13f * s));
                    p.LineTo(c + new Vector2(-0.2f * s, -0.13f * s));
                    p.LineTo(c + new Vector2(0.02f * s, -0.34f * s));
                    p.LineTo(c + new Vector2(0.02f * s, 0.34f * s));
                    p.LineTo(c + new Vector2(-0.2f * s, 0.13f * s));
                    p.LineTo(c + new Vector2(-0.38f * s, 0.13f * s));
                    p.ClosePath();
                    p.Fill();
                    if (_kind == IconKind.Sound)
                    {
                        p.BeginPath();
                        p.Arc(c + new Vector2(0.02f * s, 0), 0.2f * s, Angle.Degrees(-45f), Angle.Degrees(45f), ArcDirection.Clockwise);
                        p.Stroke();
                        p.BeginPath();
                        p.Arc(c + new Vector2(0.02f * s, 0), 0.36f * s, Angle.Degrees(-45f), Angle.Degrees(45f), ArcDirection.Clockwise);
                        p.Stroke();
                    }
                    else
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(0.16f * s, -0.14f * s));
                        p.LineTo(c + new Vector2(0.42f * s, 0.14f * s));
                        p.Stroke();
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(0.42f * s, -0.14f * s));
                        p.LineTo(c + new Vector2(0.16f * s, 0.14f * s));
                        p.Stroke();
                    }
                    break;

                case IconKind.Speed:
                    for (int k = 0; k < 2; k++)
                    {
                        float ox = (k == 0 ? -0.2f : 0.12f) * s;
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(ox - 0.14f * s, -0.3f * s));
                        p.LineTo(c + new Vector2(ox + 0.2f * s, 0));
                        p.LineTo(c + new Vector2(ox - 0.14f * s, 0.3f * s));
                        p.ClosePath();
                        p.Fill();
                    }
                    break;

                case IconKind.Play:
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.22f * s, -0.32f * s));
                    p.LineTo(c + new Vector2(0.32f * s, 0));
                    p.LineTo(c + new Vector2(-0.22f * s, 0.32f * s));
                    p.ClosePath();
                    p.Fill();
                    break;

                case IconKind.Lock:
                    p.BeginPath();
                    p.Arc(c + new Vector2(0, -0.08f * s), 0.18f * s, Angle.Degrees(180f), Angle.Degrees(360f), ArcDirection.Clockwise);
                    p.LineTo(c + new Vector2(0.18f * s, 0.02f * s));
                    p.MoveTo(c + new Vector2(-0.18f * s, -0.08f * s));
                    p.LineTo(c + new Vector2(-0.18f * s, 0.02f * s));
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.3f * s, 0f));
                    p.LineTo(c + new Vector2(0.3f * s, 0f));
                    p.LineTo(c + new Vector2(0.3f * s, 0.4f * s));
                    p.LineTo(c + new Vector2(-0.3f * s, 0.4f * s));
                    p.ClosePath();
                    p.Fill();
                    break;

                case IconKind.Bulb:
                    p.BeginPath();
                    p.Arc(c + new Vector2(0, -0.1f * s), 0.27f * s, Angle.Degrees(0f), Angle.Degrees(360f), ArcDirection.Clockwise);
                    p.Fill();
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.14f * s, 0.12f * s));
                    p.LineTo(c + new Vector2(0.14f * s, 0.12f * s));
                    p.LineTo(c + new Vector2(0.12f * s, 0.3f * s));
                    p.LineTo(c + new Vector2(-0.12f * s, 0.3f * s));
                    p.ClosePath();
                    p.Fill();
                    p.lineWidth = s * 0.08f;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.1f * s, 0.42f * s));
                    p.LineTo(c + new Vector2(0.1f * s, 0.42f * s));
                    p.Stroke();
                    break;

                case IconKind.Vibrate:
                case IconKind.VibrateOff:
                {
                    // Telefon + iki yanda titreşim çizgileri
                    p.lineWidth = s * 0.09f;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.14f * s, -0.34f * s));
                    p.LineTo(c + new Vector2(0.14f * s, -0.34f * s));
                    p.LineTo(c + new Vector2(0.14f * s, 0.34f * s));
                    p.LineTo(c + new Vector2(-0.14f * s, 0.34f * s));
                    p.ClosePath();
                    p.Stroke();
                    for (int k = -1; k <= 1; k += 2)
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(k * 0.3f * s, -0.16f * s));
                        p.LineTo(c + new Vector2(k * 0.38f * s, -0.06f * s));
                        p.LineTo(c + new Vector2(k * 0.3f * s, 0.04f * s));
                        p.LineTo(c + new Vector2(k * 0.38f * s, 0.14f * s));
                        p.Stroke();
                    }
                    if (_kind == IconKind.VibrateOff)
                    {
                        p.BeginPath();
                        p.MoveTo(c + new Vector2(-0.42f * s, 0.42f * s));
                        p.LineTo(c + new Vector2(0.42f * s, -0.42f * s));
                        p.Stroke();
                    }
                    break;
                }

                case IconKind.Check:
                    p.lineWidth = s * 0.14f;
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.28f * s, 0.02f * s));
                    p.LineTo(c + new Vector2(-0.08f * s, 0.22f * s));
                    p.LineTo(c + new Vector2(0.3f * s, -0.2f * s));
                    p.Stroke();
                    break;

                case IconKind.Salon:
                {
                    // Oje şişesi: kapak + gövde
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.1f * s, -0.46f * s));
                    p.LineTo(c + new Vector2(0.1f * s, -0.46f * s));
                    p.LineTo(c + new Vector2(0.1f * s, -0.1f * s));
                    p.LineTo(c + new Vector2(-0.1f * s, -0.1f * s));
                    p.ClosePath();
                    p.Fill();
                    p.BeginPath();
                    p.MoveTo(c + new Vector2(-0.28f * s, -0.04f * s));
                    p.LineTo(c + new Vector2(0.28f * s, -0.04f * s));
                    p.LineTo(c + new Vector2(0.3f * s, 0.42f * s));
                    p.LineTo(c + new Vector2(-0.3f * s, 0.42f * s));
                    p.ClosePath();
                    p.Fill();
                    break;
                }

                case IconKind.Close:
                case IconKind.Plus:
                {
                    float d = 0.28f * s;
                    bool x = _kind == IconKind.Close;
                    p.BeginPath();
                    p.MoveTo(c + (x ? new Vector2(-d, -d) : new Vector2(-d * 1.2f, 0)));
                    p.LineTo(c + (x ? new Vector2(d, d) : new Vector2(d * 1.2f, 0)));
                    p.Stroke();
                    p.BeginPath();
                    p.MoveTo(c + (x ? new Vector2(d, -d) : new Vector2(0, -d * 1.2f)));
                    p.LineTo(c + (x ? new Vector2(-d, d) : new Vector2(0, d * 1.2f)));
                    p.Stroke();
                    break;
                }
            }
        }
    }
}
