/* Holding Arenası: telefon bildirimleri ve internet yokken çıkan "bağlantı yok" sayfası. Oyunun sayfalarını önbelleğe almaz. */
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (e) => e.waitUntil((async () => {
  try { if (self.registration.navigationPreload) await self.registration.navigationPreload.enable(); } catch (_) { /* yok */ }
  await self.clients.claim();
})()));
/* İnternet yokken Play uygulaması kapanmasın: sayfa açılışı ağdan gelemezse küçük bir bekleme sayfası gösterilir.
   Yalnız sayfa açılışlarına bakar; ağdan gelen cevaba dokunmaz, hiçbir şey saklamaz. */
const YOK = {
  tr: ['İnternet bağlantısı yok', 'Bağlantı gelince oyun kendiliğinden açılır. İlerlemen güvende.', 'Yeniden dene'],
  en: ['No internet connection', 'The game opens by itself when you are back online. Your progress is safe.', 'Try again'],
  de: ['Keine Internetverbindung', 'Das Spiel öffnet sich von selbst, sobald du wieder online bist. Dein Fortschritt ist sicher.', 'Erneut versuchen']
};
function yokSayfasi() {
  const l = String(self.navigator.language || 'tr').slice(0, 2), t = YOK[l] || YOK.en;
  return new Response(`<!DOCTYPE html><html lang="${YOK[l] ? l : 'en'}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><meta name="color-scheme" content="dark"><title>Holding Arenası</title>
<style>html,body{height:100%;margin:0}body{display:flex;align-items:center;justify-content:center;box-sizing:border-box;padding:16px;background:#0f1c22;color:#eef5f5;font:16px/1.45 system-ui,sans-serif;text-align:center}h1{font-size:22px;margin:0 0 8px}p{margin:0 0 18px;color:#b9cdd0}button{min-height:48px;padding:0 28px;border:0;border-radius:12px;background:#f0c050;color:#22190a;font:700 17px system-ui,sans-serif}</style></head>
<body><main><h1>${t[0]}</h1><p>${t[1]}</p><button type="button" onclick="location.reload()">${t[2]}</button></main>
<script>addEventListener('online',()=>location.reload());setInterval(()=>{fetch('surum.json?n='+Date.now(),{cache:'no-store'}).then((r)=>{if(r.ok)location.reload()}).catch(()=>{})},5000)</script></body></html>`,
  { status: 200, headers: { 'Content-Type': 'text/html; charset=utf-8', 'Cache-Control': 'no-store' } });
}
self.addEventListener('fetch', (e) => {
  if (e.request.mode !== 'navigate') return;
  e.respondWith((async () => {
    try { return (await e.preloadResponse) || await fetch(e.request); } catch (_) { return yokSayfasi(); }
  })());
});
self.addEventListener('push', (e) => {
  let d = {};
  try { d = e.data ? e.data.json() : {}; } catch (_) { d = { body: e.data ? e.data.text() : '' }; }
  const base = self.registration.scope;
  e.waitUntil(self.registration.showNotification(d.title || 'Holding Arenası', {
    body: d.body || '', icon: base + 'app-icon.png', badge: base + 'bildirim-simge.png',
    tag: d.tag || 'hs', renotify: true, data: { url: d.url || base }
  }));
});
self.addEventListener('notificationclick', (e) => {
  e.notification.close();
  /* yalnız #hedef kullanılır: adres hep oyunun kendisidir */
  const m = /#([a-z]{2,12})$/.exec(String((e.notification.data && e.notification.data.url) || '')), h = '#' + (m ? m[1] : 'home');
  const url = self.registration.scope + h;
  e.waitUntil((async () => {
    const list = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
    for (const c of list) { if (c.url.startsWith(self.registration.scope) && !/^(yonetim|olcum)/.test(c.url.slice(self.registration.scope.length)) && 'focus' in c) { try { await c.focus(); } catch (_) { /* odak verilemese de hedef iletilir */ } c.postMessage({ hs: 'git', h }); return; } }
    if (self.clients.openWindow) await self.clients.openWindow(url);
  })());
});
