# Holding Arenası: ortak çalışma kuralları

Bu depoda aynı anda birden fazla Claude oturumu çalışabilir. `main` dalına giden her değişiklik birkaç dakika içinde canlı oyuna çıkar.

## Yayın tek yerden yapılır
- Oyunun asıl kaynağı ve yayın denetimleri (ekran taraması, proje akışı testi, canlı kontrol) ana sohbet oturumundadır. `index.html` ve `test.html` oradan üretilir.
- Bu depoda çalışan başka bir oturum `main` dalına DOĞRUDAN GÖNDERMEZ. Düzeltmesini `duzeltme/<kisa-ad>` adlı dalda hazırlar; ne değiştiğini, hangi satırların etkilendiğini ve nasıl denendiğini commit açıklamasına yazar. Yayına ana oturum alır.
- Ümit açıkça "buradan yayınla" derse: önce `git fetch`, `origin/main` ile aynı noktada olduğunu doğrula, `surum.json` numarasını bir artır, sonra Ümit'e ana oturuma haber vermesi gerektiğini söyle.

## Değiştirirken
- Sürüm üç yerde aynı olmalı: `index.html` içindeki `version`, `i18n.js?v=` ve sürüm notları (`CHANGELOG`) ile `surum.json`.
- Oyuncuya görünen yeni metin Türkçe yazılır, `i18n.js` içine İngilizce ve Almancası eklenir.
- Yatay telefon ekranları 568x320 ile 956x440 arasında taşma, kesik yazı ve çentik altında kalan düğme olmadan çalışmalı.
- `android` ve `ios` dallarını, `yonetim/` yetki kurallarını ve ödeme akışını istenmeden değiştirme.

## Yasaklar
- Bu depo herkese açık: şifre, anahtar, oyuncu verisi ya da yedek konmaz.
- Oyuncuların parasına, elmasına ve hesabına dokunulmaz. Güvenlik kuralları gevşetilmez.
- Oyunculara duyuru ya da bildirim yalnız Ümit isterse gönderilir.
