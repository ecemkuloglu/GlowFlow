using System.IO;
using GlowFlow.Core;
using NUnit.Framework;
using UnityEngine;

namespace GlowFlow.Tests
{
    public class GameSimulationTests
    {
        private static LevelData Level(string[] rows, BottleData[] bottles, int dock = 3, int conveyor = 5, int columns = 1)
        {
            return new LevelData
            {
                id = 999, title = "test",
                width = CellCodec.SplitRow(rows[0]).Length, height = rows.Length,
                palette = new[] { "#FF0000", "#00FF00", "#0000FF" },
                rows = rows, bottles = bottles,
                dockSlots = dock, conveyorCapacity = conveyor, queueColumns = columns
            };
        }

        private static void RunUntilDone(GameSimulation sim, int maxSteps = 1000)
        {
            for (int i = 0; i < maxSteps && sim.Result == GameResult.Playing && sim.Conveyor.Count > 0; i++) sim.Step();
        }

        [Test]
        public void SingleColorBoard_IsClearedByMatchingBottle()
        {
            var sim = new GameSimulation(Level(new[] { "0 0", "0 0" },
                new[] { new BottleData { color = 0, shots = 4, column = 0 } }));

            Assert.IsTrue(sim.TryLaunchFromColumn(0));
            RunUntilDone(sim);

            Assert.AreEqual(GameResult.Won, sim.Result);
            Assert.AreEqual(0, sim.Board.RemainingLayers);
        }

        [Test]
        public void TopLayerMustBeClearedBeforeLayerBelow()
        {
            // Tek hücre: üstte renk 1, altta renk 0.
            var sim = new GameSimulation(Level(new[] { "10" }, new[]
            {
                new BottleData { color = 0, shots = 1, column = 0 },
                new BottleData { color = 1, shots = 1, column = 0 }
            }));

            sim.TryLaunchFromColumn(0); // renk 0 şişesi: üst katman 1 olduğu için vuramaz
            RunUntilDone(sim);
            Assert.AreEqual(BottleState.Dock, sim.AllBottles[0].State);
            Assert.AreEqual(2, sim.Board.RemainingLayers);

            sim.TryLaunchFromColumn(0); // renk 1 şişesi üst katmanı siler
            RunUntilDone(sim);
            Assert.AreEqual(1, sim.Board.RemainingLayers);

            sim.TryLaunchFromDock(0);   // dock'taki renk 0 şişesi artık vurabilir
            RunUntilDone(sim);
            Assert.AreEqual(GameResult.Won, sim.Result);
        }

        [Test]
        public void BottleOnlyHitsFirstFilledCellInLine()
        {
            // Tek satır: sol hücre renk 1, sağ hücre renk 0. Renk 0 şişesi soldan bakınca 1'e takılır,
            // ama sağdan bakınca 0'ı görür → yine de temizler.
            var sim = new GameSimulation(Level(new[] { "1 0" }, new[]
            {
                new BottleData { color = 0, shots = 1, column = 0 }
            }));
            sim.TryLaunchFromColumn(0);
            RunUntilDone(sim);
            Assert.AreEqual(-1, sim.Board.TopColor(1, 0));
            Assert.AreEqual(1, sim.Board.TopColor(0, 0));
        }

        [Test]
        public void FullDock_CausesLoss()
        {
            // Hiçbir şişe vuramaz (tahtada sadece renk 2 var), dock 1 slot → ikinci şişe kaybettirir.
            var sim = new GameSimulation(Level(new[] { "2" }, new[]
            {
                new BottleData { color = 0, shots = 1, column = 0 },
                new BottleData { color = 1, shots = 1, column = 0 },
                new BottleData { color = 2, shots = 1, column = 0 }
            }, dock: 1));

            sim.TryLaunchFromColumn(0);
            RunUntilDone(sim);
            Assert.AreEqual(GameResult.Playing, sim.Result);

            sim.TryLaunchFromColumn(0);
            RunUntilDone(sim);
            Assert.AreEqual(GameResult.Lost, sim.Result);
        }

