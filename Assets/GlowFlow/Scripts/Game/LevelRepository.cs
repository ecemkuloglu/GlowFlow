using System.Collections.Generic;
using System.Linq;
using GlowFlow.Core;
using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>Resources/Levels altındaki level_XXX.json dosyalarını yükler.</summary>
    public static class LevelRepository
    {
        private static List<TextAsset> _assets;

        private static List<TextAsset> Assets
        {
            get
            {
                if (_assets == null)
                    _assets = Resources.LoadAll<TextAsset>("Levels").OrderBy(a => a.name).ToList();
                return _assets;
            }
        }

        public static int Count { get { return Assets.Count; } }

        private static LevelData[] _headers;

        /// <summary>Level seçme ekranı için id/başlık bilgisi (bir kez okunur, önbelleğe alınır).</summary>
        public static LevelData Header(int index)
        {
            if (_headers == null) _headers = new LevelData[Count];
            if (index < 0 || index >= Count) return null;
            if (_headers[index] == null) _headers[index] = Load(index);
            return _headers[index];
        }

        /// <summary>0 tabanlı indeks; level sayısını aşarsa başa döner (prototip için sonsuz döngü).</summary>
        public static LevelData Load(int index)
        {
            if (Count == 0)
            {
                Debug.LogError("Resources/Levels içinde level bulunamadı.");
                return null;
            }
            var asset = Assets[((index % Count) + Count) % Count];
            return JsonUtility.FromJson<LevelData>(asset.text);
        }
    }

    /// <summary>Oyuncu ilerlemesi (PlayerPrefs). Faz 1'de bulut kaydına taşınabilir.</summary>
    public static class Progress
    {
        private const string LevelKey = "gf_level_index";
        private const string StarsKey = "gf_stars";
        private const string UnlockedKey = "gf_unlocked";
        private const string SalonStepsKey = "gf_salon_steps";
        private const string SalonSpentKey = "gf_salon_spent";

        /// <summary>Kayıtlı salon durumu (tamamlanan adım + harcanan yıldız).</summary>
        public static GlowFlow.Core.Salon LoadSalon()
        {
            return new GlowFlow.Core.Salon(PlayerPrefs.GetInt(SalonStepsKey, 0), PlayerPrefs.GetInt(SalonSpentKey, 0));
        }

        public static void SaveSalon(GlowFlow.Core.Salon salon)
        {
            PlayerPrefs.SetInt(SalonStepsKey, salon.CompletedSteps);
            PlayerPrefs.SetInt(SalonSpentKey, salon.SpentStars);
            PlayerPrefs.Save();
        }

        /// <summary>Açılmış en yüksek level indeksi (level seçme ekranı). Eski kayıtlarda LevelIndex'ten türetilir.</summary>
        public static int MaxUnlocked
        {
            get { return Mathf.Max(PlayerPrefs.GetInt(UnlockedKey, 0), LevelIndex); }
            set
            {
                if (value <= MaxUnlocked) return;
                PlayerPrefs.SetInt(UnlockedKey, value);
                PlayerPrefs.Save();
            }
        }

        public static int LevelIndex
        {
            get { return PlayerPrefs.GetInt(LevelKey, 0); }
            set { PlayerPrefs.SetInt(LevelKey, value); PlayerPrefs.Save(); }
        }

        public static int Stars
        {
            get { return PlayerPrefs.GetInt(StarsKey, 0); }
            set { PlayerPrefs.SetInt(StarsKey, value); PlayerPrefs.Save(); }
        }

        private static string BestKey(int levelId) { return "gf_best_" + levelId; }

        /// <summary>Bu levelda şimdiye kadar alınan en iyi yıldız (0-3).</summary>
        public static int BestStars(int levelId) { return PlayerPrefs.GetInt(BestKey(levelId), 0); }

        /// <summary>
        /// Yeni sonucu kaydeder. Toplam yıldıza sadece önceki en iyiden fazlası eklenir,
        /// böylece aynı leveli tekrar oynayarak yıldız kasılamaz. Yeni rekor ise true döner.
        /// </summary>
        public static bool RecordStars(int levelId, int stars)
        {
            int best = BestStars(levelId);
            if (stars <= best) return false;
            PlayerPrefs.SetInt(BestKey(levelId), stars);
            Stars = Stars + (stars - best); // Stars setter kaydeder
            return true;
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(LevelKey);
            PlayerPrefs.DeleteKey(StarsKey);
            PlayerPrefs.DeleteKey(UnlockedKey);
            PlayerPrefs.DeleteKey(SalonStepsKey);
            PlayerPrefs.DeleteKey(SalonSpentKey);
            for (int id = 0; id <= 999; id++) PlayerPrefs.DeleteKey(BestKey(id));
            PlayerPrefs.Save();
        }
    }
}
