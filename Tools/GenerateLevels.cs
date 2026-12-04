// Geliştirici aracı: 10 başlangıç levelını üretip Assets/GlowFlow/Resources/Levels/ içine JSON yazar.
// Unity dışında da çalışır (Core klasörü Unity'den bağımsızdır):
//   mcs -out:gen.exe Tools/GenerateLevels.cs Assets/GlowFlow/Scripts/Core/*.cs && mono gen.exe
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GlowFlow.Core;

public static class GenerateLevels
{
    // 0 pembe, 1 mor, 2 nude (baz kat), 3 kırmızı, 4 parlatıcı (buz mavisi), 5 altın, 6 nane, 7 mürdüm
    static readonly string[] Palette =
    {
        "#FF7EB6", "#B07CFF", "#F2C9A0", "#E8364F", "#9EE6FF", "#F5C542", "#6EE7B7", "#6B3A5B"
    };

    class Spec
    {
        public string Title;
        public string[] Art;          // her karakter bir hücrenin renk katmanı, '.' boş
        public char BaseLayer = ' ';  // doluysa tüm dolu hücrelerin altına baz kat eklenir
        public string[] Top;          // opsiyonel üst katman (parlatıcı vb.), '.' = yok
        public string[] Drying;       // opsiyonel kuruma haritası: rakam = kaç hamle ıslak, '.' = kuru
        public LevelBuilder.Options Opt = new LevelBuilder.Options();
        public bool Hard;
    }

    public static void Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : "Assets/GlowFlow/Resources/Levels";
        Directory.CreateDirectory(outDir);

