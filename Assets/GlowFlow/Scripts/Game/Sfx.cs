using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>
    /// Prosedürel (kodla üretilen) ses efektleri. Ses dosyası gerektirmez; gerçek sesler gelince
    /// aynı metotlar AudioClip referanslarıyla değiştirilebilir.
    /// Birkaç AudioSource'u sırayla kullanır ki farklı pitch'teki sesler üst üste çalabilsin.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        private const int Rate = 44100;
        private const string MuteKey = "gf_muted";

        private AudioSource[] _sources;
        private int _next;
        private AudioClip _pop, _launch, _dock, _win, _lose, _dry, _tap;

        public static bool Muted
        {
            get { return PlayerPrefs.GetInt(MuteKey, 0) == 1; }
            set { PlayerPrefs.SetInt(MuteKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        private void Awake()
        {
            _sources = new AudioSource[6];
            for (int i = 0; i < _sources.Length; i++)
            {
                _sources[i] = gameObject.AddComponent<AudioSource>();
                _sources[i].playOnAwake = false;
            }
            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();

            // Skin'de gerçek ses dosyası varsa o, yoksa kodla üretilen ses.
            _pop = Tone("pop", 0.07f, t => 880f + 400f * t, 0.35f, sharp: true);
            _tap = Tone("tap", 0.05f, t => 600f, 0.25f, sharp: true);
            _launch = Tone("launch", 0.16f, t => 300f + 500f * t, 0.3f);
            _dock = Tone("dock", 0.14f, t => 220f - 80f * t, 0.4f);
            _dry = Tone("dry", 0.25f, t => 1320f, 0.18f);
            _win = Arpeggio("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.11f, 0.35f);
            _lose = Arpeggio("lose", new[] { 392f, 329.63f, 261.63f }, 0.16f, 0.35f);
            _pop = GlowFlowSkin.Pick(s => s.pop, _pop);
            _tap = GlowFlowSkin.Pick(s => s.tap, _tap);
            _launch = GlowFlowSkin.Pick(s => s.launch, _launch);
            _dock = GlowFlowSkin.Pick(s => s.dock, _dock);
            _dry = GlowFlowSkin.Pick(s => s.dried, _dry);
            _win = GlowFlowSkin.Pick(s => s.win, _win);
            _lose = GlowFlowSkin.Pick(s => s.lose, _lose);
        }

        public void Pop(int combo) { Play(_pop, 1f + 0.06f * Mathf.Min(combo, 14)); }
        public void Tap() { Play(_tap, 1f); }
        public void Launch() { Play(_launch, Random.Range(0.95f, 1.05f)); }
        public void Dock() { Play(_dock, 1f); }
        public void Dried() { Play(_dry, Random.Range(0.97f, 1.03f)); }
        public void Win() { Play(_win, 1f); }
        public void Lose() { Play(_lose, 1f); }

        private void Play(AudioClip clip, float pitch)
        {
            if (Muted || clip == null) return;
            var s = _sources[_next];
            _next = (_next + 1) % _sources.Length;
            s.pitch = pitch;
            s.clip = clip;
            s.Play();
        }

        private delegate float FreqFn(float t01);

        /// <summary>Frekansı zamanla değişen, hızlı saldırılı ve sönümlenen tek bir ton.</summary>
        private static AudioClip Tone(string name, float seconds, FreqFn freq, float volume, bool sharp = false)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += 2f * Mathf.PI * freq(t) / Rate;
                float env = Mathf.Min(1f, i / (Rate * 0.004f)) * Mathf.Pow(1f - t, sharp ? 3f : 1.5f);
                // Sinüse hafif ikinci harmonik ekle: daha "cam şişe" gibi parlak bir tını.
                data[i] = (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f)) * env * volume;
            }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Arpeggio(string name, float[] notes, float noteSeconds, float volume)
        {
            int per = Mathf.CeilToInt(noteSeconds * Rate);
            int tail = per * 2;
            var data = new float[per * notes.Length + tail];
            for (int k = 0; k < notes.Length; k++)
            {
                int len = per + (k == notes.Length - 1 ? tail : per / 2);
                for (int i = 0; i < len && k * per + i < data.Length; i++)
                {
                    float t = i / (float)len;
                    float env = Mathf.Min(1f, i / (Rate * 0.005f)) * Mathf.Pow(1f - t, 2f);
                    float ph = 2f * Mathf.PI * notes[k] * i / Rate;
                    data[k * per + i] += (Mathf.Sin(ph) + 0.25f * Mathf.Sin(ph * 2f)) * env * volume;
                }
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
