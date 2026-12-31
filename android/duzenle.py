#!/usr/bin/env python3
"""Bubblewrap'ın ürettiği Android projesine oyunun ek ayarlarını işler.
Kullanım: python3 duzenle.py <proje klasörü>   (beklenen satır bulunamazsa hata verip durur)"""
import pathlib, sys

kok = pathlib.Path(sys.argv[1])
paket = "com/umitgonca/holdingsimulasyonu"


def degistir(dosya, eski, yeni):
    yol = kok / dosya
    s = yol.read_text(encoding="utf-8")
    if s.count(eski) != 1:
        sys.exit(f"::error::{dosya}: beklenen metin {s.count(eski)} kez bulundu (1 olmalı): {eski[:80]}")
    yol.write_text(s.replace(eski, yeni), encoding="utf-8")


M = "app/src/main/AndroidManifest.xml"
J = f"app/src/main/java/{paket}/LauncherActivity.java"
G = "app/build.gradle"

# Açılış ekranı opak olsun (açılırken telefonun ana ekranı arkadan görünmesin); büyük ekranda pencere boyutlanabilsin
degistir(M, '<activity android:name="LauncherActivity"',
         '<activity android:name="LauncherActivity"\n'
         '            android:theme="@android:style/Theme.Black.NoTitleBar.Fullscreen"\n'
         '            android:resizeableActivity="true"')
# Uygulama türü: oyun
degistir(M, '<application\n', '<application\n        android:appCategory="game"\n')

# Küçültme kapalı (Play Faturalandırma sınıfları adla çağrılıyor)
degistir(G, "minifyEnabled true", "minifyEnabled false")

# Yön kilidi yalnız telefonda (en dar kenar < 600dp); tablet, açık katlanır ve masaüstünde serbest
degistir(J, "if (Build.VERSION.SDK_INT > Build.VERSION_CODES.O) {",
         "if (Build.VERSION.SDK_INT > Build.VERSION_CODES.O && !buyukEkran()) {")
degistir(J, "    @Override\n    protected Uri getLaunchingUrl() {", '''    private boolean buyukEkran() {
        return getResources().getConfiguration().smallestScreenWidthDp >= 600;
    }

    // Tarayıcıya giden yön isteği de aynı kurala uyar; telefonda manifestteki "landscape" geçerlidir.
    @Override
    protected TwaLauncher createTwaLauncher() {
        if (!buyukEkran()) return super.createTwaLauncher();
        return new TwaLauncher(this, getMetadata().launchingBrowser,
                SessionStore.makeSessionId(getTaskId()), new SharedPreferencesTokenStore(this),
                getMetadata().launchingBrowserToken) {
            @Override
            public void launch(TrustedWebActivityIntentBuilder twaBuilder, CustomTabsCallback callback,
                    SplashScreenStrategy splash, Runnable completion, FallbackStrategy fallback) {
                twaBuilder.setScreenOrientation(ScreenOrientation.DEFAULT);
                super.launch(twaBuilder, callback, splash, completion, fallback);
            }
        };
    }

    @Override
    protected Uri getLaunchingUrl() {''')
degistir(J, "import android.os.Bundle;\n", '''import android.os.Bundle;

import androidx.browser.customtabs.CustomTabsCallback;
import androidx.browser.trusted.ScreenOrientation;
import androidx.browser.trusted.TrustedWebActivityIntentBuilder;
import com.google.androidbrowserhelper.trusted.SessionStore;
import com.google.androidbrowserhelper.trusted.SharedPreferencesTokenStore;
import com.google.androidbrowserhelper.trusted.TwaLauncher;
import com.google.androidbrowserhelper.trusted.splashscreens.SplashScreenStrategy;
''')
print("Ek ayarlar işlendi")