        var specs = new List<Spec>
        {
            new Spec { Title = "İlk Oje", Art = new[] {
                "000000",
                "000000",
                "111111",
                "111111",
                "000000",
                "000000" },
                Opt = { ShotsPerBottle = 12, QueueColumns = 2, DockSlots = 5 } },

            new Spec { Title = "Kalp", Art = new[] {
                ".33.33.",
                "3003003",
                "3000003",
                "3000003",
                ".30003.",
                "..303..",
                "...3..." },
                Opt = { ShotsPerBottle = 8, QueueColumns = 2, DockSlots = 5 } },

            new Spec { Title = "Ruj", Art = new[] {
                "..33..",
                ".3333.",
                ".3333.",
                ".5555.",
                ".7777.",
                ".7777.",
                ".7777.",
                ".7777." },
                Opt = { ShotsPerBottle = 8, QueueColumns = 3, DockSlots = 5 } },

            new Spec { Title = "Baz Kat", BaseLayer = '2', Art = new[] {
                "..0000..",
                ".000000.",
                ".000000.",
                ".000000.",
                ".000000.",
                ".000000.",
                "..0000.." },
                Opt = { ShotsPerBottle = 10, QueueColumns = 3, DockSlots = 5 } },

            new Spec { Title = "Çiçek", Art = new[] {
                "..11.11..",
                ".1111111.",
                ".1115111.",
                "..15551..",
                ".1115111.",
                ".1111111.",
                "..11611..",
                "....6....",
                "...666..." },
                Opt = { ShotsPerBottle = 9, QueueColumns = 3, DockSlots = 4 } },

            new Spec { Title = "Parıltı", Art = new[] {
                "....5....",
                "...555...",
                "555555555",
                ".5555555.",
                "..55155..",
                ".5551555.",
                ".55...55.",
                "5.......5" },
                Opt = { ShotsPerBottle = 10, QueueColumns = 3, DockSlots = 4, GlitterChance = 0.5f } },

            new Spec { Title = "Far Paleti", BaseLayer = '7', Art = new[] {
                "00.11.33",
                "00.11.33",
                "........",
                "55.66.44",
                "55.66.44",
                "........",
                "11.33.00",
                "11.33.00" },
                Opt = { ShotsPerBottle = 8, QueueColumns = 3, DockSlots = 4 } },

            new Spec { Title = "Ombre Saç", Art = new[] {
                "77777777",
                "77777777",
                "11111111",
                "11111111",
                "00000000",
                "00000000",
                "55555555" },
                Top = new[] {
                "........",
                ".4....4.",
                "........",
                "...44...",
                "........",
                ".4....4.",
                "........" },
                Opt = { ShotsPerBottle = 10, QueueColumns = 3, DockSlots = 4, GlitterChance = 0.2f } },

            new Spec { Title = "Dudak", BaseLayer = '2', Art = new[] {
                "...33.33...",
                "..3333333..",
                ".333333333.",
                "77777777777",
                ".333333333.",
                "..3333333..",
                "....333...." },
                Top = new[] {
                "...........",
                "...4...4...",
                "...........",
                "...........",
                "....444....",
                "...........",
                "..........." },
                Opt = { ShotsPerBottle = 10, QueueColumns = 3, DockSlots = 4, GlitterChance = 0.2f } },

            new Spec { Title = "Glow Portre", Hard = true, Art = new[] {
                "..777777..",
                ".77777777.",
                "7722222277",
                "7262222627",
                "7222222227",
                "7222332227",
                ".72233227.",
                "..722227..",
                "...1111...",
                "..111111.." },
                Top = new[] {
                "..........",
                "..........",
                "..........",
                "..4....4..",
                "..........",
                "..........",
                "..........",
                "..........",
                "...5..5...",
                ".........." },
                Opt = { ShotsPerBottle = 12, QueueColumns = 4, DockSlots = 3, GlitterChance = 0.25f } },

            new Spec { Title = "Taze Manikür", Art = new[] {
                "00.11.33",
                "00.11.33",
                "00.11.33",
                "00.11.33",
                "00.11.33",
                "55555555",
                "55555555" },
                Drying = new[] {
                "2......2",
                "........",
                "...33...",
                "........",
                "........",
                "4......4",
                "........" },
                Opt = { ShotsPerBottle = 8, QueueColumns = 3, DockSlots = 4 } },

            new Spec { Title = "Islak Parlatıcı", Art = new[] {
                "..777..",
                "..777..",
                "...5...",
                ".00000.",
                "0000000",
                "0000000",
                "0000000",
                "0000000",
                ".00000." },
                Top = new[] {
                ".......",
                ".......",
                ".......",
                ".......",
                ".4.....",
                ".4.....",
                ".4.....",
                ".......",
                "......." },
                Drying = new[] {
                ".......",
                ".......",
                ".......",
                ".......",
                ".3.....",
                ".......",
                "....2..",
                ".......",
                "......." },
                Opt = { ShotsPerBottle = 9, QueueColumns = 3, DockSlots = 4 } },

            new Spec { Title = "Yıldız Tırnak", BaseLayer = '1', Art = new[] {
                "....5....",
                "....5....",
                "...555...",
                "555555555",
                ".5555555.",
                "..55555..",
                "..55.55..",
                ".55...55.",
                "55.....55" },
                Drying = new[] {
                ".........",
                ".........",
                "....3....",
                ".........",
                "....4....",
                ".........",
                ".........",
                ".........",
                "........." },
                Opt = { ShotsPerBottle = 10, QueueColumns = 3, DockSlots = 4, GlitterChance = 0.4f } },

            new Spec { Title = "Kedi Göz", BaseLayer = '2', Art = new[] {
                "..777777..",
                ".77666677.",
                "7766666677",
                "7666116667",
                "7766666677",
                ".77666677.",
                "..777777.." },
                Top = new[] {
                "..........",
                "..........",
                "...4......",
                "..........",
                "......4...",
                "..........",
                ".........." },
                Drying = new[] {
                "..4....4..",
                "..........",
                "..........",
                ".....3....",
                "..........",
                "..........",
                "..4....4.." },
                Opt = { ShotsPerBottle = 10, QueueColumns = 3, DockSlots = 4, GlitterChance = 0.2f } },

            new Spec { Title = "Gala Gecesi", Hard = true, Art = new[] {
                "0000000000",
                "0333333330",
                "0355555530",
                "0351111530",
                "0351661530",
                "0351661530",
                "0351111530",
                "0355555530",
                "0333333330",
                "0000000000" },
                Top = new[] {
                "4........4",
                "..........",
                "..........",
                "..........",
                "..........",
                "..........",
                "..........",
                "..........",
                "..........",
                "4........4" },
                Drying = new[] {
                "..........",
                "..........",
                "..........",
                "..........",
                "....55....",
                "....55....",
                "..........",
                "..........",
                "..........",
                ".........." },
                Opt = { ShotsPerBottle = 12, QueueColumns = 4, DockSlots = 3, GlitterChance = 0.25f } },
        };

