/* Holding Arenası: yalnızca telefon bildirimleri. Sayfaları önbelleğe almaz. */
self.addEventListener('install', () => self.skipWaiting());
self.addEventListener('activate', (e) => e.waitUntil(self.clients.claim()));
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
  const url = (e.notification.data && e.notification.data.url) || self.registration.scope;
  e.waitUntil((async () => {
    const list = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
    for (const c of list) { if (c.url.startsWith(self.registration.scope) && !/^(yonetim|olcum)/.test(c.url.slice(self.registration.scope.length)) && 'focus' in c) { c.focus(); return; } }
    if (self.clients.openWindow) await self.clients.openWindow(url);
  })());
});
