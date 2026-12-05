# Blast The Plate: Google Play yayın rehberi

Kod tarafı hazır. Aşağıdakiler senin hesaplarında yapılması gerekenler. Her adımın sonunda
aldığın kimlikleri **`Assets/Scripts/ReleaseConfig.cs`** dosyasına yapıştırman yeterli; boş
kalan özellik oyunda kendiliğinden kapalı kalır (oyun yine çalışır).

Paket adı: `com.karapp.blasttheplate`

---

## 1. Yükleme anahtarı (keystore), bir kez

Unity'nin kendi Java'sı ile (şifreyi sen seç, kimseyle paylaşma, dosyayı yedekle):

```powershell
& "D:\Unity\Editor\6000.6.7f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" -genkeypair -v -keystore C:\Users\ahmet\Documents\BlastThePlate\blast-upload.keystore -alias upload -keyalg RSA -keysize 2048 -validity 10000
```

Sonra proje klasöründe `keystore.properties` dosyası oluştur (git'e girmez):

```
storeFile=blast-upload.keystore
storePassword=SENIN_SIFREN
keyAlias=upload
keyPassword=SENIN_SIFREN
```

## 2. Yayın derlemesi (AAB)

Unity editörü kapalıyken:

```powershell
& "D:\Unity\Editor\6000.6.7f1\Editor\Unity.exe" -batchmode -nographics -projectPath C:\Users\ahmet\Documents\BlastThePlate -buildTarget Android -executeMethod BuildScript.BuildAndroidRelease -logFile C:\Users\ahmet\Documents\BlastThePlate\Builds\release.log
```

- Çıktı: `Builds/Android/BlastThePlate.aab`
- Her yayın derlemesi `BuildVersion.txt` içindeki `versionCode`'u 1 artırır (Play her yüklemede
  daha büyük bir sayı ister). Görünen sürüm `versionName.versionCode` olur (ör. 1.0.2).
  Büyük güncellemede `versionName`'i elle değiştir (ör. 1.1). Derlemeden sonra
  `BuildVersion.txt`'yi commit'le.
- Hedef API 36 (Android 16): Google Play'in 31 Ağustos 2026'dan beri istediği seviye.

## 3. Play Console: uygulama

1. Play Console → **Uygulama oluştur** (Oyun, Ücretsiz). Para almak için ödeme profili (satıcı
   hesabı) bağlı olmalı.
2. **Test → Dahili test** kanalı oluştur, AAB'yi yükle, kendini test kullanıcısı olarak ekle.
   (Uygulama içi ürünler ancak bir derleme yüklendikten sonra oluşturulabilir.)
3. **Play uygulama imzalama** açık kalsın (varsayılan). **Kurulum → Uygulama imzalama**
   sayfasındaki iki SHA-1'i not al: *uygulama imzalama anahtarı* ve *yükleme anahtarı*.
