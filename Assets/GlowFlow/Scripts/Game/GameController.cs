using System.Collections.Generic;
using GlowFlow.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GlowFlow.Game
{
    /// <summary>
    /// Prototipin tek giriş noktası. Boş bir GameObject'e eklemek yeterli:
    /// kamera, tahta, konveyör, şişeler ve HUD'u kodla kurar.
    /// (Menü: Glow Flow ▸ Create Prototype Scene bunu otomatik yapar.)
    /// </summary>
    public class GameController : MonoBehaviour
    {
        [Tooltip("Konveyörün bir adım ilerleme süresi (sn). Küçüldükçe oyun hızlanır.")]
        [SerializeField] private float stepInterval = 0.11f;
        [SerializeField] private Color backgroundColor = new Color(0.16f, 0.11f, 0.2f);

        private GameSimulation _sim;
        private Color[] _palette;
        private Layout _layout;
        private Transform _root;
        private BoardView _boardView;
        private readonly Dictionary<int, BottleView> _bottleViews = new Dictionary<int, BottleView>();
        private readonly List<SpriteRenderer> _dockSlotViews = new List<SpriteRenderer>();
        private float _stepTimer;
        private int _levelIndex;
        private Camera _cam;
        private Fx _fx;
        private Sfx _sfx;
        private bool _fast;
        private int _combo;
        private float _lastHitTime = -10f;
        private int _earnedStars;
        private int _par;

        // İpucu
        private const int HintsPerLevel = 3;
        private int _hintsUsed;
        private BottleView _hintedView;
        private string _toast;
        private float _toastUntil;

        // Level seçme ekranı
        private bool _showLevels;
        private Vector2 _levelScroll;
        private bool _newBest;
        private const float ComboWindow = 0.45f;

        private void Start()
        {
            Application.targetFrameRate = 60;
            _sfx = gameObject.AddComponent<Sfx>();
            SetupCamera();
            LoadLevel(Progress.LevelIndex);
        }

        // ---------------------------------------------------------------- Kurulum

        private void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                _cam = go.AddComponent<Camera>();
            }
            _cam.orthographic = true;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = backgroundColor;
            _cam.transform.position = new Vector3(0, 0, -10);
        }

        private void LoadLevel(int index)
        {
            if (_root != null) Destroy(_root.gameObject);
            _bottleViews.Clear();
            _dockSlotViews.Clear();
            _stepTimer = 0f;
            _combo = 0;
            _earnedStars = 0;
            _newBest = false;
            _hintsUsed = 0;
            _hintedView = null;
            _toast = null;
            _showLevels = false;

            _levelIndex = index;
            var level = LevelRepository.Load(index);
            if (level == null) return;

            _sim = new GameSimulation(level);
            _par = StarRating.Par(level); // çözücü ayrı bir simülasyonda oynar, bu levelı etkilemez
            _sim.OnShot += HandleShot;
            _sim.OnBottleFinished += b => { BottleView v; if (_bottleViews.TryGetValue(b.Id, out v)) v.Kill(); };
            _sim.OnGameEnded += HandleGameEnded;
            _sim.OnBottleLaunched += b => { _sfx.Launch(); ClearHint(); if (_boardView != null) _boardView.RefreshAll(); };
            _sim.OnBottleDocked += (b, slot) => _sfx.Dock();
            _sim.OnCellDried += (x, y) =>
            {
                _fx.Ring(_layout.GridToWorld(x, y), new Color(0.85f, 0.95f, 1f, 0.8f));
                _sfx.Dried();
            };

            _palette = new Color[level.palette.Length];
            for (int i = 0; i < _palette.Length; i++) _palette[i] = GrayboxArt.ParseHex(level.palette[i]);

            _layout = new Layout(level.width, level.height, _sim.Dock.Count, _sim.Columns.Count);
            _root = new GameObject("Level_" + level.id).transform;
            _fx = new GameObject("Fx").AddComponent<Fx>();
            _fx.transform.SetParent(_root, false);

            BuildConveyorTrack();
            _boardView = new GameObject("Board").AddComponent<BoardView>();
            _boardView.transform.SetParent(_root, false);
            _boardView.Build(_sim.Board, _palette, _layout);
            RebuildDockSlots();

            foreach (var b in _sim.AllBottles)
            {
                var view = new GameObject("Bottle_" + b.Id).AddComponent<BottleView>();
                view.transform.SetParent(_root, false);
                view.Init(b, _palette[b.Color]);
                _bottleViews[b.Id] = view;
            }
            UpdateBottleTargets();
            foreach (var v in _bottleViews.Values) v.SnapToTarget();

            FitCamera();
        }

        private void BuildConveyorTrack()
        {
            var track = new GameObject("ConveyorTrack").transform;
            track.SetParent(_root, false);
            foreach (var node in _sim.Path.Nodes)
            {
                var sr = GrayboxArt.MakeRenderer("Node", track, GrayboxArt.RoundedSquare, new Color(1, 1, 1, 0.1f), 0, 0.85f);
                sr.transform.position = _layout.GridToWorld(node.X, node.Y);
            }
            // Giriş noktası işareti
            var entry = GrayboxArt.MakeRenderer("Entry", track, GrayboxArt.Circle, new Color(1f, 0.85f, 0.3f, 0.5f), 1, 0.3f);
            var n0 = _sim.Path.Nodes[0];
            entry.transform.position = _layout.GridToWorld(n0.X, n0.Y) + new Vector3(0, -0.55f, 0);
        }

        private void RebuildDockSlots()
        {
            foreach (var s in _dockSlotViews) if (s != null) Destroy(s.gameObject);
            _dockSlotViews.Clear();
            for (int i = 0; i < _sim.Dock.Count; i++)
            {
                var sr = GrayboxArt.MakeRenderer("DockSlot_" + i, _root, GrayboxArt.RoundedSquare, new Color(1, 1, 1, 0.12f), 0, 0.95f);
                sr.transform.position = _layout.DockSlotToWorld(i, _sim.Dock.Count);
                _dockSlotViews.Add(sr);
            }
        }

        private void FitCamera()
        {
            var b = _layout.WorldBounds();
            _cam.transform.position = new Vector3(b.center.x, b.center.y, -10);
            float byHeight = b.extents.y;
            float byWidth = b.extents.x / Mathf.Max(0.1f, _cam.aspect);
            _cam.orthographicSize = Mathf.Max(byHeight, byWidth);
        }

        // ---------------------------------------------------------------- Döngü

        private void Update()
        {
            if (_sim == null) return;
            if (_showLevels) return; // level seçme ekranı açıkken oyun durur
            HandleInput();

            if (_sim.Result == GameResult.Playing)
            {
                float interval = _fast ? stepInterval * 0.5f : stepInterval;
                _stepTimer += Time.deltaTime;
                while (_stepTimer >= interval && _sim.Result == GameResult.Playing)
                {
                    _stepTimer -= interval;
                    _sim.Step();
                }
            }
            UpdateBottleTargets();
        }

        private void UpdateBottleTargets()
        {
            // Kuyruk
            for (int c = 0; c < _sim.Columns.Count; c++)
            {
                var col = _sim.Columns[c];
                for (int r = 0; r < col.Count; r++)
                {
                    var v = _bottleViews[col[r].Id];
                    v.Target = _layout.QueueToWorld(c, Mathf.Min(r, Layout.VisibleQueueRows - 1));
                    v.Visible = r < Layout.VisibleQueueRows;
                }
            }
            // Dock
            for (int i = 0; i < _sim.Dock.Count; i++)
            {
                var b = _sim.Dock[i];
                if (b == null) continue;
                var v = _bottleViews[b.Id];
                v.Target = _layout.DockSlotToWorld(i, _sim.Dock.Count);
                v.Visible = true;
            }
            // Konveyör
            foreach (var b in _sim.Conveyor)
            {
                var node = _sim.Path.Nodes[b.PathIndex];
                var v = _bottleViews[b.Id];
                v.Target = _layout.GridToWorld(node.X, node.Y);
                v.Visible = true;
            }
        }

        private void HandleShot(Bottle b, int x, int y)
        {
            _boardView.PlayHit(x, y);
            var cellPos = _layout.GridToWorld(x, y);
            var color = _palette[b.Color];
            BottleView v;
            if (_bottleViews.TryGetValue(b.Id, out v))
            {
                v.PlayShot();
                // Işın şişenin konveyördeki gerçek düğümünden çıkar (görsel hâlâ kayıyor olabilir).
                var node = _sim.Path.Nodes[b.PathIndex];
                _fx.Beam(_layout.GridToWorld(node.X, node.Y), cellPos, color);
            }
            _fx.Burst(cellPos, color, b.Glitter ? 12 : 8);

            // Art arda isabetlerde ses inceldikçe "kombo" hissi.
            _combo = Time.time - _lastHitTime < ComboWindow ? _combo + 1 : 0;
            _lastHitTime = Time.time;
            _sfx.Pop(_combo);
#if UNITY_IOS || UNITY_ANDROID
            // Haptik: Faz 1'de hafif titreşim eklentisiyle değiştirilecek (Handheld.Vibrate çok güçlü).
#endif
        }

        private void HandleGameEnded(GameResult result)
        {
            if (result == GameResult.Won)
            {
                _earnedStars = StarRating.For(_sim, _par, _hintsUsed);
                _newBest = Progress.RecordStars(_sim.Level.id, _earnedStars);
                Progress.LevelIndex = _levelIndex + 1;
                Progress.MaxUnlocked = _levelIndex + 1;
                ClearHint();
                _fx.Confetti(_layout.WorldBounds(), _palette);
                _sfx.Win();
            }
            else if (result == GameResult.Lost)
            {
                _sfx.Lose();
            }
        }

        // ---------------------------------------------------------------- Girdi

        private void HandleInput()
        {
            Vector2 screen;
            if (!PointerDownThisFrame(out screen)) return;
            if (_sim.Result != GameResult.Playing) return;

            var world = _cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            var hit = Physics2D.OverlapPoint(world);
            if (hit == null) return;
            var view = hit.GetComponent<BottleView>();
            if (view == null) return;

            var b = view.Bottle;
            bool launched = false;
            if (b.State == BottleState.Queue)
            {
                if (_sim.FrontOfColumn(b.Column) == b) launched = _sim.TryLaunchFromColumn(b.Column);
                else NudgeColumnFront(b.Column);
            }
            else if (b.State == BottleState.Dock)
            {
                int slot = _sim.Dock.IndexOf(b);
                launched = _sim.TryLaunchFromDock(slot);
            }
            // Konveyör girişi doluysa küçük bir "olmadı" sesi ve zıplama.
            if (!launched) { _sfx.Tap(); view.PlayShot(); }
        }

        private void NudgeColumnFront(int column)
        {
            // Arkadaki şişeye dokunulursa öndekini zıplatıp ipucu ver.
            var front = _sim.FrontOfColumn(column);
            BottleView v;
            if (front != null && _bottleViews.TryGetValue(front.Id, out v)) v.PlayShot();
        }

        private static bool PointerDownThisFrame(out Vector2 pos)
        {
#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                pos = Touchscreen.current.primaryTouch.position.ReadValue();
                return true;
            }
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                pos = Mouse.current.position.ReadValue();
                return true;
            }
            pos = Vector2.zero;
            return false;
