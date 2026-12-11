using System;
using System.Collections.Generic;
using GlowFlow.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GlowFlow.Game
{
    /// <summary>HUD'un her karede gösterdiği oyun durumu. GameController doldurur.</summary>
    public struct HudState
    {
        public int LevelNumber;
        public string Title;
        public bool Hard;
        public int TotalStars;
        public float Progress01;
        public int Moves;
        public int LiveStars;         // şu an bitse kaç yıldız alınırdı
        public int NextThreshold;     // bir alt yıldıza düşmeden önceki son hamle (-1: yok)
        public int HintsLeft;
        public bool Fast;
        public bool Muted;
        public GameResult Result;
        public int EarnedStars;
        public bool NewBest;
        public bool CanContinue;
        public string ResultNote;
        public int CurrentIndex;
        public int AvailableStars;    // salonda harcanabilir yıldız
        public bool SalonReady;       // sıradaki salon adımı alınabilir mi
        public bool HapticsOn;
    }

    /// <summary>
    /// Oyun arayüzü (UI Toolkit, tamamen kodla kurulur; UXML/USS/asset gerekmez).
    ///
    ///  Üst bar   : level adı, toplam yıldız, menü düğmesi
    ///  Durum kartı: tahta ilerleme çubuğu, hamle sayacı ve "şu an kaç yıldız" göstergesi
    ///  Alt bar   : hız düğmesi, ipucu düğmesi (kalan hak rozeti)
    ///  Modallar  : kazandın (yıldızlar sırayla patlar), kaybettin (+1 slot ile devam), duraklat menüsü, leveller
    ///
    /// Oyun mantığı burada yok: düğmeler olay (event) yayınlar, GameController dinler.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        // Referans çözünürlük (portre telefon). Tüm ölçüler bu piksel uzayında.
        private const float RefW = 1080f, RefH = 1920f;

        /// <summary>Ekranın üstünde/altında HUD'un kapladığı oran (kamera bu alanları boş bırakır).</summary>
        public const float TopReserve = 0.2f, BottomReserve = 0.1f;

        public event Action Restart, Next, Continue, Hint, ToggleSpeed, ToggleSound, ToggleHaptics, StarPopped, BuySalonStep;
        public event Action<int> PickLevel;

        /// <summary>Level seçme ekranının veri kaynakları.</summary>
        public Func<int> LevelCount;
        public Func<int, int> BestStarsAt;
        public Func<int> MaxUnlocked;
        /// <summary>Salon ekranının veri kaynağı (GameController kayıtlı durumu verir).</summary>
        public Func<Salon> GetSalon;

        private UIDocument _doc;
        private PanelSettings _settings;
        private VisualElement _root, _safe;
        private Rect _lastSafe;
        private Vector2Int _lastScreen;

        // Üst
        private Label _levelLabel, _titleLabel, _starsLabel, _hardTag, _movesLabel, _thresholdLabel, _progressLabel;
        private VisualElement _progressFill;
        private readonly IconElement[] _liveStars = new IconElement[3];
        // Alt
        private VisualElement _hintButton, _hintBadge, _speedButton;
        private Label _hintBadgeLabel, _speedLabel;
        private IconElement _speedIcon;
        // Toast
        private VisualElement _toast;
        private Label _toastLabel;
        private float _toastUntil;
        // Modallar
        private VisualElement _winModal, _loseModal, _pauseModal, _levelsModal;
        private Label _winNote, _winBest;
        private readonly IconElement[] _winStars = new IconElement[3];
        private VisualElement _continueButton;
        private Label _soundRowLabel, _speedRowLabel, _hapticRowLabel;
        private IconElement _soundRowIcon, _hapticRowIcon;
        private VisualElement _salonDot, _winSalonButton;
        // Salon
        private VisualElement _salonModal, _salonSteps, _salonDoneBox;
        private PortraitElement _portrait;
        private Label _salonStars, _customerName, _customerWish, _salonProgressLabel, _salonFeedback;
        private VisualElement _salonProgressFill;
        private int _salonBuiltFor = -1;
        private VisualElement _levelGrid;
        private Label _levelsStars, _pageLabel;
        private int _page;
        private const int PerPage = 20;

        private HudState _state;
        private GameResult _shownResult = GameResult.Playing;
        private readonly List<Tween> _tweens = new List<Tween>();

        private class Tween
        {
            public VisualElement Target;
            public float Delay, Duration, Age;
            public Action<VisualElement, float> Apply;
            public Action Done;
        }

        /// <summary>Duraklat menüsü ya da level ekranı açık mı (açıkken oyun durur).</summary>
        public bool IsPaused
        {
            get { return Visible(_pauseModal) || Visible(_levelsModal) || Visible(_salonModal); }
        }

        // ---------------------------------------------------------------- Kurulum

        private void Awake()
        {
            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _settings.referenceResolution = new Vector2Int((int)RefW, (int)RefH);
            _settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _settings.match = 0.5f;
            _settings.sortingOrder = 100;
            // Tüm stiller kodda; boş bir tema "tema yok" uyarısını susturur.
            _settings.themeStyleSheet = ScriptableObject.CreateInstance<ThemeStyleSheet>();

            _doc = gameObject.AddComponent<UIDocument>();
            _doc.panelSettings = _settings;
            Build();
        }

        /// <summary>Testler/ekran görüntüleri için: HUD'u bir RenderTexture'a çizdirir (null = ekran).</summary>
        public void SetTargetTexture(RenderTexture rt)
        {
            _settings.targetTexture = rt;
            _settings.clearColor = rt != null;
            _settings.colorClearValue = Color.clear;
        }

        private void Build()
        {
            _root = _doc.rootVisualElement;
            _root.Clear();
            _root.pickingMode = PickingMode.Ignore;
            _root.style.flexGrow = 1;

            _safe = Ui.Box(_root, "Safe").Ignore();
            _safe.style.position = Position.Absolute;
            _safe.style.left = 0; _safe.style.right = 0; _safe.style.top = 0; _safe.style.bottom = 0;
            _safe.style.paddingLeft = 36; _safe.style.paddingRight = 36;

            BuildTop(_safe);
            Ui.Spacer(_safe);
            BuildToast(_safe);
            BuildBottom(_safe);

            _winModal = BuildWinModal();
            _loseModal = BuildLoseModal();
            _pauseModal = BuildPauseModal();
            _levelsModal = BuildLevelsModal();
            _salonModal = BuildSalonModal();
        }

        private void BuildTop(VisualElement parent)
        {
            // --- Satır 1: level adı | yıldız | menü
            var bar = Ui.Box(parent, "TopBar").Ignore().Row();
            bar.style.marginTop = 28;

            var titleCol = Ui.Box(bar).Ignore();
            titleCol.style.flexGrow = 1;
            titleCol.style.flexShrink = 1;
            var levelRow = Ui.Box(titleCol).Ignore().Row();
            _levelLabel = Ui.Label(levelRow, "LEVEL 1", 34, Ui.Pink, true);
            _levelLabel.style.letterSpacing = 4;
            _hardTag = Ui.Label(levelRow, "ZOR", 26, Color.white, true);
            _hardTag.Bg(Ui.Danger).Radius(14).Pad(4, 14).Margin(0, 0, 0, 16);
            _titleLabel = Ui.Label(titleCol, "", 58, Ui.Text, true);
            _titleLabel.style.unityTextAlign = TextAnchor.MiddleLeft;
            _titleLabel.style.marginTop = -4;

            // Yıldız sayacı = salon düğmesi (yıldızlar salonda harcanır).
            var starPill = Ui.Button(bar, Ui.CardDark, Ui.Track, OpenSalon, 100);
            starPill.contentContainer.style.paddingLeft = 24; starPill.contentContainer.style.paddingRight = 28;
            starPill.style.minWidth = 170;
            Ui.Icon(starPill, IconKind.Star, 50, Ui.Gold);
            _starsLabel = Ui.Label(starPill, "0", 42, Ui.Text, true);
            _starsLabel.style.marginLeft = 12;
            _starsLabel.style.minWidth = 40;
            _salonDot = Ui.Box(starPill).Ignore().Bg(Ui.Pink).Radius(16).Border(5, Ui.CardDark);
            _salonDot.style.position = Position.Absolute;
            _salonDot.style.right = -6; _salonDot.style.top = -8;
            _salonDot.style.width = 32; _salonDot.style.height = 32;

            var menu = Ui.Button(bar, Ui.Plum, Ui.PlumDark, () => Show(_pauseModal, true), 100);
            menu.style.width = 100;
            menu.Compact();
            menu.style.marginLeft = 18;
            Ui.Icon(menu, IconKind.Menu, 52, Ui.Text);

            // --- Satır 2: durum kartı
            var card = Ui.Box(parent, "StatusCard").Ignore().Row().Bg(new Color(Ui.Card.r, Ui.Card.g, Ui.Card.b, 0.92f)).Radius(36).Pad(22, 30);
            card.style.marginTop = 22;

            var progCol = Ui.Box(card).Ignore();
            progCol.style.flexGrow = 1;
            var progHead = Ui.Box(progCol).Ignore().Row();
            var pl = Ui.Label(progHead, "Tasarım", 30, Ui.Muted);
            pl.style.unityTextAlign = TextAnchor.MiddleLeft;
            Ui.Spacer(progHead);
            _progressLabel = Ui.Label(progHead, "0%", 30, Ui.Text, true);
            var track = Ui.Box(progCol).Ignore().Bg(Ui.Track).Radius(14);
            track.style.height = 28;
            track.style.marginTop = 10;
            track.style.overflow = Overflow.Hidden;
            _progressFill = Ui.Box(track).Ignore().Bg(Ui.Pink).Radius(14);
            _progressFill.style.height = Length.Percent(100);
            _progressFill.style.width = Length.Percent(0);

            var divider = Ui.Box(card).Ignore().Bg(new Color(1, 1, 1, 0.1f));
            divider.style.width = 3; divider.style.height = 90; divider.Margin(0, 30, 0, 30);

            var movesCol = Ui.Box(card).Ignore();
            movesCol.style.alignItems = Align.Center;
            movesCol.style.minWidth = 230;
            var starsRow = Ui.Box(movesCol).Ignore().Row();
            for (int i = 0; i < 3; i++)
            {
                _liveStars[i] = Ui.Icon(starsRow, IconKind.Star, i == 1 ? 52 : 44, Ui.Gold);
                _liveStars[i].style.marginLeft = 4; _liveStars[i].style.marginRight = 4;
                if (i == 1) _liveStars[i].style.marginTop = -10;
            }
            var movesRow = Ui.Box(movesCol).Ignore().Row();
            movesRow.style.marginTop = 6;
            _movesLabel = Ui.Label(movesRow, "0", 40, Ui.Text, true);
            var ml = Ui.Label(movesRow, " hamle", 30, Ui.Muted);
            ml.style.marginTop = 6;
            _thresholdLabel = Ui.Label(movesCol, "", 24, Ui.Muted);
            _thresholdLabel.style.marginTop = 2;
        }

        private void BuildToast(VisualElement parent)
        {
            var holder = Ui.Box(parent).Ignore();
            holder.style.alignItems = Align.Center;
            holder.style.marginBottom = 24;
            _toast = Ui.Box(holder).Ignore().Bg(new Color(0.1f, 0.05f, 0.12f, 0.9f)).Radius(40).Pad(20, 40);
            _toastLabel = Ui.Label(_toast, "", 34, Ui.Text);
            _toastLabel.style.whiteSpace = WhiteSpace.Normal;
            _toast.style.opacity = 0;
            _toast.style.display = DisplayStyle.None;
        }

        private void BuildBottom(VisualElement parent)
        {
            var bar = Ui.Box(parent, "BottomBar").Ignore().Row();
            bar.style.marginBottom = 36;
            bar.style.justifyContent = Justify.SpaceBetween;

            _speedButton = Ui.Button(bar, Ui.Plum, Ui.PlumDark, () => { if (ToggleSpeed != null) ToggleSpeed(); }, 120);
            _speedButton.style.minWidth = 200;
            _speedIcon = Ui.Icon(_speedButton, IconKind.Speed, 52, Ui.Text);
            _speedLabel = Ui.Label(_speedButton, "1x", 42, Ui.Text, true);
            _speedLabel.style.marginLeft = 10;

            _hintButton = Ui.Button(bar, Ui.Gold, Ui.GoldDark, () => { if (Hint != null) Hint(); }, 120);
            _hintButton.style.minWidth = 300;
            Ui.Icon(_hintButton, IconKind.Bulb, 60, Ui.CardDark);
            var hl = Ui.Label(_hintButton, "İpucu", 44, Ui.CardDark, true);
            hl.style.marginLeft = 10;
            _hintBadge = Ui.Box(_hintButton).Ignore().Bg(Ui.Pink).Radius(30).Border(5, Ui.Gold);
            _hintBadge.style.position = Position.Absolute;
            _hintBadge.style.right = -14; _hintBadge.style.top = -22;
            _hintBadge.style.width = 60; _hintBadge.style.height = 60;
            _hintBadge.style.justifyContent = Justify.Center;
            _hintBadgeLabel = Ui.Label(_hintBadge, "3", 32, Ui.Text, true);
        }

        // ---------------------------------------------------------------- Modallar

        private VisualElement Modal(string name, out VisualElement card)
        {
            var overlay = Ui.Box(_root, name).Bg(Ui.Dim);
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0; overlay.style.right = 0; overlay.style.top = 0; overlay.style.bottom = 0;
            overlay.style.justifyContent = Justify.Center;
            overlay.style.alignItems = Align.Center;
            overlay.style.display = DisplayStyle.None;
            // Overlay tıklamayı yutar ki arkadaki oyuna gitmesin.
            overlay.RegisterCallback<PointerDownEvent>(e => e.StopPropagation());

            card = Ui.Box(overlay).Bg(Ui.Card).Radius(56).Border(6, Ui.Plum).Pad(56, 56);
            card.style.width = 860;
            card.style.alignItems = Align.Stretch;
            return overlay;
        }

        private static Label ModalTitle(VisualElement card, string text)
        {
            var t = Ui.Label(card, text, 68, Ui.Text, true);
            t.style.whiteSpace = WhiteSpace.Normal;
            return t;
        }

        private VisualElement BuildWinModal()
        {
            VisualElement card;
            var m = Modal("WinModal", out card);
            ModalTitle(card, "Harika!");
            var sub = Ui.Label(card, "Müşterin ışıl ışıl parlıyor", 34, Ui.Muted);
            sub.style.marginTop = 8;

            var stars = Ui.Box(card).Ignore().Row();
            stars.style.justifyContent = Justify.Center;
            stars.style.marginTop = 40; stars.style.marginBottom = 20;
            for (int i = 0; i < 3; i++)
            {
                _winStars[i] = Ui.Icon(stars, IconKind.Star, i == 1 ? 210 : 170, Ui.Gold);
                _winStars[i].style.marginLeft = 6; _winStars[i].style.marginRight = 6;
                if (i == 1) _winStars[i].style.marginTop = -40;
            }
            _winBest = Ui.Label(card, "Yeni rekor!", 36, Ui.Gold, true);
            _winNote = Ui.Label(card, "", 32, Ui.Muted);
            _winNote.style.marginTop = 8;
            _winNote.style.whiteSpace = WhiteSpace.Normal;

            var next = Ui.Button(card, Ui.Pink, Ui.PinkDark, () => { if (Next != null) Next(); }, 140);
            next.style.marginTop = 44;
            Ui.Label(next, "Sonraki level", 50, Ui.Text, true);
            Ui.Icon(next, IconKind.Play, 44, Ui.Text).style.marginLeft = 16;

            _winSalonButton = Ui.Button(card, Ui.Gold, Ui.GoldDark, OpenSalon, 110);
            _winSalonButton.style.marginTop = 22;
            Ui.Icon(_winSalonButton, IconKind.Salon, 46, Ui.CardDark);
            Ui.Label(_winSalonButton, "Salona git", 40, Ui.CardDark, true).style.marginLeft = 14;

            var again = Ui.Button(card, Ui.Plum, Ui.PlumDark, () => { if (Restart != null) Restart(); }, 110);
            again.style.marginTop = 22;
            Ui.Icon(again, IconKind.Restart, 46, Ui.Text);
            Ui.Label(again, "Tekrar oyna", 40, Ui.Text, true).style.marginLeft = 14;
            return m;
        }

        private VisualElement BuildLoseModal()
        {
            VisualElement card;
            var m = Modal("LoseModal", out card);
            ModalTitle(card, "Bekleme alanı doldu");
            var sub = Ui.Label(card, "Şişeleri farklı bir sırayla dene.\nBekleyen şişelere dokunarak onları tekrar gönderebilirsin.", 34, Ui.Muted);
            sub.style.whiteSpace = WhiteSpace.Normal;
            sub.style.marginTop = 18;

            _continueButton = Ui.Button(card, Ui.Gold, Ui.GoldDark, () => { if (Continue != null) Continue(); }, 150);
            _continueButton.style.marginTop = 48;
            Ui.Icon(_continueButton, IconKind.Plus, 50, Ui.CardDark);
            var cl = Ui.Box(_continueButton).Ignore();
            cl.style.marginLeft = 16;
            var c1 = Ui.Label(cl, "1 slot ile devam et", 44, Ui.CardDark, true);
            c1.style.unityTextAlign = TextAnchor.MiddleLeft;
            var c2 = Ui.Label(cl, "Reklam izle · kaldığın yerden", 28, new Color(Ui.CardDark.r, Ui.CardDark.g, Ui.CardDark.b, 0.75f));
            c2.style.unityTextAlign = TextAnchor.MiddleLeft;

            var again = Ui.Button(card, Ui.Pink, Ui.PinkDark, () => { if (Restart != null) Restart(); }, 130);
            again.style.marginTop = 24;
            Ui.Icon(again, IconKind.Restart, 50, Ui.Text);
            Ui.Label(again, "Tekrar dene", 46, Ui.Text, true).style.marginLeft = 14;
            return m;
        }

        private VisualElement BuildPauseModal()
        {
            VisualElement card;
            var m = Modal("PauseModal", out card);
            var head = Ui.Box(card).Ignore().Row();
            var t = ModalTitle(head, "Duraklatıldı");
            t.style.flexGrow = 1;
            t.style.unityTextAlign = TextAnchor.MiddleLeft;
            CloseButton(head, () => Show(_pauseModal, false));

            var resume = Ui.Button(card, Ui.Pink, Ui.PinkDark, () => Show(_pauseModal, false), 140);
            resume.style.marginTop = 40;
            Ui.Icon(resume, IconKind.Play, 48, Ui.Text);
            Ui.Label(resume, "Devam et", 50, Ui.Text, true).style.marginLeft = 16;

            var salon = Ui.Button(card, Ui.Gold, Ui.GoldDark, () => { Show(_pauseModal, false); OpenSalon(); }, 120);
            salon.style.marginTop = 22;
            Ui.Icon(salon, IconKind.Salon, 48, Ui.CardDark);
            Ui.Label(salon, "Salon", 44, Ui.CardDark, true).style.marginLeft = 14;

            var levels = Ui.Button(card, Ui.Plum, Ui.PlumDark, () => { Show(_pauseModal, false); OpenLevels(); }, 120);
            levels.style.marginTop = 22;
            Ui.Icon(levels, IconKind.Star, 50, Ui.Gold);
            Ui.Label(levels, "Leveller", 44, Ui.Text, true).style.marginLeft = 14;

            var restart = Ui.Button(card, Ui.Plum, Ui.PlumDark, () => { Show(_pauseModal, false); if (Restart != null) Restart(); }, 120);
            restart.style.marginTop = 22;
            Ui.Icon(restart, IconKind.Restart, 48, Ui.Text);
            Ui.Label(restart, "Baştan başla", 44, Ui.Text, true).style.marginLeft = 14;

            var toggles = Ui.Box(card).Ignore().Row();
            toggles.style.marginTop = 22;
            // Ayar düğmeleri: kapalıyken soluk görünür.
            var sound = ToggleButton(toggles, () => { if (ToggleSound != null) ToggleSound(); }, IconKind.Sound, "Ses",
                out _soundRowIcon, out _soundRowLabel);
            var haptic = ToggleButton(toggles, () => { if (ToggleHaptics != null) ToggleHaptics(); }, IconKind.Vibrate, "Titreşim",
                out _hapticRowIcon, out _hapticRowLabel);
            haptic.style.marginLeft = 18;
            IconElement speedIcon;
            var speed = ToggleButton(toggles, () => { if (ToggleSpeed != null) ToggleSpeed(); }, IconKind.Speed, "1x",
                out speedIcon, out _speedRowLabel);
            speed.style.marginLeft = 18;
            return m;
        }

        private PressButton ToggleButton(VisualElement parent, Action onClick, IconKind icon, string text,
            out IconElement iconEl, out Label label)
        {
            var b = Ui.Button(parent, Ui.CardDark, Ui.Track, onClick, 110);
            b.style.flexGrow = 1; b.style.flexBasis = 0;
            b.contentContainer.style.paddingLeft = 10; b.contentContainer.style.paddingRight = 10;
            iconEl = Ui.Icon(b, icon, 46, Ui.Text);
            label = Ui.Label(b, text, 34, Ui.Text, true);
            label.style.marginLeft = 10;
            return b;
        }

        // ---------------------------------------------------------------- Salon

        private VisualElement BuildSalonModal()
        {
            VisualElement card;
            var m = Modal("SalonModal", out card);
            card.style.width = 960;
            card.style.paddingTop = 44; card.style.paddingBottom = 44;

            var head = Ui.Box(card).Ignore().Row();
            var t = ModalTitle(head, "Salon");
            t.style.unityTextAlign = TextAnchor.MiddleLeft;
            var pill = Ui.Box(head).Ignore().Row().Bg(Ui.CardDark).Radius(36).Pad(10, 22).Margin(0, 0, 0, 24);
            Ui.Icon(pill, IconKind.Star, 40, Ui.Gold);
            _salonStars = Ui.Label(pill, "0", 36, Ui.Text, true);
            _salonStars.style.marginLeft = 10;
            Ui.Spacer(head);
            CloseButton(head, CloseSalon);

            var person = Ui.Box(card).Ignore().Row();
            person.style.marginTop = 24;
            _portrait = new PortraitElement();
            _portrait.style.width = 340; _portrait.style.height = 340;
            _portrait.style.flexShrink = 0;
            person.Add(_portrait);
            var info = Ui.Box(person).Ignore();
            info.style.flexGrow = 1; info.style.flexShrink = 1;
            info.style.marginLeft = 30;
            var tag = Ui.Label(info, "MÜŞTERİ", 26, Ui.Pink, true);
            tag.style.unityTextAlign = TextAnchor.MiddleLeft;
            tag.style.letterSpacing = 4;
            _customerName = Ui.Label(info, "", 60, Ui.Text, true);
            _customerName.style.unityTextAlign = TextAnchor.MiddleLeft;
            _customerWish = Ui.Label(info, "", 32, Ui.Muted);
            _customerWish.style.unityTextAlign = TextAnchor.UpperLeft;
            _customerWish.style.whiteSpace = WhiteSpace.Normal;
            _customerWish.style.marginTop = 8;
            var progRow = Ui.Box(info).Ignore().Row();
            progRow.style.marginTop = 22;
            var track = Ui.Box(progRow).Ignore().Bg(Ui.Track).Radius(12);
            track.style.flexGrow = 1; track.style.height = 24; track.style.overflow = Overflow.Hidden;
            _salonProgressFill = Ui.Box(track).Ignore().Bg(Ui.Gold).Radius(12);
            _salonProgressFill.style.height = Length.Percent(100);
            _salonProgressLabel = Ui.Label(progRow, "0/4", 30, Ui.Text, true);
            _salonProgressLabel.style.marginLeft = 16;

            _salonFeedback = Ui.Label(card, "", 36, Ui.Gold, true);
            _salonFeedback.style.marginTop = 18;
            _salonFeedback.style.height = 46;

            _salonSteps = Ui.Box(card).Ignore();
            _salonSteps.style.marginTop = 6;

            _salonDoneBox = Ui.Box(card).Ignore();
            _salonDoneBox.style.alignItems = Align.Center;
            _salonDoneBox.style.marginTop = 20;
            Ui.Icon(_salonDoneBox, IconKind.Star, 120, Ui.Gold);
            var dl = Ui.Label(_salonDoneBox, "Bütün müşteriler ışıl ışıl!\nYeni müşteriler yakında.", 40, Ui.Text, true);
            dl.style.whiteSpace = WhiteSpace.Normal;
            dl.style.marginTop = 16;
            return m;
        }

        private void CloseSalon()
        {
            Show(_salonModal, false);
            // Kazanma ekranından gelindiyse oraya dön (Sonraki level düğmesi orada).
            if (_shownResult == GameResult.Won) Show(_winModal, true);
            else if (_shownResult == GameResult.Lost) Show(_loseModal, true);
        }

        public void OpenSalon()
        {
            Show(_winModal, false);
            Show(_loseModal, false);
            _salonFeedback.text = "";
            RefreshSalon(null);
            Show(_salonModal, true);
        }

        /// <summary>Salon ekranını yeniden çizer. feedback doluysa altın yazıyla gösterilir ve portre zıplar.</summary>
        public void RefreshSalon(string feedback)
        {
            if (GetSalon == null) return;
            var salon = GetSalon();
            int available = _state.AvailableStars;
            _salonBuiltFor = available;
            _salonStars.text = available.ToString();

            var c = salon.Current;
            int done = salon.AllDone ? c.Steps.Length : salon.CurrentStepIndex;
            _customerName.text = c.Name;
            _customerWish.text = c.Wish;
            _salonProgressLabel.text = done + "/" + c.Steps.Length;
            _salonProgressFill.style.width = Length.Percent(100f * done / c.Steps.Length);
            _portrait.Set(c, salon.DoneFeatures());

            if (feedback != null)
            {
                _salonFeedback.text = feedback;
                AddTween(_portrait, 0f, 0.45f, (e, k) =>
                {
                    float sc = 1f + 0.12f * Mathf.Sin(k * Mathf.PI);
                    e.style.scale = new Scale(new Vector3(sc, sc, 1f));
                });
                AddTween(_salonFeedback, 0f, 0.3f, (e, k) =>
                {
                    float sc = 0.6f + 0.4f * EaseOutBack(k);
                    e.style.scale = new Scale(new Vector3(sc, sc, 1f));
                });
            }

            _salonSteps.Clear();
            _salonSteps.style.display = salon.AllDone ? DisplayStyle.None : DisplayStyle.Flex;
            _salonDoneBox.style.display = salon.AllDone ? DisplayStyle.Flex : DisplayStyle.None;
            if (salon.AllDone) return;

            for (int i = 0; i < c.Steps.Length; i++)
            {
                var step = c.Steps[i];
                bool isDone = i < done, isNext = i == done;
                var row = Ui.Box(_salonSteps).Ignore().Row().Radius(30).Pad(10, 18);
                row.style.height = 104;
                row.style.marginTop = 12;
                row.Bg(isNext ? new Color(1f, 1f, 1f, 0.07f) : new Color(0, 0, 0, 0));

                var dot = Ui.Box(row).Ignore().Radius(32).Bg(isDone ? Ui.Pink : isNext ? Ui.Gold : Ui.CardDark);
                dot.style.width = 64; dot.style.height = 64;
                dot.style.justifyContent = Justify.Center; dot.style.alignItems = Align.Center;
                if (isDone) Ui.Icon(dot, IconKind.Check, 40, Ui.Text);
                else Ui.Label(dot, (i + 1).ToString(), 32, isNext ? Ui.CardDark : Ui.Muted, true);

                var title = Ui.Label(row, step.Title, 40, isDone || isNext ? Ui.Text : Ui.Muted, isNext);
                title.style.marginLeft = 24;
                title.style.flexGrow = 1;
                title.style.unityTextAlign = TextAnchor.MiddleLeft;

                if (isDone)
                {
                    Ui.Label(row, "Tamam", 32, Ui.Pink, true);
                }
                else if (isNext)
                {
                    bool affordable = available >= step.Cost;
                    if (!affordable)
                    {
                        var need = Ui.Label(row, (step.Cost - available) + " eksik", 28, Ui.Muted);
                        need.style.marginRight = 18;
                    }
                    var buy = Ui.Button(row, Ui.Gold, Ui.GoldDark, () => { if (BuySalonStep != null) BuySalonStep(); }, 86);
                    buy.style.minWidth = 190;
                    Ui.Icon(buy, IconKind.Star, 40, Ui.CardDark);
                    Ui.Label(buy, step.Cost.ToString(), 40, Ui.CardDark, true).style.marginLeft = 8;
                    Ui.SetDisabledLook(buy, !affordable);
                }
                else
                {
                    var cost = Ui.Box(row).Ignore().Row();
                    cost.style.opacity = 0.5f;
                    Ui.Icon(cost, IconKind.Star, 34, Ui.Gold);
                    Ui.Label(cost, step.Cost.ToString(), 34, Ui.Text, true).style.marginLeft = 6;
                }
            }
        }

        private VisualElement BuildLevelsModal()
        {
            VisualElement card;
            var m = Modal("LevelsModal", out card);
            card.style.width = 960;
            var head = Ui.Box(card).Ignore().Row();
            var t = ModalTitle(head, "Leveller");
            t.style.unityTextAlign = TextAnchor.MiddleLeft;
            var pill = Ui.Box(head).Ignore().Row().Bg(Ui.CardDark).Radius(36).Pad(10, 22).Margin(0, 0, 0, 24);
            Ui.Icon(pill, IconKind.Star, 40, Ui.Gold);
            _levelsStars = Ui.Label(pill, "0", 36, Ui.Text, true);
            _levelsStars.style.marginLeft = 10;
            Ui.Spacer(head);
            CloseButton(head, () => Show(_levelsModal, false));

            _levelGrid = Ui.Box(card).Ignore();
            _levelGrid.style.flexDirection = FlexDirection.Row;
            _levelGrid.style.flexWrap = Wrap.Wrap;
            _levelGrid.style.marginTop = 36;

            var pager = Ui.Box(card).Ignore().Row();
            pager.style.justifyContent = Justify.Center;
            pager.style.marginTop = 24;
            var prev = Ui.Button(pager, Ui.Plum, Ui.PlumDark, () => { _page--; RebuildLevelGrid(); }, 100);
            Ui.Label(prev, "<", 48, Ui.Text, true);
            prev.style.width = 120; prev.Compact();
            _pageLabel = Ui.Label(pager, "1 / 1", 36, Ui.Muted, true);
            _pageLabel.style.marginLeft = 30; _pageLabel.style.marginRight = 30;
            var next = Ui.Button(pager, Ui.Plum, Ui.PlumDark, () => { _page++; RebuildLevelGrid(); }, 100);
            Ui.Label(next, ">", 48, Ui.Text, true);
            next.style.width = 120; next.Compact();
            pager.name = "Pager";
            return m;
        }

        private static void CloseButton(VisualElement parent, Action onClick)
        {
            var close = Ui.Button(parent, Ui.CardDark, Ui.Track, onClick, 96);
            close.style.width = 96;
            close.Compact();
            Ui.Icon(close, IconKind.Close, 44, Ui.Text);
        }

        public void OpenLevels()
        {
            int count = LevelCount != null ? LevelCount() : 0;
            _page = Mathf.Clamp(_state.CurrentIndex / PerPage, 0, Mathf.Max(0, (count - 1) / PerPage));
            RebuildLevelGrid();
            Show(_levelsModal, true);
        }

        private void RebuildLevelGrid()
        {
            _levelGrid.Clear();
            int count = LevelCount != null ? LevelCount() : 0;
            int pages = Mathf.Max(1, (count + PerPage - 1) / PerPage);
            _page = Mathf.Clamp(_page, 0, pages - 1);
            int unlocked = MaxUnlocked != null ? MaxUnlocked() : 0;
            _levelsStars.text = _state.TotalStars.ToString();
            _pageLabel.text = (_page + 1) + " / " + pages;
            _levelsModal.Q("Pager").style.display = pages > 1 ? DisplayStyle.Flex : DisplayStyle.None;

            const float tile = 188f, gap = 16f;
            for (int i = _page * PerPage; i < Mathf.Min(count, (_page + 1) * PerPage); i++)
            {
                int index = i;
                bool open = i <= unlocked;
                bool current = i == _state.CurrentIndex;
                int best = open && BestStarsAt != null ? BestStarsAt(i) : 0;

                VisualElement t;
                if (open)
                {
                    t = Ui.Button(_levelGrid, current ? Ui.Pink : Ui.Plum, current ? Ui.PinkDark : Ui.PlumDark, () =>
                    {
                        Show(_levelsModal, false);
                        if (PickLevel != null) PickLevel(index);
                    }, tile);
                }
                else
                {
                    t = Ui.Box(_levelGrid).Bg(Ui.CardDark).Radius(tile * 0.36f);
                    t.style.height = tile;
                    t.style.justifyContent = Justify.Center;
                    t.style.alignItems = Align.Center;
                }
                t.style.width = tile;
                t.contentContainer.style.flexDirection = FlexDirection.Column;
                t.contentContainer.style.paddingLeft = 0; t.contentContainer.style.paddingRight = 0;
                t.style.marginRight = (i % 4 == 3) ? 0 : gap;
                t.style.marginBottom = gap;

                if (!open)
                {
                    Ui.Icon(t, IconKind.Lock, 64, new Color(1, 1, 1, 0.3f));
                    continue;
                }
                Ui.Label(t, (i + 1).ToString(), 64, Ui.Text, true);
                var row = Ui.Box(t).Ignore().Row();
                row.style.marginTop = 4;
                for (int s = 0; s < 3; s++)
                    Ui.Icon(row, IconKind.Star, 38, s < best ? Ui.Gold : new Color(0, 0, 0, 0.25f));
            }
        }

        // ---------------------------------------------------------------- Görünürlük ve animasyon

        private static bool Visible(VisualElement e) { return e != null && e.style.display == DisplayStyle.Flex; }

        private void Show(VisualElement modal, bool on)
        {
            if (on == Visible(modal)) return;
            if (!on)
            {
                modal.style.display = DisplayStyle.None;
                return;
            }
            modal.style.display = DisplayStyle.Flex;
            modal.style.opacity = 0;
            var card = modal.ElementAt(0);
            AddTween(modal, 0f, 0.18f, (e, k) => e.style.opacity = k);
            AddTween(card, 0f, 0.28f, (e, k) =>
            {
                float sc = 0.85f + 0.15f * EaseOutBack(k);
                e.style.scale = new Scale(new Vector3(sc, sc, 1f));
            });
            if (modal == _pauseModal) RefreshToggles();
        }

        private void AddTween(VisualElement target, float delay, float duration, Action<VisualElement, float> apply, Action done = null)
        {
            _tweens.RemoveAll(t => t.Target == target);
            apply(target, 0f);
            _tweens.Add(new Tween { Target = target, Delay = delay, Duration = duration, Apply = apply, Done = done });
        }

        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }

        public void Toast(string text)
        {
            _toastLabel.text = text;
            _toastUntil = Time.unscaledTime + 2.6f;
            _toast.style.display = DisplayStyle.Flex;
            AddTween(_toast, 0f, 0.2f, (e, k) =>
            {
                e.style.opacity = k;
                e.style.translate = new Translate(0, 30f * (1f - k));
            });
        }

        private void Update()
        {
            ApplySafeArea();

            float dt = Time.unscaledDeltaTime;
            for (int i = _tweens.Count - 1; i >= 0; i--)
            {
                var t = _tweens[i];
                t.Age += dt;
                if (t.Age < t.Delay) continue;
                float k = Mathf.Clamp01((t.Age - t.Delay) / Mathf.Max(0.0001f, t.Duration));
                t.Apply(t.Target, k);
                if (k >= 1f)
                {
                    _tweens.RemoveAt(i);
                    if (t.Done != null) t.Done();
                }
            }

            if (_toast.style.display == DisplayStyle.Flex && Time.unscaledTime > _toastUntil && !_tweens.Exists(t => t.Target == _toast))
            {
                AddTween(_toast, 0f, 0.25f, (e, k) => e.style.opacity = 1f - k,
                    () => _toast.style.display = DisplayStyle.None);
            }
        }

        private void ApplySafeArea()
        {
            var screen = new Vector2Int(Screen.width, Screen.height);
            var safe = Screen.safeArea;
            if (safe == _lastSafe && screen == _lastScreen) return;
            _lastSafe = safe;
            _lastScreen = screen;
            if (_root.panel == null || Screen.width <= 0 || Screen.height <= 0) return;
            // Ekran pikselini panel birimine çevir (ölçek her iki eksende aynı).
            float scale = _root.layout.height > 0 ? _root.layout.height / Screen.height : 1f;
            _safe.style.top = (Screen.height - safe.yMax) * scale;
            _safe.style.bottom = safe.yMin * scale;
            _safe.style.left = safe.xMin * scale;
            _safe.style.right = (Screen.width - safe.xMax) * scale;
        }

        /// <summary>Ekran noktası (sol alt orijinli) bir HUD öğesinin üzerinde mi? Öyleyse oyun dokunuşu yok sayar.</summary>
        public bool IsPointerOverUI(Vector2 screenPos)
        {
            if (IsPaused || _shownResult != GameResult.Playing) return true;
            var panel = _root.panel;
            if (panel == null) return false;
            var p = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPos.x, Screen.height - screenPos.y));
            var picked = panel.Pick(p);
            return picked != null && picked != _root;
        }

        // ---------------------------------------------------------------- Durum

        public void Bind(HudState s)
        {
            bool resultChanged = s.Result != _shownResult;
            _state = s;

            _levelLabel.text = "LEVEL " + s.LevelNumber;
            _titleLabel.text = s.Title;
            _hardTag.style.display = s.Hard ? DisplayStyle.Flex : DisplayStyle.None;
            _starsLabel.text = s.AvailableStars.ToString();
            _salonDot.style.display = s.SalonReady ? DisplayStyle.Flex : DisplayStyle.None;
            _winSalonButton.style.display = s.SalonReady ? DisplayStyle.Flex : DisplayStyle.None;
            // Salon açıkken yıldız sayısı değişirse satırları (alınabilir/eksik) yeniden kur.
            if (Visible(_salonModal) && s.AvailableStars != _salonBuiltFor) RefreshSalon(null);

            int pct = Mathf.RoundToInt(s.Progress01 * 100f);
            _progressLabel.text = pct + "%";
            _progressFill.style.width = Length.Percent(Mathf.Clamp(s.Progress01 * 100f, 0f, 100f));

            _movesLabel.text = s.Moves.ToString();
            for (int i = 0; i < 3; i++) _liveStars[i].IconColor = i < s.LiveStars ? Ui.Gold : Ui.EmptyStar;
            _thresholdLabel.text = s.NextThreshold >= 0
                ? s.LiveStars + " yıldız için " + (s.NextThreshold - s.Moves) + " hamle hakkın var"
                : "";

            _hintBadgeLabel.text = s.HintsLeft.ToString();
            _hintBadge.style.display = s.HintsLeft > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            Ui.SetDisabledLook(_hintButton, s.HintsLeft <= 0 || s.Result != GameResult.Playing);
            _speedLabel.text = s.Fast ? "2x" : "1x";
            ((PressButton)_speedButton).SetColors(s.Fast ? Ui.Pink : Ui.Plum, s.Fast ? Ui.PinkDark : Ui.PlumDark);

            if (Visible(_pauseModal)) RefreshToggles();
            if (Visible(_levelsModal)) _levelsStars.text = s.TotalStars.ToString();
            if (resultChanged) OnResultChanged(s);
        }

        private void RefreshToggles()
        {
            _soundRowIcon.Set(_state.Muted ? IconKind.Mute : IconKind.Sound, Ui.Text);
            _soundRowLabel.style.opacity = _state.Muted ? 0.5f : 1f;
            _soundRowIcon.style.opacity = _state.Muted ? 0.5f : 1f;
            _hapticRowIcon.Set(_state.HapticsOn ? IconKind.Vibrate : IconKind.VibrateOff, Ui.Text);
            _hapticRowLabel.style.opacity = _state.HapticsOn ? 1f : 0.5f;
            _hapticRowIcon.style.opacity = _state.HapticsOn ? 1f : 0.5f;
            _speedRowLabel.text = _state.Fast ? "2x" : "1x";
        }

        private void OnResultChanged(HudState s)
        {
            _shownResult = s.Result;
            Show(_winModal, false);
            Show(_loseModal, false);
            if (s.Result == GameResult.Playing) return;

            Show(_pauseModal, false);
            Show(_levelsModal, false);
            Show(_salonModal, false);

            if (s.Result == GameResult.Won)
            {
                _winBest.style.display = s.NewBest ? DisplayStyle.Flex : DisplayStyle.None;
                _winNote.text = s.ResultNote;
                Show(_winModal, true);
                // Yıldızlar sırayla, zıplayarak gelir.
                for (int i = 0; i < 3; i++)
                {
                    var star = _winStars[i];
                    bool earned = i < s.EarnedStars;
                    star.IconColor = earned ? Ui.Gold : Ui.EmptyStar;
                    if (!earned) { star.style.scale = new Scale(Vector3.one); continue; }
                    AddTween(star, 0.35f + i * 0.28f, 0.4f, (e, k) =>
                    {
                        float sc = EaseOutBack(k) * 1f;
                        e.style.scale = new Scale(new Vector3(sc, sc, 1f));
                        e.style.rotate = new Rotate(Angle.Degrees(-40f * (1f - k)));
                    }, () => { if (StarPopped != null) StarPopped(); });
                    star.style.scale = new Scale(Vector3.zero);
                }
            }
            else
            {
                _continueButton.style.display = s.CanContinue ? DisplayStyle.Flex : DisplayStyle.None;
                Show(_loseModal, true);
            }
        }

        /// <summary>Level değişince açık sonuç penceresini kapatır.</summary>
        public void ResetForNewLevel()
        {
            _shownResult = GameResult.Playing;
            Show(_winModal, false);
            Show(_loseModal, false);
            _toast.style.display = DisplayStyle.None;
        }
    }
}
