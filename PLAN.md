# PLAN.md — Fizik Tabanlı "Masa Üstü Devirme" Mobil Oyunu

> Bu doküman kod içermez. Amacı, projeyi Claude Code + Unity-MCP ile fazlar
> halinde inşa ederken referans alınacak mimari, klasör yapısı, script
> envanteri ve yol haritasını tanımlamaktır. Her faz kendi içinde test
> edilebilir ve bir öncekinin üzerine inşa edilir.

## 0. Mevcut Proje Durumu (Baseline)

- Unity 6000.x, URP 17.3.0 kurulu.
- Paketler: Input System 1.19, AI Navigation, Timeline, Test Framework,
  Unity-MCP (com.ivanmurzak.unity.mcp) — henüz oyun kodu yok.
- `Assets/` şu an sadece Unity'nin varsayılan `Settings`, `Scenes`,
  `TutorialInfo`, `InputSystem_Actions` içeriyor.
- Bu plan, sıfırdan bir proje iskeleti kurulacağını varsayar.

## 0.1 Oyun Konsepti (Netleştirilmiş)

- Oyuncu ekrana dokunup top fırlatıyor (aim/launch, güç+açı).
- Karşıda bir **masa** var; masanın üzerinde level'a göre değişen
  engel/kutu/ördek gibi çeşitli objeler duruyor.
- Fizik gerçekçi: top objelere çarpıyor, objeler birbirine çarpıp devrilip
  düşebiliyor (zincirleme etki, ama **scriptlenmiş** bir domino sistemi
  değil — Unity fizik motorunun doğal sonucu).
- Engeller iki şekilde "temizlenmiş" sayılabilir (bkz. 2.4):
  masadan fiziksel olarak düşme, ya da darbe alıp kırılma — tipe göre değişir.
- Level başına sabit bir **atış hakkı** var. Atış hakkı biterken masada hâlâ
  engel kalmışsa level **başarısız**; tüm engeller temizlenirse level
  **başarılı** sayılır ve level seçim haritasında bir sonraki level açılır.
- İlerlemeyle birlikte **güç yetenekleri (power-up)** açılıyor — örn. "Mega
  Top": daha büyük/güçlü bir top göndererek tek atışta daha fazla engelin
  düşmesini sağlıyor. Belirli bir level'ı tamamlayınca kalıcı olarak açılıyor.
- Level akışı: level bitince sonuç ekranı (yıldız + coin) gösterilir, ayrıca
  bir **level seçim haritası** üzerinden istenilen açık level'a gidilebilir.
- Yıldız/skor ve coin ekonomisi kapsamda — coin'ler ileride mağaza/power-up
  yükseltmeleri için zemin hazırlar.

---

## 1. Proje Klasör Yapısı

```
Assets/
  _Project/                      # Tüm oyuna özgü içerik buranın altında (3rd-party ile karışmasın)
    Scripts/
      Core/                      # Genel altyapı: ServiceLocator/DI, GameState, EventBus, Singleton'lar
      Aim/                       # Nişan alma, trajectory, input
      Physics/                   # Fırlatılan mermi, impact/settle tespiti
      Targets/                   # Hedef/obstacle tipleri, masa sınır tespiti
      Level/                     # Level data, LevelLoader, LevelManager, win/lose kontrolü
      Progression/                # Level seçim haritası, yıldız/skor, save sistemi
      Economy/                   # Coin, IAP, reward mantığı (arayüz düzeyinde)
      PowerUps/                  # Güç yeteneği tanımı, unlock takibi, seçim mantığı
      Ads/                       # Reklam servis arayüzü ve mock/gerçek implementasyon
      Audio/                     # Ses/müzik yöneticisi
      VFX/                       # Kamera shake, particle tetikleyiciler, squash&stretch
      UI/                        # Ana menü, HUD, popup, ayarlar ekranı controller'ları
      Pooling/                   # Generic object pool altyapısı
      Utils/                     # Extension methodlar, math helper (trajectory hesap vb.)
      Editor/                    # Level editör aracı, custom inspector'lar (Editor-only asmdef)
    Prefabs/
      Targets/                   # Her hedef tipi için prefab (kutu, ördek, engel varyasyonları)
      Projectiles/                # Mermi prefabları (normal top, mega top vb.)
      Environment/                 # Masa, zemin, sınır, dekor
      UI/                          # UI prefabları (buton, popup, level-node, power-up ikonu)
      VFX/                         # Particle/efekt prefabları
    ScriptableObjects/
      Levels/                     # LevelDataSO asset'leri (Level_001.asset, ...)
      Targets/                    # TargetTypeConfig gibi tip bazlı ayar SO'ları
      PowerUps/                   # PowerUpDefinitionSO asset'leri (MegaTop.asset, ...)
      Economy/                    # EconomyConfig, ShopItemConfig
      Audio/                      # AudioLibrary / SFX-Music referans SO'ları
      GameConfig/                 # Global tuning (fizik sabitleri, güç eğrisi vb.)
    Materials/
      Targets/
      Environment/
      UI/
    Textures/
    Models/
    Animations/
    Audio/
      SFX/
      Music/
    Scenes/
      Bootstrap.unity            # Kalıcı sistemler (managers) — additive yükleme başlangıcı
      MainMenu.unity
      LevelSelect.unity          # Level seçim haritası
      Gameplay.unity             # Additive: aktif level bu sahneye yüklenir
    Settings/                    # URP asset'leri, Quality/Graphics presetleri
    Fonts/
  Plugins/                       # 3rd-party SDK'lar (Ads/IAP native plugin'leri ileride)
  TutorialInfo/                  # Unity default — silinebilir/temizlenebilir

ProjectSettings/
Packages/
```

