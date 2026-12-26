/* Holding Arenası iPhone eklentileri: derlemede oyun kodunun sonuna eklenir (Apple ile giriş, App Store doğrulaması, bildirim) */
(function () {
  if (!window.IOS_APP) return;
  window.IOS_UID = function () { return G.uid; };
  var plug = function (n) { var p = window.Capacitor && window.Capacitor.Plugins && window.Capacitor.Plugins[n]; if (!p) throw new Error('Bu özellik şu an kullanılamıyor'); return p; };

  /* ---- Satın alma: sunucuda Apple imzası doğrulanır, ödül verilince alım kapatılır ---- */
  playVerify = async function (productId, jws) {
    var r = await sb.functions.invoke('apple-verify', { body: { productId: productId, jws: jws } });
    if (r.error) {
      var msg = r.error.message;
      try { var j = await r.error.context.json(); if (j && j.error) msg = j.error; } catch (_) { /* yok */ }
      throw new Error(msg || 'Satın alma doğrulanamadı');
    }
    try {
      var pl = JSON.parse(atob(jws.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
      await plug('HoldingIOS').finish({ transactionId: String(pl.transactionId) });
    } catch (_) { /* kapanmazsa açılışta yeniden denenir; sunucu ikinci kez ödül vermez */ }
    return r.data;
  };
  try { plug('HoldingIOS').addListener('purchaseUpdated', function () { if (G.uid) playRestore(); }); } catch (_) { /* yok */ }

  /* ---- Giriş ---- */
  async function open(name) {
    try { var st = await (await fetch(CONFIG.url + '/auth/v1/settings', { headers: { apikey: CONFIG.key } })).json(); return !!(st && st.external && st.external[name]); } catch (_) { return true; }
  }
  async function apple() {
    authMsg('');
    if (!(await open('apple'))) return authMsg('Apple ile giriş çok yakında açılıyor. Şimdilik e-postanla hesap oluşturabilirsin.', 'ok');
    var raw = Array.from(crypto.getRandomValues(new Uint8Array(24)), function (x) { return x.toString(16).padStart(2, '0'); }).join('');
    var hash = Array.from(new Uint8Array(await crypto.subtle.digest('SHA-256', new TextEncoder().encode(raw))), function (x) { return x.toString(16).padStart(2, '0'); }).join('');
    var r = await plug('HoldingIOS').appleSignIn({ nonceHash: hash });
    if (r.cancel) return;
    var a = await sb.auth.signInWithIdToken({ provider: 'apple', token: r.token, nonce: raw });
    if (a.error) throw a.error;
    location.reload();
  }
  async function google() {
    authMsg('');
    if (!(await open('google'))) return authMsg('Google ile giriş şu an kapalı.', 'ok');
    var o = await sb.auth.signInWithOAuth({ provider: 'google', options: { redirectTo: 'holdingarenasi://giris', skipBrowserRedirect: true } });
    if (o.error) throw o.error;
    var r = await plug('HoldingIOS').webAuth({ url: o.data.url });
    if (r.cancel) return;
    var u = new URL(r.url), q = new URLSearchParams(u.hash.slice(1) || u.search.slice(1));
    if (q.get('error')) throw new Error(q.get('error_description') || 'Google ile giriş tamamlanamadı');
    var s = q.get('code') ? await sb.auth.exchangeCodeForSession(q.get('code')) : await sb.auth.setSession({ access_token: q.get('access_token') || '', refresh_token: q.get('refresh_token') || '' });
    if (s.error) throw s.error;
    location.reload();
  }
  var gb = document.getElementById('authGoogle');
  if (gb) {
    var ab = document.createElement('button');
    ab.type = 'button'; ab.className = 'gbtn'; ab.id = 'authApple';
    ab.style.cssText = 'background:#000;color:#fff';
    ab.innerHTML = '<span aria-hidden="true" style="font:22px/1 -apple-system,system-ui">\uF8FF</span><span>Apple ile devam et</span>';
    gb.parentNode.insertBefore(ab, gb);
    [[ab, apple], [gb, google]].forEach(function (x) {
      x[0].addEventListener('click', function (e) {
        e.preventDefault(); e.stopImmediatePropagation();
        if (x[0].disabled) return;
        x[0].disabled = true;
        x[1]().catch(function (err) { authMsg(errText(err)); }).finally(function () { x[0].disabled = false; });
      }, true);
    });
  }

  /* ---- Bildirim: inşaat bitişleri telefonda zamanlanır (gece 23-08 arası sabaha kalır) ---- */
  var IDS = [{ id: 101 }, { id: 102 }];
  var clear = function () { return plug('LocalNotifications').cancel({ notifications: IDS }).catch(function () {}); };
  var day = function (t) { var d = new Date(t), h = d.getHours(); if (h >= 23) d.setDate(d.getDate() + 1); if (h >= 23 || h < 8) d.setHours(8, 0, 0, 0); return d; };
  window.iosPlan = function () {
    var now = Date.now(), t = G.projects.filter(function (p) { return p.status === 'insaat' && new Date(p.finish_at) - now > 60e3; }).map(function (p) { return +new Date(p.finish_at); }).sort(function (a, b) { return a - b; });
    if (!t.length) return [];
    var a = [{ id: 101, title: '🏗️ İnşaatın bitti', body: 'Binan hazır. Teslim etmek için oyuna dön.', schedule: { at: day(t[0]) } }];
    var last = day(t[t.length - 1]);
    if (t.length > 1 && last - a[0].schedule.at > 30 * 60e3) a.push({ id: 102, title: '🏗️ Bütün inşaatların bitti', body: t.length + ' bina teslim bekliyor. Yeni projelere başla.', schedule: { at: last } });
    return a;
  };
  pushEnable = async function (quiet) {
    try {
      var r = await plug('LocalNotifications').requestPermissions();
      if (r.display !== 'granted') { lsSet('hs_push', '0'); if (!quiet) toast('Bildirim izni verilmedi. iPhone Ayarlar’dan açabilirsin.', 'err'); return false; }
      lsSet('hs_push', '1');
      if (!quiet) toast('🔔 Bildirimler açık: inşaatın bitince haber vereceğiz.', 'ok');
      return true;
    } catch (err) { if (!quiet) toast('Bildirim açılamadı: ' + errText(err), 'err'); return false; }
  };
  pushDisable = async function () { lsSet('hs_push', '0'); try { await clear(); } catch (_) { /* yok */ } toast('Telefon bildirimleri kapatıldı.'); };
  pushResync = function () {};
  var box = pushAskBox; pushAskBox = function (ms) { return box(ms, false); };
  document.addEventListener('visibilitychange', async function () {
    try {
      await clear();
      if (!document.hidden || lsGet('hs_push') !== '1' || !G.uid) return;
      var n = window.iosPlan(); if (n.length) await plug('LocalNotifications').schedule({ notifications: n });
    } catch (_) { /* yok */ }
  });
})();
