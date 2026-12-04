using System;
using System.Collections.Generic;
using System.Linq;

namespace GlowFlow.Core
{
    /// <summary>
    /// Bir piksel tasarımından (rows) şişeleri otomatik üretir ve levelın
    /// GreedySolver ile kazanılabilir olduğunu doğrular.
    /// Hem Editor araçları (PNG → level) hem de testler bunu kullanır.
    /// </summary>
    public static class LevelBuilder
    {
        public class Options
        {
            public int ShotsPerBottle = 10;
            public int QueueColumns = 3;
            public int ConveyorCapacity = 5;
            public int DockSlots = 5;
            public float GlitterChance = 0f;  // 0..1, sadece ateşi 6+ olan şişelerde
            public int Seed = 1;
            public int MaxAttempts = 200;
        }

        /// <summary>Şişeleri üretir; çözücü kazanana kadar farklı karıştırmaları dener.</summary>
        public static LevelData Build(LevelData pattern, Options o)
        {
            var rng = new Random(o.Seed);
            for (int attempt = 0; attempt < o.MaxAttempts; attempt++)
            {
                var level = Clone(pattern);
                level.queueColumns = o.QueueColumns;
                level.conveyorCapacity = o.ConveyorCapacity;
                level.dockSlots = o.DockSlots;
                level.bottles = MakeBottles(level, o, rng);

                if (GreedySolver.Solve(level).Won) return level;
            }
            throw new InvalidOperationException("Level " + pattern.id + " için çözülebilir bir dizilim bulunamadı");
        }

        private static BottleData[] MakeBottles(LevelData level, Options o, Random rng)
        {
            var counts = Board.FromLevel(level).CountLayersByColor();
            var list = new List<BottleData>();
            foreach (var kv in counts.OrderBy(k => k.Key))
            {
                int remaining = kv.Value;
                while (remaining > 0)
                {
                    int shots = Math.Min(o.ShotsPerBottle, remaining);
                    // Son parça çok küçükse bir öncekine ekle (1-2 atışlık şişeler sıkıcı).
                    if (remaining - shots > 0 && remaining - shots < 3) shots = remaining;
                    remaining -= shots;
                    list.Add(new BottleData
                    {
                        color = kv.Key,
                        shots = shots,
                        glitter = shots >= 6 && rng.NextDouble() < o.GlitterChance
                    });
                }
            }

            // Fisher–Yates karıştırma, sonra sütunlara sırayla dağıt.
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = list[i]; list[i] = list[j]; list[j] = t;
            }
            for (int i = 0; i < list.Count; i++) list[i].column = i % Math.Max(1, o.QueueColumns);
            return list.ToArray();
        }

