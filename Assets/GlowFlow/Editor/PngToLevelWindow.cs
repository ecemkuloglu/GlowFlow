using System.Collections.Generic;
using System.IO;
using System.Linq;
using GlowFlow.Core;
using UnityEditor;
using UnityEngine;

namespace GlowFlow.EditorTools
{
    /// <summary>
    /// Bir piksel-art PNG'yi Glow Flow levelına çevirir:
    ///  1. Görseli hedef genişliğe küçültür (en yakın komşu).
    ///  2. Renkleri en sık kullanılan N renge indirger.
    ///  3. İsteğe bağlı baz kat ekler.
    ///  4. LevelBuilder ile şişeleri üretir ve GreedySolver ile çözülebilirliği doğrular.
    ///  5. Resources/Levels/level_XXX.json olarak kaydeder.
    /// </summary>
    public class PngToLevelWindow : EditorWindow
    {
        private Texture2D _source;
        private string _title = "Yeni Tasarım";
        private int _targetWidth = 10;
        private int _maxColors = 4;
        private bool _addBaseLayer;
        private Color _baseColor = new Color(0.95f, 0.79f, 0.63f);
        private int _shotsPerBottle = 10;
        private int _queueColumns = 3;
        private int _dockSlots = 4;
        private float _glitterChance;
        private bool _hard;
        private int _seed = 1;
        private string _lastReport = "";