        [Test]
        public void GlitterBottle_ClearsMatchingNeighbours()
        {
            var sim = new GameSimulation(Level(new[] { "0 0 0", "0 0 0", "0 0 0" }, new[]
            {
                new BottleData { color = 0, shots = 9, glitter = true, column = 0 }
            }));
            sim.TryLaunchFromColumn(0);
            // Giriş düğümü sol alt köşeye (0,2) ateş eder: hedef + 3 komşusu = 4 katman tek atışta gider.
            Assert.AreEqual(5, sim.Board.RemainingLayers);
            Assert.AreEqual(5, sim.AllBottles[0].Shots);

            RunUntilDone(sim);
            Assert.AreEqual(GameResult.Won, sim.Result);
            Assert.AreEqual(BottleState.Done, sim.AllBottles[0].State);
        }

        [Test]
        public void ConveyorCapacity_IsRespected()
        {
            var sim = new GameSimulation(Level(new[] { "0 0 0 0" }, new[]
            {
                new BottleData { color = 1, shots = 1, column = 0 },
                new BottleData { color = 1, shots = 1, column = 1 }
            }, conveyor: 1, columns: 2));

            Assert.IsTrue(sim.TryLaunchFromColumn(0));
            sim.Step();
            Assert.IsFalse(sim.TryLaunchFromColumn(1));
        }

        [Test]
        public void AddDockSlot_IncreasesCapacity()
        {
            var sim = new GameSimulation(Level(new[] { "0" }, new[] { new BottleData { color = 0, shots = 1 } }, dock: 2));
            sim.AddDockSlot();
            Assert.AreEqual(3, sim.Dock.Count);
            Assert.AreEqual(3, sim.FreeDockSlots);
        }

        [Test]
        public void LevelBuilder_ProducesSolvableLevel_WithExactShotCounts()
        {
            var pattern = Level(new[] { "0 1 0 1", "1 20 1 2", "0 1 0 1" }, new BottleData[0]);
            var level = LevelBuilder.Build(pattern, new LevelBuilder.Options { ShotsPerBottle = 3, DockSlots = 4, Seed = 7 });

            int shots = 0;
            foreach (var b in level.bottles) shots += b.shots;
            Assert.AreEqual(Board.FromLevel(level).RemainingLayers, shots);
            Assert.IsTrue(GreedySolver.Solve(level).Won);
        }
    
        // ---------------------------------------------------------------- Devam et

        [Test]
        public void Continue_AfterLoss_DocksStrandedBottleAndResumes()
        {
            var sim = new GameSimulation(Level(new[] { "2" }, new[]
            {
                new BottleData { color = 0, shots = 1, column = 0 },
                new BottleData { color = 1, shots = 1, column = 0 },
                new BottleData { color = 2, shots = 1, column = 0 }
            }, dock: 1));

            sim.TryLaunchFromColumn(0); RunUntilDone(sim);
            sim.TryLaunchFromColumn(0); RunUntilDone(sim);
            Assert.AreEqual(GameResult.Lost, sim.Result);
            Assert.IsTrue(sim.CanContinue);

            Assert.IsTrue(sim.Continue());
            Assert.AreEqual(GameResult.Playing, sim.Result);
            Assert.AreEqual(2, sim.Dock.Count);
            Assert.AreEqual(0, sim.FreeDockSlots);
            Assert.AreEqual(BottleState.Dock, sim.AllBottles[1].State);
            Assert.AreEqual(0, sim.Conveyor.Count);
            Assert.AreEqual(1, sim.Columns[0].Count, "kuyruk korunmalı");
            Assert.IsFalse(sim.CanContinue);

            sim.TryLaunchFromColumn(0); RunUntilDone(sim);
            Assert.AreEqual(GameResult.Won, sim.Result);
            Assert.AreEqual(1, sim.ContinuesUsed);
        }

        [Test]
        public void Continue_IsRejected_WhenNotLost()
        {
            var sim = new GameSimulation(Level(new[] { "0" }, new[] { new BottleData { color = 0, shots = 1 } }));
            Assert.IsFalse(sim.Continue());
            Assert.AreEqual(3, sim.Dock.Count, "slot eklenmemeli");
        }

        // ---------------------------------------------------------------- Kuruma hücreleri

