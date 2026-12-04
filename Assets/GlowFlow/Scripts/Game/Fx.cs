using System.Collections.Generic;
using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>
    /// Gri kutu efektleri: atış ışını, isabet parçacıkları, kuruma halkası ve kazanma konfetisi.
    /// Hepsi GrayboxArt sprite'larıyla çizilir; gerçek sanat gelince ParticleSystem'e taşınabilir.
    /// Level kökünün altına eklenir, level değişince kendisiyle birlikte yok olur.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        private class Particle
        {
            public SpriteRenderer Sr;
            public Vector3 Velocity;
            public float Gravity, Life, Age, StartScale, EndScale, Spin;
            public Color Color;
        }

        private readonly List<Particle> _particles = new List<Particle>();

        /// <summary>Şişeden hedef hücreye kısa süre görünen parlak bir ışın.</summary>
        public void Beam(Vector3 from, Vector3 to, Color color)
        {
            var d = to - from;
            var sr = GrayboxArt.MakeRenderer("Beam", transform, GrayboxArt.Square, color, 5, 1f);
            sr.transform.position = (from + to) / 2f;
            sr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            sr.transform.localScale = new Vector3(d.magnitude, 0.14f, 1f);
            _particles.Add(new Particle
            {
                Sr = sr, Life = 0.14f, Color = Lighten(color, 0.35f),
                StartScale = 1f, EndScale = 0.2f, Gravity = 0f
            });
        }

        /// <summary>İsabet anında hücreden saçılan renkli damlacıklar.</summary>
        public void Burst(Vector3 pos, Color color, int count = 8, float speed = 3.2f)
        {
            for (int i = 0; i < count; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                float v = speed * Random.Range(0.5f, 1f);
                Spawn(pos, new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * v, Random.value < 0.5f ? color : Lighten(color, 0.5f),
                    GrayboxArt.Circle, Random.Range(0.12f, 0.22f), 0f, 0.35f, 6f, 0f);
            }
        }

        /// <summary>Kuruyan hücrede genişleyen yumuşak halka.</summary>
        public void Ring(Vector3 pos, Color color)
        {
            Spawn(pos, Vector3.zero, color, GrayboxArt.Circle, 0.4f, 1.4f, 0.4f, 0f, 0f);
        }

        /// <summary>Kazanınca ekranın üstünden dökülen konfeti.</summary>
        public void Confetti(Bounds area, Color[] colors, int count = 90)
        {
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector3(Random.Range(area.min.x, area.max.x), area.max.y + Random.Range(0f, 2f), 0f);
                var vel = new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(-1f, 2f), 0f);
                var c = colors[Random.Range(0, colors.Length)];
                Spawn(pos, vel, c, GrayboxArt.Square, Random.Range(0.15f, 0.28f), -1f,
                    Random.Range(2.2f, 3.4f), -5f, Random.Range(-540f, 540f), 30);
            }
        }

        private void Spawn(Vector3 pos, Vector3 vel, Color color, Sprite sprite, float scale, float endScale,
            float life, float gravity, float spin, int order = 20)
        {
            var sr = GrayboxArt.MakeRenderer("P", transform, sprite, color, order, scale);
            sr.transform.position = pos;
            _particles.Add(new Particle
            {
                Sr = sr, Velocity = vel, Gravity = gravity, Life = life, Color = color, Spin = spin,
                StartScale = scale, EndScale = endScale < 0 ? scale : endScale
            });
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = _particles.Count - 1; i >= 0; i--)
            {
                var p = _particles[i];
                p.Age += dt;
                if (p.Sr == null || p.Age >= p.Life)
                {
                    if (p.Sr != null) Destroy(p.Sr.gameObject);
                    _particles.RemoveAt(i);
                    continue;
                }
                float k = p.Age / p.Life;
                var t = p.Sr.transform;
                p.Velocity += Vector3.up * p.Gravity * dt;
                p.Velocity *= 1f - Mathf.Min(1f, dt * 1.5f);
                t.position += p.Velocity * dt;
                if (p.Spin != 0f) t.Rotate(0, 0, p.Spin * dt);

                if (p.Sr.name == "Beam")
                {
                    var s = t.localScale;
                    t.localScale = new Vector3(s.x, 0.14f * Mathf.Lerp(p.StartScale, p.EndScale, k), 1f);
                }
                else
                {
                    t.localScale = Vector3.one * Mathf.Lerp(p.StartScale, p.EndScale, k);
                }
                var c = p.Color;
                c.a *= 1f - k * k;
                p.Sr.color = c;
            }
        }

        public static Color Lighten(Color c, float amount)
        {
            return Color.Lerp(c, Color.white, amount);
        }
    }
}
