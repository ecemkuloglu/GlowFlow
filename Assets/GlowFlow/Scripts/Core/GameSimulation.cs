using System;
using System.Collections.Generic;

namespace GlowFlow.Core
{
    public enum GameResult { Playing, Won, Lost }

    /// <summary>
    /// Oyunun saf (Unity'siz) kuralları. Görsel katman sadece bu sınıfı çağırır ve olaylarını dinler.
    ///
    /// Akış:
    ///  1. Oyuncu bir sütunun en önündeki şişeye (ya da dock'taki bir şişeye) dokunur → şişe konveyöre çıkar.
    ///  2. Her Step()'te konveyördeki şişeler bir düğüm ilerler ve içeri doğru ateş eder:
    ///     o çizgideki İLK dolu hücrenin üst katmanı şişenin rengiyle aynıysa katman silinir, ateş 1 azalır.
    ///  3. Glitter şişe isabet ettiğinde, hedefin 8 komşusundaki aynı renk üst katmanları da siler.
    ///  4. Ateşi biten şişe oyundan çıkar. Turunu ateşi bitmeden tamamlayan şişe dock'a iner.
    ///  5. Dock doluyken bir şişe daha inmek zorunda kalırsa → KAYIP. Tahta temizlenirse → KAZANÇ.
    ///  6. Kuruma hücreleri: ıslak hücre çizgiyi kapatır ama vurulamaz. Her fırlatma (hamle) ıslak
    ///     hücreleri 1 kurutur; sayaç 0 olunca hücre normal hücre gibi boyanabilir.
    ///  7. Kayıptan sonra Continue() dock'a +1 slot ekler ve inemeyen şişeyi oraya koyup oyunu sürdürür.
    /// </summary>
    public class GameSimulation
    {
        public readonly LevelData Level;
        public readonly Board Board;
        public readonly ConveyorPath Path;
        public readonly List<Bottle> AllBottles = new List<Bottle>();
        public readonly List<List<Bottle>> Columns = new List<List<Bottle>>(); // index 0 = en öndeki
        public readonly List<Bottle> Conveyor = new List<Bottle>();
        public readonly List<Bottle> Dock = new List<Bottle>(); // null = boş slot

        public GameResult Result { get; private set; }
        public int MovesUsed { get; private set; }
        /// <summary>Kayıptan sonra kaç kez devam edildi (yıldız hesabı için).</summary>
        public int ContinuesUsed { get; private set; }

        /// <summary>Kaybettiren şişe: turunu bitirdi ama dock'ta yer bulamadı.</summary>
        private Bottle _stranded;
        private readonly List<int> _justDried = new List<int>();

        // Görsel katman için olaylar
        public event Action<Bottle, int, int> OnShot;          // şişe, hedef x, hedef y
        public event Action<Bottle> OnBottleLaunched;
        public event Action<Bottle, int> OnBottleDocked;       // şişe, dock slotu
        public event Action<Bottle> OnBottleFinished;
        public event Action<GameResult> OnGameEnded;
        public event Action<int, int> OnCellDried;             // x, y
        public event Action OnContinued;

        public GameSimulation(LevelData level)
        {
            Level = level;
            Board = Board.FromLevel(level);
            Path = new ConveyorPath(level.width, level.height);
            for (int i = 0; i < Math.Max(1, level.dockSlots); i++) Dock.Add(null);

            int columns = Math.Max(1, level.queueColumns);
            for (int i = 0; i < columns; i++) Columns.Add(new List<Bottle>());

            for (int i = 0; i < level.bottles.Length; i++)
            {
                var b = new Bottle(i, level.bottles[i]);
                AllBottles.Add(b);
                Columns[Math.Min(Math.Max(b.Column, 0), columns - 1)].Add(b);
            }
            Result = Board.IsCleared ? GameResult.Won : GameResult.Playing;
        }

        public Bottle FrontOfColumn(int column)
        {
            if (column < 0 || column >= Columns.Count) return null;
            var col = Columns[column];
            return col.Count > 0 ? col[0] : null;
        }

        public bool CanLaunch()
        {
            if (Result != GameResult.Playing) return false;
            if (Conveyor.Count >= Level.conveyorCapacity) return false;
            // Giriş düğümü (0) boş olmalı ki şişeler üst üste binmesin.
            foreach (var b in Conveyor) if (b.PathIndex == 0) return false;
            return true;
        }

        public bool TryLaunchFromColumn(int column)
        {
            var b = FrontOfColumn(column);
            if (b == null || !CanLaunch()) return false;
            Columns[column].RemoveAt(0);
            Launch(b);
            return true;
        }

        public bool TryLaunchFromDock(int slot)
        {
            if (slot < 0 || slot >= Dock.Count || Dock[slot] == null || !CanLaunch()) return false;
            var b = Dock[slot];
            Dock[slot] = null;
            Launch(b);
            return true;
        }

