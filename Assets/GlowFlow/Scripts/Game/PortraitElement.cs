using System.Collections.Generic;
using GlowFlow.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GlowFlow.Game
{
    /// <summary>
    /// Salon müşterisinin portresi (Painter2D ile vektör). Tamamlanan her makeover adımı portrede görünür:
    /// saç toparlanıp renklenir, cilt parlar ve allık gelir, göze far/eyeliner, dudağa ruj, tırnaklara oje,
    /// omuzlara elbise. Gerçek illüstrasyon gelene kadar meta ilerlemeyi göstermeye yeter.
    /// </summary>
    public class PortraitElement : VisualElement
    {
        private Salon.Customer _customer;
        private HashSet<Salon.Feature> _done = new HashSet<Salon.Feature>();

        public PortraitElement()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(Salon.Customer customer, HashSet<Salon.Feature> done)
        {
            _customer = customer;
            _done = done ?? new HashSet<Salon.Feature>();
            MarkDirtyRepaint();
        }

        private bool Has(Salon.Feature f) { return _done.Contains(f); }

        private static Color Dull(Color c) { return Color.Lerp(c, new Color(0.55f, 0.5f, 0.55f), 0.55f); }

        private void Draw(MeshGenerationContext mgc)
        {
            if (_customer == null) return;
            var r = contentRect;
            float s = Mathf.Min(r.width, r.height);
            if (s <= 0) return;
            var p = mgc.painter2D;
            var o = new Vector2(r.x + (r.width - s) / 2f, r.y + (r.height - s) / 2f); // kare çizim alanı
            System.Func<float, float, Vector2> P = (x, y) => o + new Vector2(x * s, y * s);

            Color hair = Ui.Hex(_customer.HairColor), skin = Ui.Hex(_customer.SkinColor);
            Color lips = Ui.Hex(_customer.LipColor), nails = Ui.Hex(_customer.NailColor);
            Color dress = Ui.Hex(_customer.DressColor), eyes = Ui.Hex(_customer.EyeColor);
            Color skinNow = Has(Salon.Feature.Skin) ? skin : Color.Lerp(skin, new Color(0.7f, 0.68f, 0.6f), 0.3f);
            Color hairNow = Has(Salon.Feature.Hair) ? hair : Dull(hair);
            Color shade = new Color(0, 0, 0, 0.18f);

            // Arka plan halkası
            p.fillColor = new Color(1f, 1f, 1f, 0.06f);
            Circle(p, P(0.5f, 0.5f), 0.49f * s); p.Fill();

            // Arka saç (uzun saç kütlesi)
            p.fillColor = hairNow;
            if (Has(Salon.Feature.Hair))
            {
                Ellipse(p, P(0.5f, 0.44f), 0.3f * s, 0.33f * s); p.Fill();
            }
            else
            {
                // Dağınık: kenarları pürüzlü
                p.BeginPath();
                for (int i = 0; i <= 24; i++)
                {
                    float a = Mathf.PI * 2f * i / 24f;
                    float rr = (i % 2 == 0 ? 0.34f : 0.29f);
                    var pt = P(0.5f + Mathf.Cos(a) * rr, 0.45f + Mathf.Sin(a) * rr * 1.05f);
                    if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
                }
                p.ClosePath(); p.Fill();
            }

            // Omuzlar / elbise
            p.fillColor = Has(Salon.Feature.Dress) ? dress : new Color(0.62f, 0.6f, 0.64f);
            p.BeginPath();
            p.MoveTo(P(0.14f, 1f));
            p.BezierCurveTo(P(0.14f, 0.82f), P(0.28f, 0.76f), P(0.42f, 0.75f));
            p.LineTo(P(0.58f, 0.75f));
            p.BezierCurveTo(P(0.72f, 0.76f), P(0.86f, 0.82f), P(0.86f, 1f));
            p.ClosePath(); p.Fill();
            if (Has(Salon.Feature.Dress))
            {
                // Yaka ve parıltı
                p.fillColor = Color.Lerp(dress, Color.white, 0.45f);
                p.BeginPath();
                p.MoveTo(P(0.42f, 0.75f)); p.LineTo(P(0.5f, 0.86f)); p.LineTo(P(0.58f, 0.75f)); p.ClosePath(); p.Fill();
                Sparkle(p, P(0.27f, 0.88f), 0.03f * s);
                Sparkle(p, P(0.73f, 0.9f), 0.025f * s);
            }

            // Boyun
            p.fillColor = skinNow;
            p.BeginPath();
            p.MoveTo(P(0.44f, 0.6f)); p.LineTo(P(0.56f, 0.6f)); p.LineTo(P(0.57f, 0.77f)); p.LineTo(P(0.43f, 0.77f));
            p.ClosePath(); p.Fill();
            p.fillColor = shade;
            p.BeginPath();
            p.MoveTo(P(0.44f, 0.62f)); p.LineTo(P(0.56f, 0.62f)); p.LineTo(P(0.56f, 0.67f)); p.LineTo(P(0.44f, 0.67f));
            p.ClosePath(); p.Fill();

            // Yüz
            p.fillColor = skinNow;
            Ellipse(p, P(0.5f, 0.46f), 0.17f * s, 0.205f * s); p.Fill();

            // Ön saç / kakül
            p.fillColor = hairNow;
            p.BeginPath();
            if (Has(Salon.Feature.Hair))
            {
                p.MoveTo(P(0.32f, 0.44f));
                p.BezierCurveTo(P(0.3f, 0.22f), P(0.56f, 0.18f), P(0.68f, 0.3f));
                p.BezierCurveTo(P(0.6f, 0.3f), P(0.5f, 0.33f), P(0.44f, 0.29f));
                p.BezierCurveTo(P(0.4f, 0.34f), P(0.36f, 0.38f), P(0.32f, 0.44f));
            }
            else
            {
                p.MoveTo(P(0.31f, 0.46f));
                p.LineTo(P(0.33f, 0.26f)); p.LineTo(P(0.4f, 0.3f)); p.LineTo(P(0.43f, 0.22f)); p.LineTo(P(0.5f, 0.3f));
                p.LineTo(P(0.55f, 0.21f)); p.LineTo(P(0.6f, 0.31f)); p.LineTo(P(0.67f, 0.25f)); p.LineTo(P(0.69f, 0.45f));
                p.LineTo(P(0.64f, 0.33f)); p.LineTo(P(0.5f, 0.35f)); p.LineTo(P(0.36f, 0.33f));
            }
            p.ClosePath(); p.Fill();
            if (Has(Salon.Feature.Hair))
            {
                // Parlama çizgisi
                p.strokeColor = new Color(1, 1, 1, 0.35f);
                p.lineWidth = 0.012f * s;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.Arc(P(0.5f, 0.42f), 0.27f * s, Angle.Degrees(205f), Angle.Degrees(240f), ArcDirection.Clockwise);
                p.Stroke();
            }

            // Allık
            if (Has(Salon.Feature.Skin))
            {
                p.fillColor = new Color(1f, 0.45f, 0.55f, 0.28f);
                Ellipse(p, P(0.4f, 0.52f), 0.035f * s, 0.022f * s); p.Fill();
                Ellipse(p, P(0.6f, 0.52f), 0.035f * s, 0.022f * s); p.Fill();
            }

            // Gözler
            foreach (float ex in new[] { 0.43f, 0.57f })
            {
                if (Has(Salon.Feature.Eyes))
                {
                    p.fillColor = new Color(eyes.r, eyes.g, eyes.b, 0.55f);
                    Ellipse(p, P(ex, 0.435f), 0.04f * s, 0.022f * s); p.Fill();
                }
                p.fillColor = new Color(0.16f, 0.1f, 0.12f);
                Ellipse(p, P(ex, 0.45f), 0.016f * s, 0.02f * s); p.Fill();
                if (Has(Salon.Feature.Eyes))
                {
                    p.strokeColor = new Color(0.1f, 0.06f, 0.08f);
                    p.lineWidth = 0.009f * s;
                    p.BeginPath();
                    p.MoveTo(P(ex - 0.03f, 0.442f));
                    p.BezierCurveTo(P(ex - 0.01f, 0.43f), P(ex + 0.02f, 0.43f), P(ex + 0.045f, 0.428f));
                    p.Stroke();
                }
                p.fillColor = Color.white;
                Circle(p, P(ex + 0.006f, 0.443f), 0.005f * s); p.Fill();
            }
            // Kaşlar
            p.strokeColor = Color.Lerp(hairNow, Color.black, 0.3f);
            p.lineWidth = 0.01f * s;
            p.lineCap = LineCap.Round;
            foreach (float ex in new[] { 0.43f, 0.57f })
            {
                p.BeginPath();
                p.MoveTo(P(ex - 0.03f, 0.405f)); p.LineTo(P(ex + 0.03f, 0.4f));
                p.Stroke();
            }

            // Dudak
            if (Has(Salon.Feature.Lips))
            {
                p.fillColor = lips;
                p.BeginPath();
                p.MoveTo(P(0.455f, 0.56f));
                p.BezierCurveTo(P(0.475f, 0.545f), P(0.49f, 0.55f), P(0.5f, 0.555f));
                p.BezierCurveTo(P(0.51f, 0.55f), P(0.525f, 0.545f), P(0.545f, 0.56f));
                p.BezierCurveTo(P(0.53f, 0.585f), P(0.47f, 0.585f), P(0.455f, 0.56f));
                p.ClosePath(); p.Fill();
                p.fillColor = new Color(1, 1, 1, 0.45f);
                Ellipse(p, P(0.515f, 0.568f), 0.008f * s, 0.004f * s); p.Fill();
            }
            else
            {
                p.strokeColor = Color.Lerp(skin, new Color(0.6f, 0.3f, 0.3f), 0.5f);
                p.lineWidth = 0.008f * s;
                p.BeginPath();
                p.MoveTo(P(0.47f, 0.565f)); p.LineTo(P(0.53f, 0.565f));
                p.Stroke();
            }

            // El ve tırnaklar (sağ altta, çeneye doğru kalkmış)
            p.fillColor = skinNow;
            p.BeginPath();
            p.MoveTo(P(0.7f, 1f)); p.LineTo(P(0.7f, 0.78f));
            p.BezierCurveTo(P(0.7f, 0.72f), P(0.84f, 0.72f), P(0.84f, 0.78f));
            p.LineTo(P(0.84f, 1f)); p.ClosePath(); p.Fill();
            for (int i = 0; i < 4; i++)
            {
                float fx = 0.71f + i * 0.034f;
                float top = i == 1 || i == 2 ? 0.6f : 0.63f;
                p.fillColor = skinNow;
                RoundRect(p, P(fx, top), 0.03f * s, (0.76f - top) * s, 0.015f * s); p.Fill();
                p.fillColor = Has(Salon.Feature.Nails) ? nails : new Color(1f, 0.93f, 0.9f, 0.85f);
                RoundRect(p, P(fx + 0.004f, top + 0.004f), 0.022f * s, 0.032f * s, 0.011f * s); p.Fill();
            }
            if (Has(Salon.Feature.Nails)) Sparkle(p, P(0.8f, 0.57f), 0.025f * s);
        }

        // ---------------------------------------------------------------- Şekil yardımcıları

        private static void Circle(Painter2D p, Vector2 c, float r)
        {
            p.BeginPath();
            p.Arc(c, r, Angle.Degrees(0f), Angle.Degrees(360f), ArcDirection.Clockwise);
            p.ClosePath();
        }

        private static void Ellipse(Painter2D p, Vector2 c, float rx, float ry)
        {
            const float k = 0.5523f;
            p.BeginPath();
            p.MoveTo(c + new Vector2(rx, 0));
            p.BezierCurveTo(c + new Vector2(rx, ry * k), c + new Vector2(rx * k, ry), c + new Vector2(0, ry));
            p.BezierCurveTo(c + new Vector2(-rx * k, ry), c + new Vector2(-rx, ry * k), c + new Vector2(-rx, 0));
            p.BezierCurveTo(c + new Vector2(-rx, -ry * k), c + new Vector2(-rx * k, -ry), c + new Vector2(0, -ry));
            p.BezierCurveTo(c + new Vector2(rx * k, -ry), c + new Vector2(rx, -ry * k), c + new Vector2(rx, 0));
            p.ClosePath();
        }

        private static void RoundRect(Painter2D p, Vector2 topLeft, float w, float h, float r)
        {
            r = Mathf.Min(r, w / 2f, h / 2f);
            p.BeginPath();
            p.MoveTo(topLeft + new Vector2(r, 0));
            p.LineTo(topLeft + new Vector2(w - r, 0));
            p.ArcTo(topLeft + new Vector2(w, 0), topLeft + new Vector2(w, r), r);
            p.LineTo(topLeft + new Vector2(w, h - r));
            p.ArcTo(topLeft + new Vector2(w, h), topLeft + new Vector2(w - r, h), r);
            p.LineTo(topLeft + new Vector2(r, h));
            p.ArcTo(topLeft + new Vector2(0, h), topLeft + new Vector2(0, h - r), r);
            p.LineTo(topLeft + new Vector2(0, r));
            p.ArcTo(topLeft, topLeft + new Vector2(r, 0), r);
            p.ClosePath();
        }

        private static void Sparkle(Painter2D p, Vector2 c, float r)
        {
            p.fillColor = new Color(1f, 1f, 1f, 0.9f);
            p.BeginPath();
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI / 4f * i - Mathf.PI / 2f;
                float rr = i % 2 == 0 ? r : r * 0.3f;
                var pt = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
                if (i == 0) p.MoveTo(pt); else p.LineTo(pt);
            }
            p.ClosePath(); p.Fill();
        }
    }
}
