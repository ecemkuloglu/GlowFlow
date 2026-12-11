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
        private bool _newBest;
        private Hud _hud;
        private int _initialLayers;
        private int _starPops;
        private Salon _salon;
        private float _levelStartTime;
        private readonly Dictionary<int, int> _attempts = new Dictionary<int, int>();
        private const float ComboWindow = 0.45f;

        private void Start()
        {
            Application.targetFrameRate = 60;
            _sfx = gameObject.AddComponent<Sfx>();
            _salon = Progress.LoadSalon();
            SetupCamera();
            SetupHud();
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
            _starPops = 0;
            if (_hud != null) _hud.ResetForNewLevel();

            _levelIndex = index;
            var level = LevelRepository.Load(index);
            if (level == null) return;

            _sim = new GameSimulation(level);
            _par = StarRating.Par(level); // çözücü ayrı bir simülasyonda oynar, bu levelı etkilemez
            _initialLayers = _sim.Board.RemainingLayers;
            _levelStartTime = Time.time;
            int attempt;
            _attempts.TryGetValue(level.id, out attempt);
            _attempts[level.id] = ++attempt;
            Analytics.Track(new AnalyticsEvent("level_start").With("level", level.id).With("attempt", attempt));
            _sim.OnShot += HandleShot;
            _sim.OnBottleFinished += b => { BottleView v; if (_bottleViews.TryGetValue(b.Id, out v)) v.Kill(); };
            _sim.OnGameEnded += HandleGameEnded;
            _sim.OnBottleLaunched += b =>
            {
                _sfx.Launch();
                Haptics.Play(Haptics.Kind.Light);
                ClearHint();
                if (_boardView != null) _boardView.RefreshAll();
            };
            _sim.OnBottleDocked += (b, slot) => { _sfx.Dock(); Haptics.Play(Haptics.Kind.Medium); };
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
                var sr = GrayboxArt.MakeRenderer("Node", track, GrayboxArt.SlotSprite, new Color(1, 1, 1, 0.1f), 0, 0.85f);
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
                var sr = GrayboxArt.MakeRenderer("DockSlot_" + i, _root, GrayboxArt.SlotSprite, new Color(1, 1, 1, 0.12f), 0, 0.95f);
                sr.transform.position = _layout.DockSlotToWorld(i, _sim.Dock.Count);
                _dockSlotViews.Add(sr);
            }
        }

        /// <summary>
        /// Oyun alanını ekranın HUD'a ayrılmamış ortadaki bölgesine sığdırır
        /// (üstte Hud.TopReserve, altta Hud.BottomReserve kadar yer boş kalır).
        /// </summary>
        private void FitCamera()
        {
            var b = _layout.WorldBounds();
            float usable = 1f - Hud.TopReserve - Hud.BottomReserve;
            float byHeight = b.extents.y / usable;
            float byWidth = b.extents.x / Mathf.Max(0.1f, _cam.aspect);
            float size = Mathf.Max(byHeight, byWidth);
            _cam.orthographicSize = size;
            // Kullanılabilir bölgenin merkezi ekran merkezinden ne kadar aşağıda?
            float centerFrac = Hud.BottomReserve + usable / 2f; // alttan oran
            float offset = (centerFrac - 0.5f) * 2f * size;
            _cam.transform.position = new Vector3(b.center.x, b.center.y - offset, -10);
        }

        private float _lastAspect;

        private void OnRectChanged()
        {
            if (_layout != null && !Mathf.Approximately(_cam.aspect, _lastAspect))
            {
                _lastAspect = _cam.aspect;
                FitCamera();
            }
        }

        // ---------------------------------------------------------------- Döngü

        private void Update()
        {
            if (_sim == null) return;
            OnRectChanged(); // ekran döner / pencere boyutu değişirse kamerayı yeniden sığdır
            if (_hud != null && _hud.IsPaused) return; // menü/level ekranı açıkken oyun durur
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
            Haptics.LightThrottled();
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
                Haptics.Play(Haptics.Kind.Success);
                Analytics.Track(new AnalyticsEvent("level_win").With("level", _sim.Level.id)
                    .With("moves", _sim.MovesUsed).With("par", _par).With("stars", _earnedStars)
                    .With("hints", _hintsUsed).With("continues", _sim.ContinuesUsed)
                    .With("seconds", Mathf.Round(Time.time - _levelStartTime)));
            }
            else if (result == GameResult.Lost)
            {
                _sfx.Lose();
                Haptics.Play(Haptics.Kind.Error);
                Analytics.Track(new AnalyticsEvent("level_lose").With("level", _sim.Level.id)
                    .With("moves", _sim.MovesUsed).With("progress", ProgressRatio())
                    .With("seconds", Mathf.Round(Time.time - _levelStartTime)));
            }
        }

        // ---------------------------------------------------------------- Girdi

        private void HandleInput()
        {
            Vector2 screen;
            if (!PointerDownThisFrame(out screen)) return;
            if (_sim.Result != GameResult.Playing) return;
            if (_hud != null && _hud.IsPointerOverUI(screen)) return; // dokunuş bir düğmeye gitti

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
                _hud.Toast(_sim.CanLaunch() ? "Parlayan şişeye dokun" : "Giriş boşalınca parlayan şişeyi gönder");
            }
            else if (h.Kind == HintAdvisor.Kind.Wait)
            {
                _hud.Toast("Biraz bekle: konveyördeki şişeler yolu açıyor");
            }
            else
            {
                _hud.Toast("Şu an önerilecek hamle yok");
                return; // hak harcanmasın
            }
            _hintsUsed++;
            _sfx.Tap();
            Analytics.Track(new AnalyticsEvent("hint_used").With("level", _sim.Level.id)
                .With("hints_left", HintsPerLevel - _hintsUsed));
        }

        private void ClearHint()
        {
            if (_hintedView != null) _hintedView.SetHint(false);
            _hintedView = null;
        }

        // ---------------------------------------------------------------- HUD

        private void SetupHud()
        {
            _hud = new GameObject("Hud").AddComponent<Hud>();
            _hud.transform.SetParent(transform, false);
            _hud.Restart += RestartLevel;
            _hud.Next += () => LoadLevel(_levelIndex + 1);
            _hud.Continue += ContinueWithExtraSlot;
            _hud.Hint += ShowHint;
            _hud.ToggleSpeed += () => _fast = !_fast;
            _hud.ToggleSound += () => Sfx.Muted = !Sfx.Muted;
            _hud.ToggleHaptics += () =>
            {
                Haptics.Enabled = !Haptics.Enabled;
                Haptics.Play(Haptics.Kind.Medium); // açınca hemen hissettir
            };
            _hud.StarPopped += () => { _sfx.Pop(_starPops++ * 3); Haptics.Play(Haptics.Kind.Medium); };
            _hud.GetSalon = () => _salon;
            _hud.BuySalonStep += BuySalonStep;
            _hud.PickLevel += LoadLevel;
            _hud.LevelCount = () => LevelRepository.Count;
            _hud.MaxUnlocked = () => Progress.MaxUnlocked;
            _hud.BestStarsAt = i =>
            {
                var header = LevelRepository.Header(i);
                return Progress.BestStars(header != null ? header.id : i + 1);
            };
        }

        private void LateUpdate()
        {
            if (_sim == null || _hud == null) return;
            int earned = Progress.Stars;
            var s = new HudState
            {
                LevelNumber = _levelIndex + 1,
                Title = _sim.Level.title,
                Hard = _sim.Level.hard,
                TotalStars = Progress.Stars,
                Progress01 = ProgressRatio(),
                AvailableStars = _salon.Available(earned),
                SalonReady = _salon.CanBuyNext(earned),
                HapticsOn = Haptics.Enabled,
                Moves = _sim.MovesUsed,
                HintsLeft = HintsPerLevel - _hintsUsed,
                Fast = _fast,
                Muted = Sfx.Muted,
                Result = _sim.Result,
                EarnedStars = _earnedStars,
                NewBest = _newBest,
                CanContinue = _sim.CanContinue && _sim.ContinuesUsed == 0,
                CurrentIndex = _levelIndex,
                ResultNote = _sim.MovesUsed + " hamle" +
                    (_sim.ContinuesUsed > 0 ? " · devam kullanıldı" : _hintsUsed > 0 ? " · ipucu kullanıldı" : ""),
            };

            // Canlı yıldız göstergesi: şu an bitse kaç yıldız, bir alta düşmeden kaç hamle kaldı.
            int three = StarRating.ThreeStarMoves(_par), two = StarRating.TwoStarMoves(_par);
            s.LiveStars = StarRating.For(_par, Mathf.Max(_sim.MovesUsed, 0), _sim.ContinuesUsed, _hintsUsed);
            s.NextThreshold = -1;
            if (_sim.ContinuesUsed == 0)
            {
                if (s.LiveStars == 3) s.NextThreshold = three;
                else if (s.LiveStars == 2) s.NextThreshold = two;
            }
            _hud.Bind(s);
        }

        private float ProgressRatio()
        {
            return 1f - _sim.Board.RemainingLayers / (float)Mathf.Max(1, _initialLayers);
        }

        private void RestartLevel()
        {
            if (_sim.Result == GameResult.Playing && _sim.MovesUsed > 0)
                Analytics.Track(new AnalyticsEvent("level_restart").With("level", _sim.Level.id)
                    .With("moves", _sim.MovesUsed).With("progress", ProgressRatio()));
            LoadLevel(_levelIndex);
        }

        // ---------------------------------------------------------------- Salon

        private void BuySalonStep()
        {
            var step = _salon.NextStep;
            var customer = _salon.Current;
            bool customerFinished;
            if (step == null || !_salon.BuyNext(Progress.Stars, out customerFinished))
            {
                _sfx.Tap();
                return;
            }
            Progress.SaveSalon(_salon);
            Analytics.Track(new AnalyticsEvent("salon_step").With("customer", customer.Name)
                .With("step", step.Title).With("cost", step.Cost));
            _sfx.Win();
            Haptics.Play(Haptics.Kind.Success);

            string feedback;
            if (_salon.AllDone) feedback = customer.Name + " hazır! Bütün müşteriler tamam";
            else if (customerFinished) feedback = customer.Name + " hazır! Sıradaki: " + _salon.Current.Name;
            else feedback = step.Title + " tamam!";
            LateUpdate(); // yıldız sayısını hemen güncelle
            _hud.RefreshSalon(feedback);
        }

        private void ContinueWithExtraSlot()
        {
            // Kayıp anındaki durumdan devam: tahta, kuyruk ve konveyör olduğu gibi kalır;
            // inemeyen şişe yeni slota iner.
            if (!_sim.Continue()) return;
            Analytics.Track(new AnalyticsEvent("continue_used").With("level", _sim.Level.id));
            _layout = new Layout(_sim.Level.width, _sim.Level.height, _sim.Dock.Count, _sim.Columns.Count);
            RebuildDockSlots();
            FitCamera();
        }
    }
}
