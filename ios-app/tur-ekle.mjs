// Deneme turunu yalnızca verilen App.app kopyasına ekler (depodaki www ve mağaza derlemesi değişmez)
import { readFileSync, writeFileSync } from 'node:fs';
const d = process.argv[2] + '/public', h = readFileSync(d + '/index.html', 'utf8'), t = '<script src="ios-kopru.js"></script>';
if (h.split(t).length !== 2) throw new Error('köprü satırı bulunamadı');
const k = JSON.stringify({ e: process.env.TEST_EPOSTA || '', s: process.env.TEST_SIFRE || '' });
writeFileSync(d + '/tur.js', 'window.__TUR=' + k + ';\n' + readFileSync('tur.js', 'utf8'));
writeFileSync(d + '/index.html', h.replace(t, () => t + '\n<script src="tur.js"></script>'));
console.log('tur eklendi, deneme hesabı', process.env.TEST_EPOSTA && process.env.TEST_SIFRE ? 'var' : 'yok');
