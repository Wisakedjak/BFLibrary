# BFLibrary

Unity için yeniden kullanılabilir oyun bileşenleri ve C# yardımcıları. Aşağıdaki örneklerde, aksi belirtilmedikçe `using BFL;` ve `using UnityEngine;` kullanılır.

## Kurulum

1. Package Manager'da **Add/Install package from disk** ile bu klasördeki `package.json` dosyasını seçin. Paket Unity 2022.3 ve sonrasını hedefler.
2. Oyun kodunuz kendi assembly definition dosyasındaysa referanslarına `BFL` ekleyin.
3. Fare veya Space tuşunu doğrudan okuyan örnek bileşenler için klasik Input Manager'ı etkinleştirin. Yeni Input System kullanan projelerde hareket hedefini kendi input action'ınızdan `FollowPoint2D` metoduna iletebilirsiniz.

## Fork ile sürüm yayımlama

1. Güncel `main` üzerinden yaptığınız paket değişikliklerini test edip commit edin. Sürüm numarasını ve değişiklik listesini elle düzenlemeniz gerekmez.
2. Fork'ta bu commit'e sağ tıklayın ve **Create Tag** ile örneğin `release/2.2.1` etiketini oluşturun. İsterseniz etiket açıklamasının ilk satırına kısa bir sürüm özeti yazın. Açıklama yoksa paket değişikliklerinin commit başlıkları kullanılır.
3. Yalnızca bu yeni etiketi push edin. [GitHub Actions](https://github.com/Wisakedjak/BFLibrary/actions/workflows/publish-bflibrary.yml) sayfasında **publish** adımının başarılı olduğunu kontrol edin.

Otomasyon kaynak commit'i korur. Ayrı bir yayın commit'inde `package.json` ve `CHANGELOG.md` dosyalarını günceller, doğrular ve `v2.2.1` etiketini oluşturur. Yayımlanan paketi görmek için [sürüm etiketini](https://github.com/Wisakedjak/BFLibrary/tags) açın. `main` dalında geliştirme sürümü kalır. Kaynak değişikliklerinizi ekiple paylaşmak için dalınızı normal şekilde push edin veya birleştirin.

Her yayın için önceki sürümden büyük, yeni bir `release/X.Y.Z` etiketi kullanın. Önceki yayının kaynak commit'i geçmişinizde bulunmalıdır. Yalnızca dokümantasyon veya otomasyon değişiklikleri yayın başlatmaz. Doğrudan `vX.Y.Z` etiketi oluşturmayın ve yayımlanmış etiketleri taşımayın.

Trigon Framework 1.1.2 ve üzerini kullanan oyunlarda doğrudan Git bağımlılığı olarak kurulan BFLibrary güncellemeleri Unity açılışında sunulur. Elle kontrol etmek için **Tools → Trigon → Package Manager** menüsünü açın. Diskten kurulan paketler otomatik güncellenmez.

## Nesne havuzu

Sahneye bir **GlobalPool** ekleyin. Aşağıdaki bileşene Project penceresinden bir efekt prefabının Transform'unu atayın. İlk 16 örnek önceden hazırlanır. Bir anda daha fazlası gerekirse havuz 32'ye kadar büyür. Bütçe doluyken yeni efekt atlanır.

```csharp
using BFL;
using UnityEngine;

public class EffectSpawner : MonoBehaviour
{
    [SerializeField] private Transform effect;
    private GlobalPool pool;

    void Start()
    {
        pool = GlobalPool.Instance;
        pool.Configure(effect, maxCapacity: 32, canExpand: true);
        pool.PreWarm(effect, 16);
    }

    public void PlayEffect(Vector3 position)
    {
        if (!pool.TryAcquire(effect, out var lease, localPosition: position)) return;
        lease.StartTimer(pool, 2f, item => pool.Return(item));
    }
}
```

- Sabit bütçe için `canExpand: false` verip `PreWarm` çağırın. Önceden ayırma açıktır, alım sırasında üretim kapanır. Kapasite toplam aktif ve yedek nesneleri kapsar. Mevcut toplamın altına indirmek için önce nesneleri iade edip `Clear(prefab)` ile yedekleri temizleyin.
- `TryAcquire` kapasite dolduğunda `false` ve boş bir handle verir. `Acquire` ve `AcquireDisabled` aynı sınırda exception üretir. Yapılandırılmamış havuzlar gerektiğinde büyür.
- `AcquireDisabled` veya `TryAcquire(..., activate: false)` ile önce nesneyi hazırlayıp sonra etkinleştirebilirsiniz. Parent verdiğinizde pozisyon ve rotasyon yereldir. Bir prefab için yapılandırma, hazırlama ve alımda aynı component tipini kullanın.
- Nesneye `lease.Instance` ile erişin. İadeden sonra `lease.IsValid` false olur. Her alımda sıfırlanacak durumlar için prefab üzerinde `IPooledComponent.OnAcquire/OnReturn` veya `PooledBehaviour.Initialize/Cleanup` kullanın.
- Play Mode'da **Window → BFL → Pool Monitor** penceresini açın. *Active* kullanımdaki, *Reserve* hazırdaki, *Peak* en yüksek eşzamanlı kullanımdaki nesne sayısıdır. *Created on demand* hazırlananlar dışında kaç kez üretim gerektiğini gösterir.
- Sahneye özel bir havuz için `new PrefabPoolCollection(transform)`, tek prefab için `new PrefabPool<Transform>(prefab, transform)` oluşturabilirsiniz. Sahibi kapandığında `Dispose()` çağırın.

## Zamanlayıcılar ve coroutine beklemeleri

```csharp
GameTimer timer = GameTimer.Start(this, 5f, FinishReload, TimerClock.GameTime);
timer.Pause();                     // Kalan süreyi sabitler
float secondsLeft = timer.Remaining;
timer.Resume();                    // Aynı noktadan devam eder
// İşlem iptal edilirse: timer.Cancel();
```

`FinishReload` parametresiz bir metottur. **GameTime** varsayılandır ve `Time.timeScale` ile ilerler. Menü bildirimleri gibi oyun durduğunda da işleyecek süreler için **RealTime** seçin. Zamanlayıcıyı çalıştıran GameObject'i etkin tutun. Sıfır gecikmede bile callback en erken sonraki karede çalışır.

Havuzdan alınmış bir nesnede `lease.StartTimer(runner, seconds, action, clock)` kullanın. Callback yalnızca aynı alım hâlâ geçerliyse çalışır. Eski `lease.DelayAction(runner, action, seconds)` ve `Coroutines.DelayAction(runner, action, seconds)` gerçek zaman kullanır ve bir `Coroutine` döndürür.

Koşulu süre sınırıyla beklemek için bir coroutine içinde `yield return new WaitUntilOrForSecondsRealtime(() => ready, 3f);` yazın. `WaitWhileOrForSecondsRealtime` koşul false olana veya süre dolana kadar bekler. `WaitUntilAndForSecondsRealtime` ve `WaitWhileAndForSecondsRealtime` koşul ve bekleme süresini birlikte kullanır.

## Tipli değişkenler ve değişim olayları

Project penceresinde **Create → BFL → Variables → Int** ile bir skor asset'i oluşturun, başlangıç değerini girin. Aynı asset'i skor yazan ve okuyan bileşenlere atayın. Float, Bool ve String seçenekleri de bulunur.

```csharp
using BFL;
using UnityEngine;

public class ScoreDisplay : MonoBehaviour
{
    [SerializeField] private IntVariable score;

    void OnEnable()
    {
        score.Changed += OnScoreChanged;
        Debug.Log($"Başlangıç skoru: {score.Value}");
    }

    void OnDisable() => score.Changed -= OnScoreChanged;
    void OnScoreChanged(int previous, int current) => Debug.Log($"{previous} → {current}");
    public void AwardPoint() => score.Value++;
}
```

`Changed` yalnızca değer değiştiğinde eski ve yeni değeri bu sırayla verir. `ResetValue()` Inspector'daki başlangıç değerini geri yükler. Runtime değeri asset'e yazılmaz. Özel bir tip için kendi `GameVariable<T>` alt sınıfınızı tanımlayabilirsiniz.

String anahtarlı çalışma zamanı verileri için `GlobalVariableSystem.Set("level", 3)` ve `GlobalVariableSystem.TryGet<int>("level", out var level)` kullanın. `GetAll()` bir kopya döndürür. Bu sözlük oyun kaydı oluşturmaz.

## Inspector'dan sahne seçme

```csharp
using BFL;
using UnityEngine;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private SceneReference gameScene;
    public void Play()
    {
        if (!gameScene.TryLoadAsync(out var operation))
            Debug.LogWarning("Oyun sahnesini etkin build listesine ekleyin.");
    }
}
```

Sahne asset'ini Inspector'daki alana sürükleyin. Unity 2022.3'te **Build Settings**, Unity 6'da aktif **Build Profile** sahne listesinde sahneyi etkinleştirin. Alan boşsa veya sahne listede yoksa Inspector uyarı gösterir. Sahneyi taşıdıktan veya yeniden adlandırdıktan sonra referansı taşıyan Inspector'ı açıp güncellenen yolu kaydedin. Player, kaydedilmiş tam yolu kendi sahne listesinde çözer. Eklemeli yükleme için ikinci parametreye `UnityEngine.SceneManagement.LoadSceneMode.Additive` verin.

## Küçük oyun kayıtları

```csharp
[System.Serializable]
public class Progress { public int level = 1; public int coins; }

// Bir metot içinde:
var slot = new VersionedSaveSlot<Progress>("campaign", version: 1);
Progress progress = slot.Load(out SaveSource source);
progress.coins += 10;
slot.Save(progress);
```

İlk yüklemede yeni veri döner. Sonraki yüklemelerde ana kopyanın bütünlüğü kontrol edilir ve gerekirse yedek okunur. `source` hangi kaynağın kullanıldığını bildirir. Şema değişince sürümü artırın ve kurucuya `(fromVersion, json) => upgradedJson` verin. Her çağrı tek bir sürüm ileri taşır. Eski düz PlayerPrefs kaydını içeri almak için `legacyKey` ve sürüm 0 dönüşümünü belirtin. Dönüşümün kalıcı olması için yükleme sonrasında `Save` çağırın.

Basit tek kayıt için `SaveLoadSystem.Load<Progress>("slot1")` ve `progress.Save("slot1")` yeterlidir. Bu API ilk okumada eksik anahtarı oluşturur. Her iki kayıt API'si Unity ana thread'inde çalışır ve JsonUtility ile PlayerPrefs kullanır.

## Hareket, matematik ve koleksiyonlar

| İhtiyaç | Kullanım |
|---|---|
| 2D fizik takibi | `FixedUpdate` içinde `body.FollowPoint2D(target.position, speed: 5f, rotateSpeed: 180f)`. Hedef bir GameObject veya Transform ise `FollowObject2D`, klasik fare için `FollowMouse2D` kullanın. |
| Transform hareketi | `Update` içinde `transform.GoForward(3f, Space.Self)`. Yukarı, aşağı, ileri, geri, sağ ve sol yardımcıları hızı kare süresine göre uygular. `gameObject.RotateLeft(90f)` ve `RotateRight` Y ekseninde döndürür. |
| Sayı ve vektör | `5.Map(0, 10, 0, 100)` sonucu 50'dir. Aralık dışında -1 döner. `Round`, `RoundToNearestHalf`, `Clamp`, `ToArray`, `ToVector2/3` yuvarlama, sınırlama ve dönüşüm sağlar. İki elemanlı dizide `Flip()` ters sıralı kopya verir. |
| Açı ve koordinat | `90f.VectorFromAngle()` yukarı yönü verir. `direction.RotateByAngle(30f, UnitType.Deg)` ve `AngleFromVector()` ile döndürüp açıyı okuyun. `GeoDistanceTo` enlem/boylam çiftleri arasındaki mesafeyi metre olarak verir. |
| Quaternion | Birbirine yakın yönelimleri ortalamak için sıfır bir `Vector4` toplamı tutun ve her örnekte `QuaternionExtensions.AverageQuaternions(ref sum, sample, first, count)` çağırın. `count` 1'den başlar. `AverageQuaternionsFast` normalizasyonu atlar. |
| Seçim ve karıştırma | `ListExtensions.GetNonRepeatingRandomNumbers(3, 10, seed: 42)` 0–9 aralığından üç farklı sayı verir. `GetRandomNumbers` tekrara izin verir. `list.Shuffle()` listeyi yerinde karıştırır. |
| Sahne nesnesi ve log | `animator.IsAnimatorPlaying()` ilk katmandaki durumu sorgular. `message.Print(LogType.Warning)` veya `CustomBehaviour.LogWarning` ile log yazabilirsiniz. |

## Hazır bileşenler

| Bileşen | Nasıl kullanılır? |
|---|---|
| `BFL.CameraExtensions.CamShake` | Kameraya ekleyip `Shake(minIntensity, maxIntensity, duration)` çağırın. Konum ve rotasyon etkisini Inspector'dan ayarlayın. |
| `BFL.CameraExtensions.AutoResolution` | Kameraya ekleyin. `setWidth` ve `setHeight` hedef oranı belirler. Başlangıçta veya `SetResolution()` çağrıldığında viewport ayarlanır. |
| `BFL.UI.SpriteScaler` | Ölçeklenecek nesneye ekleyin. Inspector'da temel ekran oranını ve ek ölçeği belirleyin. İki referans oran arasında ölçekleme için lerp seçeneğini açın. |
| `TerrainEditor` | MainCamera etiketli bir kamera ve raycast alabilen Terrain hazırlayın. Bileşende fırça boyutu, güç ve işlemi seçin. Sol tuşla yükseltin, alçaltın, örnekleyin, düzleştirin veya yumuşatın. |
| `MakePixel` | Okunabilir bir Texture2D kullanan mesh ve raycast için UV veren MeshCollider hazırlayın. MeshRenderer içeren küp prefabını ve pozitif küp boyutunu atayın. Play Mode'da Space taramayı başlatır. |
| `ScreenShooter` | Bir GameObject'e ekleyin. Inspector'da platform veya özel çözünürlük listesini ve çıktı klasörünü seçin. Editor Play Mode'da Space ile Game View görüntülerini alın. `GameViewUtils` Game View boyutlarını bulmak, eklemek ve seçmek için Editor yardımcıları sağlar. |

Sahnede tek bir yönetici için `class AudioManager : Singleton<AudioManager>` tanımlayıp bileşeni sahneye ekleyin. Sahneler arasında korunması için `SingletonPersistent<T>`, ilk erişimde otomatik oluşması için `SingletonLazy<T>` seçin. `Awake` metodunu override ediyorsanız `base.Awake()` çağırın. Unity nesnesi olmayan servisler için `SingletonService<T>` kullanılabilir.

## Testleri çalıştırma

Test projesine Unity Test Framework ekleyin. `Packages/manifest.json` içindeki `testables` dizisine `"com.infinitex.bflibrary"` ekleyin. **Window → General → Test Runner** üzerinden EditMode'da `BFL.Tests`, PlayMode'da `BFL.PlayModeTests` grubunu çalıştırın.
