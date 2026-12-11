# Glow Flow: Salon Puzzle (prototip)

Oje şişeleri konveyörde (salon tezgâhında) piksel tasarımın etrafında döner ve aynı renkteki pikselleri boyar/temizler.
Bu Unity projesi çekirdek oynanışı, 15 levelı, PNG → level aracını ve testleri içerir.

## Kurulum (Unity 6)

1. Depoyu klonla veya GitHub'dan indir.
2. Unity Hub'da **Add project from disk** ile depo klasörünü aç. Proje Unity 6 ile yapılandırılmıştır.
3. `Assets/GlowFlow/Scenes/GlowFlow_Prototype.unity` sahnesini açıp **Play**'e bas. Sahneyi yeniden oluşturmak için üst menüden **Glow Flow ▸ Create Prototype Scene**'i seç.
4. Telefonda denemek için platformu iOS/Android olarak seç ve ekran yönünü **Portrait** yap.

Input System paketi kuruluysa onu, değilse eski Input'u otomatik kullanır.

## Nasıl oynanır

- Alttaki sütunların **en önündeki** şişeye dokun → şişe konveyöre çıkar.
- Şişe ızgaranın etrafında bir tur atar. Her adımda içeri doğru bakar: o çizgideki **ilk dolu hücrenin üst katmanı** kendi rengiyse onu siler ve sayısı 1 azalır.
- Sayısı biten şişe kaybolur. Turu bitirip hâlâ sayısı olan şişe **bekleme slotuna** iner. Oraya dokunursan tekrar konveyöre çıkar.
- Bekleme slotları doluyken bir şişe daha inmek zorunda kalırsa level kaybedilir.
- **Katmanlar:** hücrenin köşesindeki küçük nokta, alttaki katmanın rengidir. Önce üst katman temizlenmeli.
- **Glitter şişe** (altın halkalı): isabet ettiği hücrenin 8 komşusundaki aynı renkleri de siler.
- **Kuruma hücreleri** (üstünde parlak örtü ve sayı olan hücreler): oje henüz ıslak. Sayı, hücrenin kaç **hamle** (şişe fırlatma) sonra kuruyacağıdır. Islak hücre vurulamaz ve arkasındaki hücreleri de kapatır; her fırlatmada sayı 1 azalır.
- **Yıldızlar:** kazanınca hamle sayısına göre 1-3 ★ alırsın. Hedef (par), otomatik çözücünün hamle sayısıdır (en az şişe sayısı kadar). 3 ★ için par + %15, 2 ★ için par + %50 hamle. Her levelın en iyi skoru saklanır; toplam yıldıza sadece rekoru geçen kısım eklenir.
- **Reklamla devam:** kaybedince bir kez, kaldığın yerden +1 bekleme slotuyla devam edebilirsin (tahta ve kuyruk korunur). Devam edilen level en fazla 1 ★ verir.
- **Arayüz:** üstte level adı, toplam yıldız ve menü (≡); altında tasarımın ne kadarının temizlendiğini gösteren çubuk ve "şu an bitse kaç yıldız" göstergesi (kaç hamle hakkın kaldığıyla). Altta hız (1x/2x) ve ipucu düğmeleri. Menüden devam/leveller/baştan başla/ses/hız.
- **İpucu** (sağ altta, level başına 3 hak): önerilen şişenin etrafında beyaz bir halka atar. İpucu her olası hamleyi oyunun bir kopyasında dener ve sonrasını otomatik çözücüyle oynatıp en iyisini seçer; gerekirse "bekle" der. İpucu kullanılan level en fazla 2 ★ verir.
- **Salon:** levellardan kazanılan yıldızlar salonda harcanır. Üst bardaki yıldız sayacına (ya da menüdeki **Salon**'a) dokun: sıradaki müşterinin makeover adımlarını (saç, cilt, göz, ruj, oje, elbise) sırayla yıldızla açarsın ve portresi her adımda değişir. Müşteri bitince sıradaki gelir (Elif → Zeynep → Derya → Melis). Alınabilir bir adım varsa yıldız sayacında pembe nokta ve kazanma ekranında **Salona git** düğmesi çıkar.
- **Leveller** (menüden): tüm levelları, en iyi yıldızları ve kilitli olanları gösterir. Menü ya da level ekranı açıkken oyun durur.

## Klasör yapısı

```
Assets/GlowFlow/
  Scripts/Core/      Saf C# oyun kuralları (Unity'siz, test edilebilir)
    LevelData.cs       Level formatı + hücre kodlaması
    Board.cs           Katmanlı piksel ızgarası
    ConveyorPath.cs    Izgaranın etrafındaki konveyör yolu
    GameSimulation.cs  Kurallar: fırlatma, adım, atış, dock, kazan/kaybet; hamle kaydı + Replay()
    LevelBuilder.cs    Tasarımdan şişe üretimi + GreedySolver (çözülebilirlik kontrolü)
    StarRating.cs      Yıldız hesabı (çözücüye göre par)
    Salon.cs           Salon meta oyunu: müşteriler, makeover adımları, yıldız harcama
    AnalyticsEvent.cs  Analitik olayı + tek satır JSON
    HintAdvisor.cs     İpucu: hamleleri oyunun kopyasında deneyip en iyisini seçer
  Scripts/Game/      Unity görsel katmanı (gri kutu)
    GameController.cs  Sahneyi kodla kurar, girdi, HUD, booster
    BoardView.cs / BottleView.cs / Layout.cs / GrayboxArt.cs / LevelRepository.cs
    Fx.cs              Atış ışını, isabet parçacıkları, kuruma halkası, konfeti
    Sfx.cs             Kodla üretilen ses efektleri (dosya gerekmez), kombo sesi
    Hud.cs             Oyun arayüzü (UI Toolkit, tamamen kodla): üst bar, durum kartı, alt bar, modallar
    UiKit.cs           Arayüz renkleri, stil yardımcıları, basılabilir düğme, vektör ikonlar (Painter2D)
    PortraitElement.cs Salon müşterisinin vektör portresi (adımlar portrede görünür)
    Analytics.cs       Analitik giriş noktası ve sink'ler (Console + analytics.jsonl)
    Haptics.cs         iOS/Android dokunsal geri bildirim
    GlowFlowSkin.cs    Gerçek sprite/ses/font için bağlantı noktası (Resources/GlowFlowSkin.asset)
  Plugins/iOS/       GlowFlowHaptics.mm (UIImpactFeedbackGenerator)
  Editor/
    GlowFlowMenu.cs     Sahne oluşturma, skin oluşturma, ilerleme sıfırlama
    PngToLevelWindow.cs PNG → Level aracı
  Resources/Levels/  level_001.json … level_015.json
  Tests/EditMode/    NUnit testleri (Window ▸ General ▸ Test Runner)
Tools/GenerateLevels.cs  başlangıç levellarını üreten geliştirici aracı
```

## Level formatı

`rows` içinde her hücre boşlukla ayrılır. `.` boş hücredir. Rakamlar katmanlardır ve **ilk karakter en üst katmandır**: `"40"` üstte parlatıcı (4), altta pembe (0) demek.
Renk numaraları `palette` dizisindeki sırayı gösterir.

Opsiyonel `drying` dizisi `rows` ile aynı şekildedir: rakam = hücrenin kaç hamle ıslak kalacağı, `.` = kuru hücre.

```json
"drying": [
  "2 . . 2",
  ". . . ."
]
```

## PNG → Level

**Glow Flow ▸ PNG → Level**: bir piksel-art PNG seç, ızgara genişliğini ve renk sayısını ayarla, istersen baz kat ekle → **Level oluştur**.
Araç şişeleri üretir, otomatik çözücüyle kazanılabilir olduğunu doğrular ve sıradaki `level_XXX.json` olarak kaydeder.

## Başlangıç levelları (çözücü sonuçları)

| # | Ad | Izgara | Şişe | Not |
|---|---|---|---|---|
| 1 | İlk Oje | 6x6 | 3 | Tutorial |
| 2 | Kalp | 7x7 | 4 | |
| 3 | Ruj | 6x8 | 4 | |
| 4 | Baz Kat | 8x7 | 8 | İlk katmanlı level |
| 5 | Çiçek | 9x9 | 6 | |
| 6 | Parıltı | 9x8 | 5 | Glitter tanıtımı |
| 7 | Far Paleti | 8x8 | 11 | Koyu baz kat |
| 8 | Ombre Saç | 8x7 | 8 | Parlatıcı üst katman |
| 9 | Dudak | 11x7 | 11 | |
| 10 | Glow Portre | 10x10 | 11 | ZOR, 3 bekleme slotu |
| 11 | Taze Manikür | 8x7 | 5 | Kuruma hücreleri tanıtımı |
| 12 | Islak Parlatıcı | 7x9 | 7 | Katman + kuruma |
| 13 | Yıldız Tırnak | 9x9 | 8 | Glitter + kuruma, baz kat |
| 14 | Kedi Göz | 10x7 | 14 | Hepsi bir arada, dock 4'te 3'e kadar doluyor |
| 15 | Gala Gecesi | 10x10 | 11 | ZOR, 3 bekleme slotu, 5 hamle ıslak merkez |

Zorluk eğrisi henüz kaba bir taslak; oynadıkça `Opt` değerleri (atış, slot, sütun) ayarlanmalı.

## Analitik

Olaylar `Analytics.Track` ile gönderilir. Şu an Editor/development build'de Console'a (`[Analytics] {...}`) ve cihazda
`Application.persistentDataPath/analytics.jsonl` dosyasına (satır başına bir JSON, 1 MB'da döner) yazılır.
Gerçek SDK'yı bağlamak için `IAnalyticsSink` uygulayan bir sınıf yazıp açılışta `Analytics.AddSink(...)` çağırmak yeter.

| Olay | Parametreler |
|---|---|
| `level_start` | level, attempt |
| `level_win` | level, moves, par, stars, hints, continues, seconds |
| `level_lose` | level, moves, progress (0-1), seconds |
| `level_restart` | level, moves, progress |
| `continue_used` | level |
| `hint_used` | level, hints_left |
| `salon_step` | customer, step, cost |

Her olayda ayrıca `event`, `session` (açılış başına rastgele kimlik) ve `ts` (Unix ms) vardır. Kişisel veri toplanmaz.

## Haptik

Fırlatma (hafif), isabet (hafif, seyreltilmiş), bekleme alanına inme (orta), yıldız (orta), kazanma (başarı), kaybetme (hata).
iOS'ta `Plugins/iOS/GlowFlowHaptics.mm`, Android 8+'da `VibrationEffect` kullanılır; editörde bir şey yapmaz.
Menüdeki **Titreşim** düğmesiyle kapatılabilir.

## Gerçek sanat, ses ve font

**Glow Flow ▸ Create Skin Asset** → `Resources/GlowFlowSkin.asset` oluşur. Inspector'dan atanan her şey kodla üretilen
yerine kullanılır; boş bırakılan alanlar gri kutu hâlinde kalır:
- **Font:** arayüz ve şişe sayıları (Türkçe karakterleri içeren bir font seç).
- **Sprite'lar:** `cell` (piksel hücresi), `bottle` (oje şişesi), `slot` (konveyör/bekleme yeri). Beyaz tonlu çiz; oyun palet rengiyle boyar.
- **Sesler:** pop, launch, dock, dried, tap, win, lose.

## Faz 1 için sıradaki işler

- ~~Gerçek "reklamla devam"~~ ✅ (gerçek reklam SDK'sı hâlâ bağlanmadı)
- ~~Kuruma hücreleri~~ ✅
- ~~Yıldız puanlama, ses, temel efektler, hız düğmesi~~ ✅
- ~~İpucu booster'ı, level seçme ekranı~~ ✅
- ~~OnGUI yerine gerçek arayüz~~ ✅ (UI Toolkit; ek paket gerekmez)
- ~~Salon meta ekranı: yıldız → müşteri makeover adımları~~ ✅
- ~~Haptik~~ ✅ (iOS + Android; gerçek cihazda denenmeli)
- ~~Analitik: level başlangıç/bitiş/kayıp eventleri~~ ✅ (yerel dosya; gerçek SDK Faz 2)
- Gerçek sanat, ses dosyaları ve marka fontu: kod tarafı hazır (Skin asset); dosyaların sanatçıdan gelmesi gerekiyor.
