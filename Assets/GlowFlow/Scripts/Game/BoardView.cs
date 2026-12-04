using System.Collections;
using GlowFlow.Core;
using UnityEngine;

namespace GlowFlow.Game
{
    /// <summary>
    /// Izgarayı çizer. Her hücre: üst katman rengi (büyük kare) + altında katman varsa
    /// köşede küçük bir nokta (bir alttaki katmanın rengi) ve katman sayısı.
    /// Islak (kuruyan) hücrelerin üstünde yarı saydam bir parlama ve kalan hamle sayısı görünür.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        private Board _board;
        private Color[] _palette;
        private Layout _layout;
        private SpriteRenderer[] _top, _under, _wet;
        private TextMesh[] _wetLabel;
        private static readonly Color WetColor = new Color(0.85f, 0.95f, 1f, 0.55f);

        public void Build(Board board, Color[] palette, Layout layout)
        {
            _board = board;
            _palette = palette;
            _layout = layout;
            _top = new SpriteRenderer[board.Width * board.Height];
            _under = new SpriteRenderer[board.Width * board.Height];
            _wet = new SpriteRenderer[board.Width * board.Height];
            _wetLabel = new TextMesh[board.Width * board.Height];

            for (int y = 0; y < board.Height; y++)
                for (int x = 0; x < board.Width; x++)
                {
                    var cell = new GameObject("Cell_" + x + "_" + y).transform;
                    cell.SetParent(transform, false);
                    cell.position = layout.GridToWorld(x, y);

                    GrayboxArt.MakeRenderer("Slot", cell, GrayboxArt.Square, new Color(1, 1, 1, 0.06f), 0, 0.96f);
                    var top = GrayboxArt.MakeRenderer("Top", cell, GrayboxArt.RoundedSquare, Color.white, 1, 0.9f);
                    var under = GrayboxArt.MakeRenderer("Under", cell, GrayboxArt.Circle, Color.white, 2, 0.32f);
                    under.transform.localPosition = new Vector3(0.24f, -0.24f, 0);

                    var wet = GrayboxArt.MakeRenderer("Wet", cell, GrayboxArt.RoundedSquare, WetColor, 3, 0.9f);
                    var wetLabel = GrayboxArt.MakeLabel(cell, "", 4, 0.1f);
                    wetLabel.color = new Color(0.2f, 0.25f, 0.4f);

                    _top[y * board.Width + x] = top;
                    _under[y * board.Width + x] = under;
                    _wet[y * board.Width + x] = wet;
                    _wetLabel[y * board.Width + x] = wetLabel;
                    Refresh(x, y);
                }
        }

        public void Refresh(int x, int y)
        {
            int i = y * _board.Width + x;
            var layers = _board.Layers(x, y); // alttan üste
            var top = _top[i];
            var under = _under[i];

            int turns = _board.DryingTurns(x, y);
            bool wet = layers.Length > 0 && turns > 0;
            _wet[i].enabled = wet;
            _wetLabel[i].text = wet ? turns.ToString() : "";

            if (layers.Length == 0)
            {
                top.enabled = false;
                under.enabled = false;
                return;
            }
            top.enabled = true;
            top.color = _palette[layers[layers.Length - 1]];
            under.enabled = layers.Length > 1;
            if (layers.Length > 1) under.color = _palette[layers[layers.Length - 2]];
        }

        public void RefreshAll()
        {
            for (int y = 0; y < _board.Height; y++)
                for (int x = 0; x < _board.Width; x++)
                    Refresh(x, y);
        }

        /// <summary>İsabet anında hücreyi zıplatır ve yeniler.</summary>
        public void PlayHit(int x, int y)
        {
            Refresh(x, y);
            var t = _top[y * _board.Width + x].transform.parent;
            StartCoroutine(Pop(t));
        }

        private static IEnumerator Pop(Transform t)
        {
            const float duration = 0.15f;
            for (float e = 0; e < duration; e += Time.deltaTime)
            {
                float k = 1f + 0.25f * Mathf.Sin(e / duration * Mathf.PI);
                if (t == null) yield break;
                t.localScale = Vector3.one * k;
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one;
        }
    }
}