        public static LevelData Clone(LevelData src)
        {
            return new LevelData
            {
                id = src.id,
                title = src.title,
                width = src.width,
                height = src.height,
                palette = (string[])src.palette.Clone(),
                rows = (string[])src.rows.Clone(),
                bottles = src.bottles == null ? new BottleData[0] : src.bottles.Select(b => new BottleData
                {
                    color = b.color, shots = b.shots, glitter = b.glitter, column = b.column
                }).ToArray(),
                queueColumns = src.queueColumns,
                conveyorCapacity = src.conveyorCapacity,
                dockSlots = src.dockSlots,
                hard = src.hard,
                drying = src.drying == null ? null : (string[])src.drying.Clone()
            };
        }
    }

    /// <summary>
    /// Basit otomatik oyuncu: her an, şu anda en çok hedefe isabet edebilecek şişeyi gönderir.
    /// Gerçek oyuncu bundan daha iyi ya da kötü oynayabilir; amaç "en az bir çözüm var" demek
    /// ve kabaca zorluk ölçmek (kaç hamle, dock ne kadar doldu).
    /// </summary>
    public static class GreedySolver
    {
        public struct Report
        {
            public bool Won;
            public int Moves;
            public int Steps;
            public int PeakDockUse;
        }

        public static Report Solve(LevelData level, int maxSteps = 20000)
        {
            return Solve(new GameSimulation(level), maxSteps);
        }

        /// <summary>Verilen durumdan devam ederek oynar (sim değişir). Moves toplam hamledir (öncekiler dahil).</summary>
        public static Report Solve(GameSimulation sim, int maxSteps = 20000)
        {
            var r = new Report();
            while (sim.Result == GameResult.Playing && r.Steps < maxSteps)
            {
                TryBestLaunch(sim);
                sim.Step();
                r.Steps++;
                int used = sim.Dock.Count - sim.FreeDockSlots;
                if (used > r.PeakDockUse) r.PeakDockUse = used;

                if (sim.Conveyor.Count == 0 && !HasAnyLaunchable(sim)) break; // kilitlendi
            }
            r.Won = sim.Result == GameResult.Won;
            r.Moves = sim.MovesUsed;
            return r;
        }

        private static bool HasAnyLaunchable(GameSimulation sim)
        {
            for (int c = 0; c < sim.Columns.Count; c++) if (sim.FrontOfColumn(c) != null) return true;
            foreach (var b in sim.Dock) if (b != null) return true;
            return false;
        }

        public static void TryBestLaunch(GameSimulation sim)
        {
            if (!sim.CanLaunch()) return;
            var exposed = ExposedTargetsByColor(sim);

            int bestScore = 0, bestColumn = -1, bestDock = -1;
            for (int i = 0; i < sim.Dock.Count; i++)
            {
                var b = sim.Dock[i];
                if (b == null) continue;
                int s = Score(b, exposed);
                if (s > bestScore) { bestScore = s; bestDock = i; bestColumn = -1; }
            }
            for (int c = 0; c < sim.Columns.Count; c++)
            {
                var b = sim.FrontOfColumn(c);
                if (b == null) continue;
                int s = Score(b, exposed);
                if (s > bestScore) { bestScore = s; bestColumn = c; bestDock = -1; }
            }

            if (bestDock >= 0) { sim.TryLaunchFromDock(bestDock); return; }
            if (bestColumn >= 0) { sim.TryLaunchFromColumn(bestColumn); return; }

            // Islak hücre kurusun diye hamle gerekiyorsa önce dock'taki şişeyi tekrar gönder (yer kaybetmez).
            if (sim.Conveyor.Count == 0 && sim.Board.AnyDrying)
                for (int i = 0; i < sim.Dock.Count; i++)
                    if (sim.Dock[i] != null && sim.TryLaunchFromDock(i)) return;

            // Hiçbir şişe şu an isabet edemiyor: konveyör boşsa ve dock'ta yer varsa bir şişe "harca".
            if (sim.Conveyor.Count == 0 && sim.FreeDockSlots > 0)
                for (int c = 0; c < sim.Columns.Count; c++)
                    if (sim.TryLaunchFromColumn(c)) return;
        }

        private static int Score(Bottle b, Dictionary<int, int> exposed)
        {
            int n;
            exposed.TryGetValue(b.Color, out n);
            return Math.Min(n, b.Shots);
        }

        /// <summary>Konveyör düğümlerinden görünen (ilk dolu hücre) üst renklerin sayısı.</summary>
        public static Dictionary<int, int> ExposedTargetsByColor(GameSimulation sim)
        {
            var seen = new HashSet<int>();
            var result = new Dictionary<int, int>();
            foreach (var node in sim.Path.Nodes)
            {
                int x = node.X + node.Dx, y = node.Y + node.Dy;
                while (sim.Board.InBounds(x, y) && sim.Board.IsEmpty(x, y)) { x += node.Dx; y += node.Dy; }
                if (!sim.Board.InBounds(x, y) || sim.Board.IsDrying(x, y)) continue;
                int key = y * sim.Board.Width + x;
                if (!seen.Add(key)) continue;
                int color = sim.Board.TopColor(x, y);
                int n;
                result.TryGetValue(color, out n);
                result[color] = n + 1;
            }
            return result;
        }
    }
}
