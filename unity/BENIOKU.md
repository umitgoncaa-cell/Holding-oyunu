# Holding Simülasyonu · Unity sürümü

Bu klasör oyunun Unity (Android) sürümüdür. Web sürümüyle aynı Supabase veritabanını ve aynı hesabı kullanır.
Arayüz tamamen kodla kurulur; projeyi Unity'de açmak gerekmez. GitHub, her değişiklikte APK'yı otomatik derler.

## Tek seferlik kurulum: Unity lisansı

Unity'nin ücretsiz (Personal) lisansı bulutta yalnızca bir lisans dosyasıyla çalışır ve bu dosya bir kez bilgisayarda alınır (10 dakika).
Herhangi bir bilgisayar olur (arkadaş, internet kafe, iş yeri).

1. https://unity.com/download adresinden **Unity Hub**'ı kur, Unity hesabınla giriş yap.
2. Unity Hub > Preferences (Tercihler) > Licenses > **Add** > **Get a free personal license**.
3. Lisans dosyasını bul:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - Mac: `/Library/Application Support/Unity/Unity_lic.ulf`
4. Dosyayı Not Defteri ile aç, tüm içeriğini kopyala.
5. GitHub'da depoyu aç: **Settings > Secrets and variables > Actions > New repository secret** ve üç secret ekle:
   - `UNITY_LICENSE` → kopyaladığın dosya içeriği
   - `UNITY_EMAIL` → Unity hesabının e-postası
   - `UNITY_PASSWORD` → Unity hesabının şifresi
6. Unity Hub'dan çıkış yap (lisans koltuğu bilgisayarda kalmasın).

## APK'yı indirme

GitHub'da **Actions > Unity Android APK** iş akışını aç. "Run workflow" ile elle de başlatabilirsin.
Derleme bitince (ilk seferde 20-40 dakika) sayfanın altındaki **Artifacts** bölümünden `HoldingSim-APK` dosyasını indir,
zipi aç ve APK'yı telefona kur (bilinmeyen kaynaklara izin vermen gerekir).

## İçerik (0.1)

- Giriş / kayıt (web hesabıyla aynı)
- Ana ekran: kasa, seviye, itibar, proje özeti, geliri topla ve teslim et, karakterli olay kartları
- Projeler: filtreler, canlı ilerleme, hasarlı binayı onarma
- Diğer: henüz taşınmayan ekranlar için web sürümü bağlantısı, çıkış

Sıradaki adımlar: arsa pazarı ve harita, proje sihirbazı, ihaleler, ekip, ortaklık, borsa ve banka, sıralama, profil.

## Teknik

- Unity 2022.3 LTS, uGUI (kodla), Newtonsoft JSON, UnityWebRequest ile Supabase REST
- Tüm para işlemleri sunucu fonksiyonlarındadır (RPC); istemci bakiyeyi değiştiremez
- Derleme: `Assets/Editor/BuildScript.cs` sahneyi ve oyuncu ayarlarını kodla oluşturur
