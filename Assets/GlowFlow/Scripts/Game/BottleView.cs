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
        private float _scale = 0.78f;
        private bool _dying;
        private const float FollowSpeed = 14f;

        public void Init(Bottle bottle, Color color)
        {
            Bottle = bottle;
            if (bottle.Glitter)
                GrayboxArt.MakeRenderer("Glitter", transform, GrayboxArt.Circle, new Color(1f, 0.85f, 0.3f), 9, 1.15f);
            _shadow = GrayboxArt.MakeRenderer("Shadow", transform, GrayboxArt.Circle, new Color(0, 0, 0, 0.35f), 9, 1.02f);
            _body = GrayboxArt.MakeRenderer("Body", transform, GrayboxArt.Circle, color, 10, 0.95f);
            _label = GrayboxArt.MakeLabel(transform, bottle.Shots.ToString(), 11);

            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            transform.localScale = Vector3.one * _scale;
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
