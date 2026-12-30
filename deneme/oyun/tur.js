/* Yalnız telefon denemesi. Ekranları sırayla açar, ölçer, her adımda görüntü aldırır. Veri sahtedir, gerçek sunucuya bağlanmaz. */
(() => {
  const bekle = (ms) => new Promise((r) => setTimeout(r, ms)), gor = (s) => [...document.querySelectorAll(s)].filter((e) => e.offsetWidth), hata = [];
  addEventListener('error', (e) => hata.push(String(e.message || (e.target && (e.target.src || e.target.href)) || 'hata').slice(0, 160)), true); addEventListener('unhandledrejection', (e) => hata.push('söz: ' + String((e.reason && e.reason.message) || e.reason).slice(0, 160)));
  const yolla = (o) => fetch('/isaret', { method: 'POST', body: JSON.stringify(o) }).catch(() => 0), yap = (q) => fetch('/yap?' + q).then((r) => r.text()).catch(() => 'yok');
  const pay = () => { const d = document.createElement('div'); d.style.cssText = 'position:fixed;visibility:hidden;padding:env(safe-area-inset-top) env(safe-area-inset-right) env(safe-area-inset-bottom) env(safe-area-inset-left)'; document.body.appendChild(d); const s = getComputedStyle(d), p = ['Top', 'Right', 'Bottom', 'Left'].map((k) => parseFloat(s['padding' + k]) || 0); d.remove(); return p; };
  const olc = () => { const W = innerWidth, H = innerHeight, [, R, , L] = pay(), tas = [], cen = [], kes = [];
    gor('button,a.btn,input,select').forEach((e) => { const r = e.getBoundingClientRect(); if (r.bottom < 0 || r.top > H || getComputedStyle(e).visibility === 'hidden') return; let kay = false;
      for (let p = e.parentElement; p && p !== document.body; p = p.parentElement) if (/auto|scroll|hidden/.test(getComputedStyle(p).overflowX) && p.scrollWidth > p.clientWidth + 1) kay = true;
      const ad = (e.innerText || e.id || e.className || '?').trim().slice(0, 20).replace(/\s+/g, ' '); if (!kay && (r.right > W + 2 || r.left < -2)) tas.push(ad); if (!kay && (r.left < L - 2 || r.right > W - R + 2) && r.width < W * .9) cen.push(ad);
      if (e.scrollWidth > e.clientWidth + 2 && getComputedStyle(e).overflowX === 'hidden') kes.push(ad); });
    const o = {}; if (tas.length) o.tasan = tas.slice(0, 5); if (cen.length) o.centikte = cen.slice(0, 5); if (kes.length) o.kesik = kes.slice(0, 5); return o; };
  const kare = (ms) => new Promise((r) => { const t = [], b = performance.now(), f = (n) => { t.push(n); if (n - b < ms) requestAnimationFrame(f); else { const d = t.slice(1).map((x, i) => x - t[i]); r({ fps: Math.round(d.length / (t[t.length - 1] - t[0]) * 1000), enUzunMs: Math.round(Math.max(...d)), yavas: d.filter((x) => x > 50).length }); } }; requestAnimationFrame(f); });
  const temiz = () => document.querySelectorAll('.toast,.tipcard,.intro-card,.askback,.sheet-back,.kut,#gkap').forEach((e) => e.remove());
  const cek = async (ad, ek) => { await yolla(Object.assign({ adim: ad, resim: ad }, olc(), ek || {}, hata.length ? { hata: hata.splice(0) } : {})); };
  const dokun = async (e) => { const r = e.getBoundingClientRect(), k = devicePixelRatio, ust = (window.outerHeight - innerHeight) || 0; let ok = false; const f = () => { ok = true; }; e.addEventListener('click', f, { capture: true, once: true }); const c = await yap(`is=dokun&x=${Math.round((r.left + r.width / 2 + (window.screenX || 0)) * k)}&y=${Math.round((r.top + r.height / 2 + ust) * k)}`); if (c === 'yok') return null; await bekle(1500); e.removeEventListener('click', f, true); return ok; };
  async function tur() {
    const b0 = performance.now(); while (!(window.__t && document.querySelector('#app') && !document.querySelector('#app').classList.contains('hidden') && gor('#sidenav button,#tabbar button').length)) { if (performance.now() - b0 > 90000) { await cek('oyun-acilmadi'); return; } await bekle(200); }
    const G = __t.G, ac = Math.round(performance.now()); Object.assign(G.config, { 'fikir.karkarti': true, 'fikir.gunisi': false, 'fikir.sabah': true, 'fikir.album': true, 'fikir.gazete': true, 'fikir.hayal': true, 'fikir.posta': true });
    await bekle(3500); temiz(); await cek('ana-ekran', { acilisMs: ac, ekran: innerWidth + 'x' + innerHeight, dpr: devicePixelRatio, pay: pay(), ajan: navigator.userAgent.slice(-70) });
    yolla({ adim: 'ana ekran akıcılık', ...(await kare(3000)) });
    { const v = document.scrollingElement; const p = kare(3000); for (let i = 0; i < 30; i++) { v.scrollTop += 18; await bekle(80); } yolla({ adim: 'kaydırırken akıcılık', ...(await p) }); v.scrollTop = 0; }
    const n = gor('#sidenav button,#tabbar button').length;
    for (let i = 1; i < n; i++) { const d = gor('#sidenav button,#tabbar button')[i]; if (!d) continue; const ad = (d.dataset.tab || 'daha-fazla').replace(/[^a-z0-9-]/gi, ''); temiz(); const s = performance.now(); d.click(); await bekle(60); const ms = Math.round(performance.now() - s - 60); await bekle(2200); if (d.dataset.tab) temiz(); await cek(ad, { tepkiMs: ms }); }
    temiz(); G.profile.cash = 5e10; __t.setTab('land'); await bekle(1500); const pl = G.plots.find((x) => x.id === 'pl_an_k') || G.plots[0];
    if (pl) { __t.plotPortfolio(pl.district_id); await bekle(2000); temiz(); await cek('arsa-kartlari'); __t.PF.s = null; __t.pflowStart(pl); await bekle(2500); temiz(); await cek('proje-tasarla'); }
    __t.setTab('home'); await bekle(1500); temiz();
    { const e = gor('#sidenav button,#tabbar button')[1]; if (e) { const r = await dokun(e); if (r !== null) { yolla({ adim: 'gerçek dokunma', oldu: r, sekme: G.tab }); await cek('gercek-dokunma'); } } }
    if (await yap('is=geri') === 'tamam') { await bekle(2000); await cek('geri-tusu', { sekme: G.tab }); }
    __t.setTab('profile'); await bekle(1800); { const e = gor('#view button')[0]; if (e) await cek('profil'); }
    { const i = document.createElement('input'); i.id = 'klvd'; i.style.cssText = 'position:fixed;left:40%;top:40%;width:160px;height:40px;z-index:99999;font-size:16px'; i.value = 'klavye denemesi'; document.body.appendChild(i); const r = await dokun(i); if (r !== null) { await bekle(2000); await cek('klavye', { gorunenYukseklik: Math.round((window.visualViewport || {}).height || 0), pencere: innerHeight }); await yap('is=geri'); await bekle(1200); } i.remove(); }
    __t.setTab('home'); await bekle(1200);
    if (await yap('is=dik') === 'tamam') { await bekle(4000); await cek('dik-tutunca', { ekran: innerWidth + 'x' + innerHeight }); await yap('is=yatay'); await bekle(4000); await cek('yeniden-yatay', { ekran: innerWidth + 'x' + innerHeight }); }
    if (await yap('is=arka') === 'tamam') { await bekle(5000); await cek('arkadan-donunce', { sekme: G.tab }); }
    const b = performance.memory; yolla({ adim: 'son', bellekMb: b ? Math.round(b.usedJSHeapSize / 1048576) : null, eleman: document.querySelectorAll('*').length, hata: hata.splice(0) });
  }
  addEventListener('load', () => tur().catch((e) => yolla({ adim: 'TUR DURDU', hata: String(e && e.stack).slice(0, 300) })).then(() => bekle(500)).then(() => yolla({ bitti: 1 })));
})();