4. Mağaza girişi, içerik derecelendirmesi, hedef kitle, reklam yok beyanı ve **Veri güvenliği**
   formu: oyun bir kullanıcı kimliği, oyuncu adı ve en yüksek skoru (Firebase'de) saklar,
   satın alma geçmişini Google Play işler. Bir **gizlilik politikası** adresi gerekir.

## 4. Altın paketleri (Google Play Billing)

**Para kazanma → Ürünler → Uygulama içi ürünler**, tümü *tek seferlik / tüketilebilir*:

| Ürün kimliği | İçerik | Fiyat |
|---|---|---|
| `gold_1000` | 1.000 altın | 0,40 $ |
| `gold_3300` | 3.300 altın | 1,00 $ |
| `gold_6000` | 6.000 altın | 2,00 $ |
| `gold_13000` | 13.000 altın | 4,00 $ |
| `gold_28000` | 28.000 altın | 10,00 $ |

Kimlikler birebir aynı olmalı (`ReleaseConfig.GoldProductIds`). Fiyatlar oyunda Play'den gelen
yerel para birimiyle gösterilir. Test için **Ayarlar → Lisans testi** listesine kendi Gmail'ini ekle
(test kartıyla ücretsiz satın alırsın).

## 5. Play Games Hizmetleri (giriş + başarımlar)

1. **Play Games Hizmetleri → Kurulum ve yönetim → Yapılandırma**: yeni bir Games projesi oluştur
   (Google Cloud projesi de oluşur).
2. **Kimlik bilgileri** ekle:
   - *Android* türü: paket adı + **uygulama imzalama anahtarının SHA-1'i** (test için yükleme
     anahtarının SHA-1'i ile ikinci bir Android kimliği de ekle).
   - *Oyun sunucusu / Web uygulaması* türü (Firebase girişi için): Google Cloud'da bir
     **Web application** OAuth istemcisi oluştur ve buraya bağla.
3. Yapılandırma sayfasındaki sayısal **Proje kimliği** → `ReleaseConfig.PlayGamesAppId`
   Web istemcisinin `…apps.googleusercontent.com` kimliği → `ReleaseConfig.WebClientId`
4. **Başarımlar**: aşağıdaki 12 başarımı oluştur, her birinin kimliğini (CgkI…)
   `ReleaseConfig.AchievementIds` içinde ilgili anahtarın yanına yapıştır. Puanlar toplamı 1000'i
   geçmemeli.

| Anahtar | Ad | Açıklama | Puan |
|---|---|---|---|
| `first_win` | İlk Zafer | İlk bölümü bitir | 10 |
| `blast_10` | Blast Çırağı | Blast 10. bölümü bitir | 50 |
| `blast_25` | Blast Ustası | Blast 25. bölümü bitir | 100 |
| `blast_50` | Plaka Efsanesi | Blast 50. bölümü bitir | 200 |
| `craft_10` | Usta Zanaatkâr | Craft 10. bölümü bitir | 75 |
| `three_stars` | Kusursuz | Bir bölümü 3 yıldızla bitir | 25 |
| `player_lv10` | Tecrübeli | Oyuncu seviyesi 10'a ulaş | 75 |
| `player_lv25` | Veteran | Oyuncu seviyesi 25'e ulaş | 150 |
| `first_gun` | İlk Silahım | Marketten bir silah satın al | 25 |
| `guns_10` | Koleksiyoncu | 10 silaha sahip ol | 100 |
| `rich_10000` | Zengin | Aynı anda 10.000 altına sahip ol | 50 |
| `score_50000` | Rekortmen | 50.000 en yüksek skora ulaş | 140 |

5. **Test kullanıcıları** sekmesine kendini ekle; yayın öncesi Games yapılandırmasını
   **Yayınla** (incelemeye gönder).

## 6. Firebase (sıralama listesi)

1. Firebase konsolu → **Proje ekle** → Play Games'in oluşturduğu **aynı Google Cloud projesini**
   seç (en kolayı budur).
2. **Android uygulaması ekle**: paket adı `com.karapp.blasttheplate`, iki SHA-1'i de ekle.
   `google-services.json` indirmen gerekmiyor; oradan şu üç değeri al:
   - *Web API anahtarı* → `ReleaseConfig.FirebaseApiKey`
   - *Proje kimliği* → `ReleaseConfig.FirebaseProjectId`
   - *Uygulama kimliği* (1:…:android:…) → `ReleaseConfig.FirebaseAppId`
3. **Authentication → Oturum açma yöntemi**: **Anonim**'i aç, **Play Oyunları**'nı aç (web
   istemcisinin kimliği ve gizli anahtarı istenir: 5. adımdaki Web application istemcisi).
4. **Firestore Database → Veritabanı oluştur** (üretim modu, yakın bir bölge, ör. europe-west).
5. **Kurallar** sekmesine projedeki `firestore.rules` dosyasının içeriğini yapıştır, yayınla.

Skorlar `scores/{uid}` belgelerinde tutulur (ad, skor, oyuncu seviyesi). Oyun her oyuncunun en
yüksek skorunu yazar, kurallar skoru yalnızca yükseltmeye izin verir. Yeniden yüklemede, Play
Games ile giriş yapan oyuncunun eski skoru geri gelir.

## 7. Son

`ReleaseConfig.cs`'yi doldurduktan sonra 2. adımdaki yayın derlemesini al, Dahili test'e yükle,
telefonda dene: giriş, bir altın paketi (lisans testi), Sıralamalar ve Başarımlar penceresi.
Sonra Kapalı test → Üretim. (Yeni kişisel geliştirici hesaplarında üretimden önce en az 12
test kullanıcısıyla 14 günlük kapalı test şartı vardır.)

## Sıradaki plan

Konsol ayarları bitince: kimlikler `ReleaseConfig.cs`'ye girilecek, oyuna 12–15 yeni dil eklenecek (İspanyolca, Portekizce, Almanca, Fransızca, İtalyanca, Endonezce, Japonca, Korece, Vietnamca, Lehçe, Ukraynaca, Farsça…), sonra ilk yayın `.aab`'si alınacak.
