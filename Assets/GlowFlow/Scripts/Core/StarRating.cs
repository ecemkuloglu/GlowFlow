using System;

namespace GlowFlow.Core
{
    /// <summary>
    /// Level sonu yıldız puanı (1-3). Ölçü: kullanılan hamle (fırlatma) sayısı.
    ///
    /// Par (hedef hamle) = max(şişe sayısı, otomatik çözücünün hamlesi). Böylece kuruma hücreli ya da
    /// katmanlı levellar, hamle gerektirdikleri için cezalandırılmaz; eşikler her levelda kendiliğinden ayarlanır.
    ///   3 ★ : hamle ≤ par + %15 pay
    ///   2 ★ : hamle ≤ par + %50 pay
    ///   1 ★ : kazanmak yeterli
    /// Reklamla devam edilen levelda en fazla 1 ★, ipucu kullanılan levelda en fazla 2 ★ verilir.
    /// </summary>
    public static class StarRating
    {
        public static int Par(LevelData level)
        {
            int bottles = level.bottles == null ? 0 : level.bottles.Length;
            var report = GreedySolver.Solve(level);
            return report.Won ? Math.Max(bottles, report.Moves) : bottles;
        }

        public static int ThreeStarMoves(int par) { return par + (int)Math.Ceiling(par * 0.15); }
        public static int TwoStarMoves(int par) { return par + (int)Math.Ceiling(par * 0.5); }

        public static int For(int par, int movesUsed, int continuesUsed, int hintsUsed = 0)
        {
            if (continuesUsed > 0) return 1;
            if (movesUsed <= ThreeStarMoves(par)) return hintsUsed > 0 ? 2 : 3;
            if (movesUsed <= TwoStarMoves(par)) return 2;
            return 1;
        }

        public static int For(GameSimulation sim, int par, int hintsUsed = 0)
        {
            if (sim.Result != GameResult.Won) return 0;
            return For(par, sim.MovesUsed, sim.ContinuesUsed, hintsUsed);
        }
    }
}
