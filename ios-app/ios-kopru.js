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
  // Yerel sayfalar (kurallar, gizlilik, hesap silme): uygulamada yeni sekme yoktur, oyunun üstünde tam ekran pencerede açılır
  var win = null, SITE = /^umitgoncaa-cell\.github\.io$/;
  var local = function (href) {
    try {
      var u = new URL(href, location.href), m = u.pathname.match(/([\w-]+)\.html$/);
      if (!m || /^(index|test)$/.test(m[1])) return null;
      if (u.protocol === location.protocol && u.host === location.host) return u.href;
      return SITE.test(u.hostname) && /^(kurallar|gizlilik|hesap-silme)$/.test(m[1]) ? new URL(m[0] + u.hash, location.href).href : null;
    } catch (e) { return null; }
  };
  var home = function (href) { try { var u = new URL(href, location.href); return u.protocol === location.protocol && u.host === location.host && /\/(index\.html)?$/.test(u.pathname); } catch (e) { return false; } };
  var nativeOpen = window.open.bind(window);
  var shut = function () { if (!win) return; var w = win; win = null; w.el.remove(); document.removeEventListener('keydown', w.key, true); try { w.back && w.back.focus({ preventScroll: true }); } catch (e) { /* yok */ } };
  var page = function (url) {
    shut();
    var kapat = { en: 'Close', de: 'Schließen' }[window.LANG] || 'Kapat';
    var el = document.createElement('div');
    el.id = 'iosSayfa'; el.setAttribute('role', 'dialog'); el.setAttribute('aria-modal', 'true');
    el.style.cssText = 'position:fixed;inset:0;z-index:2147483647;display:flex;flex-direction:column;box-sizing:border-box;background:#0f1c22;color:#e6f0f3;padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left);font:600 16px/1.2 -apple-system,system-ui,sans-serif';
    el.innerHTML = '<div style="flex:none;display:flex;align-items:center;gap:12px;padding:4px 12px;border-bottom:1px solid #2f5a66;background:#14262d"><b style="flex:1;min-width:0;overflow:hidden;text-overflow:ellipsis;white-space:nowrap"></b>' +
      '<button type="button" style="flex:none;min-width:112px;height:52px;padding:0 18px;border:0;border-radius:12px;background:#f5c766;color:#14262d;font:700 17px/1 -apple-system,system-ui,sans-serif"></button></div>' +
      '<iframe style="flex:1;min-height:0;width:100%;border:0;background:#0f1c22"></iframe>';
    var ad = el.querySelector('b'), dug = el.querySelector('button'), fr = el.querySelector('iframe');
    ad.textContent = 'Holding Arenası'; fr.title = 'Holding Arenası'; dug.textContent = '✕ ' + kapat;
    dug.addEventListener('click', shut);
    // Oyunun genel dokunma dinleyicileri bu pencereye karışmasın
    ['click', 'pointerdown', 'pointerup', 'touchstart', 'touchend'].forEach(function (n) { el.addEventListener(n, function (e) { e.stopPropagation(); }, { passive: true }); });
    fr.addEventListener('load', function () {
      var d; try { d = fr.contentDocument; } catch (e) { d = null; }
      if (!d) return;
      var t = (d.title || '').split('·')[0].trim(); if (t) { ad.textContent = t; fr.title = t; el.setAttribute('aria-label', t); }
      // Oyuna dönen bağlantılar pencerenin içinde ikinci bir oyun açmasın
      d.querySelectorAll('nav a[href]').forEach(function (a) { if (home(a.href)) a.style.display = 'none'; });
      d.addEventListener('click', function (e) {
        var a = e.target.closest && e.target.closest('a[href]'); if (!a || (a.getAttribute('href') || '')[0] === '#') return;
        e.preventDefault();
        var l = local(a.href);
        if (l) fr.contentWindow.location.href = l; else if (home(a.href)) shut(); else nativeOpen(a.href, '_blank');
      });
      d.addEventListener('keydown', function (e) { if (e.key === 'Escape') shut(); });
    });
    var key = function (e) { if (e.key === 'Escape') { e.stopPropagation(); shut(); } };
    document.addEventListener('keydown', key, true);
    win = { el: el, key: key, back: document.activeElement };
    fr.src = url;
    document.documentElement.appendChild(el);
    dug.focus({ preventScroll: true });
  };
  document.addEventListener('click', function (e) {
    var a = e.target && e.target.closest && e.target.closest('a[href]'), l = a && !a.hasAttribute('download') && local(a.href);
    if (!l) return;
    e.preventDefault(); e.stopPropagation(); page(l);
  }, true);
  window.open = function (u) { var l = u && local(u); if (l) { page(l); return null; } return nativeOpen.apply(null, arguments); };
  // Dokunuşta titreşim
  var last = 0;
  document.addEventListener('click', function (e) {
    var b = e.target && e.target.closest && e.target.closest('button,.btn,[role=button]');
    if (!b || b.disabled || Date.now() - last < 80) return;
    last = Date.now();
    try { P().Haptics.impact({ style: b.classList.contains('primary') ? 'MEDIUM' : 'LIGHT' }); } catch (e2) { /* yok */ }
  }, true);
})();
