using System;
using System.Collections.Generic;

namespace GlowFlow.Core
{
    /// <summary>
    /// Salon meta oyunu: levellardan kazanılan yıldızlar, müşterilerin makeover adımlarına harcanır.
    /// Her müşterinin sıralı adımları vardır; bir adım ancak öncekiler bitince açılabilir.
    /// Bir müşterinin bütün adımları bitince sıradaki müşteri salona gelir.
    ///
    /// Kalıcı durum tek bir sayıdır (toplam tamamlanan adım) + harcanan yıldız;
    /// bu yüzden kaydı ve buluta taşınması basittir.
    /// </summary>
    public class Salon
    {
        public enum Feature { Hair, Skin, Eyes, Lips, Nails, Dress }

        public class Step
        {
            public readonly string Title;
            public readonly int Cost;
            public readonly Feature Feature;
            public Step(string title, int cost, Feature feature) { Title = title; Cost = cost; Feature = feature; }
        }

        public class Customer
        {
            public readonly string Name;
            public readonly string Wish;             // müşterinin isteği (kart alt yazısı)
            public readonly string HairColor, SkinColor, LipColor, NailColor, DressColor, EyeColor;
            public readonly Step[] Steps;

            public Customer(string name, string wish, string hair, string skin, string lips, string nails,
                string dress, string eyes, params Step[] steps)
            {
                Name = name; Wish = wish; HairColor = hair; SkinColor = skin; LipColor = lips;
                NailColor = nails; DressColor = dress; EyeColor = eyes; Steps = steps;
            }
        }

        /// <summary>Oyundaki müşteriler (sırayla gelir). Yeni müşteri eklemek için listeye eklemek yeter.</summary>
        public static readonly Customer[] Customers =
        {
            new Customer("Elif", "İlk randevusu var, doğal ve taze görünmek istiyor",
                "#8B5A3C", "#F2C9A0", "#E86A8A", "#FF7EB6", "#9EE6FF", "#5B3A29",
                new Step("Saç bakımı", 2, Feature.Hair),
                new Step("Cilt bakımı", 2, Feature.Skin),
                new Step("Pembe ruj", 3, Feature.Lips),
                new Step("Oje", 3, Feature.Nails)),

            new Customer("Zeynep", "Mezuniyet balosu için ışıltılı bir görünüm",
                "#2B1B17", "#D9A27A", "#E8364F", "#E8364F", "#B07CFF", "#3A2A20",
                new Step("Fön", 3, Feature.Hair),
                new Step("Göz makyajı", 3, Feature.Eyes),
                new Step("Kırmızı ruj", 3, Feature.Lips),
                new Step("Kırmızı oje", 4, Feature.Nails),
                new Step("Balo elbisesi", 5, Feature.Dress)),

            new Customer("Derya", "Düğün davetinde göz kamaştırmak istiyor",
                "#F5C542", "#F7D8C0", "#C9558A", "#F5C542", "#6EE7B7", "#2F6B4F",
                new Step("Topuz", 4, Feature.Hair),
                new Step("Cilt bakımı", 3, Feature.Skin),
                new Step("Smokey göz", 4, Feature.Eyes),
                new Step("Mürdüm ruj", 4, Feature.Lips),
                new Step("Altın oje", 5, Feature.Nails),
                new Step("Gece elbisesi", 6, Feature.Dress)),

            new Customer("Melis", "Sahneye çıkacak, unutulmaz olmalı",
                "#B07CFF", "#C68E68", "#FF7EB6", "#9EE6FF", "#FF7EB6", "#4B2E6B",
                new Step("Renkli saç", 5, Feature.Hair),
                new Step("Parlak göz", 5, Feature.Eyes),
                new Step("Glitter ruj", 5, Feature.Lips),
                new Step("Simli oje", 6, Feature.Nails),
                new Step("Sahne kostümü", 7, Feature.Dress)),
        };

        public int CompletedSteps { get; private set; }
        public int SpentStars { get; private set; }

        public Salon(int completedSteps, int spentStars)
        {
            CompletedSteps = Math.Max(0, Math.Min(completedSteps, TotalSteps));
            SpentStars = Math.Max(0, spentStars);
        }

        public static int TotalSteps
        {
            get { int n = 0; foreach (var c in Customers) n += c.Steps.Length; return n; }
        }

        public bool AllDone { get { return CompletedSteps >= TotalSteps; } }

        /// <summary>Şu anki müşteri indeksi (hepsi bittiyse son müşteri).</summary>
        public int CustomerIndex
        {
            get
            {
                int left = CompletedSteps;
                for (int i = 0; i < Customers.Length; i++)
                {
                    if (left < Customers[i].Steps.Length) return i;
                    left -= Customers[i].Steps.Length;
                }
                return Customers.Length - 1;
            }
        }

        public Customer Current { get { return Customers[CustomerIndex]; } }

        /// <summary>Şu anki müşteride kaç adım tamamlandı.</summary>
        public int CurrentStepIndex
        {
            get
            {
                int left = CompletedSteps;
                for (int i = 0; i < CustomerIndex; i++) left -= Customers[i].Steps.Length;
                return left;
            }
        }

        public Step NextStep
        {
            get { return AllDone ? null : Current.Steps[CurrentStepIndex]; }
        }

        public int Available(int earnedStars) { return Math.Max(0, earnedStars - SpentStars); }

        public bool CanBuyNext(int earnedStars)
        {
            var s = NextStep;
            return s != null && Available(earnedStars) >= s.Cost;
        }

        /// <summary>Sıradaki adımı yıldız harcayarak tamamlar. Yeni müşteriye geçildiyse true döner (customerFinished).</summary>
        public bool BuyNext(int earnedStars, out bool customerFinished)
        {
            customerFinished = false;
            if (!CanBuyNext(earnedStars)) return false;
            int customerBefore = CustomerIndex;
            SpentStars += NextStep.Cost;
            CompletedSteps++;
            customerFinished = AllDone || CustomerIndex != customerBefore;
            return true;
        }

        /// <summary>Şu anki müşterinin tamamlanmış özellikleri (portre çizimi için).</summary>
        public HashSet<Feature> DoneFeatures()
        {
            var set = new HashSet<Feature>();
            var steps = Current.Steps;
            int done = AllDone ? steps.Length : CurrentStepIndex;
            for (int i = 0; i < done; i++) set.Add(steps[i].Feature);
            return set;
        }
    }
}
