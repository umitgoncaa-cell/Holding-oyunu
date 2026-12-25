/* Holding Arenası iPhone köprüsü: oyunun ana kodundan önce çalışır */
(function () {
  // Oyun "ana ekrana ekle" yönlendirmesini göstermesin: zaten uygulamadayız
  try { Object.defineProperty(navigator, 'standalone', { get: function () { return true; }, configurable: true }); } catch (e) { /* yok */ }
  window.IOS_APP = true;
  var P = function () { return (window.Capacitor && window.Capacitor.Plugins) || {}; };
  // Açılış ekranı, oyun çizilene kadar kalır (en fazla 12 sn)
  var hid = false, hide = function () { if (hid) return; hid = true; try { P().SplashScreen.hide({ fadeOutDuration: 250 }); } catch (e) { /* yok */ } };
  window.addEventListener('DOMContentLoaded', function () { setTimeout(hide, 400); });
  setTimeout(hide, 12000);
  // Dokunuşta titreşim
  var last = 0;
  document.addEventListener('click', function (e) {
    var b = e.target && e.target.closest && e.target.closest('button,.btn,[role=button]');
    if (!b || b.disabled || Date.now() - last < 80) return;
    last = Date.now();
    try { P().Haptics.impact({ style: b.classList.contains('primary') ? 'MEDIUM' : 'LIGHT' }); } catch (e2) { /* yok */ }
  }, true);
})();
