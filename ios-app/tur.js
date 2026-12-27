/* YALNIZCA deneme derlemesi: Codemagic'te simülatördeki kopyaya eklenir, mağazaya giden uygulamada yoktur.
   Ekranları sırayla açar; hiçbir satın alma, yatırım ya da kayıt düğmesine basmaz. */
(function () {
  var D = window.__TUR || {}, bekle = function (ms) { return new Promise(function (r) { setTimeout(r, ms); }); };
  var q = function (s) { return Array.from(document.querySelectorAll(s)).filter(function (e) { return e.offsetWidth; }); };
  var no = 0, ad = function (t) { return t.replace(/İ/g, 'i').toLowerCase().replace(/ı/g, 'i').replace(/ğ/g, 'g').replace(/ü/g, 'u').replace(/ş/g, 's').replace(/ö/g, 'o').replace(/ç/g, 'c').normalize('NFD').replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '').slice(0, 24); };
  var olc = function () {
    var W = innerWidth, H = innerHeight, k = [];
    q('button,a.btn,input,select').forEach(function (e) {
      var r = e.getBoundingClientRect(), yan = false; if (r.bottom < 0 || r.top > H || getComputedStyle(e).visibility === 'hidden') return;
      for (var p = e.parentElement; p; p = p.parentElement) if (/auto|scroll|hidden/.test(getComputedStyle(p).overflowX) && p !== document.body && p !== document.documentElement && p.scrollWidth > p.clientWidth + 1) yan = true;
      if (!yan && (r.right > W + 2 || r.left < -2)) k.push((e.innerText || e.name || e.id || '?').trim().slice(0, 18).replace(/\s+/g, ' '));
    });
    return 'tasan=' + (k.length ? k.slice(0, 4).join('|') : 'yok');
  };
  async function cek(t) { no++; await bekle(2500); console.log('TURNOT:' + ad(t) + ' ' + olc() + (q('#registerForm').length ? ' form=kayit' : q('#loginForm').length ? ' form=giris' : '')); console.log('TUR:' + String(no).padStart(2, '0') + '-' + ad(t) + ':'); await bekle(7000); }
  var kapat = function () { document.querySelectorAll('.toast,.tipcard,.intro-card,.askback,.sheet-back').forEach(function (e) { e.remove(); }); };
  async function gor(f, sn) { for (var i = 0; i < sn * 2; i++) { var e = f(); if (e) return e; await bekle(500); } return null; }
  async function tur() {
    var nav = function () { return q('#sidenav button,#tabbar button'); };
    await gor(function () { return q('#auth .playbtn').length || nav().length; }, 60);
    if (!nav().length) {
      await gor(function () { return q('#scMap .pv').length || document.querySelector('#scMap .pv'); }, 20);
      await cek('giris');
      var b = document.querySelector('#auth [data-amode="register"]'); if (b) { b.click(); await cek('yeni hesap'); }
      b = document.querySelector('#auth [data-amode="login"]'); if (b) { b.click(); await cek('hesabima giris'); }
      if (!D.e || !D.s) { console.log('TURNOT:oyun-ici atlandi, deneme hesabi tanimli degil'); return; }
      var f = document.querySelector('#loginForm'); f.elements.email.value = D.e; f.elements.password.value = D.s;
      f.querySelector('button[type=submit]').click();
    }
    if (!(await gor(function () { return nav().length; }, 60))) {
      // Ekran görüntüsünde deneme hesabının bilgileri görünmesin
      document.querySelectorAll('#auth input').forEach(function (e) { if (e.type !== 'checkbox' && e.type !== 'radio') { e.value = ''; e.blur(); } });
      await cek('giris olmadi'); return;
    }
    await bekle(8000); await cek('acilis'); kapat();
    var n = nav().length;
    for (var i = 0; i < n; i++) {
      var d = nav()[i]; if (!d) continue; var ism = d.dataset.tab ? (d.innerText.trim().split('\n').pop() || String(i)) : 'daha fazla';
      d.click(); await bekle(600); if (ism !== 'daha fazla') kapat();
      await cek(ism); kapat();
    }
    b = document.querySelector('#profileBtn') || document.querySelector('#profileChip'); if (b) { b.click(); await cek('profil'); }
  }
  window.addEventListener('load', function () { tur().catch(function (e) { console.log('TURNOT:hata ' + (e && e.message)); }).then(function () { console.log('TURBITTI:'); }); });
})();
