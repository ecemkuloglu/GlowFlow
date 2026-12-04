using System;
using System.Collections.Generic;

namespace GlowFlow.Core
{
    /// <summary>
    /// Piksel tasarımın tutulduğu ızgara. Her hücre bir katman yığınıdır
    /// (listenin SONU = en üst katman). Sadece en üst katman boyanabilir/temizlenebilir.
    /// </summary>
    public class Board
    {
        public readonly int Width;
        public readonly int Height;
        private readonly List<int>[] _cells;
        private readonly int[] _drying;
        private int _remainingLayers;

        public Board(int width, int height)
        {
            Width = width;
            Height = height;
            _cells = new List<int>[width * height];
            _drying = new int[width * height];
            for (int i = 0; i < _cells.Length; i++) _cells[i] = new List<int>();
        }

        public static Board FromLevel(LevelData level)
        {
            if (level.rows == null || level.rows.Length != level.height)
                throw new FormatException("rows sayısı height ile eşleşmiyor (level " + level.id + ")");

            var board = new Board(level.width, level.height);
            for (int y = 0; y < level.height; y++)
            {
                var tokens = CellCodec.SplitRow(level.rows[y]);
                if (tokens.Length != level.width)
                    throw new FormatException("Satır " + y + " genişliği hatalı (level " + level.id + ")");

                for (int x = 0; x < level.width; x++)
                {
                    string t = tokens[x];
                    if (t == ".") continue;
                    // Token'da ilk karakter en üst katman → yığına tersten ekle.
                    for (int i = t.Length - 1; i >= 0; i--)
                        board.PushLayer(x, y, CellCodec.CharToColor(t[i]));
                }
            }

            if (level.drying != null && level.drying.Length > 0)
            {
                if (level.drying.Length != level.height)
                    throw new FormatException("drying satır sayısı height ile eşleşmiyor (level " + level.id + ")");
                for (int y = 0; y < level.height; y++)
                {
                    var tokens = CellCodec.SplitRow(level.drying[y]);
                    if (tokens.Length != level.width)
                        throw new FormatException("drying satırı " + y + " genişliği hatalı (level " + level.id + ")");
                    for (int x = 0; x < level.width; x++)
                    {
                        int turns;
                        if (tokens[x] != "." && int.TryParse(tokens[x], out turns) && !board.IsEmpty(x, y))
                            board.SetDrying(x, y, turns);
                    }
                }
            }
            return board;
        }

        public bool InBounds(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height; }

        private List<int> Cell(int x, int y) { return _cells[y * Width + x]; }

        public void PushLayer(int x, int y, int color)
        {
            Cell(x, y).Add(color);
            _remainingLayers++;
        }

        public bool IsEmpty(int x, int y) { return Cell(x, y).Count == 0; }

        /// <summary>En üst katmanın rengi; boşsa -1.</summary>
        public int TopColor(int x, int y)
        {
            var c = Cell(x, y);
            return c.Count == 0 ? -1 : c[c.Count - 1];
        }

        public int LayerCount(int x, int y) { return Cell(x, y).Count; }

        /// <summary>Alttan üste katman renkleri (görselleştirme için kopya).</summary>
        public int[] Layers(int x, int y) { return Cell(x, y).ToArray(); }

        public void RemoveTop(int x, int y)
        {
            var c = Cell(x, y);
            if (c.Count == 0) throw new InvalidOperationException("Boş hücreden katman silinemez");
            c.RemoveAt(c.Count - 1);
            _remainingLayers--;
        }

        // ---------------------------------------------------------------- Kuruma

        /// <summary>Hücre kaç hamle daha ıslak kalacak (0 = kuru, boyanabilir).</summary>
        public int DryingTurns(int x, int y) { return _drying[y * Width + x]; }
        public bool IsDrying(int x, int y) { return _drying[y * Width + x] > 0; }
        public void SetDrying(int x, int y, int turns) { _drying[y * Width + x] = Math.Max(0, turns); }

        public bool AnyDrying
        {
            get { foreach (var d in _drying) if (d > 0) return true; return false; }
        }

        /// <summary>Tüm ıslak hücreleri bir hamle kurutur; yeni kuruyan hücreleri listeye ekler.</summary>
        public void TickDrying(List<int> justDried)
        {
            for (int i = 0; i < _drying.Length; i++)
            {
                if (_drying[i] <= 0) continue;
                _drying[i]--;
                if (_drying[i] == 0 && justDried != null) justDried.Add(i);
            }
        }

        public int RemainingLayers { get { return _remainingLayers; } }
        public bool IsCleared { get { return _remainingLayers == 0; } }

        /// <summary>Her rengin tahtadaki toplam katman sayısı (şişe üretimi için).</summary>
        public Dictionary<int, int> CountLayersByColor()
        {
            var result = new Dictionary<int, int>();
            foreach (var cell in _cells)
                foreach (var color in cell)
                {
                    int n;
                    result.TryGetValue(color, out n);
                    result[color] = n + 1;
                }
            return result;
        }
    }
}
