using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>
    /// Gerçek sanat/ses/font için tek bağlantı noktası. Resources/GlowFlowSkin.asset varsa oyun buradaki
    /// dosyaları kullanır; boş bırakılan her alan için kodla üretilen gri kutu varlığına döner.
    /// Oluşturmak için: Glow Flow ▸ Create Skin Asset. Sonra sprite/ses/font dosyalarını sürükle.
    ///
    /// Sprite'lar beyaz/gri tonlu olmalı: oyun onları palet rengiyle boyar (SpriteRenderer.color).
    /// </summary>
    [CreateAssetMenu(menuName = "Glow Flow/Skin", fileName = "GlowFlowSkin")]
    public class GlowFlowSkin : ScriptableObject
    {
        [Header("Font (arayüz ve şişe sayıları)")]
        public Font font;

        [Header("Sprite'lar (beyaz tonlu; oyun renklendirir)")]
        [Tooltip("Piksel hücresi (üst katman)")] public Sprite cell;
        [Tooltip("Oje şişesi gövdesi")] public Sprite bottle;
        [Tooltip("Konveyör düğümü ve bekleme slotu")] public Sprite slot;

        [Header("Sesler (boşsa kodla üretilen ses çalar)")]
        public AudioClip pop;
        public AudioClip launch;
        public AudioClip dock;
        public AudioClip dried;
        public AudioClip tap;
        public AudioClip win;
        public AudioClip lose;

        private static GlowFlowSkin _current;
        private static bool _loaded;

        /// <summary>Resources/GlowFlowSkin; yoksa null.</summary>
        public static GlowFlowSkin Current
        {
            get
            {
                if (!_loaded)
                {
                    _loaded = true;
                    _current = Resources.Load<GlowFlowSkin>("GlowFlowSkin");
                }
                return _current;
            }
        }

        public static T Pick<T>(System.Func<GlowFlowSkin, T> field, T fallback) where T : Object
        {
            var s = Current;
            if (s == null) return fallback;
            var v = field(s);
            return v != null ? v : fallback;
        }
    }
}
