using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>
    /// Gri kutu prototipi için kodla üretilen sprite ve font'lar.
    /// Gerçek sanat gelince bu sınıf yerine sprite atlas kullanılacak.
    /// </summary>
    public static class GrayboxArt
    {
        private static Sprite _square, _circle, _roundedSquare;
        private static Font _font;

        public static Sprite Square
        {
            get
            {
                if (_square == null) _square = MakeSprite(32, (x, y, s) => 1f);
                return _square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (_circle == null)
                    _circle = MakeSprite(64, (x, y, s) =>
                    {
                        float r = s / 2f, dx = x + 0.5f - r, dy = y + 0.5f - r;
                        return Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    });
                return _circle;
            }
        }

        public static Sprite RoundedSquare
        {
            get
            {
                if (_roundedSquare == null)
                    _roundedSquare = MakeSprite(32, (x, y, s) =>
                    {
                        const float radius = 7f;
                        float cx = Mathf.Clamp(x + 0.5f, radius, s - radius);
                        float cy = Mathf.Clamp(y + 0.5f, radius, s - radius);
                        float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                        return Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                    });
                return _roundedSquare;
            }
        }

        // Skin (Resources/GlowFlowSkin) varsa onun sprite'ları, yoksa kodla üretilenler.
        public static Sprite CellSprite { get { return GlowFlowSkin.Pick(s => s.cell, RoundedSquare); } }
        public static Sprite BottleSprite { get { return GlowFlowSkin.Pick(s => s.bottle, Circle); } }
        public static Sprite SlotSprite { get { return GlowFlowSkin.Pick(s => s.slot, RoundedSquare); } }

        public static Font Font
        {
            get
            {
                if (_font != null) return _font;
                _font = GlowFlowSkin.Pick(s => s.font, (Font)null);
                if (_font != null) return _font;
                // Unity 2022.2+ "LegacyRuntime.ttf", eski sürümler "Arial.ttf" kullanır.
                try { _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                if (_font == null) { try { _font = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { } }
                return _font;
            }
        }

        private delegate float AlphaFn(int x, int y, int size);

        private static Sprite MakeSprite(int size, AlphaFn alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color(1f, 1f, 1f, alpha(x, y, size));
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        public static SpriteRenderer MakeRenderer(string name, Transform parent, Sprite sprite, Color color, int order, float scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        public static TextMesh MakeLabel(Transform parent, string text, int order, float charSize = 0.12f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.characterSize = charSize;
            tm.fontSize = 48;
            tm.color = Color.white;
            var font = Font;
            if (font != null)
            {
                tm.font = font;
                go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            }
            go.GetComponent<MeshRenderer>().sortingOrder = order;
            return tm;
        }

        public static Color ParseHex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.magenta;
        }
    }
}