        for (int i = 0; i < specs.Count; i++)
        {
            var s = specs[i];
            s.Opt.Seed = 1000 + i;
            var pattern = ToPattern(i + 1, s);
            var level = LevelBuilder.Build(pattern, s.Opt);
            var report = GreedySolver.Solve(level);
            string path = Path.Combine(outDir, string.Format("level_{0:000}.json", level.id));
            File.WriteAllText(path, ToJson(level), new UTF8Encoding(false));
            Console.WriteLine("{0,-12} {1,2}x{2,-2} şişe:{3,2} hamle:{4,2} dock-pik:{5} -> {6}",
                level.title, level.width, level.height, level.bottles.Length, report.Moves, report.PeakDockUse, path);
        }
    }

    static LevelData ToPattern(int id, Spec s)
    {
        int h = s.Art.Length, w = s.Art[0].Length;
        var rows = new string[h];
        for (int y = 0; y < h; y++)
        {
            if (s.Art[y].Length != w) throw new Exception(s.Title + ": satır " + y + " genişliği hatalı");
            var tokens = new string[w];
            for (int x = 0; x < w; x++)
            {
                char c = s.Art[y][x];
                if (c == '.') { tokens[x] = "."; continue; }
                var sb = new StringBuilder();                     // ilk karakter = en üst katman
                if (s.Top != null && s.Top[y][x] != '.') sb.Append(s.Top[y][x]);
                sb.Append(c);
                if (s.BaseLayer != ' ') sb.Append(s.BaseLayer);
                tokens[x] = sb.ToString();
            }
            rows[y] = string.Join(" ", tokens);
        }
        string[] drying = null;
        if (s.Drying != null)
        {
            drying = new string[h];
            for (int y = 0; y < h; y++)
            {
                var tokens = new string[w];
                for (int x = 0; x < w; x++) tokens[x] = s.Drying[y][x].ToString();
                drying[y] = string.Join(" ", tokens);
            }
        }
        return new LevelData { id = id, title = s.Title, width = w, height = h, palette = Palette, rows = rows, hard = s.Hard, drying = drying };
    }

    // JsonUtility ile birebir uyumlu, elle yazılmış basit JSON.
    static string ToJson(LevelData l)
    {
        var sb = new StringBuilder();
        sb.Append("{\n");
        sb.AppendFormat("  \"id\": {0},\n  \"title\": \"{1}\",\n  \"width\": {2},\n  \"height\": {3},\n", l.id, l.title, l.width, l.height);
        sb.Append("  \"palette\": [" + string.Join(", ", Array.ConvertAll(l.palette, p => "\"" + p + "\"")) + "],\n");
        sb.Append("  \"rows\": [\n");
        for (int i = 0; i < l.rows.Length; i++)
            sb.Append("    \"" + l.rows[i] + "\"" + (i < l.rows.Length - 1 ? "," : "") + "\n");
        sb.Append("  ],\n");
        if (l.drying != null)
        {
            sb.Append("  \"drying\": [\n");
            for (int i = 0; i < l.drying.Length; i++)
                sb.Append("    \"" + l.drying[i] + "\"" + (i < l.drying.Length - 1 ? "," : "") + "\n");
            sb.Append("  ],\n");
        }
        sb.Append("  \"bottles\": [\n");
        for (int i = 0; i < l.bottles.Length; i++)
        {
            var b = l.bottles[i];
            sb.AppendFormat("    {{ \"color\": {0}, \"shots\": {1}, \"glitter\": {2}, \"column\": {3} }}{4}\n",
                b.color, b.shots, b.glitter ? "true" : "false", b.column, i < l.bottles.Length - 1 ? "," : "");
        }
        sb.Append("  ],\n");
        sb.AppendFormat("  \"queueColumns\": {0},\n  \"conveyorCapacity\": {1},\n  \"dockSlots\": {2},\n  \"hard\": {3}\n}}\n",
            l.queueColumns, l.conveyorCapacity, l.dockSlots, l.hard ? "true" : "false");
        return sb.ToString();
    }
}
