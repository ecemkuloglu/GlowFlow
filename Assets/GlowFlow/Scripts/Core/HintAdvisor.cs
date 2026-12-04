using System.Collections.Generic;

namespace GlowFlow.Core
{
    /// <summary>
    /// İpucu: şu an yapılabilecek her hamleyi (her sütunun öndeki şişesi, dock'taki her şişe ve "bekle")
    /// oyunun kopyası üzerinde dener, sonrasını GreedySolver ile oynatır ve en iyi sonucu seçer.
    /// Sıralama: kazanan > kaybeden; kazananlar arasında daha az toplam hamle; eşitlikte fırlatma > bekleme.
    /// Hiçbir aday kazanmıyorsa, şu an en çok hedef vurabilecek şişe önerilir.
    /// </summary>
    public static class HintAdvisor
    {
        public enum Kind { None, LaunchColumn, LaunchDock, Wait }

        public struct Hint
        {
            public Kind Kind;
            public int Index;          // sütun ya da dock slotu
            public bool LeadsToWin;    // önerilen hamleden sonra çözücü kazanabiliyor mu
            public Bottle Bottle;      // asıl oyundaki şişe (Wait/None için null)

            public override string ToString() { return Kind + "(" + Index + ")" + (LeadsToWin ? " win" : ""); }
        }

        public static Hint Suggest(GameSimulation sim)
        {
            var none = new Hint { Kind = Kind.None, Index = -1 };
            if (sim.Result != GameResult.Playing) return none;

            var candidates = new List<Hint>();
            if (sim.CanLaunch())
            {
                for (int c = 0; c < sim.Columns.Count; c++)
                    if (sim.FrontOfColumn(c) != null)
                        candidates.Add(new Hint { Kind = Kind.LaunchColumn, Index = c, Bottle = sim.FrontOfColumn(c) });
                for (int i = 0; i < sim.Dock.Count; i++)
                    if (sim.Dock[i] != null)
                        candidates.Add(new Hint { Kind = Kind.LaunchDock, Index = i, Bottle = sim.Dock[i] });
            }
            // Konveyörde şişe varken beklemek anlamlıdır (şişeler önü açabilir).
            if (sim.Conveyor.Count > 0 || candidates.Count == 0)
                candidates.Add(new Hint { Kind = Kind.Wait, Index = -1 });

            Hint best = none;
            int bestMoves = int.MaxValue;
            foreach (var h in candidates)
            {
                var trial = sim.Replay();
                if (h.Kind == Kind.LaunchColumn) trial.TryLaunchFromColumn(h.Index);
                else if (h.Kind == Kind.LaunchDock) trial.TryLaunchFromDock(h.Index);
                else trial.Step(); // bir adım bekle, sonra çözücü devralsın

                var r = GreedySolver.Solve(trial);
                if (!r.Won) continue;
                bool better = r.Moves < bestMoves ||
                              (r.Moves == bestMoves && best.Kind == Kind.Wait && h.Kind != Kind.Wait);
                if (better)
                {
                    best = h;
                    best.LeadsToWin = true;
                    bestMoves = r.Moves;
                }
            }
            if (best.Kind != Kind.None) return best;
            return FallbackByExposure(sim, candidates);
        }

        private static Hint FallbackByExposure(GameSimulation sim, List<Hint> candidates)
        {
            var exposed = GreedySolver.ExposedTargetsByColor(sim);
            Hint best = new Hint { Kind = Kind.None, Index = -1 };
            int bestScore = 0;
            foreach (var h in candidates)
            {
                if (h.Bottle == null) continue;
                int n;
                exposed.TryGetValue(h.Bottle.Color, out n);
                int score = System.Math.Min(n, h.Bottle.Shots);
                if (score > bestScore) { bestScore = score; best = h; }
            }
            if (best.Kind == Kind.None && sim.Conveyor.Count > 0) best.Kind = Kind.Wait;
            return best;
        }
    }
}
