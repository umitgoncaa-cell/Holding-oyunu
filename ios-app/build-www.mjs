// Oyunun canlı dosyalarını iPhone uygulamasının içine kopyalar ve yalnızca bu kopyayı iPhone'a uyarlar. Ana oyun değişmez.
import { cpSync, rmSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
const src = '..', out = 'www';
rmSync(out, { recursive: true, force: true }); mkdirSync(out);
const files = ['index.html','app-icon.png','apple-touch-icon.png','bina3d.js','favicon.png','fonts','gizlilik.html','harita.js','kurallar.html','hesap-silme.html','i18n.js','manifest.webmanifest','r3','santiye-1.svg','santiye-2.svg','santiye-3.svg','santiye-4.svg','santiye.svg','supabase-2.121.0.js','surum.json','three.min.js','umitapp.webp','yukleme.webp'];
for (const f of files) cpSync(`${src}/${f}`, `${out}/${f}`, { recursive: true });
// Deneme derlemesi OYUN_KAYNAK=test.html ile test sayfasındaki sürümü paketler
const kaynak = process.env.OYUN_KAYNAK || 'index.html';
if (kaynak !== 'index.html') cpSync(`${src}/${kaynak}`, `${out}/index.html`);
const rep = (s, a, b) => { const n = s.split(a).length - 1; if (n !== 1) throw new Error(`beklenen 1 eşleşme, bulunan ${n}: ${a.slice(0, 60)}`); return s.replace(a, () => b); };
// Mağaza adları: ünlü uyumu ekleriyle birlikte
const store = (s) => s
  .replace(/Google Play Store ve Chrome(['’])u güncelleyip/g, 'İnternetini kontrol edip')
  .replace(/Google Play Store ve Chrome(['’])u güncelle/g, 'İnternetini kontrol et')
  .replace(/(?:Google Play Store|Google Play|Play Store)(\\?['’])(den|deki|de|e|in|i)(?![a-zçğıöşü])/g, (_, q, e) => 'App Store' + q + ({ den: 'dan', deki: 'daki', de: 'da', e: 'a', in: 'un', i: 'u' })[e])
  .replace(/Google Play Store|Google Play|Play Store/g, 'App Store')
  .replace(/Google-Play-/g, 'App-Store-');
let h = readFileSync(`${out}/index.html`, 'utf8');
h = rep(h, "const isPlayApp = () => { try {", "const isPlayApp = () => { if (window.IOS_APP) return false; try {");
h = rep(h, "const pushSupported = () => ", "const pushSupported = () => window.IOS_APP ? true : ");
h = rep(h, "const pushOn = () => ", "const pushOn = () => window.IOS_APP ? lsGet('hs_push') === '1' : ");
// Panelde iPhone oyuncusu Android/Play olarak görünmesin
h = rep(h, "const play = document.referrer.startsWith('android-app://') || inPlayApp() || sessionStorage.getItem('twa') === '1';", "const play = false;");
h = rep(h, "const platform = play ? 'android-play' : ", "const platform = window.IOS_APP ? 'ios-app' : play ? 'android-play' : ");
h = rep(h, "version: CONFIG.version, platform: isPlayApp() ? 'android-play' : ", "version: CONFIG.version, platform: window.IOS_APP ? 'ios-app' : isPlayApp() ? 'android-play' : ");
// Sürüm notlarından başka platformlara ait satırları çıkar
const a = h.indexOf('const CHANGELOG = [');
if (a < 0) throw new Error('sürüm notları bulunamadı');
let b = -1, list = null;
for (let p = h.indexOf('];', a), n = 0; p > 0 && n < 500 && !list; p = h.indexOf('];', p + 2), n++) {
  try { list = new Function('return (' + h.slice(a + 'const CHANGELOG = '.length, p + 1) + ')')(); b = p; } catch (_) { /* dizinin içindeyiz, sonraki bitişe bak */ }
}
if (!list || !list.every((v) => v && Array.isArray(v.items))) throw new Error('sürüm notlarının sonu bulunamadı');
const kept = list.map((v) => ({ ...v, items: v.items.filter((x) => !/Google Play|Play Store|Android|Safari|ana ekrana ekle|Uygulama sürüm/i.test(x)) })).filter((v) => v.items.length);
h = h.slice(0, a) + 'const CHANGELOG = ' + JSON.stringify(kept) + ';' + h.slice(b + 2);
h = store(h);
const i = h.indexOf('<script');
h = h.slice(0, i) + '<script src="ios-kopru.js"></script>\n' + h.slice(i);
// Oyun kodu kapalı bir blokta çalışır: iPhone eklentileri o bloğun sonuna yerleştirilir
const e = h.lastIndexOf('</script>'), k = h.lastIndexOf('\n}\n', e);
if (k < 0 || h.slice(k + 3, e).trim()) throw new Error('oyun kodunun sonu bulunamadı');
h = h.slice(0, k) + '\n' + readFileSync('ios-oyun.js', 'utf8') + '\n' + h.slice(k);
writeFileSync(`${out}/index.html`, h);
const policy = (t) => store(t).replace(/Google tarafından işlenir/g, 'Apple tarafından işlenir').replace(/App Store Developer API/g, 'Apple imzası');
for (const f of ['i18n.js', 'gizlilik.html', 'hesap-silme.html']) writeFileSync(`${out}/${f}`, policy(readFileSync(`${out}/${f}`, 'utf8')));
let g = readFileSync(`${out}/gizlilik.html`, 'utf8');
g = rep(g, 'cihaz türü (ör. Android, iPhone, masaüstü)', 'cihaz türü (ör. iPhone, masaüstü)');
g = rep(g, '(web sürümü, App Store uygulaması ve iPhone uygulaması)', '(iPhone uygulaması ve web sürümü)');
g = rep(g, 'App Store üzerinden yaptığın satın almaların sipariş numarası ve satın alma jetonu. iPhone uygulamasında App Store satın alımının işlem numarası. Kart veya ödeme bilgilerin Google ya da Apple tarafından işlenir', 'App Store üzerinden yaptığın satın almaların işlem numarası. Kart veya ödeme bilgilerin Apple tarafından işlenir');
g = rep(g, 'bildirimleri açarsan tarayıcının ya da telefonun verdiği bildirim adresi (abonelik). Bildirimleri Seçenekler\'den kapattığında bu adres silinir.', 'iPhone uygulamasında inşaat hatırlatmaları yalnızca telefonunda zamanlanır; bize bildirim adresi gönderilmez. Web sürümünde açarsan bildirim adresi (abonelik) saklanır. İkisini de Seçenekler\'den kapatabilirsin; web aboneliği o anda silinir.');
if (/Android|Chrome|Google Play/.test(g)) throw new Error('gizlilik metninde başka platform adı kaldı');
writeFileSync(`${out}/gizlilik.html`, g);
cpSync('ios-kopru.js', `${out}/ios-kopru.js`);
// Uyarlama sırasında oyun kodu eksilmesin: bütün işlev ve sabit adları yerinde olmalı
const names = (t) => new Set([...t.matchAll(/^(?:async )?(?:function|const|let) ([\w$]+)/gm)].map((m) => m[1]));
const now = names(h), gone = [...names(readFileSync(`${src}/${kaynak}`, 'utf8'))].filter((x) => !now.has(x));
if (gone.length) throw new Error('eksilen kod: ' + gone.slice(0, 8).join(', '));
const left = h.match(/.{0,40}(Google Play|Play Store).{0,40}/g);
if (left) throw new Error('kalan mağaza adı: ' + left[0]);
console.log('www hazır, sürüm notu', list.length, '→', kept.length);