**Kurallar:**
- Tüm proje kodu/varlığı `_Project/` altında; 3rd-party asset'ler (ör. ileride
  eklenecek Ads SDK) dışarıda kalır, çakışma riski azalır.
- Her üst klasörde asmdef sınırları: `Game.Core`, `Game.Gameplay`,
  `Game.UI`, `Game.Editor` (Editor-only). Derleme sürelerini kısa
  tutar, Editor kodu runtime build'e sızmaz.
- Prefab/SO isimlendirme: `PF_` prefix prefab, `SO_` prefix ScriptableObject
  instance'ları için (opsiyonel ama aramayı kolaylaştırır).

---

## 2. Script / Component Envanteri

### 2.1 Core

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `GameManager` | Oyunun üst seviye durum makinesi (Boot, Menu, LevelSelect, Gameplay, Win, Lose, Paused) | `Bootstrap` sahnesinde kalıcı boş GameObject |
| `ServiceLocator` | Manager'lara (Audio, Ads, Save, Economy, PowerUp) global erişim, DI yerine hafif çözüm | `Bootstrap` |
| `EventBus` (statik ya da SO-event tabanlı) | Sistemler arası gevşek bağlı iletişim (ör. `OnTargetCleared`, `OnLevelWon`, `OnPowerUpUnlocked`) | Statik sınıf / SO event asset'leri |
| `SceneLoader` | Additive sahne yükleme/boşaltma, loading ekranı tetikleme | `Bootstrap` |
| `SaveSystem` | JSON tabanlı local save (progression, coin, unlock'lar, ayarlar) — ileride cloud save'e taşınabilir arayüz | `Bootstrap` |

### 2.2 Aim / Input

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `AimInputController` | Dokunma/mouse input'unu okur (Input System), sürükleme vektörünü hesaplar | `Launcher` GameObject |
| `TrajectoryPredictor` | Fizik simülasyonu ile (ör. `Physics.SimulateBody` veya analitik parabol) yörünge noktalarını hesaplar | `Launcher` |
| `TrajectoryLineRenderer` | Hesaplanan noktaları `LineRenderer`/dot-dash prefab dizisiyle görselleştirir | `Launcher` altında child |
| `LaunchController` | Güç/açı sınırlarını uygular, seçili mermi tipini (normal top / aktif power-up) fırlatır, atış sayısını `LevelManager`'a bildirir | `Launcher` |
| `AimAngleClamp` (opsiyonel yardımcı) | Min/max açı ve güç kısıtlarını level bazlı okuma | `Launcher` |

### 2.3 Physics / Projectile

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `Projectile` | Mermi davranışı: yaşam süresi, çarpışma tespiti, havuza geri dönüş tetikleme | Her mermi prefabı |
| `ImpactForceApplier` | Çarpışma anında gerçek fizik itkisini "game feel" için ölçekler (ör. hafif ek kuvvet) — birincil mekanik değil, sadece his ayarı | Mermi prefabı |
| `RestingBodySleeper` (opsiyonel optimizasyon) | Sahne sakinleştiğinde `Rigidbody.Sleep()` ile fizik yükünü azaltır, "level bitti mi" kontrolü için sinyal verir | `PhysicsLevelWatcher` üstünde |
| `PhysicsLevelWatcher` | Sahnedeki tüm rigidbody'lerin uyku durumuna geçtiğini algılar → "atış sonu, sonuç değerlendir" event'i fırlatır | `Gameplay` sahnesinde boş GameObject |

> Not: Zincirleme etki (bir obje diğerine çarpıp onu da düşürmesi) ayrı bir
> "chain reaction" scripti gerektirmez — gerçekçi Rigidbody çarpışmalarının
> doğal sonucudur. Bu, hem daha az kod hem de daha inandırıcı fizik demektir.

### 2.4 Targets / Obstacles (Masa Üstü Objeler)

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `TargetBase` (abstract) | Ortak hedef davranışı: id, `OnCleared` event, `TargetRegistry`'ye otomatik kayıt/çıkış | Tüm hedef prefablarının base'i |
| `FallOffTarget` : `TargetBase` | Masa yüzeyinden fiziksel olarak ayrılınca (bkz. `TableBoundsWatcher`) cleared sayılır — health yok, saf konum/fizik tabanlı. Çoğu obje (kutu, ördek, genel engel) için **varsayılan tip** | Genel amaçlı masa üstü prop prefabları |
| `BreakableTarget` : `TargetBase` | Darbe şiddeti eşiği aşılınca kırılır/parçalanır ve cleared sayılır (health tabanlı) — masadan düşmesi şart değil, dayanıklı/özel objeler için | Güçlendirilmiş kutu, özel dayanıklı prop'lar |
| `TableBoundsWatcher` | Masanın "üzerinde" sayılan alanı tanımlar (trigger volume ya da Y-eşik + masa sınırı); bir `FallOffTarget` bu alandan çıkınca `OnCleared`'ı tetikler | `Table` GameObject (masa geometrisine göre kurulur) |
| `SpecialMechanicTarget` (ör. `BouncePad`, `FuseBox`) | Özel davranışlı objeler için genişletilebilir taban; her biri ayrı script | İlgili özel prefablar |
| `TargetRegistry` | Aktif level'deki tüm `TargetBase` referanslarını tutar, kalan hedef sayısını `LevelManager`'a bildirir | `Gameplay` sahnesinde boş GameObject |

> Genişletilebilirlik notu: Yeni bir obstacle tipi eklemek = `TargetBase`'den
> türeyen yeni bir script + prefab. Var olan sistemlere dokunmadan
> eklenebilmeli. Daha karmaşık davranışlar (domino sırası, denge yapısı vb.)
> ileride `FallOffTarget`'tan türeyen ek bir tip olarak eklenebilir; mimari
> buna açık ama başlangıç kapsamında zorunlu değil.

### 2.5 Level

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `LevelDataSO` (ScriptableObject) | Bir level'in tüm verisi: obje yerleşimleri, atış hakkı, yıldız eşikleri, aim kısıtları, izin verilen power-up'lar | `ScriptableObjects/Levels/Level_XXX.asset` |
| `LevelLoader` | `LevelDataSO`'yu okuyup sahneye prefab instantiate eder (spawn işlemi) | `Gameplay` sahnesi |
| `LevelManager` | Win/lose koşulunu değerlendirir (`TargetRegistry` boşaldı mı / atış hakkı bitti mi), `GameManager`'a bildirir | `Gameplay` sahnesi |
| `ShotCounter` | Kalan atış hakkını takip eder, UI'a bildirir | `Gameplay` sahnesi |
| `StarScoreCalculator` | Level sonunda kalan atışa göre 1-3 yıldız hesaplar | `LevelManager` üstünde ya da ayrı obje |

### 2.6 Progression / Economy

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `LevelProgressData` | Save edilen ilerleme: açık level, yıldızlar, en iyi skor, açılmış power-up id'leri | `SaveSystem` içinde serileştirilen model |
| `LevelSelectController` | Level seçim haritasındaki grid/node'ları `LevelProgressData`'ya göre kilit/açık render eder | `LevelSelect` sahnesi |
| `EconomyManager` | Coin bakiyesi, kazanma/harcama işlemleri, event yayınlama | `Bootstrap` (servis) |
| `ShopController` (iskelet) | Coin ile açılabilecek kozmetik/power-up yükseltme öğeleri listesi | `Shop` UI prefabı |

### 2.7 Power-Ups (Güç Yetenekleri)

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `PowerUpDefinitionSO` (ScriptableObject) | Bir power-up'ın tanımı: id, isim, ikon, `unlockLevelId` (kaçıncı level tamamlanınca açılır), mermi override prefabı, kullanım modeli (sınırsız / level başına sınırlı hak / coin maliyeti) | `ScriptableObjects/PowerUps/MegaTop.asset` |
| `PowerUpManager` | `LevelProgressData`'dan açılmış power-up'ları okur, seçili power-up state'ini tutar, kullanım hakkını/coin maliyetini düşer, level tamamlanınca yeni unlock kontrolü yapar | `Bootstrap` (servis) |
| `PowerUpSelectorUI` | HUD'da açılmış power-up'ları ikon olarak listeler, seçim/iptal etkileşimini yönetir | `Gameplay` sahnesi UI |
| `PowerUpUnlockPopup` | Yeni bir power-up açıldığında (level tamamlama anında) tebrik/tanıtım popup'ı gösterir | `Gameplay` sahnesi UI |
| `MegaBallProjectile` : `Projectile` | İlk power-up örneği: büyük ölçek/kütle, çarpma anında yakın rigidbody'lere ek dışa doğru itki uygulayan `AreaImpactForce` bileşeniyle "daha fazla engel düşürme" hissini verir | Mega top mermi prefabı |
| `AreaImpactForce` | Çarpışma noktası etrafındaki belirli yarıçaptaki rigidbody'lere radyal patlama benzeri kuvvet uygular | Mega top ve ileride eklenecek diğer "alan etkili" power-up prefabları |

> Tasarım notu: `PowerUpDefinitionSO`, `LevelDataSO`'ya değil kendi
> `unlockLevelId`'sine referans verir — bu, level ve power-up sistemlerini
> birbirinden bağımsız (döngüsel referans olmadan) tutar. `LevelDataSO`
> üzerindeki `restrictedPowerUpIds` alanı, istenirse "bu level'da power-up
> kullanılamaz" tarzı saf-beceri seviyeleri tanımlamak için opsiyonel kalır.

### 2.8 Monetization İskeleti (Ads/IAP)

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `IAdsService` (arayüz) | `ShowInterstitial()`, `ShowRewarded(callback)`, `IsRewardedReady()` | — |
| `MockAdsService` : `IAdsService` | Geliştirme sırasında sahte reklam (log + gecikme simülasyonu) | `Bootstrap` servis kaydı |
| `IIAPService` (arayüz) | `PurchaseProduct(id, onSuccess, onFail)`, `RestorePurchases()` | — |
| `MockIAPService` : `IIAPService` | Sahte satın alma akışı | `Bootstrap` servis kaydı |
| `MonetizationTriggerPoints` | Level sonu interstitial, "reklam izle → ekstra atış/power-up hakkı" rewarded akışı, coin paketi IAP mock akışı | `GameManager` ile entegre |

> Gerçek SDK (AdMob/Unity Ads, IAP) ileride `IAdsService`/`IIAPService`'i
> implemente eden yeni bir sınıfla eklenir; oyun mantığı değişmez.

### 2.9 Audio

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `AudioManager` | SFX/müzik çalma, ses seviyesi ayarları, havuzlanmış `AudioSource` yönetimi | `Bootstrap` |
| `AudioLibrarySO` | İsim → AudioClip eşleşmesi (string yerine enum/ID ile çağrı) | `ScriptableObjects/Audio` |
| `MusicPlaylistController` | Sahne bazlı arka plan müziği geçişleri (fade in/out) | `Bootstrap` |

### 2.10 VFX / Juice

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `CameraShakeController` | Impact büyüklüğüne göre kamera sarsıntısı (Cinemachine impulse ya da custom); mega top için belirgin şekilde daha güçlü | Ana kamera |
| `SquashStretchAnimator` | Çarpışma/fırlatma anında obje ölçek animasyonu | Mermi ve hedef prefabları |
| `ParticleEffectSpawner` | Havuzlanmış particle prefab'ları tetikleme (kırılma, toz, konfeti) | `VFXManager` servis |
| `HitFeedbackController` | Impact anında birleşik feedback (particle + shake + sfx) tek noktadan tetikler | Hedef prefabları / merkezi servis |

### 2.11 UI

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `MainMenuController` | Ana menü buton akışı (Play → LevelSelect, Settings, Shop) | `MainMenu` sahnesi |
| `SettingsController` | Ses aç/kapa, kalite ayarı, dil (ileride) | `Settings` popup prefabı |
| `HUDController` | Atış sayacı, hedef sayacı, pause butonu, power-up seçici bağlantısı | `Gameplay` sahnesi UI |
| `LevelResultPopup` | Win/lose ekranı, yıldız gösterimi, coin animasyonu, "sıradaki level" / tekrar butonları, level select'e dönüş | `Gameplay` sahnesi UI |
| `PopupBase` / `UIManager` | Popup açma/kapama, stack yönetimi | `Bootstrap` veya her sahnede UI Canvas |

### 2.12 Pooling / Utils

| Script | Görev | Bağlandığı Obje |
|---|---|---|
| `ObjectPool<T>` (generic) | Mermi, particle, UI popup gibi sık yaratılıp yok edilen objeler için havuz | Statik/servis sınıfı |
| `PoolManager` | Farklı pool'ları tip bazlı kayıt altına alır, `Get`/`Release` API'si sunar | `Bootstrap` |
| `TrajectoryMath` (statik yardımcı) | Parabolik hareket formülleri, açı/güç → hız vektörü dönüşümü | Kod içi kullanım (component değil) |

---

## 3. Level Data Yapısı Önerisi

**Karar: ScriptableObject tabanlı, hibrit yaklaşım.**

Gerekçe: Unity içi görsel düzenleme (Inspector'da hedef listesi, referans
prefab sürükleme) JSON'a göre çok daha hızlı iterasyon sağlar; version
control'de her level ayrı `.asset` dosyası olarak diff'lenebilir. İleride
bir level editör aracı eklenecekse SO zaten Editor script'leriyle doğrudan
konuşabiliyor (custom `EditorWindow` + `SerializedObject`), ayrı bir
parser/serializer katmanına gerek kalmıyor.

```
LevelDataSO
├── levelId: int
├── levelName: string
├── shotLimit: int
├── starThresholds: int[3]        // kalan atışa göre 1/2/3 yıldız eşiği
├── aimConstraints: AimConstraintData (minAngle, maxAngle, minPower, maxPower)
├── launcherSpawnPoint: Vector3
├── tableConfig: TableConfigData (masa boyutu/sınırı, prefab referansı)
├── restrictedPowerUpIds: string[]   // opsiyonel — bu levelda kullanılamayan power-up'lar
├── cameraOverride: (opsiyonel) sabit kamera pozisyonu/FOV
├── targetPlacements: TargetPlacementData[]
│     ├── targetPrefabRef: prefab ref (FallOffTarget ya da BreakableTarget türevi)
│     ├── position, rotation, scale
│     └── overrideConfig (opsiyonel, ör. break eşiği override)
└── environmentPrefabRef: (opsiyonel) level'e özel zemin/dekor prefabı
```

**JSON köprüsü (ileriye dönük, opsiyonel katman):**
- `LevelDataSO` için bir `ToJson()/FromJson()` dönüştürücü yazılabilir.
  Bu, ileride sunucu taraflı level dağıtımı (canlı güncelleme, A/B test)
  gerekirse SO'ları JSON'a export edip CDN'den çekmeyi mümkün kılar —
  ama bu ileri fazlar sonrası bir opsiyon, başlangıçta gerekmez.
- Prefab referansları JSON'da string ID (Addressables key) olarak tutulur,
  böylece SO ↔ JSON dönüşümü kayıpsız olur.

**Level Editör Aracı için tasarım notu:**
- `TargetPlacementData` listesi editör aracında sahne görünümünde
  sürükle-bırak ile düzenlenebilecek şekilde düz bir liste olmalı
  (nested/iç içe SO'lardan kaçının — Editor tooling'i basitleştirir).
- `Editor/LevelEditorWindow` (Faz 2 sonrasında): sahnede canlı obje
  yerleştirmeyi `LevelDataSO`'ya "Bake" eden bir buton; tersi yönde
  "Load into Scene" butonu. Bu, MCP üzerinden de kolayca script-execute
  ile tetiklenebilir bir akış olur.
- Addressables'a şimdiden geçmeye gerek yok; `Resources` ya da doğrudan
  prefab referansı yeterli. 50+ level ölçeğinde performans sorunu
  yaratmaz. Addressables, reklam/asset bundle indirme senaryosu
  gündeme gelirse ileride değerlendirilir.

---

## 4. Fazlar

Her faz bir öncekinin üzerine biner; paralel çalışılabilecek görevler aynı
faz içinde ayrı maddeler halinde belirtildi.

### Faz 0 — Proje İskeleti
- Klasör yapısını oluştur (`_Project/...`), asmdef'leri kur.
- `Bootstrap`, `MainMenu`, `LevelSelect`, `Gameplay` sahnelerini oluştur,
  additive yükleme akışını kur (`SceneLoader` + `GameManager` state machine
  iskeleti).
- URP ayarlarını mobil hedefe göre gözden geçir (varsayılan kalite seviyesi,
  shadow/post-processing maliyeti — detaylı tuning ileride).
- **Test edilebilirlik:** Boş sahneler arasında Bootstrap → MainMenu →
  LevelSelect → Gameplay geçişi çalışıyor, console hatasız.

### Faz 1 — Temel Aim & Launch Mekaniği
*Bağımlılık: Faz 0 (sahne/GameManager altyapısı).*
- `AimInputController` ile dokunma/sürükleme girişini oku.
- `TrajectoryPredictor` + `TrajectoryLineRenderer` ile yörünge önizlemesi.
- `LaunchController` ile mermiyi fırlat (tek mermi tipi, basit `Rigidbody`).
- Test masası (basit bir düzlem/kutu) ve üzerinde birkaç test objesi.
- **Test edilebilirlik:** Oyuncu parmakla/mouse ile nişan alıp bırakınca top
  doğru yörüngede fırlıyor, yörünge çizgisi güç/açıyla tutarlı güncelleniyor.

### Faz 2 — Masa Üstü Hedef Sistemi
*Bağımlılık: Faz 1 (mermi ve çarpışma olayları mevcut olmalı).*
- `TargetBase`, `FallOffTarget`, `BreakableTarget` implementasyonları.
- `TableBoundsWatcher` ile masadan düşme tespiti.
- `TargetRegistry` + `PhysicsLevelWatcher` ile "sahne sakinleşti mi" tespiti.
- `LevelManager` ilk hali: tüm hedefler temizlenince "level won" sinyali.
- En az 3 farklı görsel obje çeşidi (kutu, ördek, genel engel) — aynı
  `FallOffTarget` davranışını paylaşan farklı prefablar.
- **Test edilebilirlik:** Elle kurulmuş bir test masasında tek atışla birden
  fazla objenin gerçekçi fizikle masadan düştüğü, en az bir tanesinin
  kırılma yoluyla temizlendiği ve oyunun doğru şekilde "won" durumuna
  geçtiği gözlemlenebiliyor.

### Faz 3 — Level Sistemi & İçerik Boru Hattı
*Bağımlılık: Faz 2 (hedef tipleri stabil olmalı — level data bu tiplere referans verecek).*
- `LevelDataSO` şemasını finalize et, `LevelLoader` ile sahneye spawn.
- `ShotCounter`, `StarScoreCalculator`, kaybetme koşulu (atış bitti + engel kaldı).
- İlk 5-10 elle tasarlanmış level (farklı obje kombinasyonlarını test etmek için).
- Temel `LevelEditorWindow` (sahne → SO "bake" akışı) — sonraki 40+ level'in
  üretim hızını belirleyeceği için erken kurulması önerilir.
- **Test edilebilirlik:** Level listesindeki her level bağımsız yüklenip
  win/lose koşuluyla tamamlanabiliyor; yeni bir level SO'yu koddan
  dokunmadan ekleyip oynanabiliyor.

### Faz 4 — Progression & Ekonomi
*Bağımlılık: Faz 3 (level tamamlama/yıldız verisi üretiyor olmalı).*
- `SaveSystem` ile `LevelProgressData` kalıcılığı.
- `LevelSelectController` (harita/grid görünümü, kilit/açık durumu).
- `EconomyManager` (coin kazanma: level bitişi, yıldız başına ödül).
- `LevelResultPopup` (yıldız gösterimi, coin animasyonu, sıradaki level'a
  geçiş, level select'e dönüş).
- **Test edilebilirlik:** Oyunu kapatıp açınca ilerleme korunuyor; bir level
  bitince bir sonraki otomatik açılıyor; level select haritası kilit/açık
  durumunu doğru yansıtıyor; coin bakiyesi doğru birikiyor.

### Faz 5 — Güç Yetenekleri (Power-Ups)
*Bağımlılık: Faz 4 (unlock takibi için `LevelProgressData` gerekli) ve Faz 1 (mermi fırlatma noktasına override eklenecek).*
- `PowerUpDefinitionSO` şemasını kur, ilk power-up olarak **Mega Top**'u tanımla.
- `PowerUpManager`: unlock takibi (level tamamlanınca kontrol), seçili
  power-up state'i, kullanım hakkı/coin maliyeti mantığı.
- `LaunchController`'a power-up mermi override entegrasyonu.
- `MegaBallProjectile` + `AreaImpactForce` ile "daha fazla engel düşürme" efekti.
- `PowerUpSelectorUI` (HUD) ve `PowerUpUnlockPopup`.
- **Test edilebilirlik:** Belirlenen level tamamlanınca Mega Top otomatik
  açılıyor ve HUD'da seçilebiliyor; seçilip atıldığında gözle görülür şekilde
  daha fazla engel tek atışta düşüyor; seçim yapılmadığında varsayılan top
  davranışı değişmeden çalışmaya devam ediyor.

### Faz 6 — Ana Menü, Ayarlar, Ses
*Bağımlılık: Faz 4 (menüden level select'e geçiş gerekiyor); ses sistemi diğer fazlarla paralel erken başlatılabilir (Faz 1'den itibaren SFX hook'ları eklenebilir).*
- `MainMenuController`, `SettingsController`.
- `AudioManager` + `AudioLibrarySO`, mevcut aksiyonlara (fırlatma, çarpışma,
  engel temizlenme, win/lose, power-up kullanımı) SFX bağlama.
- Arka plan müziği ve sahne geçişlerinde fade.
- **Test edilebilirlik:** Ana menüden oyuna girip ayarlardan sesi kapatınca
  tüm SFX/müzik gerçekten susuyor; ayar tercihleri kalıcı.

### Faz 7 — VFX / Juice
*Bağımlılık: Faz 2 (impact/cleared event'leri), Faz 5 (power-up'a özgü feedback) ve Faz 6 (audio ile senkronize feedback).*
- `HitFeedbackController` ile particle + shake + sfx birleşik tetikleme.
- `SquashStretchAnimator` mermi ve hedeflerde.
- `CameraShakeController` impact büyüklüğüne orantılı sarsıntı; Mega Top
  için belirgin şekilde daha güçlü versiyon.
- Kırılma/toz/konfeti particle prefabları, renk paleti ve "cheerful" stil rehberi.
- **Test edilebilirlik:** Aynı level'i juice açık/kapalı iki şekilde oynatıp
  gözle görülür fark var; Mega Top'un feedback'i normal toptan belirgin
  şekilde ayırt edilebiliyor; performans (Faz 9) etkilenmiyor.

### Faz 8 — Monetizasyon İskeleti
*Bağımlılık: Faz 4 (ekonomi ve level result akışı) ve Faz 5 (power-up sistemi — rewarded reklamla ekstra hak verilebilecek).*
- `IAdsService`/`MockAdsService`, `IIAPService`/`MockIAPService`.
- `MonetizationTriggerPoints`: level sonu interstitial noktası, "reklam izle
  → ekstra atış/power-up hakkı" rewarded akışı, coin paketi IAP mock akışı.
- Gerçek SDK entegrasyonu kapsam dışı — arayüz + mock + tetikleme noktaları
  yeterli; ileride tek dosya değişikliğiyle gerçek SDK takılabilecek.
- **Test edilebilirlik:** Mock reklam/IAP çağrıları console'da doğru sırayla
  ve doğru tetikleme noktalarında (level sonu, ekstra hak talebi) loglanıyor.

### Faz 9 — Mobil Performans Optimizasyonu
*Bağımlılık: Tüm gameplay sistemleri (Faz 1-7) feature-complete olmalı — optimizasyon erken yapılırsa değişen mimariyle tekrar elden geçer.*
- `PoolManager`/`ObjectPool<T>`'i mermi, particle, UI popup'lara uygula
  (bu görev aslında Faz 1-7 boyunca "kullan" prensibiyle ilerlemeli;
  burada kapsamlı gözden geçirme ve eksik pool'ları tamamlama yapılır).
- Fizik ayarları: sabit `Fixed Timestep`, gereksiz `Collision Matrix`
  eşleşmelerini kapatma, `Rigidbody.Sleep` eşiklerini mobil için tuning.
- Draw call / batching gözden geçirmesi (SRP Batcher, static/dynamic batching,
  texture atlaslama).
- Profiler ile hedef cihazlarda (orta seviye Android) frame time analizi.
- **Test edilebilirlik:** En yoğun level'de (en çok obje/particle) hedef
  cihazda stabil 60 FPS (ya da belirlenen hedef FPS) ve GC alloc spike'ı yok.

> Not: Performans, tek seferlik bir faz değil sürekli bir disiplin
> olmalı — Faz 9, "genel gözden geçirme ve sertleştirme" noktasıdır, ama
> pooling gibi temel kararlar Faz 1-2'den itibaren uygulanmalı.

---

## 5. Sistem Bağımlılık Haritası

```
Core (GameManager, ServiceLocator, EventBus, SceneLoader, SaveSystem)
  ├─ Aim/Launch  ──requires──> Core
  ├─ Physics/Projectile ──requires──> Aim/Launch
  ├─ Targets ──requires──> Physics/Projectile (çarpışma event'leri)
  ├─ Level (LevelDataSO, LevelLoader, LevelManager) ──requires──> Targets, Core
  ├─ Progression (Save, LevelSelect) ──requires──> Level, Core.SaveSystem
  ├─ Economy ──requires──> Progression (yıldız/level bitişi coin tetikler)
  ├─ PowerUps ──requires──> Progression (unlock takibi), Aim/Launch (mermi override noktası)
  ├─ Audio ──requires──> Core (servis kaydı) — gameplay event'lerine erken bağlanabilir
  ├─ VFX/Juice ──requires──> Targets (impact/cleared event'leri), PowerUps (özel feedback), Audio (senkron feedback)
  ├─ UI (MainMenu/HUD/Popup) ──requires──> Progression, Economy, Level, PowerUps
  ├─ Monetization (Ads/IAP) ──requires──> Economy, Level, PowerUps (rewarded → ekstra hak)
  └─ Pooling ──requires──> Core; kullanılır: Physics/Projectile, VFX, UI (popup pool)
```

Kritik yol: **Core → Aim/Launch → Physics → Targets → Level** zinciri kırılırsa
hiçbir üst sistem (Progression, Economy, PowerUps, UI, Monetization) test
edilemez. Bu yüzden Faz 0-3 sıralamasından sapılmamalı; Faz 4 ve sonrası
göreceli olarak daha esnek sıralanabilir (ör. Audio, Aim ile paralel erken
başlatılabilir).

---

## 6. Potansiyel Risk Noktaları

1. **Fizik "hissettirme" (game feel) tuning'i.**
   Bu tür oyunlarda en çok iterasyon burada harcanır: güç eğrisi, mermi
   kütlesi, `Physics Material` sürtünme/sıçrama değerleri, objelerin masa
   üzerinde ne kadar kolay/zor devrileceği — hepsi "doğru hissettirene
   kadar" defalarca elden geçer. Erken bir "tuning sahnesi" (tüm sabitlerin
   canlı Inspector'dan değiştirilebildiği bir test level'ı) kurmak zaman
   kazandırır.

2. **Fizik tabanlı sonucun öngörülebilirliği vs. rastgeleliği.**
   Gerçekçi fizik, level'i bazen çözülemez ya da beklenmedik şekilde çok
   kolay hale getirebilir (ör. bir obje beklenmedik yöne kayıp komşusunu
   ıskalıyor ya da tek atışta tüm masayı temizliyor). Level tasarımının
   fizik varyansına dayanıklı olması için test/iterasyon süreci gerekir —
   özellikle her level "çözülebilir mi" kontrolü otomatikleştirilemez,
   elle playtest gerektirir.

3. **Masadan düşme tespitinin güvenilirliği.**
   `FallOffTarget` için "ne zaman gerçekten düştü sayılır" eşiği (Y-yüksekliği,
   masa sınırı, hız eşiği) yanlış ayarlanırsa obje kenarda sallanıp
   düşmediği halde "cleared" sayılabilir ya da tam tersi. Bu, level tasarımı
   ilerledikçe (farklı masa/obje boyutları) tekrar tekrar tuning gerektirir.

4. **Trajectory tahmininin gerçek fizikle tutarlılığı.**
   Yörünge çizgisi analitik (basit parabol) hesaplanırsa gerçek
   `Rigidbody` davranışından (hava direnci yok ama çarpışma/sürtünme var)
   sapabilir; `Physics.Simulate`/gölge sahne yaklaşımı daha doğru ama daha
   maliyetlidir. Bu ödünleşim erken karar gerektirir.

5. **Mobilde fizik performansı.**
   Çok sayıda aktif `Rigidbody` (yoğun masa dizilimleri) düşük-orta seviye
   Android cihazlarda frame düşüşüne yol açabilir. "Kaç aktif rigidbody
   güvenli" sorusu profiling olmadan cevaplanamaz — Faz 9'u beklemeden
   Faz 2-3 sırasında ara ara profiling yapılması önerilir.

6. **Level içerik üretim hızı.**
   50+ level hedefi, level editör aracı yeterince erken ve kullanışlı
   olmazsa darboğaz haline gelir. Faz 3'te editör aracına yatırım yapmak,
   sonraki fazlarda "elle SO düzenleme" yorgunluğunu önler.

7. **Power-up dengesi.**
   Mega Top gibi güçlü yetenekler çok erken/çok güçlü açılırsa level
   tasarımının zorluğunu anlamsızlaştırabilir (oyuncu her level'i tek
   atışta geçer). Unlock zamanlaması ve kullanım kısıtları (sınırsız mı,
   level başına sınırlı mı, coin maliyeti mi) dikkatli dengelenmeli;
   bu genellikle içerik büyüdükçe yeniden ayarlama gerektirir.

8. **Kırılabilir objelerin görsel kalitesi (parçalanma VFX).**
   Gerçekçi "kırılma" (mesh fracture) ya maliyetli bir araç/plugin ya da
   önceden fracture edilmiş prefab varyantları gerektirir. Basit ölçek/fade
   ile "havada dağılma" efektine düşmek, kaliteyi düşürür ama üretimi
   hızlandırır — bu ödünleşim erken netleştirilmeli.

9. **Ekonomi dengesi (coin kazanım/harcama oranı).**
   Gerçek IAP/reklam entegrasyonu olmasa bile ekonomi sabitleri (level
   başına coin, mağaza fiyatları, power-up coin maliyeti) sayısal olarak
   dengelenmeli; bu genellikle içerik büyüdükçe (30+ level) yeniden
   ayarlama gerektirir — sabitleri `EconomyConfig` SO'sunda merkezi tutmak
   yeniden dengelemeyi kolaylaştırır.

10. **Additive sahne / state machine karmaşıklığı.**
    `GameManager` state machine'i büyüdükçe (pause, popup stack, level
    geçişi, reklam gösterimi aynı anda tetiklenirse) race condition riski
    artar. Erken ve net bir state diyagramı olmadan ilerlemek, ileride
    debug maliyetini artırır.

---

## 7. Definition of Done (Faz Bazlı)

- **Faz 0:** Dört sahne (Bootstrap/MainMenu/LevelSelect/Gameplay) additive
  akışla sorunsuz geçiş yapıyor; asmdef'ler derleniyor; console'da
  hata/uyarı yok.
- **Faz 1:** Oyuncu girişiyle top fırlatılabiliyor; yörünge çizgisi güç/açı
  değişimini gerçek zamanlı yansıtıyor; en az bir test objesine isabetli
  atış yapılabiliyor.
- **Faz 2:** Hem `FallOffTarget` hem `BreakableTarget` çalışır durumda; bir
  atışla birden fazla objenin gerçekçi fizikle masadan düştüğü/kırıldığı,
  `LevelManager`'ın "tüm engeller temiz" durumunu doğru tespit ettiği
  gösterilebiliyor.
- **Faz 3:** En az 10 level SO olarak var, hepsi bağımsız oynanabiliyor;
  level editör aracıyla kod dokunmadan yeni bir level kurulup test edilebiliyor.
- **Faz 4:** İlerleme ve coin verisi uygulama yeniden başlatıldığında
  korunuyor; bir level bitince sıradaki otomatik açılıyor; level select
  haritası kilit/açık durumunu doğru yansıtıyor.
- **Faz 5:** Belirlenen level tamamlanınca Mega Top açılıp HUD'dan
  seçilebiliyor; seçildiğinde ölçülebilir şekilde daha fazla engel tek
  atışta temizleniyor; kullanım hakkı/maliyet mantığı doğru işliyor.
- **Faz 6:** Ana menüden oyuna tam bir döngü (menü → level select → oyna →
  sonuç → level select) sessiz/sesli ayarlara duyarlı şekilde çalışıyor.
- **Faz 7:** Impact/cleared anlarında particle+shake+sfx tutarlı şekilde
  tetikleniyor; Mega Top feedback'i normal toptan ayırt edilebiliyor; juice
  sistemleri kapatıldığında oyun mantığı etkilenmiyor (görsel katman
  gameplay'den ayrık).
- **Faz 8:** Level sonu, "ekstra hak" ve power-up ile ilişkili en az 2
  tetikleme noktası mock servisler üzerinden uçtan uca çalışıyor; gerçek
  SDK sadece arayüz implementasyonu değiştirilerek takılabilecek şekilde
  izole.
- **Faz 9:** Belirlenen referans cihaz/profilde en yoğun level stabil hedef
  FPS'te çalışıyor; profiler'da anormal GC alloc/draw call spike'ı yok;
  tüm sık-yaratılan objeler (mermi, particle, popup) pool'dan geliyor.
