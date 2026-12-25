// Oyunun canlı dosyalarını iPhone uygulamasının içine kopyalar; yalnızca uygulamaya gereken küçük ekleri yapar.
import { cpSync, rmSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
const src = '..', out = 'www';
rmSync(out, { recursive: true, force: true }); mkdirSync(out);
const files = ['index.html','app-icon.png','apple-touch-icon.png','bina3d.js','favicon.png','fonts','gizlilik.html','harita.js','hesap-silme.html','i18n.js','manifest.webmanifest','santiye-1.svg','santiye-2.svg','santiye-3.svg','santiye-4.svg','santiye.svg','supabase-2.121.0.js','surum.json','three.min.js','yukleme.webp'];
for (const f of files) cpSync(`${src}/${f}`, `${out}/${f}`, { recursive: true });
let h = readFileSync(`${out}/index.html`, 'utf8');
const i = h.indexOf('<script');
if (i < 0) throw new Error('index.html beklenen yapıda değil');
h = h.slice(0, i) + '<script src="ios-kopru.js"></script>\n' + h.slice(i);
writeFileSync(`${out}/index.html`, h);
cpSync('ios-kopru.js', `${out}/ios-kopru.js`);
console.log('www hazır');
