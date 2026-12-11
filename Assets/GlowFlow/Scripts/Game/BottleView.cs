using GlowFlow.Core;
using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>
    /// Tek bir oje şişesinin görseli. Hedef konuma yumuşakça kayar; üstünde kalan atış sayısı yazar.
    /// Glitter şişelerin etrafında altın bir halka vardır.
    /// </summary>
    public class BottleView : MonoBehaviour
    {
        public Bottle Bottle { get; private set; }
        public Vector3 Target;
        public bool Visible = true;

        private TextMesh _label;
        private SpriteRenderer _body;
        private SpriteRenderer _shadow;
        private SpriteRenderer _hintRing;
        private bool _hinted;
        private float _scale = 0.78f;
        private bool _dying;
        private const float FollowSpeed = 14f;

        public void Init(Bottle bottle, Color color)
        {
            Bottle = bottle;
            if (bottle.Glitter)
                GrayboxArt.MakeRenderer("Glitter", transform, GrayboxArt.Circle, new Color(1f, 0.85f, 0.3f), 9, 1.15f);
            _hintRing = GrayboxArt.MakeRenderer("HintRing", transform, GrayboxArt.Circle, new Color(1f, 1f, 1f, 0.9f), 8, 1.35f);
            _hintRing.enabled = false;
            _shadow = GrayboxArt.MakeRenderer("Shadow", transform, GrayboxArt.BottleSprite, new Color(0, 0, 0, 0.35f), 9, 1.02f);
            _body = GrayboxArt.MakeRenderer("Body", transform, GrayboxArt.BottleSprite, color, 10, 0.95f);
            _label = GrayboxArt.MakeLabel(transform, bottle.Shots.ToString(), 11);

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            transform.localScale = Vector3.one * _scale;
        }

        /// <summary>İpucu: şişenin etrafında nabız gibi atan beyaz halka.</summary>
        public void SetHint(bool on)
        {
            _hinted = on;
            if (_hintRing != null) _hintRing.enabled = on;
        }

        public void SnapToTarget() { transform.position = Target; }

        public void Kill() { _dying = true; GetComponent<Collider2D>().enabled = false; }

        private void Update()
        {
            if (Bottle == null) return;
            _label.text = Bottle.Shots.ToString();

            if (_dying)
            {
                _scale = Mathf.MoveTowards(_scale, 0f, Time.deltaTime * 4f);
                transform.localScale = Vector3.one * _scale;
                if (_scale <= 0f) Destroy(gameObject);
                return;
            }

            if (_hinted)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 8f);
                _hintRing.transform.localScale = Vector3.one * (1.25f + 0.2f * pulse);
                _hintRing.color = new Color(1f, 1f, 1f, 0.5f + 0.45f * pulse);
            }

            transform.position = Vector3.Lerp(transform.position, Target, 1f - Mathf.Exp(-FollowSpeed * Time.deltaTime));
            float target = Visible ? 0.78f : 0f;
            _scale = Mathf.MoveTowards(_scale, target, Time.deltaTime * 4f);
            transform.localScale = Vector3.one * _scale;
        }

        public void PlayShot()
        {
            // Atış anında kısa bir "nefes" efekti.
            transform.localScale = Vector3.one * (_scale * 1.15f);
        }
    }
}