        private void Launch(Bottle b)
        {
            b.State = BottleState.Conveyor;
            b.PathIndex = 0;
            b.StepsThisLap = 0;
            Conveyor.Add(b);
            MovesUsed++;
            TickDrying();
            if (OnBottleLaunched != null) OnBottleLaunched(b);
            // Giriş düğümünde de hemen ateş eder.
            Fire(b);
            if (b.Shots == 0) Finish(b);
            CheckWin();
        }

        /// <summary>Konveyörü bir adım ilerletir. GameController bunu sabit aralıkla çağırır.</summary>
        public void Step()
        {
            if (Result != GameResult.Playing) return;

            // Kopya üzerinde dön: Finish/Dock listeyi değiştirir.
            var moving = Conveyor.ToArray();
            foreach (var b in moving)
            {
                if (b.State != BottleState.Conveyor) continue;

                b.StepsThisLap++;
                if (b.StepsThisLap >= Path.Length)
                {
                    // Tur tamamlandı ve hâlâ ateşi var → dock'a in.
                    if (!SendToDock(b)) { _stranded = b; Lose(); return; }
                    continue;
                }

                b.PathIndex = (b.PathIndex + 1) % Path.Length;
                Fire(b);
                if (b.Shots == 0) Finish(b);
                if (CheckWin()) return;
            }
        }

        private void Fire(Bottle b)
        {
            if (b.Shots <= 0) return;
            var node = Path.Nodes[b.PathIndex];
            int x = node.X + node.Dx, y = node.Y + node.Dy;

            // Çizgideki ilk dolu hücreyi bul.
            while (Board.InBounds(x, y) && Board.IsEmpty(x, y)) { x += node.Dx; y += node.Dy; }
            if (!Board.InBounds(x, y)) return;
            if (Board.IsDrying(x, y)) return; // ıslak hücre çizgiyi kapatır
            if (Board.TopColor(x, y) != b.Color) return; // başka renk önünü kapatıyor

            Hit(b, x, y);

            if (b.Glitter)
            {
                for (int oy = -1; oy <= 1 && b.Shots > 0; oy++)
                    for (int ox = -1; ox <= 1 && b.Shots > 0; ox++)
                    {
                        if (ox == 0 && oy == 0) continue;
                        int nx = x + ox, ny = y + oy;
                        if (Board.InBounds(nx, ny) && !Board.IsDrying(nx, ny) && Board.TopColor(nx, ny) == b.Color)
                            Hit(b, nx, ny);
                    }
            }
        }

        private void Hit(Bottle b, int x, int y)
        {
            Board.RemoveTop(x, y);
            b.Shots--;
            if (OnShot != null) OnShot(b, x, y);
        }

        private bool SendToDock(Bottle b)
        {
            for (int i = 0; i < Dock.Count; i++)
            {
                if (Dock[i] != null) continue;
                Conveyor.Remove(b);
                Dock[i] = b;
                b.State = BottleState.Dock;
                if (OnBottleDocked != null) OnBottleDocked(b, i);
                return true;
            }
            return false;
        }

        private void Finish(Bottle b)
        {
            Conveyor.Remove(b);
            b.State = BottleState.Done;
            if (OnBottleFinished != null) OnBottleFinished(b);
        }

        private bool CheckWin()
        {
            if (!Board.IsCleared) return false;
            Result = GameResult.Won;
            if (OnGameEnded != null) OnGameEnded(Result);
            return true;
        }

        private void Lose()
        {
            Result = GameResult.Lost;
            if (OnGameEnded != null) OnGameEnded(Result);
        }

        private void TickDrying()
        {
            _justDried.Clear();
            Board.TickDrying(_justDried);
            if (OnCellDried == null) return;
            foreach (int i in _justDried) OnCellDried(i % Board.Width, i / Board.Width);
        }

        /// <summary>Booster: dock'a +1 slot (rewarded reklam ödülü için).</summary>
        public void AddDockSlot() { Dock.Add(null); }

        public bool CanContinue { get { return Result == GameResult.Lost && _stranded != null; } }

        /// <summary>
        /// Kayıp anından devam: dock'a +1 slot ekler, inemeyen şişeyi oraya indirir ve oyunu sürdürür.
        /// Tahta, kuyruk ve konveyördeki diğer şişeler olduğu gibi kalır.
        /// </summary>
        public bool Continue()
        {
            if (!CanContinue) return false;
            AddDockSlot();
            Result = GameResult.Playing;
            var b = _stranded;
            _stranded = null;
            SendToDock(b);
            ContinuesUsed++;
            if (OnContinued != null) OnContinued();
            return true;
        }

        public int FreeDockSlots
        {
            get { int n = 0; foreach (var b in Dock) if (b == null) n++; return n; }
        }
    }
}