        [Test]
        public void DryingCell_BlocksShotsUntilEnoughMoves()
        {
            var level = Level(new[] { "0 0" }, new[] { new BottleData { color = 0, shots = 2, column = 0 } });
            level.drying = new[] { "2 ." };
            var sim = new GameSimulation(level);
            int dried = 0;
            sim.OnCellDried += (x, y) => { dried++; Assert.AreEqual(0, x); };
            Assert.IsTrue(sim.Board.IsDrying(0, 0));

            // Hamle 1: sayaç 2→1, sol hücre hâlâ ıslak → sadece sağ hücre temizlenir, şişe dock'a iner.
            sim.TryLaunchFromColumn(0); RunUntilDone(sim);
            Assert.AreEqual(1, sim.Board.DryingTurns(0, 0));
            Assert.AreEqual(0, sim.Board.TopColor(0, 0));
            Assert.IsTrue(sim.Board.IsEmpty(1, 0));
            Assert.AreEqual(BottleState.Dock, sim.AllBottles[0].State);

            // Hamle 2: sayaç 1→0, hücre kurur ve vurulur.
            sim.TryLaunchFromDock(0); RunUntilDone(sim);
            Assert.AreEqual(1, dried);
            Assert.AreEqual(GameResult.Won, sim.Result);
        }

        [Test]
        public void DryingCell_BlocksLineBehindIt()
        {
            // Sağdan bakan şişe ıslak (1,0)'a takılır ve arkasındaki (0,0)'ı göremez.
            var level = Level(new[] { "0 0" }, new BottleData[0]);
            level.drying = new[] { ". 9" };
            var sim = new GameSimulation(level);
            var exposed = GreedySolver.ExposedTargetsByColor(sim);
            Assert.AreEqual(1, exposed[0], "sadece (0,0) üstten/alttan/soldan görünür");
        }

        [Test]
        public void GlitterBottle_SkipsDryingNeighbours()
        {
            var level = Level(new[] { "0 0" }, new[] { new BottleData { color = 0, shots = 2, glitter = true } });
            level.drying = new[] { ". 5" };
            var sim = new GameSimulation(level);
            sim.TryLaunchFromColumn(0); // giriş (0,0)'a ateş eder; komşu (1,0) ıslak
            Assert.IsTrue(sim.Board.IsEmpty(0, 0));
            Assert.AreEqual(0, sim.Board.TopColor(1, 0));
        }

        [Test]
        public void DryingMap_WithWrongShape_Throws()
        {
            var level = Level(new[] { "0 0" }, new BottleData[0]);
            level.drying = new[] { "1" };
            Assert.Throws<System.FormatException>(() => new GameSimulation(level));
        }

        // ---------------------------------------------------------------- Yıldızlar

        [Test]
        public void StarRating_DependsOnMovesAndContinues()
        {
            Assert.AreEqual(3, StarRating.For(10, 10, 0));
            Assert.AreEqual(3, StarRating.For(10, 12, 0));
            Assert.AreEqual(2, StarRating.For(10, 13, 0));
            Assert.AreEqual(2, StarRating.For(10, 15, 0));
            Assert.AreEqual(1, StarRating.For(10, 16, 0));
            Assert.AreEqual(1, StarRating.For(10, 10, 1));
            Assert.AreEqual(3, StarRating.For(3, 4, 0));
        }

        [Test]
        public void StarPar_IsAtLeastBottleCount_AndAtLeastSolverMoves()
        {
            // Islak hücre 3 hamle istiyor ama tek şişe var → par çözücünün hamlesi kadar olmalı.
            var level = Level(new[] { "0" }, new[] { new BottleData { color = 0, shots = 1 } });
            level.drying = new[] { "3" };
            var report = GreedySolver.Solve(level);
            Assert.IsTrue(report.Won);
            Assert.AreEqual(3, report.Moves);
            Assert.AreEqual(3, StarRating.Par(level));

            var simple = Level(new[] { "0 0" }, new[] { new BottleData { color = 0, shots = 2 } });
            Assert.AreEqual(1, StarRating.Par(simple));
        }

        // ---------------------------------------------------------------- Gönderilen leveller

        [Test]
        public void AllShippedLevels_AreSolvable_AndShotsMatchLayers()
        {
            var dir = Path.Combine(Application.dataPath, "GlowFlow/Resources/Levels");
            var files = Directory.GetFiles(dir, "level_*.json");
            Assert.GreaterOrEqual(files.Length, 10);
            foreach (var f in files)
            {
                var level = JsonUtility.FromJson<LevelData>(File.ReadAllText(f));
                int shots = 0;
                foreach (var b in level.bottles) shots += b.shots;
                Assert.AreEqual(Board.FromLevel(level).RemainingLayers, shots, Path.GetFileName(f) + " atış sayısı");
                Assert.IsTrue(GreedySolver.Solve(level).Won, Path.GetFileName(f) + " çözülemedi");
            }
        }
}
}