        [MenuItem("Glow Flow/PNG → Level", priority = 10)]
        public static void Open() { GetWindow<PngToLevelWindow>("PNG → Level"); }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Kaynak görsel", EditorStyles.boldLabel);
            _source = (Texture2D)EditorGUILayout.ObjectField("PNG", _source, typeof(Texture2D), false);
            _title = EditorGUILayout.TextField("Başlık", _title);
            _targetWidth = EditorGUILayout.IntSlider("Izgara genişliği", _targetWidth, 4, 16);
            _maxColors = EditorGUILayout.IntSlider("En fazla renk", _maxColors, 2, 8);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Katmanlar", EditorStyles.boldLabel);
            _addBaseLayer = EditorGUILayout.Toggle("Baz kat ekle", _addBaseLayer);
            if (_addBaseLayer) _baseColor = EditorGUILayout.ColorField("Baz kat rengi", _baseColor);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Zorluk", EditorStyles.boldLabel);
            _shotsPerBottle = EditorGUILayout.IntSlider("Şişe başına atış", _shotsPerBottle, 4, 20);
            _queueColumns = EditorGUILayout.IntSlider("Kuyruk sütunu", _queueColumns, 1, 5);
            _dockSlots = EditorGUILayout.IntSlider("Bekleme slotu", _dockSlots, 2, 7);
            _glitterChance = EditorGUILayout.Slider("Glitter olasılığı", _glitterChance, 0f, 1f);
            _hard = EditorGUILayout.Toggle("Zor level", _hard);
            _seed = EditorGUILayout.IntField("Seed", _seed);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(_source == null))
            {
                if (GUILayout.Button("Level oluştur", GUILayout.Height(32))) Generate();
            }
            if (!string.IsNullOrEmpty(_lastReport)) EditorGUILayout.HelpBox(_lastReport, MessageType.Info);
        }

        private void Generate()
        {
            var pixels = ReadDownscaled(_source, _targetWidth, out int w, out int h);
            var palette = BuildPalette(pixels, _maxColors);

            var paletteList = palette.ToList();
            int baseIndex = -1;
            if (_addBaseLayer) { baseIndex = paletteList.Count; paletteList.Add(_baseColor); }

            var rows = new string[h];
            for (int y = 0; y < h; y++)
            {
                var tokens = new string[w];
                for (int x = 0; x < w; x++)
                {
                    // Texture'da y=0 alttadır; levelda satır 0 üstte.
                    var c = pixels[(h - 1 - y) * w + x];
                    if (c.a < 0.5f) { tokens[x] = "."; continue; }
                    string t = CellCodec.ColorToChar(Nearest(palette, c)).ToString();
                    if (baseIndex >= 0) t += CellCodec.ColorToChar(baseIndex);
                    tokens[x] = t;
                }
                rows[y] = string.Join(" ", tokens);
            }

            int id = NextLevelId();
            var pattern = new LevelData
            {
                id = id,
                title = _title,
                width = w,
                height = h,
                palette = paletteList.Select(c => "#" + ColorUtility.ToHtmlStringRGB(c)).ToArray(),
                rows = rows,
                hard = _hard
            };

            LevelData level;
            try
            {
                level = LevelBuilder.Build(pattern, new LevelBuilder.Options
                {
                    ShotsPerBottle = _shotsPerBottle,
                    QueueColumns = _queueColumns,
                    DockSlots = _dockSlots,
                    GlitterChance = _glitterChance,
                    Seed = _seed
                });
            }
            catch (System.InvalidOperationException e)
            {
                _lastReport = "Çözülebilir dizilim bulunamadı: " + e.Message + "\nBekleme slotunu artırmayı ya da renk sayısını azaltmayı dene.";
                return;
            }

            var report = GreedySolver.Solve(level);
            string dir = "Assets/GlowFlow/Resources/Levels";
            Directory.CreateDirectory(dir);
            string path = string.Format("{0}/level_{1:000}.json", dir, id);
            File.WriteAllText(path, JsonUtility.ToJson(level, true));
            AssetDatabase.Refresh();

            _lastReport = string.Format("Kaydedildi: {0}\n{1}x{2} ızgara · {3} şişe · çözücü {4} hamlede bitirdi · en fazla {5}/{6} bekleme slotu kullandı",
                path, w, h, level.bottles.Length, report.Moves, report.PeakDockUse, level.dockSlots);
        }

        private static Color[] ReadDownscaled(Texture2D src, int targetWidth, out int w, out int h)
        {
            // Import ayarına dokunmadan okumak için GPU üzerinden kopyala.
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var readable = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
            readable.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            readable.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            w = Mathf.Min(targetWidth, src.width);
            h = Mathf.Max(1, Mathf.RoundToInt(src.height * (w / (float)src.width)));
            var result = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sx = Mathf.Min(src.width - 1, Mathf.FloorToInt((x + 0.5f) * src.width / w));
                    int sy = Mathf.Min(src.height - 1, Mathf.FloorToInt((y + 0.5f) * src.height / h));
                    result[y * w + x] = readable.GetPixel(sx, sy);
                }
            DestroyImmediate(readable);
            return result;
        }

        private static Color[] BuildPalette(Color[] pixels, int maxColors)
        {
            // Renkleri 16 seviyeye yuvarlayıp en sık kullanılan N tanesini al.
            var freq = new Dictionary<Color32, int>();
            foreach (var p in pixels)
            {
                if (p.a < 0.5f) continue;
                var q = new Color32((byte)(Mathf.RoundToInt(p.r * 15) * 17), (byte)(Mathf.RoundToInt(p.g * 15) * 17),
                    (byte)(Mathf.RoundToInt(p.b * 15) * 17), 255);
                freq.TryGetValue(q, out int n);
                freq[q] = n + 1;
            }
            return freq.OrderByDescending(kv => kv.Value).Take(maxColors).Select(kv => (Color)kv.Key).ToArray();
        }

        private static int Nearest(Color[] palette, Color c)
        {
            int best = 0;
            float bestD = float.MaxValue;
            for (int i = 0; i < palette.Length; i++)
            {
                float dr = palette[i].r - c.r, dg = palette[i].g - c.g, db = palette[i].b - c.b;
                float d = dr * dr * 0.3f + dg * dg * 0.59f + db * db * 0.11f;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        private static int NextLevelId()
        {
            var dir = "Assets/GlowFlow/Resources/Levels";
            if (!Directory.Exists(dir)) return 1;
            int max = 0;
            foreach (var f in Directory.GetFiles(dir, "level_*.json"))
            {
                var name = Path.GetFileNameWithoutExtension(f).Substring("level_".Length);
                if (int.TryParse(name, out int n) && n > max) max = n;
            }
            return max + 1;
        }
    }
}