#else
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                pos = Input.GetTouch(0).position;
                return true;
            }
            if (Input.GetMouseButtonDown(0))
            {
                pos = Input.mousePosition;
                return true;
            }
            pos = Vector2.zero;
            return false;
#endif
        }

        // ---------------------------------------------------------------- HUD (gri kutu, OnGUI)

        private GUIStyle _title, _small, _button, _buttonActive, _panelTitle, _panelSub;

        private void OnGUI()
        {
            if (_sim == null) return;
            EnsureStyles();
            float s = Screen.height / 1080f;
            float pad = 20 * s;

            GUI.Label(new Rect(pad, pad, Screen.width - 2 * pad, 60 * s),
                "Level " + (_levelIndex + 1) + " · " + _sim.Level.title + (_sim.Level.hard ? "  (ZOR)" : ""), _title);
            GUI.Label(new Rect(pad, pad + 60 * s, Screen.width - 2 * pad, 40 * s),
                "★ " + Progress.Stars + "    Kalan piksel: " + _sim.Board.RemainingLayers +
                "    Bekleme: " + (_sim.Dock.Count - _sim.FreeDockSlots) + "/" + _sim.Dock.Count, _small);
            GUI.Label(new Rect(pad, pad + 100 * s, Screen.width - 2 * pad, 40 * s),
                "Hamle: " + _sim.MovesUsed + "   (★★★ ≤ " + StarRating.ThreeStarMoves(_par) +
                ", ★★ ≤ " + StarRating.TwoStarMoves(_par) + ")" + BestLabel(), _small);

            float bw = 180 * s, bh = 64 * s, gap = 10 * s;
            if (GUI.Button(new Rect(Screen.width - bw - pad, pad, bw, bh), "Tekrar", _button)) LoadLevel(_levelIndex);
            if (GUI.Button(new Rect(Screen.width - bw - pad, pad + bh + gap, bw, bh), _fast ? "Hız: 2x" : "Hız: 1x", _button))
                _fast = !_fast;
            if (GUI.Button(new Rect(Screen.width - bw - pad, pad + 2 * (bh + gap), bw, bh), Sfx.Muted ? "Ses: kapalı" : "Ses: açık", _button))
                Sfx.Muted = !Sfx.Muted;
            if (GUI.Button(new Rect(Screen.width - bw - pad, pad + 3 * (bh + gap), bw, bh), "Leveller", _button))
                _showLevels = !_showLevels;

            // İpucu düğmesi: ekranın altında, ortada (başparmak erişimi).
            if (_sim.Result == GameResult.Playing && !_showLevels)
            {
                int left = HintsPerLevel - _hintsUsed;
                GUI.enabled = left > 0;
                var hr = new Rect(Screen.width / 2f - 150 * s, Screen.height - 110 * s, 300 * s, 80 * s);
                if (GUI.Button(hr, "İpucu (" + left + ")", _button)) ShowHint();
                GUI.enabled = true;
            }
            if (_toast != null && Time.time < _toastUntil)
                GUI.Label(new Rect(pad, Screen.height - 180 * s, Screen.width - 2 * pad, 50 * s), _toast, _panelSub);

            if (_showLevels) { LevelSelectPanel(s); return; }

            if (_sim.Result == GameResult.Won)
            {
                string sub = StarString(_earnedStars) + (_newBest ? "   Yeni rekor!" : "") + "\n" +
                    _sim.MovesUsed + " hamle" + (_sim.ContinuesUsed > 0 ? " · devam kullanıldı" : "") +
                    (_hintsUsed > 0 && _sim.ContinuesUsed == 0 ? " · ipucu kullanıldı" : "");
                ResultPanel("Harika! ✨", sub, "Sonraki", () => LoadLevel(_levelIndex + 1));
            }
            else if (_sim.Result == GameResult.Lost)
            {
                ResultPanel("Bekleme alanı doldu", "Şişeleri farklı sırayla dene.", "Tekrar", () => LoadLevel(_levelIndex));
                if (_sim.CanContinue && _sim.ContinuesUsed == 0)
                {
                    // Rewarded reklam simülasyonu: +1 slot ile kaldığın yerden devam (Faz 2'de gerçek reklam SDK'sı bağlanacak).
                    var r = new Rect(Screen.width / 2f - 220 * s, Screen.height / 2f + 150 * s, 440 * s, 70 * s);
                    if (GUI.Button(r, "▶ Reklam izle: +1 slot ile devam", _button)) ContinueWithExtraSlot();
                }
            }
        }

        // ---------------------------------------------------------------- İpucu

        private void ShowHint()
        {
            if (_sim.Result != GameResult.Playing || _hintsUsed >= HintsPerLevel) return;
            ClearHint();
            var h = HintAdvisor.Suggest(_sim);
            BottleView v;
            if (h.Bottle != null && _bottleViews.TryGetValue(h.Bottle.Id, out v))
            {
                _hintedView = v;
                v.SetHint(true);
                if (!_sim.CanLaunch()) Toast("Giriş boşalınca parlayan şişeyi gönder");
            }
            else if (h.Kind == HintAdvisor.Kind.Wait)
            {
                Toast("Biraz bekle: konveyördeki şişeler yolu açıyor");
            }
            else
            {
                Toast("Şu an önerilecek hamle yok");
                return; // hak harcanmasın
            }
            _hintsUsed++;
            _sfx.Tap();
        }

        private void ClearHint()
        {
            if (_hintedView != null) _hintedView.SetHint(false);
            _hintedView = null;
        }

        private void Toast(string text)
        {
            _toast = text;
            _toastUntil = Time.time + 2.5f;
        }

        // ---------------------------------------------------------------- Level seçme

        private void LevelSelectPanel(float s)
        {
            var r = new Rect(Screen.width * 0.06f, Screen.height * 0.1f, Screen.width * 0.88f, Screen.height * 0.8f);
            GUI.Box(r, GUIContent.none);
            GUI.Box(r, GUIContent.none); // iki kat: varsayılan skin'de daha opak bir arka plan
            GUI.Label(new Rect(r.x, r.y + 15 * s, r.width, 60 * s), "Leveller   ★ " + Progress.Stars, _panelTitle);

            int count = LevelRepository.Count;
            int unlocked = Mathf.Min(Progress.MaxUnlocked, count - 1);
            const int cols = 4;
            float inner = r.width - 40 * s;
            float cell = inner / cols, bh = 120 * s;
            int rows = (count + cols - 1) / cols;
            var view = new Rect(r.x + 20 * s, r.y + 90 * s, inner, r.height - 200 * s);
            var content = new Rect(0, 0, inner - 20 * s, rows * (bh + 12 * s));
            _levelScroll = GUI.BeginScrollView(view, _levelScroll, content);
            for (int i = 0; i < count; i++)
            {
                var b = new Rect((i % cols) * cell + 6 * s, (i / cols) * (bh + 12 * s), cell - 12 * s, bh);
                var header = LevelRepository.Header(i);
                bool open = i <= unlocked;
                string label = (i + 1) + "\n" + (open ? StarString(Progress.BestStars(header != null ? header.id : i + 1)) : "kilitli");
                GUI.enabled = open;
                if (GUI.Button(b, label, i == _levelIndex ? _buttonActive : _button)) LoadLevel(i);
                GUI.enabled = true;
            }
            GUI.EndScrollView();

            if (GUI.Button(new Rect(r.x + r.width / 2f - 130 * s, r.yMax - 100 * s, 260 * s, 80 * s), "Kapat", _button))
                _showLevels = false;
        }

        private string BestLabel()
        {
            int best = Progress.BestStars(_sim.Level.id);
            return best > 0 ? "   En iyi: " + StarString(best) : "";
        }

        private static string StarString(int stars)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < 3; i++) sb.Append(i < stars ? "★" : "☆");
            return sb.ToString();
        }

        private void ContinueWithExtraSlot()
        {
            // Kayıp anındaki durumdan devam: tahta, kuyruk ve konveyör olduğu gibi kalır;
            // inemeyen şişe yeni slota iner.
            if (!_sim.Continue()) return;
            _layout = new Layout(_sim.Level.width, _sim.Level.height, _sim.Dock.Count, _sim.Columns.Count);
            RebuildDockSlots();
            FitCamera();
        }

        private void ResultPanel(string title, string subtitle, string buttonText, System.Action onClick)
        {
            float s = Screen.height / 1080f;
            var r = new Rect(Screen.width / 2f - 300 * s, Screen.height / 2f - 150 * s, 600 * s, 280 * s);
            GUI.Box(r, GUIContent.none);
            GUI.Label(new Rect(r.x, r.y + 20 * s, r.width, 70 * s), title, _panelTitle);
            GUI.Label(new Rect(r.x, r.y + 85 * s, r.width, 80 * s), subtitle, _panelSub);
            if (GUI.Button(new Rect(r.x + r.width / 2f - 130 * s, r.y + 170 * s, 260 * s, 80 * s), buttonText, _button)) onClick();
        }

        private void EnsureStyles()
        {
            float s = Screen.height / 1080f;
            int big = Mathf.RoundToInt(44 * s), mid = Mathf.RoundToInt(30 * s);
            if (_title != null && _title.fontSize == big) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = big, fontStyle = FontStyle.Bold };
            _title.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = mid, alignment = TextAnchor.UpperLeft };
            _small.normal.textColor = new Color(1, 1, 1, 0.8f);
            _button = new GUIStyle(GUI.skin.button) { fontSize = mid };
            _buttonActive = new GUIStyle(_button) { fontStyle = FontStyle.Bold };
            _buttonActive.normal.textColor = new Color(1f, 0.85f, 0.3f);
            _panelTitle = new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter };
            _panelSub = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter };
        }
    }
}
