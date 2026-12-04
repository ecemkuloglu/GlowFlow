namespace GlowFlow.Core
{
    public enum BottleState
    {
        Queue,     // alttaki sütunlarda bekliyor
        Conveyor,  // tezgâhta (konveyörde) dönüyor
        Dock,      // turunu bitirdi, ateşi kaldı, bekleme slotunda
        Done       // ateşi bitti, oyundan çıktı
    }

    public class Bottle
    {
        public readonly int Id;
        public readonly int Color;
        public readonly bool Glitter;
        public readonly int Column;
        public int Shots;
        public BottleState State;

        /// <summary>Konveyördeki konum (perimeter node indeksi).</summary>
        public int PathIndex;
        /// <summary>Bu turda atılan adım sayısı; yol uzunluğuna ulaşınca tur biter.</summary>
        public int StepsThisLap;

        public Bottle(int id, BottleData data)
        {
            Id = id;
            Color = data.color;
            Shots = data.shots;
            Glitter = data.glitter;
            Column = data.column;
            State = BottleState.Queue;
        }
    }
}
