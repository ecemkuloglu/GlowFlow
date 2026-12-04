using System;

namespace GlowFlow.Core
{
    /// <summary>
    /// Bir levelin serileştirilebilir verisi (Unity JsonUtility ile uyumlu: sadece public alanlar).
    ///
    /// Hücre kodlaması (rows):
    ///   - Her satır boşlukla ayrılmış token'lardan oluşur, satır 0 = en üst satır.
    ///   - "." boş hücre.
    ///   - Rakam/harf dizisi = katmanlar, EN ÜSTTEKİ KATMAN İLK karakter.
    ///     Ör: "31" → üstte renk 3 (ör. parlatıcı), altında renk 1 (baz kat).
    ///   - Renk indeksleri 0-9 ve a-z (palette dizisindeki sıra).
    /// </summary>
    [Serializable]
    public class LevelData
    {
        public int id;
        public string title;
        public int width;
        public int height;
        public string[] palette;       // "#RRGGBB"
        public string[] rows;          // height adet satır
        public BottleData[] bottles;   // kuyruktaki şişeler
        public int queueColumns = 3;   // alttaki şişe sütunu sayısı
        public int conveyorCapacity = 5; // konveyörde aynı anda en fazla şişe
        public int dockSlots = 5;      // tur bitiren şişelerin beklediği slot sayısı
        public bool hard;              // "zor level" etiketi
        /// <summary>
        /// Opsiyonel kuruma haritası (rows ile aynı şekil). Rakam = hücrenin kaç hamle (şişe fırlatma)
        /// boyunca ıslak/kilitli kalacağı; "." = normal hücre. Kuruyan hücre atışları engeller.
        /// </summary>
        public string[] drying;
    }

    [Serializable]
    public class BottleData
    {
        public int color;
        public int shots;
        public bool glitter;
        public int column;
    }

    public static class CellCodec
    {
        public static int CharToColor(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'a' && c <= 'z') return 10 + (c - 'a');
            throw new FormatException("Geçersiz renk karakteri: " + c);
        }

        public static char ColorToChar(int color)
        {
            if (color >= 0 && color <= 9) return (char)('0' + color);
            if (color >= 10 && color < 36) return (char)('a' + color - 10);
            throw new ArgumentOutOfRangeException("color");
        }

        public static string[] SplitRow(string row)
        {
            return row.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}
