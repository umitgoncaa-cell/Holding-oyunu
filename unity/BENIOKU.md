# Holding Simülasyonu · Unity sürümü

Bu klasör oyunun Unity (Android) sürümüdür. Web sürümüyle aynı Supabase veritabanını ve aynı hesabı kullanır.
Arayüz tamamen kodla kurulur; projeyi Unity'de açmak gerekmez. GitHub, her değişiklikte APK'yı otomatik derler.

## Tek seferlik kurulum: Unity hesabı (bilgisayar gerekmez)

1. Telefonundan https://id.unity.com adresinde ücretsiz bir Unity hesabı aç ve e-postanı doğrula.
   Hesapta iki adımlı doğrulama (2FA) kapalı olmalı; açıksa bulut derleme giriş yapamaz.
2. GitHub'da depoyu aç: **Settings > Secrets and variables > Actions > New repository secret** ve iki secret ekle:
   - `UNITY_EMAIL` → Unity hesabının e-postası
   - `UNITY_PASSWORD` → Unity hesabının şifresi
3. **Actions > Unity Android APK > Run workflow** ile derlemeyi başlat.

Derleme her seferinde Unity'yi bulutta kurar, lisansı e-posta ve şifrenle etkinleştirir ve APK üretir.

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
