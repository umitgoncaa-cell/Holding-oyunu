/* Holding Arenası iPhone köprüsü: oyunun ana kodundan önce çalışır */
(function () {
  // Oyun "ana ekrana ekle" yönlendirmesini göstermesin: zaten uygulamadayız
  try { Object.defineProperty(navigator, 'standalone', { get: function () { return true; }, configurable: true }); } catch (e) { /* yok */ }
  window.IOS_APP = true;
  var P = function () { return (window.Capacitor && window.Capacitor.Plugins) || {}; };
  var H = function () { var h = P().HoldingIOS; if (!h) throw new Error('App Store servisi hazır değil'); return h; };
  // WebKit uygulama içinde Notification vermez; oyunun izin denetimleri hata vermesin (asıl izin ios-oyun.js'te)
  if (!('Notification' in window)) window.Notification = { permission: 'default', requestPermission: function () { return Promise.resolve('default'); } };
  // Mağaza: oyunun beklediği ödeme arayüzü App Store (StoreKit) ile karşılanır
  window.getDigitalGoodsService = async function () {
    H();
    return {
      getDetails: async function (ids) { var r = await H().products({ ids: ids }); return (r.products || []).map(function (p) { return { itemId: p.id, price: { currency: p.currency, value: p.price } }; }); },
      listPurchases: async function () { var r = await H().pending(); return (r.items || []).map(function (i) { return { itemId: i.productId, purchaseToken: i.jws }; }); }
    };
  };
  window.PaymentRequest = function (methods) { this.sku = methods[0].data.sku; };
  window.PaymentRequest.prototype.show = async function () {
    var uid = window.IOS_UID && window.IOS_UID();
    if (!uid) throw new Error('Önce oyuna giriş yap');
    var r = await H().purchase({ id: this.sku, account: uid });
    if (r.state === 'cancel') throw new DOMException('Vazgeçildi', 'AbortError');
    if (r.state === 'pending') throw new Error('Satın alma onay bekliyor; onaylanınca hesabına işlenir');
    return { details: { purchaseToken: r.jws }, complete: async function () {} };
  };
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
