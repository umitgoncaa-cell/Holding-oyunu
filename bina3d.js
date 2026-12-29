/* Holding Simülasyonu · 3D bina görselleri. three.js r170 (MIT lisansı) kullanır. */
import * as T from './three.min.js';

const D2R = Math.PI / 180;
const clamp = (x, a = 0, b = 1) => Math.max(a, Math.min(b, x));
const lerp = (a, b, t) => a + (b - a) * t;
const hash = (s) => { let h = 2166136261; for (let i = 0; i < s.length; i++) { h ^= s.charCodeAt(i); h = Math.imul(h, 16777619); } return h >>> 0; };
function rng(a) { return () => { a |= 0; a = a + 0x6D2B79F5 | 0; let t = Math.imul(a ^ a >>> 15, 1 | a); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; }; }
const pick = (R, arr) => arr[Math.floor(R() * arr.length) % arr.length];

/* ---------- Ortak geometri ---------- */
function prismGeo(saw) {
  // Taban 1x1 (y=0), tepe y=1. saw=false: beşik çatı (mahya x ekseninde). saw=true: testere dişi (dik yüz x=-0.5)
  const A = [-.5, 0, -.5], Bv = [.5, 0, -.5], C = [.5, 0, .5], D = [-.5, 0, .5];
  const E = saw ? [-.5, 1, -.5] : [-.5, 1, 0], F = saw ? [-.5, 1, .5] : [.5, 1, 0];
  const tris = saw
    ? [[E, F, C], [E, C, Bv], [A, D, F], [A, F, E], [A, E, Bv], [D, C, F], [A, Bv, C], [A, C, D]]
    : [[D, C, F], [D, F, E], [Bv, A, E], [Bv, E, F], [A, D, E], [C, Bv, F], [A, Bv, C], [A, C, D]];
  const pos = [], uv = [];
  for (const t of tris) for (const v of t) { pos.push(...v); uv.push(v[0] + .5, saw ? v[2] + .5 : (v[1] > .5 ? 1 : 0)); }
  const g = new T.BufferGeometry();
  g.setAttribute('position', new T.Float32BufferAttribute(pos, 3));
  g.setAttribute('uv', new T.Float32BufferAttribute(uv, 2));
  g.computeVertexNormals();
  return g;
}
function crownGeo(seed) {
  const g = new T.IcosahedronGeometry(.5, 4), p = g.attributes.position, R = rng(seed), k = [R() * 6, R() * 6, R() * 6];
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
    const n = 1 + .085 * Math.sin(x * 8 + k[0]) * Math.cos(y * 7 + k[1]) + .05 * Math.sin(z * 9 + k[2]) + .022 * Math.sin(x * 23 + k[1]) * Math.sin(y * 21 + z * 19 + k[0]);
    p.setXYZ(i, x * n, y * n * .92, z * n);
  }
  const nr = g.attributes.normal, v = new T.Vector3();
  for (let i = 0; i < p.count; i++) { v.set(p.getX(i), p.getY(i) + .12, p.getZ(i)).normalize(); nr.setXYZ(i, v.x, v.y, v.z); }
  return g;
}
const GEO = {
  box: new T.BoxGeometry(1, 1, 1), cyl: new T.CylinderGeometry(.5, .5, 1, 18), cone: new T.ConeGeometry(.5, 1, 14), pyr: new T.ConeGeometry(.5, 1, 4),
  sph: new T.SphereGeometry(.5, 14, 10), plane: new T.PlaneGeometry(1, 1), disc: new T.CircleGeometry(.5, 56),
  prism: prismGeo(false), saw: prismGeo(true), crown0: crownGeo(11), crown1: crownGeo(23), crown2: crownGeo(37)
};
GEO.plane.rotateX(-Math.PI / 2); GEO.disc.rotateX(-Math.PI / 2);

/* ---------- Doku ve malzeme önbelleği ---------- */
const PT = new Map(), MAT = new Map(), FAC = new Map(), REP = new Map();
function canvasTex(w, h, draw, srgb = true) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h);
  const t = new T.CanvasTexture(c); if (srgb) t.colorSpace = T.SRGBColorSpace; t.anisotropy = 8; return t;
}
function ptex(key, w, h, draw, rep) {
  let t = PT.get(key);
  if (!t) { t = canvasTex(w, h, draw); if (rep) { t.wrapS = t.wrapT = T.RepeatWrapping; t.repeat.set(rep[0], rep[1]); } PT.set(key, t); }
  return t;
}
function repTex(t, u, v) {
  const k = t.uuid + '|' + u + '|' + v; let c = REP.get(k);
  if (!c) { c = t.clone(); c.wrapS = c.wrapT = T.RepeatWrapping; c.repeat.set(u, v); c.needsUpdate = true; REP.set(k, c); }
  return c;
}
const mat = (key, make) => { let m = MAT.get(key); if (!m) { m = make(); MAT.set(key, m); } return m; };
const col = (hex, rough = .85, metal = 0, extra) => mat('c' + hex + rough + metal + (extra ? JSON.stringify(extra) : ''), () => new T.MeshStandardMaterial(Object.assign({ color: hex, roughness: rough, metalness: metal }, extra || {})));
function speck(g, w, h, n, dark = .06, light = .05) {
  for (let i = 0; i < n; i++) { g.fillStyle = Math.random() < .5 ? `rgba(0,0,0,${Math.random() * dark})` : `rgba(255,255,255,${Math.random() * light})`; g.fillRect(Math.random() * w, Math.random() * h, 1 + Math.random() * 2.5, 1 + Math.random() * 2.5); }
}
const TX = {
  ground: () => ptex('ground', 256, 256, (g, w, h) => { g.fillStyle = '#8d8c84'; g.fillRect(0, 0, w, h); for (let i = 0; i < 46; i++) { g.fillStyle = pick(Math.random, ['#97968c55', '#7f7e7755', '#a09c8f44', '#84897c44']); g.beginPath(); g.ellipse(Math.random() * w, Math.random() * h, 8 + Math.random() * 30, 6 + Math.random() * 22, Math.random() * 3, 0, 7); g.fill(); } speck(g, w, h, 2500, .1, .06); }, [90, 90]),
  grass: () => ptex('grass', 256, 256, (g, w, h) => { g.fillStyle = '#5c9142'; g.fillRect(0, 0, w, h); for (let i = 0; i < 2600; i++) { g.fillStyle = pick(Math.random, ['#4f8238', '#6aa04c', '#57903f', '#74a957', '#487a34']); g.fillRect(Math.random() * w, Math.random() * h, 1.5, 2 + Math.random() * 3); } }, [6, 6]),
  asphalt: () => ptex('asphalt', 256, 256, (g, w, h) => { g.fillStyle = '#3b3e43'; g.fillRect(0, 0, w, h); speck(g, w, h, 5000, .18, .1); }, [40, 2]),
  paver: () => ptex('paver', 128, 128, (g, w, h) => { g.fillStyle = '#b9b3a7'; g.fillRect(0, 0, w, h); speck(g, w, h, 500, .06, .06); g.strokeStyle = 'rgba(70,64,54,.35)'; g.lineWidth = 1; for (let i = 0; i <= 4; i++) { g.beginPath(); g.moveTo(0, i * 32); g.lineTo(w, i * 32); g.moveTo(i * 32 + (0), 0); g.lineTo(i * 32, h); g.stroke(); } }, [10, 10]),
  soil: () => ptex('soil', 256, 256, (g, w, h) => { g.fillStyle = '#8b7355'; g.fillRect(0, 0, w, h); for (let i = 0; i < 50; i++) { g.fillStyle = pick(Math.random, ['#7a644a66', '#9a815f55', '#6f5a4255']); g.beginPath(); g.ellipse(Math.random() * w, Math.random() * h, 6 + Math.random() * 26, 4 + Math.random() * 14, Math.random() * 3, 0, 7); g.fill(); } g.strokeStyle = 'rgba(60,45,30,.10)'; g.lineWidth = 2; for (let i = 0; i < 3; i++) { g.beginPath(); const y = Math.random() * h; g.moveTo(0, y); g.bezierCurveTo(w * .3, y + 20, w * .6, y - 20, w, y + 6); g.stroke(); } speck(g, w, h, 2500, .14, .08); }, [3, 3]),
  concrete: () => ptex('concrete', 128, 128, (g, w, h) => { g.fillStyle = '#b3b0a8'; g.fillRect(0, 0, w, h); speck(g, w, h, 900, .1, .08); g.strokeStyle = 'rgba(0,0,0,.08)'; for (let i = 0; i < 4; i++) { g.beginPath(); g.moveTo(0, i * 32 + .5); g.lineTo(w, i * 32 + .5); g.stroke(); } }),
  roof: () => ptex('roof', 128, 128, (g, w, h) => { g.fillStyle = '#7b7d80'; g.fillRect(0, 0, w, h); speck(g, w, h, 1800, .16, .12); }, [3, 3]),
  tile: () => ptex('tile', 128, 128, (g, w, h) => { g.fillStyle = '#b4563b'; g.fillRect(0, 0, w, h); for (let y = 0; y < h; y += 16) { g.fillStyle = 'rgba(0,0,0,.22)'; g.fillRect(0, y, w, 2.5); for (let x = (y / 16 % 2) * 8; x < w; x += 16) { g.fillStyle = `rgba(${Math.random() < .5 ? '255,220,190' : '80,30,10'},${.05 + Math.random() * .12})`; g.fillRect(x, y + 2.5, 15, 13.5); g.fillStyle = 'rgba(0,0,0,.14)'; g.fillRect(x, y, 1.2, 16); } } }, [8, 5]),
  lattice: () => ptex('lattice', 64, 64, (g, w, h) => { g.clearRect(0, 0, w, h); g.strokeStyle = '#ffffff'; g.lineWidth = 7; g.strokeRect(3.5, 3.5, w - 7, h - 7); g.lineWidth = 4.5; g.beginPath(); g.moveTo(4, 4); g.lineTo(w - 4, h - 4); g.moveTo(w - 4, 4); g.lineTo(4, h - 4); g.stroke(); }),
  net: () => ptex('net', 64, 64, (g, w, h) => { g.fillStyle = 'rgba(52,140,96,.74)'; g.fillRect(0, 0, w, h); g.strokeStyle = 'rgba(20,70,48,.55)'; g.lineWidth = 1; for (let i = 0; i <= 8; i++) { g.beginPath(); g.moveTo(i * 8, 0); g.lineTo(i * 8, h); g.moveTo(0, i * 8); g.lineTo(w, i * 8); g.stroke(); } g.fillStyle = 'rgba(255,255,255,.07)'; g.fillRect(0, 0, w, 6); }),
  hoard: () => ptex('hoard', 128, 96, (g, w, h) => { g.fillStyle = '#e9edf0'; g.fillRect(0, 0, w, h); g.fillStyle = '#1f5fae'; g.fillRect(0, h * .32, w, h * .68); g.fillStyle = '#f2b705'; g.fillRect(0, h * .28, w, 5); g.strokeStyle = 'rgba(0,0,0,.14)'; for (let x = 0; x < w; x += 8) { g.beginPath(); g.moveTo(x + .5, 0); g.lineTo(x + .5, h); g.stroke(); } }),
  leaf: () => ptex('leaf', 128, 128, (g, w, h) => { const gr = g.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, '#ffffff'); gr.addColorStop(.45, '#dfe6d6'); gr.addColorStop(1, '#8a9a86'); g.fillStyle = gr; g.fillRect(0, 0, w, h); const Q = rng(77); for (let i = 0; i < 900; i++) { const y = Q() * h; g.fillStyle = Q() < .55 ? `rgba(20,48,16,${.08 + Q() * .16})` : `rgba(250,255,214,${.08 + Q() * .2})`; g.beginPath(); g.ellipse(Q() * w, y, 1.4 + Q() * 2.4, 1 + Q() * 1.5, Q() * 3, 0, 7); g.fill(); } }, [2, 1]),
  water: () => ptex('water', 128, 128, (g, w, h) => { const gr = g.createLinearGradient(0, 0, w, h); gr.addColorStop(0, '#39b6d8'); gr.addColorStop(1, '#1b86b8'); g.fillStyle = gr; g.fillRect(0, 0, w, h); g.strokeStyle = 'rgba(255,255,255,.28)'; g.lineWidth = 1.4; for (let i = 0; i < 26; i++) { const x = Math.random() * w, y = Math.random() * h; g.beginPath(); g.moveTo(x, y); g.quadraticCurveTo(x + 8, y - 5, x + 16, y + 1); g.stroke(); } }),
  court: () => ptex('court', 256, 144, (g, w, h) => { g.fillStyle = '#2f7d6a'; g.fillRect(0, 0, w, h); g.fillStyle = '#c86a44'; g.fillRect(14, 12, w - 28, h - 24); g.strokeStyle = '#fff'; g.lineWidth = 2.5; g.strokeRect(14, 12, w - 28, h - 24); g.beginPath(); g.moveTo(w / 2, 12); g.lineTo(w / 2, h - 12); g.stroke(); g.beginPath(); g.arc(w / 2, h / 2, 18, 0, 7); g.stroke(); g.strokeRect(14, h / 2 - 22, 34, 44); g.strokeRect(w - 48, h / 2 - 22, 34, 44); }),
  heli: () => ptex('heli', 128, 128, (g, w, h) => { g.fillStyle = '#4a4f55'; g.fillRect(0, 0, w, h); g.strokeStyle = '#f4d21f'; g.lineWidth = 6; g.beginPath(); g.arc(64, 64, 52, 0, 7); g.stroke(); g.fillStyle = '#fff'; g.font = '900 72px sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText('H', 64, 68); }),
  flag: () => ptex('flag', 150, 100, (g, w, h) => { g.fillStyle = '#e30a17'; g.fillRect(0, 0, w, h); g.fillStyle = '#fff'; g.beginPath(); g.arc(56, 50, 25, 0, 7); g.fill(); g.fillStyle = '#e30a17'; g.beginPath(); g.arc(62, 50, 20, 0, 7); g.fill(); g.fillStyle = '#fff'; g.beginPath(); for (let i = 0; i < 5; i++) { const a = -Math.PI / 2 + i * 4 * Math.PI / 5 + .32; g.lineTo(88 + Math.cos(a) * 12.5, 50 + Math.sin(a) * 12.5); } g.fill(); }),
  crack: () => ptex('crack', 256, 256, (g, w, h) => { g.clearRect(0, 0, w, h); for (let k = 0; k < 4; k++) { let x = 40 + Math.random() * 170, y = 0; g.strokeStyle = 'rgba(28,20,16,.92)'; g.lineWidth = 3.4 - k * .5; g.beginPath(); g.moveTo(x, y); while (y < h) { x += (Math.random() - .5) * 34; y += 8 + Math.random() * 22; g.lineTo(x, y); if (Math.random() < .25) { g.lineTo(x + (Math.random() - .5) * 50, y + 14); g.moveTo(x, y); } } g.stroke(); } for (let i = 0; i < 9; i++) { g.fillStyle = `rgba(40,30,24,${.12 + Math.random() * .2})`; g.beginPath(); g.ellipse(Math.random() * w, Math.random() * h, 10 + Math.random() * 30, 14 + Math.random() * 40, 0, 0, 7); g.fill(); } }),
  glow: () => ptex('glow', 64, 64, (g, w, h) => { const gr = g.createRadialGradient(32, 32, 0, 32, 32, 32); gr.addColorStop(0, 'rgba(255,255,255,1)'); gr.addColorStop(.25, 'rgba(255,255,255,.55)'); gr.addColorStop(1, 'rgba(255,255,255,0)'); g.fillStyle = gr; g.fillRect(0, 0, w, h); }),
  puff: () => ptex('puff', 64, 64, (g, w, h) => { const gr = g.createRadialGradient(32, 32, 2, 32, 32, 32); gr.addColorStop(0, 'rgba(236,238,240,.85)'); gr.addColorStop(.6, 'rgba(225,228,232,.35)'); gr.addColorStop(1, 'rgba(225,228,232,0)'); g.fillStyle = gr; g.fillRect(0, 0, w, h); }),
  stripe: () => ptex('stripe', 32, 128, (g, w, h) => { for (let i = 0; i < 4; i++) { g.fillStyle = i % 2 ? '#f4f4f2' : '#c9372c'; g.fillRect(0, i * 32, w, 32); } }),
  bricks: () => ptex('bricks', 64, 64, (g, w, h) => { g.fillStyle = '#a5523c'; g.fillRect(0, 0, w, h); g.strokeStyle = 'rgba(235,220,200,.5)'; g.lineWidth = 1; for (let y = 0; y < h; y += 8) { g.beginPath(); g.moveTo(0, y + .5); g.lineTo(w, y + .5); g.stroke(); for (let x = (y / 8 % 2) * 8; x < w; x += 16) { g.beginPath(); g.moveTo(x + .5, y); g.lineTo(x + .5, y + 8); g.stroke(); } } }),
  wood: () => ptex('wood', 64, 64, (g, w, h) => { g.fillStyle = '#b08a5a'; g.fillRect(0, 0, w, h); for (let x = 0; x < w; x += 8) { g.fillStyle = `rgba(${Math.random() < .5 ? '60,35,10' : '255,230,190'},${.06 + Math.random() * .12})`; g.fillRect(x, 0, 8, h); g.fillStyle = 'rgba(0,0,0,.2)'; g.fillRect(x, 0, 1, h); } })
};
const M_ = {
  concrete: () => mat('m-conc', () => new T.MeshStandardMaterial({ map: TX.concrete(), roughness: .95 })),
  conc2: () => col('#8f8c85', .95), steel: () => col('#8c949b', .45, .8), dark: () => col('#2b2e33', .7), white: () => col('#f1f2f0', .7),
  wood: () => mat('m-wood', () => new T.MeshStandardMaterial({ map: TX.wood(), roughness: .85 })),
  glassDark: () => col('#1c2a36', .08, .85), rail: () => col('#a9cfe0', .08, .3, { transparent: true, opacity: .38 }),
  trunk: () => col('#6a4b33', 1), leaf: (i) => mat('m-leaf' + i % 4, () => new T.MeshStandardMaterial({ map: TX.leaf(), color: ['#4a8c42', '#5a9c4b', '#417c3b', '#69a855'][i % 4], roughness: 1 })), pine: () => mat('m-pine', () => new T.MeshStandardMaterial({ map: TX.leaf(), color: '#3b7347', roughness: 1 })),
  roof: () => mat('m-roof', () => new T.MeshStandardMaterial({ map: TX.roof(), roughness: 1 })),
  tile: () => mat('m-tile', () => new T.MeshStandardMaterial({ map: TX.tile(), roughness: .85 })),
  lattice: (u, v, color = '#f2b705') => mat('m-lat' + u + '|' + v + color, () => new T.MeshStandardMaterial({ map: repTex(TX.lattice(), u, v), color, alphaTest: .5, side: T.DoubleSide, roughness: .55, metalness: .25 })),
  net: (u, v) => mat('m-net' + u + '|' + v, () => new T.MeshStandardMaterial({ map: repTex(TX.net(), u, v), transparent: true, side: T.DoubleSide, roughness: 1, depthWrite: false })),
  hoard: () => mat('m-hoard', () => new T.MeshStandardMaterial({ map: TX.hoard(), roughness: .6, metalness: .2 })),
  tex: (name, rough = .9, extra) => mat('m-t-' + name, () => new T.MeshStandardMaterial(Object.assign({ map: TX[name](), roughness: rough }, extra || {})))
};

/* ---------- Cephe dokuları ---------- */
const PAL = {
  apt: [
    { id: 'a1', wall: '#ebe4d4', accent: '#c9b08a', frame: '#f6f6f3', base: '#8b8377' },
    { id: 'a2', wall: '#ece5dc', accent: '#b9654b', frame: '#f4f3f0', base: '#7c6f66' },
    { id: 'a3', wall: '#dde3e7', accent: '#5f819b', frame: '#f0f3f5', base: '#6f7780' },
    { id: 'a4', wall: '#f0e9db', accent: '#86a071', frame: '#f6f6f3', base: '#7f7a6c' },
    { id: 'a5', wall: '#e5d4be', accent: '#a9784d', frame: '#f6f1e8', base: '#7d6a58' },
    { id: 'a6', wall: '#e9e6e1', accent: '#d2a94e', frame: '#f6f6f3', base: '#77736b' }],
  lux: [
    { id: 'l1', wall: '#f2f0ec', accent: '#3f444b', frame: '#2c3035', base: '#4a4640' },
    { id: 'l2', wall: '#e9e3d8', accent: '#8a6a4a', frame: '#3a332c', base: '#5a5046' }],
  eco: [
    { id: 'e1', wall: '#e2dccf', accent: null, frame: '#efefec', base: '#8b867c' },
    { id: 'e2', wall: '#d9d2c6', accent: null, frame: '#efefec', base: '#827c72' }],
  glass: [
    { id: 'g1', g0: '#86b6d4', g1: '#2f6485', sp: '#1f465e', mull: '#d3dfe6' },
    { id: 'g2', g0: '#78bdb4', g1: '#256a6c', sp: '#1a4a4c', mull: '#d5e4e1' },
    { id: 'g3', g0: '#93a6cf', g1: '#3a4a7c', sp: '#28345c', mull: '#d9deea' },
    { id: 'g4', g0: '#c2ac8a', g1: '#6a553c', sp: '#4a3a28', mull: '#e6dccb' }],
  mall: [{ id: 'm1', wall: '#e7e3da', accent: '#c94f3d', frame: '#3a3f45', base: '#6d6962' }, { id: 'm2', wall: '#dfe4e8', accent: '#2f7fbf', frame: '#3a3f45', base: '#666c72' }],
  school: [{ id: 's1', wall: '#f1e3c6', accent: '#c7583f', frame: '#f6f6f3', base: '#8a7a62' }, { id: 's2', wall: '#efe6d2', accent: '#3d7fb3', frame: '#f6f6f3', base: '#84796a' }],
  hosp: [{ id: 'h1', wall: '#f3f5f6', accent: '#2f8fbf', frame: '#dfe6ea', base: '#77808a' }],
  metal: [{ id: 'f1', wall: '#b9c0c6', accent: '#2f6fae', frame: '#6c757d', base: '#6c6f72' }, { id: 'f2', wall: '#c8c4b8', accent: '#c2572f', frame: '#6c757d', base: '#716c62' }, { id: 'f3', wall: '#aab6b0', accent: '#2f8f6a', frame: '#6c757d', base: '#666c66' }],
  villa: [{ id: 'v1', wall: '#f3ecdf', accent: '#8a6a4a', frame: '#5a4636', base: '#9a8f7d' }, { id: 'v2', wall: '#efe9e2', accent: '#55606b', frame: '#3a3f45', base: '#8d8a84' }, { id: 'v3', wall: '#f1e2c9', accent: '#a65f3f', frame: '#f6f1e8', base: '#96856c' }]
};
const balcBay = (c, cols) => cols >= 3 && (c === 0 || c === cols - 1 || (cols >= 7 && (c === 2 || c === cols - 3)));
function drawWin(g, go, ge, x, y, w, h, pal, R, lit, tall) {
  g.fillStyle = 'rgba(0,0,0,.30)'; g.fillRect(x - 2.5, y - 2.5, w + 5, h + 5);
  g.fillStyle = pal.frame; g.fillRect(x - 1.6, y - 1.6, w + 3.2, h + 3.2);
  const gl = g.createLinearGradient(x, y, x + w * .5, y + h); gl.addColorStop(0, '#1e2c38'); gl.addColorStop(.55, '#324a5c'); gl.addColorStop(1, '#55748a'); g.fillStyle = gl; g.fillRect(x, y, w, h);
  g.fillStyle = 'rgba(255,255,255,.10)'; g.beginPath(); g.moveTo(x + w * .15, y); g.lineTo(x + w * .45, y); g.lineTo(x + w * .2, y + h); g.lineTo(x, y + h); g.lineTo(x, y + h * .6); g.fill();
  const k = R();
  if (k < .32) { g.fillStyle = 'rgba(238,231,216,.82)'; const cw = w * (.28 + R() * .22); g.fillRect(R() < .5 ? x : x + w - cw, y, cw, h); }
  else if (k < .46) { g.fillStyle = 'rgba(232,228,220,.85)'; g.fillRect(x, y, w, h * (.25 + R() * .35)); }
  else if (k < .54) { g.fillStyle = 'rgba(200,205,208,.6)'; for (let yy = y; yy < y + h * .7; yy += 3) g.fillRect(x, yy, w, 1.4); }
  g.fillStyle = pal.frame; g.fillRect(x + w / 2 - .9, y, 1.8, h); if (tall) g.fillRect(x, y + h * .3, w, 1.6);
  g.fillStyle = 'rgba(0,0,0,.36)'; g.fillRect(x, y, w, 2.6);
  if (!tall) { g.fillStyle = 'rgba(255,255,255,.55)'; g.fillRect(x - 3.5, y + h + 1.6, w + 7, 2.4); const st = g.createLinearGradient(0, y + h + 4, 0, y + h + 15); st.addColorStop(0, 'rgba(0,0,0,.13)'); st.addColorStop(1, 'rgba(0,0,0,0)'); g.fillStyle = st; g.fillRect(x - 2, y + h + 4, w + 4, 11); }
  go.fillStyle = 'rgb(0,26,175)'; go.fillRect(x, y, w, h);
  if (ge && R() < lit) { const e = ge.createLinearGradient(x, y, x, y + h); const warm = R() < .8; e.addColorStop(0, warm ? '#ffd27a' : '#dfeaff'); e.addColorStop(1, warm ? '#ffb24a' : '#b9cdf5'); ge.fillStyle = e; ge.fillRect(x, y, w, h); ge.fillStyle = 'rgba(0,0,0,.35)'; ge.fillRect(x + w / 2 - .9, y, 1.8, h); if (R() < .4) { ge.fillStyle = 'rgba(0,0,0,.4)'; ge.fillRect(x, y, w * .3, h); } }
}
/* Dükkân vitrini: raf, ürün ve manken karartıları hem gündüz camında hem gece ışığında görünür (rastgelelik ayrı: cephenin kalanı değişmez) */
function drawShop(g, ge, x, y, w, h, n, seed, lit) {
  const pw = w / n, U = ['#c0503f', '#3b7fb5', '#e0a63a', '#4c9a6a', '#8a5aa8', '#d9d2c2'];
  const paint = (c, gece) => {
    const Q = rng(seed); c.save(); c.beginPath(); c.rect(x, y, w, h); c.clip();
    if (gece) { const l = c.createLinearGradient(0, y, 0, y + h); l.addColorStop(0, '#e8b667'); l.addColorStop(.35, '#b98745'); l.addColorStop(1, '#5e4323'); c.fillStyle = l; c.fillRect(x, y, w, h); }
    else { const l = c.createLinearGradient(x, y, x + w * .4, y + h); l.addColorStop(0, '#22303b'); l.addColorStop(1, '#4b6472'); c.fillStyle = l; c.fillRect(x, y, w, h); }
    for (let i = 0; i < n; i++) {
      const px = x + i * pw, t = Q();
      if (t < .62) for (let r = 0; r < 3; r++) { const sy = y + h * (.36 + r * .24); c.fillStyle = gece ? '#3a2816' : '#141c22'; c.fillRect(px + pw * .08, sy, pw * .84, Math.max(1, h * .03)); for (let q = 0; q < 5; q++) { const hh = h * (.07 + Q() * .1); c.globalAlpha = gece ? .8 : .72; c.fillStyle = pick(Q, U); c.fillRect(px + pw * (.11 + q * .162), sy - hh, pw * .12, hh); c.globalAlpha = 1; } }
      else if (t < .86) { c.fillStyle = gece ? '#2f2013' : '#10171c'; const mx = px + pw * (.35 + Q() * .3), u = h * .1; c.beginPath(); c.arc(mx, y + h * .3, u * .62, 0, 7); c.fill(); c.fillStyle = pick(Q, U); c.fillRect(mx - u * .9, y + h * .38, u * 1.8, h * .3); c.fillStyle = gece ? '#2f2013' : '#10171c'; c.fillRect(mx - u * .6, y + h * .68, u * 1.2, h * .24); }
      else { c.fillStyle = gece ? '#f3cf8d' : '#6f8b9a'; c.fillRect(px + pw * .18, y + h * .12, pw * .64, h * .88); c.fillStyle = gece ? '#4a3319' : '#1b252c'; c.fillRect(px + pw * .7, y + h * .5, pw * .06, h * .14); }
    }
    if (!gece) { c.fillStyle = 'rgba(214,234,244,.16)'; c.beginPath(); c.moveTo(x + w * .08, y); c.lineTo(x + w * .3, y); c.lineTo(x + w * .16, y + h); c.lineTo(x - w * .06, y + h); c.fill(); }
    c.fillStyle = gece ? '#000' : '#20262c'; for (let i = 1; i < n; i++) c.fillRect(x + i * pw - 1, y, 2, h); c.fillRect(x, y + h - 2, w, 2);
    c.restore();
  };
  paint(g, false); if (ge && lit > 0) paint(ge, true);
}
const DRAW = {
  apt(g, go, ge, W, H, cols, rows, cw, ch, pal, R, o) {
    g.fillStyle = pal.wall; g.fillRect(0, 0, W, H);
    for (let c = 0; c < cols; c++) if (pal.accent && (o.balc ? balcBay(c, cols) : (cols >= 4 && c === Math.floor(cols / 2)))) { g.fillStyle = pal.accent; g.fillRect(c * cw, 0, cw, H); }
    const gr = g.createLinearGradient(0, 0, 0, H); gr.addColorStop(0, 'rgba(255,255,255,.06)'); gr.addColorStop(1, 'rgba(0,0,0,.10)'); g.fillStyle = gr; g.fillRect(0, 0, W, H);
    speck(g, W, H, W * H / 700);
    for (let r = 0; r < rows; r++) {
      const y0 = H - (r + 1) * ch;
      g.fillStyle = 'rgba(0,0,0,.07)'; g.fillRect(0, y0 + ch - 1.5, W, 1.5);
      if (r === 0 && o.gf === 'shop') {
        let c = 0;
        while (c < cols) {
          const span = Math.min(cols - c, 1 + (R() < .55 ? 1 : 0)), x = c * cw + 3, w = span * cw - 6;
          g.fillStyle = '#20262c'; g.fillRect(x, y0 + ch * .1, w, ch * .9);
          const sg = g.createLinearGradient(x, y0, x + w, y0 + ch); sg.addColorStop(0, '#2b3c4a'); sg.addColorStop(1, '#5a7d93'); g.fillStyle = sg; g.fillRect(x + 2, y0 + ch * .36, w - 4, ch * .58);
          g.fillStyle = pick(R, ['#c0392b', '#1f6fb2', '#2e8b57', '#d68910', '#6c3483', '#17202a', '#b03a2e']); g.fillRect(x, y0 + ch * .1, w, ch * .22);
          g.fillStyle = 'rgba(255,255,255,.85)'; g.fillRect(x + w * .18, y0 + ch * .17, w * .64, ch * .07);
          go.fillStyle = 'rgb(0,24,180)'; go.fillRect(x + 2, y0 + ch * .36, w - 4, ch * .58);
          drawShop(g, ge, x + 2, y0 + ch * .36, w - 4, ch * .58, span * 2, 97 + c * 31 + cols, o.lit); if (ge && o.lit > 0) { ge.fillStyle = 'rgba(255,255,255,.9)'; ge.fillRect(x + w * .18, y0 + ch * .17, w * .64, ch * .07); }
          c += span;
        }
        continue;
      }
      for (let c = 0; c < cols; c++) {
        const x0 = c * cw, b = o.balc && balcBay(c, cols) && r > 0, core = cols >= 5 && cols % 2 === 1 && c === (cols - 1) / 2;
        if (r === 0 && o.gf === 'door' && c === Math.floor(cols / 2)) {
          const w = cw * .56, x = x0 + (cw - w) / 2;
          g.fillStyle = 'rgba(0,0,0,.35)'; g.fillRect(x - 5, y0 + ch * .1, w + 10, ch * .9); g.fillStyle = '#3a2d22'; g.fillRect(x, y0 + ch * .2, w, ch * .8);
          g.fillStyle = '#5d7b8f'; g.fillRect(x + 4, y0 + ch * .26, w / 2 - 6, ch * .6); g.fillRect(x + w / 2 + 2, y0 + ch * .26, w / 2 - 6, ch * .6);
          g.fillStyle = pal.base; g.fillRect(x - 10, y0 + ch * .08, w + 20, ch * .09);
          if (ge && o.lit > 0) { ge.fillStyle = '#ffe2a8'; ge.fillRect(x + 4, y0 + ch * .26, w - 8, ch * .6); }
          continue;
        }
        if (core) { const w = cw * .26, h = ch * .66; drawWin(g, go, ge, x0 + (cw - w) / 2, y0 + ch * .5 - h / 2 - ch * .5 * (r > 0 ? .5 : 0) + ch * .25, w, h, pal, R, o.lit * 1.6, true); continue; }
        const w = b ? cw * .64 : cw * .5, h = b ? ch * .7 : ch * .48;
        drawWin(g, go, ge, x0 + (cw - w) / 2, y0 + (b ? ch * .22 : ch * .24), w, h, pal, R, o.lit, b);
        if (!b && R() < .1) { const ax = x0 + cw * .68, ay = y0 + ch * .78; g.fillStyle = 'rgba(0,0,0,.25)'; g.fillRect(ax - 1, ay - 1, cw * .22 + 2, ch * .13 + 3); g.fillStyle = '#eceeec'; g.fillRect(ax, ay, cw * .22, ch * .13); g.fillStyle = '#9aa0a4'; g.beginPath(); g.arc(ax + cw * .11, ay + ch * .065, ch * .04, 0, 7); g.fill(); }
      }
    }
    if (o.top) { g.fillStyle = 'rgba(255,255,255,.35)'; g.fillRect(0, 0, W, 4); g.fillStyle = 'rgba(0,0,0,.22)'; g.fillRect(0, 4, W, 3); }
    g.fillStyle = pal.base; g.fillRect(0, H - 5, W, 5);
  },
  glass(g, go, ge, W, H, cols, rows, cw, ch, pal, R, o) {
    const gr = g.createLinearGradient(0, 0, W * .25, H); gr.addColorStop(0, pal.g0); gr.addColorStop(1, pal.g1); g.fillStyle = o.px ? pal.g0 : gr; g.fillRect(0, 0, W, H);
    go.fillStyle = 'rgb(0,20,105)'; go.fillRect(0, 0, W, H);
    const pw = cw / 2;
    for (let r = 0; r < rows; r++) {
      const y0 = H - (r + 1) * ch; let run = 0, on = false;
      for (let c = 0; c < cols * 2; c++) {
        const x = c * pw, k = R();
        g.fillStyle = k < .33 ? `rgba(255,255,255,${.03 + R() * .09})` : `rgba(0,10,25,${R() * .14})`; g.fillRect(x, y0, pw, ch);
        if (ge) { if (run <= 0) { on = R() < o.lit * .6; run = 1 + Math.floor(R() * 4); } run--; if (on) { ge.fillStyle = R() < .5 ? '#c9d6f2' : '#f2d29a'; ge.globalAlpha = .3 + R() * .4; ge.fillRect(x + 1, y0 + ch * .24, pw - 2, ch * .74); ge.globalAlpha = 1; } }
      }
      g.fillStyle = pal.sp; g.fillRect(0, y0, W, ch * .2); go.fillStyle = 'rgb(0,70,120)'; go.fillRect(0, y0, W, ch * .2);
      g.fillStyle = 'rgba(255,255,255,.16)'; g.fillRect(0, y0 + ch * .2, W, 1.2);
    }
    g.fillStyle = pal.mull; g.globalAlpha = .75; for (let c = 0; c <= cols * 2; c++) g.fillRect(c * pw - .9, 0, 1.8, H); g.globalAlpha = 1;
    go.fillStyle = 'rgb(0,110,255)'; for (let c = 0; c <= cols * 2; c++) go.fillRect(c * pw - .9, 0, 1.8, H);
    const sh = g.createLinearGradient(0, 0, W, 0); sh.addColorStop(0, 'rgba(255,255,255,.10)'); sh.addColorStop(.5, 'rgba(255,255,255,0)'); sh.addColorStop(1, 'rgba(0,0,0,.12)'); g.fillStyle = sh; if (!o.px) g.fillRect(0, 0, W, H);
    if (o.gf) { const y0 = H - ch; g.fillStyle = '#15202a'; g.fillRect(W / 2 - cw * .8, y0 + ch * .2, cw * 1.6, ch * .8); g.fillStyle = '#7fa6bd'; g.fillRect(W / 2 - cw * .7, y0 + ch * .28, cw * 1.4, ch * .72); if (ge && o.lit > 0) { ge.fillStyle = '#fff0cf'; ge.fillRect(W / 2 - cw * .7, y0 + ch * .28, cw * 1.4, ch * .72); } }
  },
  ribbon(g, go, ge, W, H, cols, rows, cw, ch, pal, R, o) {
    g.fillStyle = pal.wall; g.fillRect(0, 0, W, H);
    const gr = g.createLinearGradient(0, 0, 0, H); gr.addColorStop(0, 'rgba(255,255,255,.05)'); gr.addColorStop(1, 'rgba(0,0,0,.08)'); g.fillStyle = gr; g.fillRect(0, 0, W, H);
    speck(g, W, H, W * H / 900);
    g.strokeStyle = 'rgba(0,0,0,.07)'; g.lineWidth = 1; for (let c = 0; c <= cols; c++) { g.beginPath(); g.moveTo(c * cw + .5, 0); g.lineTo(c * cw + .5, H); g.stroke(); }
    for (let r = 0; r < rows; r++) {
      const y0 = H - (r + 1) * ch, y = y0 + ch * (o.few ? .3 : .26), h = ch * (o.few ? .3 : .44), x1 = cw * .12, x2 = W - cw * .12;
      if (o.few && r % 2 === 0 && r > 0) { g.fillStyle = 'rgba(0,0,0,.05)'; g.fillRect(0, y0, W, ch); continue; }
      g.fillStyle = 'rgba(0,0,0,.28)'; g.fillRect(x1 - 2, y - 2, x2 - x1 + 4, h + 4);
      const gl = g.createLinearGradient(0, y, 0, y + h); gl.addColorStop(0, '#21303d'); gl.addColorStop(1, o.tint || '#58788e'); g.fillStyle = gl; g.fillRect(x1, y, x2 - x1, h);
      go.fillStyle = 'rgb(0,26,175)'; go.fillRect(x1, y, x2 - x1, h);
      const n = cols * 2;
      for (let c = 0; c < n; c++) { const x = x1 + c * (x2 - x1) / n, w = (x2 - x1) / n; if (R() < .3) { g.fillStyle = 'rgba(236,232,222,.7)'; g.fillRect(x + 1, y, w - 2, h * (.2 + R() * .4)); } if (ge && R() < o.lit) { ge.fillStyle = R() < .5 ? '#fff1cf' : '#e6eeff'; ge.fillRect(x + 1, y, w - 2, h); } g.fillStyle = pal.frame; g.fillRect(x - 1, y, 2, h); }
      g.fillStyle = 'rgba(0,0,0,.33)'; g.fillRect(x1, y, x2 - x1, 2.4);
      g.fillStyle = pal.accent; g.fillRect(0, y0 + ch * .84, W, ch * .07);
    }
    if (o.gf) { const y0 = H - ch, w = Math.min(W * .5, cw * 2.2); g.fillStyle = '#1b242c'; g.fillRect(W / 2 - w / 2 - 4, y0 + ch * .12, w + 8, ch * .88); const sg = g.createLinearGradient(0, y0, 0, y0 + ch); sg.addColorStop(0, '#34495a'); sg.addColorStop(1, '#7fa3b9'); g.fillStyle = sg; g.fillRect(W / 2 - w / 2, y0 + ch * .2, w, ch * .8); g.fillStyle = '#1b242c'; g.fillRect(W / 2 - 1, y0 + ch * .2, 2, ch * .8); go.fillStyle = 'rgb(0,24,180)'; go.fillRect(W / 2 - w / 2, y0 + ch * .2, w, ch * .8); if (ge && o.lit > 0) { ge.fillStyle = '#ffeec8'; ge.fillRect(W / 2 - w / 2, y0 + ch * .2, w, ch * .8); } }
    g.fillStyle = pal.accent; g.fillRect(0, 0, W, Math.max(4, ch * .08)); g.fillStyle = pal.base; g.fillRect(0, H - 5, W, 5);
  },
  metal(g, go, ge, W, H, cols, rows, cw, ch, pal, R, o) {
    g.fillStyle = pal.wall; g.fillRect(0, 0, W, H);
    for (let x = 0; x < W; x += 5) { g.fillStyle = 'rgba(255,255,255,.10)'; g.fillRect(x, 0, 1.6, H); g.fillStyle = 'rgba(0,0,0,.12)'; g.fillRect(x + 2.5, 0, 1.4, H); }
    go.fillStyle = 'rgb(0,120,150)'; go.fillRect(0, 0, W, H);
    const gr = g.createLinearGradient(0, 0, 0, H); gr.addColorStop(0, 'rgba(255,255,255,.07)'); gr.addColorStop(1, 'rgba(0,0,0,.14)'); g.fillStyle = gr; g.fillRect(0, 0, W, H);
    g.fillStyle = pal.accent; g.fillRect(0, 0, W, H * .12); g.fillStyle = 'rgba(0,0,0,.25)'; g.fillRect(0, H * .12, W, 2);
    const wy = H * .2, wh = H * .13; g.fillStyle = 'rgba(0,0,0,.3)'; g.fillRect(cw * .3 - 2, wy - 2, W - cw * .6 + 4, wh + 4); g.fillStyle = '#9fc1d6'; g.fillRect(cw * .3, wy, W - cw * .6, wh); go.fillStyle = 'rgb(0,40,120)'; go.fillRect(cw * .3, wy, W - cw * .6, wh);
    g.fillStyle = pal.frame; for (let x = cw * .3; x < W - cw * .3; x += cw / 2) g.fillRect(x, wy, 2, wh);
    if (ge && o.lit > 0) { ge.fillStyle = '#fff3d6'; ge.fillRect(cw * .3, wy, W - cw * .6, wh); }
    if (o.gf) for (let c = 0; c < cols; c++) if (c % 3 === 1) { const x = c * cw + cw * .08, w = cw * .84, y = H * .52; g.fillStyle = 'rgba(0,0,0,.3)'; g.fillRect(x - 2, y - 2, w + 4, H - y + 2); g.fillStyle = '#d9dcde'; g.fillRect(x, y, w, H - y); g.fillStyle = 'rgba(0,0,0,.16)'; for (let yy = y; yy < H; yy += 6) g.fillRect(x, yy, w, 1.4); }
    g.fillStyle = pal.base; g.fillRect(0, H - 8, W, 8);
  }
};
function facade(style, cols, rows, pal, sd, o = {}) {
  cols = Math.max(1, cols | 0); rows = Math.max(1, rows | 0);
  const litQ = Math.round(clamp(o.lit || 0) * 5), key = [style, cols, rows, pal.id, sd, litQ, o.dmg ? 1 : 0, o.gf || '', o.balc ? 1 : 0, o.top ? 1 : 0, o.few ? 1 : 0, o.tint || ''].join('|') + (o.px ? '|px' + o.px : '');
  let m = FAC.get(key); if (m) { FAC.delete(key); FAC.set(key, m); return m; }
  const cw = o.px || Math.max(24, Math.min(92, Math.floor(1024 / cols))), ch = o.px || Math.max(20, Math.min(84, Math.floor(2048 / rows))), W = cols * cw, H = rows * ch;
  const mk = () => { const c = document.createElement('canvas'); c.width = W; c.height = H; return c; };
  const cc = mk(), co = mk(), ce = litQ ? mk() : null, g = cc.getContext('2d'), go = co.getContext('2d'), ge = ce && ce.getContext('2d');
  go.fillStyle = 'rgb(0,235,0)'; go.fillRect(0, 0, W, H); if (ge) { ge.fillStyle = '#000'; ge.fillRect(0, 0, W, H); }
  const R = rng(hash(key));
  DRAW[style](g, go, ge, W, H, cols, rows, cw, ch, pal, R, Object.assign({}, o, { lit: litQ / 5 }));
  if (o.dmg) {
    for (let k = 0; k < 3 + cols / 2; k++) { let x = R() * W, y = R() * H * .3; g.strokeStyle = 'rgba(30,22,18,.85)'; g.lineWidth = 1.6 + R() * 1.6; g.beginPath(); g.moveTo(x, y); for (let i = 0; i < 9; i++) { x += (R() - .5) * cw * .7; y += ch * (.3 + R() * .5); g.lineTo(x, y); } g.stroke(); }
    for (let k = 0; k < cols * rows / 5; k++) { const x = R() * W, y = R() * H; g.fillStyle = `rgba(38,30,26,${.18 + R() * .25})`; g.beginPath(); g.ellipse(x, y, cw * (.2 + R() * .4), ch * (.3 + R() * .6), 0, 0, 7); g.fill(); }
    for (let k = 0; k < cols * rows / 6; k++) { const c = Math.floor(R() * cols), r = Math.floor(R() * rows); g.fillStyle = '#0c0f12'; g.fillRect(c * cw + cw * .26, H - (r + 1) * ch + ch * .26, cw * .48, ch * .44); }
  }
  const tx = (c, srgb) => { const t = new T.CanvasTexture(c); if (srgb) t.colorSpace = T.SRGBColorSpace; t.anisotropy = 8; if (o.px) t.wrapS = t.wrapT = T.RepeatWrapping; return t; };
  const orm = tx(co, false);
  m = new T.MeshStandardMaterial({ map: tx(cc, true), roughnessMap: orm, metalnessMap: orm, roughness: 1, metalness: 1, envMapIntensity: style === 'glass' ? 1.7 : 1.15, vertexColors: !!o.px });
  if (ce) { m.emissiveMap = tx(ce, true); m.emissive = new T.Color('#ffffff'); m.emissiveIntensity = 1.5; }
  FAC.set(key, m);
  if (FAC.size > 70) { const k = FAC.keys().next().value, old = FAC.get(k); FAC.delete(k); for (const t of [old.map, old.roughnessMap, old.emissiveMap]) if (t) t.dispose(); old.dispose(); }
  return m;
}

/* ---------- Toplu çizim (InstancedMesh) ---------- */
const _m = new T.Matrix4(), _q = new T.Quaternion(), _e = new T.Euler(), _p = new T.Vector3(), _s = new T.Vector3(), _up = new T.Vector3(0, 1, 0);
class Batch {
  constructor() { this.map = new Map(); this.par = new T.Matrix4(); }
  at(x = 0, y = 0, z = 0, ry = 0) { _e.set(0, ry, 0); this.par.compose(_p.set(x, y, z), _q.setFromEuler(_e), _s.set(1, 1, 1)); return this; }
  put(geo, material, sx, sy, sz, x, y, z, rx = 0, ry = 0, rz = 0) {
    const k = geo + '|' + material.uuid; let b = this.map.get(k); if (!b) this.map.set(k, b = { geo: GEO[geo], material, arr: [] });
    _e.set(rx, ry, rz); _m.compose(_p.set(x, y, z), _q.setFromEuler(_e), _s.set(sx, sy, sz)); b.arr.push(new T.Matrix4().multiplyMatrices(this.par, _m));
  }
  box(material, w, h, d, x, y, z, ry = 0) { this.put('box', material, w, h, d, x, y + h / 2, z, 0, ry, 0); }
  cyl(material, r, h, x, y, z) { this.put('cyl', material, r * 2, h, r * 2, x, y + h / 2, z); }
  rod(material, a, b, r) { const d = _s.set(b[0] - a[0], b[1] - a[1], b[2] - a[2]), len = d.length(); _q.setFromUnitVectors(_up, d.normalize()); const k = 'cyl|' + material.uuid; let bb = this.map.get(k); if (!bb) this.map.set(k, bb = { geo: GEO.cyl, material, arr: [] }); _m.compose(_p.set((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2), _q, new T.Vector3(r * 2, len, r * 2)); bb.arr.push(new T.Matrix4().multiplyMatrices(this.par, _m)); }
  flush(group) {
    for (const b of this.map.values()) { const im = new T.InstancedMesh(b.geo, b.material, b.arr.length); b.arr.forEach((mm, i) => im.setMatrixAt(i, mm)); im.castShadow = !b.material.transparent; im.receiveShadow = true; group.add(im); }
    this.map.clear(); this.par.identity();
  }
}
function mesh(parent, geo, material, sx, sy, sz, x, y, z, cast = true) { const m = new T.Mesh(GEO[geo], material); m.scale.set(sx, sy, sz); m.position.set(x, y, z); m.castShadow = cast; m.receiveShadow = true; parent.add(m); return m; }

/* ---------- Küçük nesneler ---------- */
function tree(B, R, x, z, s = 1, pine = false) {
  const h = (pine ? 5.5 : 3.2 + R() * 1.6) * s;
  B.cyl(M_.trunk(), .16 * s, h * (pine ? .3 : .55), x, 0, z);
  if (pine) { const dn = R() * 6; for (const [k, y, q] of [[2.8, .36, .4], [2.3, .54, .36], [1.75, .72, .32], [1.1, .88, .26]]) B.put('cone', M_.pine(), k * s, h * q, k * s, x, h * y, z, 0, dn + y * 9, 0); return; }
  const lm = M_.leaf(Math.floor(R() * 4)), r = (2.4 + R() * 1.2) * s;
  B.put('crown' + Math.floor(R() * 3), lm, r, r * .9, r, x, h * .55 + r * .32, z, 0, R() * 6, 0);
  const c2 = Math.floor(R() * 3), l2 = M_.leaf(Math.floor(R() * 4)), a2 = R() * 6;
  B.put('crown' + c2, l2, r * .72, r * .68, r * .72, x + r * .26, h * .55 + r * .6, z + r * .12, 0, a2, 0);
  B.put('crown' + (c2 + 1) % 3, lm, r * .62, r * .54, r * .62, x - r * .34, h * .55 + r * .3, z + r * .2, 0, a2 + 2, 0);
}
const CARS = ['#c0392b', '#f4f4f2', '#1c2833', '#5d6d7e', '#2471a3', '#d5d8dc', '#7d3c98', '#196f3d', '#e0a526'];
function car(B, R, x, z, ry, color) {
  B.at(x, 0, z, ry); const c = col(color || pick(R, CARS), .32, .55), blk = M_.dark();
  B.box(c, 4.3, .5, 1.8, 0, .32, 0); B.box(c, 1.25, .16, 1.74, 1.45, .8, 0); B.box(c, .9, .2, 1.74, -1.68, .8, 0);
  B.put('box', M_.glassDark(), .9, .5, 1.6, .62, 1.08, 0, 0, 0, -.5); B.put('box', M_.glassDark(), .8, .5, 1.6, -1.12, 1.08, 0, 0, 0, .55);
  B.box(M_.glassDark(), 1.5, .46, 1.66, -.25, .86, 0); B.box(c, 1.55, .07, 1.6, -.25, 1.32, 0);
  for (const [wx, wz] of [[1.35, .84], [1.35, -.84], [-1.35, .84], [-1.35, -.84]]) { B.put('cyl', blk, .66, .2, .66, wx, .33, wz, Math.PI / 2, 0, 0); B.put('cyl', M_.steel(), .36, .22, .36, wx, .33, wz, Math.PI / 2, 0, 0); }
  B.box(blk, 4.34, .14, 1.84, 0, .26, 0);
  B.box(col('#fff6d6', .4, 0, { emissive: '#fff2c0', emissiveIntensity: .6 }), .06, .14, 1.36, 2.16, .62, 0); B.box(col('#9b1c1c', .4, 0, { emissive: '#ff2a2a', emissiveIntensity: .5 }), .06, .12, 1.36, -2.16, .64, 0);
  B.at();
}
function truck(B, R, x, z, ry, kind = 'box', color = '#e8e8e6') {
  B.at(x, 0, z, ry); const cab = col(pick(R, ['#c0392b', '#f4f4f2', '#1f6fb2', '#e0a526']), .4, .4);
  B.box(M_.dark(), 7.4, .3, 2.1, 0, .55, 0); B.box(cab, 1.9, 2, 2.3, 2.9, .7, 0); B.box(M_.glassDark(), .08, .8, 1.9, 3.86, 1.7, 0);
  if (kind === 'box') B.box(col(color, .6, .2), 5.2, 2.5, 2.4, -.9, .85, 0);
  else if (kind === 'dump') { B.put('box', col('#d98a1f', .6, .3), 5, 1.4, 2.4, -.9, 1.7, 0, 0, 0, -.05); B.put('box', col('#7a644a', 1), 4.4, .7, 2, -.9, 2.5, 0); }
  else { B.put('cyl', col('#eceeec', .5, .2), 2.3, 4, 2.3, -.9, 2.1, 0, 0, 0, Math.PI / 2 - .22); B.put('cyl', col('#c0392b', .5, .2), 2.34, .5, 2.34, -.9, 2.1, 0, 0, 0, Math.PI / 2 - .22); }
  for (const wx of [2.7, -1.4, -2.6]) for (const wz of [1.05, -1.05]) B.put('cyl', M_.dark(), .95, .32, .95, wx, .48, wz, Math.PI / 2, 0, 0);
  B.at();
}
function person(B, R, x, y, z, vest = true) {
  const ry = R() * 6; B.at(x, y, z, ry);
  const pan = col(pick(R, ['#2c3e50', '#34495e', '#1b2631']), 1), ust = col(vest ? pick(R, ['#f39c12', '#e9d21f', '#e67e22']) : pick(R, ['#c0392b', '#2e86c1', '#f4f4f2', '#27ae60']), .9), ten = col('#e0b48f', 1);
  for (const q of [-1, 1]) { B.put('box', pan, .14, .8, .17, q * .09, .42, q * .07, q * -.13, 0, 0); B.box(M_.dark(), .15, .08, .27, q * .09, 0, q * .12); B.put('cyl', ust, .12, .5, .12, q * .25, 1.13, q * -.05, q * .22, 0, q * .12); B.put('sph', ten, .11, .12, .11, q * .28, .86, q * -.1); }
  B.box(ust, .36, .5, .22, 0, .8, 0); B.put('sph', ust, .46, .22, .24, 0, 1.31, 0); B.cyl(ten, .055, .12, 0, 1.36, 0);
  B.put('sph', ten, .24, .27, .25, 0, 1.58, 0);
  if (vest) B.put('sph', col(pick(R, ['#f4d21f', '#f4f4f2', '#e67e22']), .5), .3, .2, .3, 0, 1.68, 0); else B.put('sph', col(['#2b1d14', '#4a3020', '#1a1a1e', '#7a5230'][Math.floor(Math.abs(x * 7 + z * 3)) % 4], 1), .27, .2, .28, 0, 1.66, -.02);
  B.at();
}
function lamp(S, x, z, ry) {
  const B = S.B; B.at(x, 0, z, ry); B.cyl(col('#4a4f55', .5, .7), .07, 6.4, 0, 0, 0); B.box(col('#4a4f55', .5, .7), 1.5, .08, .1, .7, 6.36, 0);
  const on = S.L.night > .3; B.box(col(on ? '#fff3cf' : '#d9dde0', .3, 0, on ? { emissive: '#ffe9b0', emissiveIntensity: 3 } : null), .5, .09, .22, 1.3, 6.28, 0); B.at();
  if (on) { const c = Math.cos(ry), s = Math.sin(ry), lx = x + 1.3 * c, lz = z - 1.3 * s; S.glows.push([lx, 6.2, lz, 3.2, '#ffe3a0', .9]); S.pools.push([lx, lz, 13, '#ffd98a', .5 * S.L.night]); }
}
function signTex(text, bg, fg) { return ptex('sign' + text + bg, 256, 64, (g, w, h) => { g.fillStyle = bg; g.fillRect(0, 0, w, h); g.fillStyle = fg; g.font = '900 44px sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle'; { const tw = g.measureText(text).width; if (tw > 232) g.font = `900 ${Math.floor(44 * 232 / tw)}px sans-serif`; } g.fillText(text, w / 2, h / 2 + 3); }); }
function sign(S, text, w, h, x, y, z, ry = 0, bg = '#c0392b', fg = '#fff') {
  const lit = S.L.night > .3, m = mat('sg' + text + bg + (lit ? 1 : 0), () => new T.MeshStandardMaterial(Object.assign({ map: signTex(text, bg, fg), roughness: .5 }, lit ? { emissiveMap: signTex(text, bg, fg), emissive: new T.Color('#fff'), emissiveIntensity: 1.6 } : {})));
  const p = mesh(S.g, 'box', [col(bg, .6), col(bg, .6), col(bg, .6), col(bg, .6), m, m], w, h, .25, x, y, z); p.rotation.y = ry; return p;
}
function hedge(B, x1, z1, x2, z2) { const dx = x2 - x1, dz = z2 - z1, len = Math.hypot(dx, dz); B.put('box', mat('m-cit', () => new T.MeshStandardMaterial({ map: repTex(TX.leaf(), 9, 1), color: '#4a8240', roughness: 1 })), len, .9, .7, (x1 + x2) / 2, .45, (z1 + z2) / 2, 0, -Math.atan2(dz, dx), 0); }

/* ---------- Bina gövdesi ---------- */
function addBlock(S, b) {
  const B = S.B, fh = b.fh, n = b.floors, y0 = b.y0 || 0, w = b.w, d = b.d, x = b.x || 0, z = b.z || 0, pal = b.pal;
  const builtF = S.done ? n : clamp(S.built) * n, finF = S.done ? n : Math.min(clamp(S.fin) * n, builtF);
  const nf = S.done ? n : Math.floor(finF + 1e-6), nb = S.done ? n : Math.max(nf, Math.floor(builtF + 1e-6));
  const hf = nf * fh, colsF = Math.max(1, Math.round(w / 3.3)), colsS = Math.max(1, Math.round(d / 3.3)), full = nf === n;
  const topM = M_.roof();
  if (nf > 0) {
    const o = { lit: S.sk && S.sk.lit ? Math.max(S.sk.lit * .9, S.L.lit) : S.L.lit * (b.litK || 1), dmg: S.dmg, gf: b.gf, balc: b.balc, top: full, few: b.few, tint: b.tint };
    const mf = facade(b.style, colsF, nf, pal, S.sd, o), ms = facade(b.style, colsS, nf, pal, S.sd + 1, Object.assign({}, o, { gf: b.gf === 'door' ? null : b.gf, balc: false }));
    const body = mesh(S.g, 'box', [ms, ms, topM, topM, mf, mf], w, hf, d, x, y0 + hf / 2, z);
    body.userData.main = true;
    if (!y0) B.box(col(pal.base || '#77736b', .9), w + .24, .55, d + .24, x, 0, z);
    if (b.balc && colsF >= 3) {
      const bw = w / colsF, slab = col('#d9d5cc', .9), solid = S.q === 'ekonomik', rail = solid ? col(pal.wall || '#d9d5cc', .9) : M_.rail();
      for (let r = 1; r < nf; r++) for (let c = 0; c < colsF; c++) if (balcBay(c, colsF)) for (const sgn of [1, -1]) {
        const cx = x - w / 2 + (c + .5) * bw, cz = z + sgn * (d / 2 + .6), y = y0 + r * fh;
        B.box(slab, bw * .88, .14, 1.2, cx, y - .07, cz);
        B.box(rail, bw * .88, .95, .06, cx, y + .07, cz + sgn * .57); B.box(rail, .06, .95, 1.14, cx - bw * .44 + .03, y + .07, cz); B.box(rail, .06, .95, 1.14, cx + bw * .44 - .03, y + .07, cz);
        if (!solid) B.box(M_.steel(), bw * .88, .05, .07, cx, y + 1.02, cz + sgn * .57);
      }
    }
    if (b.gf === 'shop' && nf >= 1) for (let c = 0; c < colsF; c++) if (c % 2 === 0) B.put('box', col(pick(S.R, ['#b03a2e', '#1f618d', '#1e8449', '#b9770e', '#5b2c6f']), .9), w / colsF * .9, .08, 1.3, x - w / 2 + (c + .5) * w / colsF, y0 + fh * .8, z + d / 2 + .6, .32, 0, 0);
    if (S.dmg) for (const [sx, rot, ww] of [[0, 0, w], [1, Math.PI / 2, d]]) { const cm = mat('crackm', () => new T.MeshStandardMaterial({ map: TX.crack(), transparent: true, roughness: 1, depthWrite: false })); const pl = new T.Mesh(new T.PlaneGeometry(1, 1), cm); pl.scale.set(Math.min(ww * .5, 9), Math.min(hf * .8, 22), 1); pl.position.set(sx ? x + w / 2 + .04 : x - w * .12, y0 + hf * .5, sx ? z + d * .1 : z + d / 2 + .04); pl.rotation.y = rot; S.g.add(pl); }
  }
  if (nf > 0 && !S.bare) blockDetail(S, b, nf, full);
  // Kaba inşaat: döşeme, kolon, çekirdek
  if (nb > nf || (!S.done && builtF > 0 && nb < n)) {
    const conc = M_.concrete(), nx = Math.max(2, Math.round(w / 5.5) + 1), nz = Math.max(2, Math.round(d / 5.5) + 1);
    const cols = (f, hgt, rebar) => { for (let i = 0; i < nx; i++) for (let j = 0; j < nz; j++) { const cx = x - w / 2 + .5 + i * (w - 1) / (nx - 1), cz = z - d / 2 + .5 + j * (d - 1) / (nz - 1); B.box(conc, .46, hgt, .46, cx, y0 + f * fh, cz); if (rebar) B.box(col('#5a3d2b', .8, .4), .1, 1.1, .1, cx, y0 + f * fh + hgt, cz); } };
    if (nf === 0) B.box(conc, w + .8, .32, d + .8, x, y0 - .02, z);
    for (let f = nf; f < nb; f++) { cols(f, fh - .26, false); B.box(conc, w, .26, d, x, y0 + (f + 1) * fh - .26, z); B.box(M_.conc2(), Math.min(3.4, w * .3), fh - .26, Math.min(3, d * .3), x, y0 + f * fh, z - d * .12); }
    if (nb < n) { const fr = clamp(builtF - nb, .15, 1); cols(nb, (fh - .26) * fr, true); if (fr > .7) B.box(M_.wood(), w * .96, .1, d * .96, x, y0 + (nb + 1) * fh - .34, z); }
    // İskele ve güvenlik filesi
    const ya = y0 + nf * fh, hs = (nb - nf) * fh + 1.2;
    if (nb - nf >= 1 && hs > 2) {
      const st = M_.steel();
      for (const [face, len, px, pz, ry] of [['f', w, x, z + d / 2 + .9, 0], ['s', d, x + w / 2 + .9, z, Math.PI / 2]]) {
        B.at(px, ya, pz, ry);
        for (let i = 0; i <= Math.ceil(len / 2.4); i++) B.cyl(st, .045, hs, -len / 2 + i * len / Math.ceil(len / 2.4), 0, 0);
        for (let yy = 1.9; yy < hs; yy += 2) { B.box(st, len, .06, .06, 0, yy, 0); B.box(M_.wood(), len, .05, .7, 0, yy - .1, -.4); }
        B.at();
        if (face === 's') { const net = new T.Mesh(new T.PlaneGeometry(1, 1), M_.net(Math.max(1, Math.round(len / 2)), Math.max(1, Math.round(hs / 2)))); net.scale.set(len, hs, 1); net.position.set(px + .08, ya + hs / 2, pz); net.rotation.y = ry; S.g.add(net); }
      }
    }
    if (y0 + nb * fh > (S.topY || 0)) { S.topY = y0 + nb * fh; S.topV = b; }
  }
  // Çatı
  if (full && nf > 0) {
    const yr = y0 + hf, wall = col(pal.wall || pal.sp || '#39424b', .9);
    if (b.roof === 'gable') { const hr = Math.min(d * .34, 4.2); const p = mesh(S.g, 'prism', M_.tile(), w + 1.1, hr, d + 1.1, x, yr, z); p.userData.roof = 1; B.box(col('#9a8f84', .9), .9, 1.6, .9, x + w * .25, yr + hr * .45, z - d * .15); }
    else if (b.roof === 'hip') { const hr = Math.min(Math.min(w, d) * .3, 4); const p = mesh(S.g, 'pyr', M_.tile(), (w + 1.2) * 1.414, hr, (d + 1.2) * 1.414, x, yr + hr / 2, z); p.rotation.y = Math.PI / 4; }
    else if (b.roof === 'saw') { const nT = Math.max(2, Math.round(w / 7)), tw = w / nT, sm = col('#8d979f', .5, .6); for (let i = 0; i < nT; i++) { mesh(S.g, 'saw', sm, tw, 2.4, d, x - w / 2 + (i + .5) * tw, yr, z); B.box(col('#a9d2e8', .1, .4, { emissive: '#bfe3f7', emissiveIntensity: S.L.night > .3 ? 1.2 : 0 }), .08, 1.7, d - 1.4, x - w / 2 + i * tw - .02, yr + .4, z); } }
    else {
      const t = .25, ph = b.parapet ?? .9;
      B.box(wall, w, ph, t, x, yr, z + d / 2 - t / 2); B.box(wall, w, ph, t, x, yr, z - d / 2 + t / 2); B.box(wall, t, ph, d, x + w / 2 - t / 2, yr, z); B.box(wall, t, ph, d, x - w / 2 + t / 2, yr, z);
      if (!b.noStuff) {
        B.box(wall, Math.min(3.6, w * .3), 2.7, Math.min(3.2, d * .3), x + w * .18, yr, z - d * .15); B.box(M_.roof(), Math.min(4, w * .34), .14, Math.min(3.6, d * .34), x + w * .18, yr + 2.7, z - d * .15);
        if (b.style === 'apt') { const k = clamp(Math.round(w * d / 55), 2, 7); for (let i = 0; i < k; i++) { const sx = x - w * .38 + (i % 4) * 2.3, sz = z + d * .22 - Math.floor(i / 4) * 3; B.put('box', col('#1d2f55', .15, .6), 1.1, .06, 1.9, sx, yr + .75, sz, -.6, 0, 0); B.put('cyl', col('#dfe3e6', .3, .7), .56, 1.3, .56, sx, yr + 1.5, sz - .85, 0, 0, Math.PI / 2); B.box(M_.steel(), .05, 1.1, .05, sx - .45, yr, sz - .7); B.box(M_.steel(), .05, 1.1, .05, sx + .45, yr, sz - .7); } }
        else for (let i = 0; i < 3; i++) B.box(col('#d9dcde', .6, .3), 1.6, 1.1, 1.2, x - w * .3 + i * 2.6, yr, z + d * .2);
        if (S.q === 'luks') { B.box(M_.wood(), w * .32, .12, d * .34, x - w * .26, yr + .02, z - d * .2); tree(B, S.R, x - w * .34, z - d * .28, .45); tree(B, S.R, x - w * .18, z - d * .12, .4); for (const [ax, az] of [[-.4, -.34], [-.12, -.34], [-.4, -.06], [-.12, -.06]]) B.box(M_.dark(), .12, 2.3, .12, x + w * ax, yr, z + d * az); B.box(M_.wood(), w * .32, .1, d * .32, x - w * .26, yr + 2.3, z - d * .2); }
      }
    }
  }
}

/* ---------- 3.1: yakın plan mimari detaylar (kat silmesi, denizlik, giriş, güneş kırıcı, çatı). Kendi rastgeleliğini kullanır; yerleşimi değiştirmez ---------- */
function blockDetail(S, b, nf, full) {
  const B = S.B, R = rng(hash('detay' + S.sd + '|' + (b.x || 0) + '|' + (b.z || 0) + '|' + b.floors)), fh = b.fh, w = b.w, d = b.d, x = b.x || 0, z = b.z || 0, y0 = b.y0 || 0, pal = b.pal;
  const cF = Math.max(1, Math.round(w / 3.3)), cS = Math.max(1, Math.round(d / 3.3)), hf = nf * fh, nt = S.L.night > .3, lux = S.q === 'luks', eco = S.q === 'ekonomik';
  const fr = col(pal.frame || pal.mull || '#f0f0ec', .7), stone = col(pal.base || pal.sp || '#77736b', .85), lamp = col(nt ? '#ffe6b0' : '#f3efe4', .4, 0, nt ? { emissive: '#ffd58a', emissiveIntensity: 1.6 } : null);
  // yüz: 0 ön, 1 arka, 2 sağ, 3 sol. u: yüz boyunca (dokudaki sütun yönü), o: dışa çıkıntı
  const face = (f, m, ww, hh, dd, u, y, o) => { if (f === 0) B.box(m, ww, hh, dd, x + u, y, z + d / 2 + o); else if (f === 1) B.box(m, ww, hh, dd, x - u, y, z - d / 2 - o); else if (f === 2) B.box(m, dd, hh, ww, x + w / 2 + o, y, z - u); else B.box(m, dd, hh, ww, x - w / 2 - o, y, z + u); };
  const lip = (m, hh, o, y) => B.box(m, w + o * 2, hh, d + o * 2, x, y, z);
  if (b.style === 'apt') {
    const step = nf > 10 ? 2 : 1;
    for (let k = 1; k < nf; k++) if (k === 1 || !eco) lip(k === 1 ? stone : fr, k === 1 ? .22 : .1, k === 1 ? .14 : .07, y0 + k * fh - .06);
    for (let f = 0; f < 4; f++) {
      const n = f < 2 ? cF : cS, cw = (f < 2 ? w : d) / n;
      for (let k = 0; k < nf; k++) for (let c = 0; c < n; c++) {
        const dr = k === 0 && b.gf === 'door' && f < 2 && c === Math.floor(n / 2);
        if ((k === 0 && b.gf === 'shop') || dr || (n >= 5 && n % 2 === 1 && c === (n - 1) / 2) || (k > 0 && b.balc && f < 2 && balcBay(c, n)) || (S.dmg && R() < .35)) continue;
        const u = -(f < 2 ? w : d) / 2 + (c + .5) * cw, y = y0 + k * fh;
        face(f, fr, cw * .62, .1, .26, u, y + fh * .245, .1);
        if (!eco) face(f, fr, cw * .6, .12, .16, u, y + fh * .765, .06);
        if (lux) for (const q of [-1, 1]) face(f, fr, .1, fh * .52, .14, u + q * cw * .28, y + fh * .25, .05);
        if (k > 0 && f > 0 && !lux && k % step === 0 && R() < .16) { face(f, M_.white(), .85, .58, .34, u + cw * .12, y + fh * .02, .2); face(f, M_.dark(), .4, .4, .05, u + cw * .12, y + fh * .05, .38); }
        else if (k > 0 && !eco && R() < .13) { face(f, M_.wood(), cw * .5, .2, .24, u, y + fh * .28, .2); face(f, col(pick(R, ['#c8486a', '#d9803a', '#4f8f43', '#8a5bb0']), 1), cw * .46, .18, .22, u, y + fh * .34, .2); }
      }
    }
    if (b.balc && cF >= 3) for (let k = 1; k < nf; k++) for (let c = 0; c < cF; c++) if (balcBay(c, cF)) for (const f of [0, 1]) {
      const cw = w / cF, u = -w / 2 + (c + .5) * cw, y = y0 + k * fh, t = R();
      if (t < .34) { face(f, M_.wood(), .55, .4, .4, u - cw * .22, y + .07, .75); face(f, M_.leaf(k + c), .5, .5, .42, u - cw * .22, y + .45, .75); }
      else if (t < .55) { face(f, M_.wood(), .7, .06, .5, u + cw * .1, y + .62, .7); face(f, M_.dark(), .08, .55, .08, u + cw * .1, y + .07, .7); }
      else if (t < .72 && !lux) face(f, col(pick(R, ['#d8cfb8', '#b7c4cf', '#c98f6a']), 1), cw * .84, .5, .07, u, y + fh - .62, 1.12);
    }
    for (const q of [1, -1]) B.cyl(col('#9aa1a6', .5, .5), .07, hf, x + q * (w / 2 - .22), y0, z - d / 2 - .1);
  } else if (b.style === 'glass') {
    const m = col(pal.mull, .35, .7), tall = y0 > 0, fs = nf > 18 ? 2 : 1;
    for (let k = fs; k < nf; k += fs) lip(m, .12, .12, y0 + k * fh - .06);
    for (let f = 0; f < 4; f++) { const n = f < 2 ? cF : cS, L = f < 2 ? w : d; for (let c = 0; c <= n; c++) face(f, m, .13, hf, tall ? .34 : .22, -L / 2 + c * L / n, y0, .1); }
  } else if (b.style === 'ribbon') {
    const m = col(pal.frame, .5, .4), ac = col(pal.accent, .6, .2);
    for (let k = 0; k < nf; k++) { if (b.few && k % 2 === 0 && k > 0) continue; const y = y0 + k * fh; if (!(k === 0 && b.gf)) { lip(m, .09, .1, y + fh * (b.few ? .39 : .29)); lip(k % 2 ? m : ac, .1, .42, y + fh * (b.few ? .72 : .76)); } }
  } else if (b.style === 'metal') {
    const m = col(pal.frame, .5, .5), ac = col(pal.accent, .6, .3);
    for (let f = 0; f < 4; f++) { const n = Math.round((f < 2 ? w : d) / 6.6), L = f < 2 ? w : d; for (let c = 0; c <= n; c++) face(f, m, .28, hf, .24, -L / 2 + c * L / n, y0, .1); }
    lip(ac, .3, .2, y0 + hf * .86);
    for (let c = 0; c < cF; c++) if (c % 3 === 1) { const u = -w / 2 + (c + .5) * w / cF; face(0, ac, 3.6, .16, 1.7, u, y0 + hf * .5, .9); face(0, stone, 3.4, 1, 1.2, u, y0, .7); for (const q of [-1.3, 1.3]) face(0, M_.dark(), .3, .7, .2, u + q, y0 + .25, 1.4); }
  }
  // Giriş: saçak, kapı kasası, basamak, aydınlatma, saksı
  if (b.gf === 'door' && !y0 && b.style !== 'metal') {
    const g = b.style !== 'apt', u = g ? 0 : -w / 2 + (Math.floor(cF / 2) + .5) * w / cF, ww = g ? Math.min(6, w * .4) : 2.9, hh = fh * (g ? .86 : .84), al = col('#3b4249', .4, .6);
    face(0, al, ww + .8, .18, 1.9, u, y0 + hh, .95); face(0, lamp, ww * .5, .05, .5, u, y0 + hh - .05, 1);
    for (const q of [-1, 1]) { face(0, al, .16, hh, .3, u + q * ww / 2, y0, .15); face(0, al, .1, hh, .1, u + q * (ww / 2 + .2), y0, 1.75); face(0, stone, .75, .6, .75, u + q * (ww / 2 + .95), y0, 1.1); face(0, M_.leaf(q + 1), .62, .8, .62, u + q * (ww / 2 + .95), y0 + .6, 1.1); }
    face(0, stone, ww + .6, .16, 1.9, u, y0, .95); face(0, stone, ww + 1.2, .08, 2.5, u, y0, 1.25);
  }
  // Dükkan: çıkma tabela, vitrin eşiği, kaldırım saksısı
  if (b.gf === 'shop') {
    face(0, stone, w, .3, .22, 0, y0, .1);
    for (let c = 0; c < cF; c++) { const u = -w / 2 + (c + .5) * w / cF; if (c % 2) face(0, col(pick(R, ['#c0392b', '#1f6fb2', '#2e8b57', '#d68910']), .5, 0, nt ? { emissive: '#ffb070', emissiveIntensity: .5 } : null), .09, .7, .8, u + w / cF * .42, y0 + fh * .72, .5); if (R() < .4) { face(0, stone, .6, .5, .6, u, y0, 1.7); face(0, M_.leaf(c), .55, .7, .55, u, y0 + .5, 1.7); } }
  }
  // Çatı: harpuşta, havalandırma, taç
  if (full && !['gable', 'hip', 'saw'].includes(b.roof)) {
    const yr = y0 + hf, ph = b.parapet ?? .9, cp = col(pal.frame || pal.mull || '#e6e6e2', .5, .2);
    for (const q of [1, -1]) { B.box(cp, w + .3, .1, .48, x, yr + ph, z + q * (d / 2 - .1)); B.box(cp, .48, .1, d + .3, x + q * (w / 2 - .1), yr + ph, z); }
    for (let i = 0; i < 4; i++) { const vx = x + w * (-.3 + i * .17), vz = z + d * (i % 2 ? .34 : -.36); B.cyl(M_.steel(), .16, .9, vx, yr, vz); B.cyl(M_.dark(), .26, .14, vx, yr + .9, vz); }
    if (b.style === 'glass' && y0 > 0) { const m = col(pal.mull, .35, .7); for (let f = 0; f < 4; f++) { const L = f < 2 ? w : d, n = Math.round(L / 1.5); for (let c = 0; c <= n; c++) face(f, m, .12, 2.6, .3, -L / 2 + c * L / n, yr, -.1); } lip(m, .02, -.05, yr); for (const q of [1, -1]) { B.box(m, w + .4, .16, .34, x, yr + 2.6, z + q * (d / 2 - .05)); B.box(m, .34, .16, d + .4, x + q * (w / 2 - .05), yr + 2.6, z); } for (let i = 0; i < 3; i++) { B.box(col('#d9dcde', .6, .3), 2, 1.5, 1.8, x - w * .32, yr, z - d * .3 + i * 2.6); B.cyl(M_.dark(), .7, .1, x - w * .32, yr + 1.5, z - d * .3 + i * 2.6); } }
    else if (b.style === 'ribbon') for (let i = 0; i < 3; i++) { B.box(col('#c7ccd0', .5, .5), 5, .6, .7, x - w * .22 + i * 5.6, yr + .3, z + d * .1); B.box(M_.white(), 1.6, 1, 1.3, x - w * .22 + i * 5.6, yr, z + d * .22); }
  } else if (full && b.style === 'apt') { const gt = col('#8b5a3c', .6, .3); for (const q of [1, -1]) { B.box(gt, w + 1.2, .16, .18, x, y0 + hf - .02, z + q * (d / 2 + .55)); if (b.roof === 'hip') B.box(gt, .18, .16, d + 1.2, x + q * (w / 2 + .55), y0 + hf - .02, z); } }
}

/* ---------- 3.0: elmasla alınan bina görünümleri (yalnız teslim edilmiş bina) ---------- */
const SKIN = {
  mermer: { pal: { id: 'kM', wall: '#f8f6f1', accent: '#c99a3c', frame: '#ffffff', base: '#cfc8ba' }, glass: { id: 'kMg', g0: '#e3edf1', g1: '#93adbb', sp: '#f3f0ea', mull: '#c99a3c' }, edge: ['#c99a3c'] },
  granit: { pal: { id: 'kG', wall: '#2f3237', accent: '#b0783a', frame: '#141619', base: '#1b1d20' }, glass: { id: 'kGg', g0: '#5f6b78', g1: '#171c22', sp: '#101316', mull: '#b0783a' }, edge: ['#b0783a'] },
  altin: { pal: { id: 'kA', wall: '#e3b84a', accent: '#8a5a12', frame: '#fff0b8', base: '#7a5a1c' }, glass: { id: 'kAg', g0: '#ffe9a0', g1: '#b27c18', sp: '#8f6412', mull: '#ffe7a0' }, edge: ['#ffd24a'], shine: .45 },
  isik: { lit: 1, edge: ['#ffc46b'], shine: 1 },
  neon: { pal: { id: 'kN', wall: '#262238', accent: '#7a3df0', frame: '#120f1f', base: '#171326' }, glass: { id: 'kNg', g0: '#4c4a7a', g1: '#17152c', sp: '#100e20', mull: '#8d5bff' }, lit: .8, edge: ['#b14bff', '#22e3e0'], shine: 1.2, rings: 1 },
  yesil: { green: 1, edge: [] }
};
function skinDeco(S, b, sk) {
  const B = S.B, x = b.x || 0, z = b.z || 0, y0 = b.y0 || 0, hf = b.floors * b.fh, w = b.w, d = b.d, nt = S.L.night > .3;
  const em = (h) => (sk.shine ? col(h, .4, 0, { emissive: h, emissiveIntensity: sk.shine * (nt ? .95 : .7) }) : col(h, .3, .85));
  if (sk.edge.length) {
    const t = .42, c1 = em(sk.edge[0]), c2 = em(sk.edge[sk.edge.length - 1]);
    for (const [sx, sz] of [[1, 1], [1, -1], [-1, 1], [-1, -1]]) B.box(c1, t, hf, t, x + sx * (w / 2 + .05), y0, z + sz * (d / 2 + .05));
    const ring = (m, y) => { for (const s of [1, -1]) { B.box(m, w + .4, .22, .2, x, y, z + s * (d / 2 + .08)); B.box(m, .2, .22, d + .4, x + s * (w / 2 + .08), y, z); } };
    ring(c2, y0 + hf - .22);
    if (sk.rings) for (let f = 3; f < b.floors; f += 3) ring(f % 2 ? c1 : c2, y0 + f * b.fh - .1);
    if (sk.shine && nt) S.glows.push([x, y0 + hf + 1, z, Math.max(w, d) * 1.5, sk.edge[0], .28]);
  }
  if (sk.green) {
    const R = rng(hash('yesil' + S.sd + x)), g = ['#3b7436', '#4f8d43', '#2c6233', '#67a04c'], step = b.floors > 14 ? 2 : 1;
    for (let f = 1; f <= b.floors; f += step) for (const [len, fx] of [[w, 0], [d, 1]]) for (const s of [1, -1]) for (let i = 0, n = Math.max(1, Math.round(len / 3.3)), cw = len / n; i < n; i++) {
      if (R() < .22) continue;
      const u = -len / 2 + (i + .5) * cw, y = y0 + f * b.fh - .32, off = (fx ? w : d) / 2 + .2, q = (m, ww, hh, dd, du, dy) => (fx ? B.box(m, dd, hh, ww, x + s * off, y + dy, z + u + du) : B.box(m, ww, hh, dd, x + u + du, y + dy, z + s * off));
      q(col(pick(R, g), 1), cw * .96, .42 + R() * .3, .5, 0, 0);
      for (let k = 0; k < 5; k++) { const hh = .3 + R() * (b.fh * .42); q(col(pick(R, g), 1), cw * (.09 + R() * .1), hh, .3, (k - 2) * cw * .19, -hh); }
    }
  }
}

/* ---------- 3.8: eğrisel kule (yuvarlak köşe, incelme, burulma). b.loft: { e: köşe keskinliği | 'uc', s: t => ölçek, tw: burulma, a: açı, ribs, tac } ---------- */
const volK = (v, k) => (v.k ? clamp((k - v.k[0]) / (v.k[1] - v.k[0])) : k);
const LK = 48, URING = new Map();
function unitRing(e) {
  let u = URING.get(e); if (u) return u;
  const f = (th) => { const s = Math.sin(th), c = Math.cos(th); if (e === 'uc') { const r = (1 + .17 * Math.cos(3 * th)) / 1.17; return [s * r, c * r]; } const g = (v) => Math.sign(v) * Math.pow(Math.abs(v), 2 / e); return [g(s), g(c)]; };
  const N = 1440, q = []; let len = 0; for (let i = 0; i <= N; i++) { const p = f(i / N * Math.PI * 2); if (i) len += Math.hypot(p[0] - q[i - 1][0], p[1] - q[i - 1][1]); q.push([p[0], p[1], len]); }
  const p = [], n = []; let j = 0;
  for (let k = 0; k < LK; k++) { const at = k / LK * len; while (q[j + 1][2] < at) j++; p.push([q[j][0], q[j][1]]); }
  for (let k = 0; k < LK; k++) { const a = p[(k + LK - 1) % LK], b = p[(k + 1) % LK], dx = b[0] - a[0], dz = b[1] - a[1], l = Math.hypot(dx, dz) || 1; n.push([-dz / l, dx / l]); }
  u = { p, n }; URING.set(e, u); return u;
}
/* f katındaki çevre noktası: [x, y, z, dış yön x, dış yön z] */
function loftPt(b, k, f, o = 0) {
  const U = unitRing(b.loft.e), t = f / b.floors, s = b.loft.s ? b.loft.s(t) : 1, a = (b.loft.a || 0) + (b.loft.tw || 0) * t, i = ((k % LK) + LK) % LK, ca = Math.cos(a), sa = Math.sin(a);
  let nx = U.n[i][0] / b.w, nz = U.n[i][1] / b.d; const l = Math.hypot(nx, nz) || 1; nx /= l; nz /= l;
  const px = U.p[i][0] * b.w / 2 * s + nx * o, pz = U.p[i][1] * b.d / 2 * s + nz * o;
  return [(b.x || 0) + px * ca + pz * sa, (b.y0 || 0) + f * b.fh, (b.z || 0) - px * sa + pz * ca, nx * ca + nz * sa, -nx * sa + nz * ca];
}
/* katlar: [[kat, y farkı, dışa payı]...] arası yüzey; kapak: 'ust' | 'iki' */
function loftGeo(b, rows, o = {}) {
  const pos = [], nor = [], uv = [], clr = [], idx = [], ta = new T.Color(b.pal.g0 || '#fff'), tb = new T.Color(b.pal.g1 || '#ddd'), oran = ['r', 'g', 'b'].map((c) => clamp(tb[c] / Math.max(.02, ta[c]), .1, 1)), k0 = o.k0 || 0, k1 = o.k1 ?? LK, m = k1 - k0 + 1, ur = o.ur || 1, vr = o.vr || 1;
  const band = (rs) => { const st = pos.length / 3; rs.forEach(([f, dy, out], r) => { for (let k = k0; k <= k1; k++) { const p = loftPt(b, k, f, out || 0); pos.push(p[0], p[1] + dy, p[2]); nor.push(p[3], 0, p[4]); uv.push(k / LK * ur, f / vr); if (o.renk) { const q = Math.pow(clamp(f / b.floors), .8); for (const c of oran) clr.push(lerp(lerp(c, 1, .12), 1, q)); } } if (r) for (let i = 0; i < m - 1; i++) { const A = st + (r - 1) * m + i, C = st + r * m + i; idx.push(A, A + 1, C + 1, A, C + 1, C); } }); };
  const cap = (f, dy, out, up) => { const st = pos.length / 3, c = [b.x || 0, (b.y0 || 0) + f * b.fh + dy, b.z || 0]; pos.push(...c); nor.push(0, up, 0); uv.push(.5, .5); for (let k = 0; k <= LK; k++) { const p = loftPt(b, k, f, out); pos.push(p[0], p[1] + dy, p[2]); nor.push(0, up, 0); uv.push(p[0] / 8, p[2] / 8); } for (let k = 1; k <= LK; k++) up > 0 ? idx.push(st, st + k, st + k + 1) : idx.push(st, st + k + 1, st + k); };
  if (o.bands) for (const [f, y1, y2, out, kp] of o.bands) { band([[f, y1, out], [f, y2, out]]); if (kp) { cap(f, y2, out, 1); if (kp > 1) cap(f, y1, out, -1); } }
  if (rows) band(rows); if (o.cap) cap(...o.cap);
  const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); g.setAttribute('normal', new T.Float32BufferAttribute(nor, 3)); g.setAttribute('uv', new T.Float32BufferAttribute(uv, 2)); if (o.renk) g.setAttribute('color', new T.Float32BufferAttribute(clr, 3)); g.setIndex(idx); return g;
}
function ownMesh(S, geo, m, cast = true) { const o = new T.Mesh(geo, m); o.castShadow = cast; o.receiveShadow = true; S.g.add(o); return o; }
function addLoft(S, b) {
  const B = S.B, n = b.floors, fh = b.fh, y0 = b.y0 || 0, x = b.x || 0, z = b.z || 0, pal = b.pal, lf = b.loft, nt = S.L.night > .3, eco = S.q === 'ekonomik', sk = S.sk;
  const builtF = S.done ? n : clamp(S.built) * n, finF = S.done ? n : Math.min(clamp(S.fin) * n, builtF), nf = S.done ? n : Math.floor(finF + 1e-6), nb = S.done ? n : Math.max(nf, Math.floor(builtF + 1e-6)), full = nf === n;
  const shine = sk && sk.shine ? sk.shine : 0, ribC = sk && sk.edge.length ? sk.edge[0] : S.q === 'luks' ? '#dcb56c' : pal.mull || pal.frame, ribM = shine ? col(ribC, .4, 0, { emissive: ribC, emissiveIntensity: shine * (nt ? .95 : .7) }) : col(ribC, .3, .75, nt && lf.isik ? { emissive: lf.isik, emissiveIntensity: .8 } : null);
  if (nf > 0) {
    const cols = Math.max(3, Math.round((b.w + b.d) * 1.6 / 3.3 / 2)), vr = Math.min(n, 22), px = S.bare ? 24 : 48;
    const m = facade(b.style, cols, vr, pal, S.sd, { lit: sk && sk.lit ? Math.max(sk.lit * .9, S.L.lit) : S.L.lit * (b.litK || 1.2), dmg: S.dmg, few: b.few, tint: b.tint, px });
    const st = lf.tw || lf.s ? 1 : nf, rows = []; for (let f = 0; f < nf; f += st) rows.push([f, 0, 0]); rows.push([nf, 0, 0]);
    ownMesh(S, loftGeo(b, rows, { ur: 2, vr, renk: 1 }), m).userData.main = true;
    if (!y0) ownMesh(S, loftGeo(b, null, { bands: [[0, 0, .6, .25]] }), col(pal.sp || pal.base, .8));
    if (!S.bare && !eco) { const bands = [], q = nf > 34 ? 2 : 1; for (let f = q; f < nf; f += q) bands.push([f, -.08, .1, .16]); if (bands.length) ownMesh(S, loftGeo(b, null, { bands }), col(pal.mull || pal.frame, .35, .65), false); }
    if (lf.ribs && !eco) { const q = lf.tw || lf.s ? 2 : nf, rr = lf.ribR || .2; for (let i = 0; i < lf.ribs; i++) { const k = (lf.rib0 || 0) + i * LK / lf.ribs; for (let f = 0; f < nf; f += q) { const g = Math.min(nf, f + q); B.rod(ribM, loftPt(b, k, f, .12), loftPt(b, k, g, .12), rr); } } }
    if (sk && sk.rings) { const c = [sk.edge[0], sk.edge[sk.edge.length - 1]].map((h) => col(h, .4, 0, { emissive: h, emissiveIntensity: shine * (nt ? .95 : .7) })); for (const i of [0, 1]) { const bands = []; for (let f = 3 + i * 3; f < nf; f += 6) bands.push([f, -.15, .15, .3]); if (bands.length) ownMesh(S, loftGeo(b, null, { bands }), c[i], false); } }
    if (sk && sk.green) { const R = rng(hash('yesil' + S.sd + x)), g = ['#3b7436', '#4f8d43', '#2c6233', '#67a04c'], q = n > 14 ? 2 : 1; for (let f = 1; f <= nf; f += q) for (let k = 0; k < LK; k += 2) { if (R() < .25) continue; const p = loftPt(b, k, f, .25), ry = Math.atan2(p[3], p[4]); B.box(col(pick(R, g), 1), 1.7, .4 + R() * .4, .5, p[0], p[1] - .3, p[2], ry); for (let i = 0; i < 2; i++) { const hh = .4 + R() * fh * .45; B.box(col(pick(R, g), 1), .4, hh, .25, p[0], p[1] - hh, p[2], ry); } } }
    if (shine && nt) S.glows.push([x, y0 + nf * fh + 1, z, Math.max(b.w, b.d) * 1.5, sk.edge[0], .28]);
  }
  if (nb > nf || (!S.done && builtF > 0 && nb < n)) {
    const conc = M_.concrete(), bands = []; if (nf === 0) bands.push([0, 0, .3, .4, 1]);
    for (let f = nf + 1; f <= nb; f++) bands.push([f, -.26, 0, 0, 2]);
    if (bands.length) ownMesh(S, loftGeo(b, null, { bands }), conc);
    const colm = (f, h, rebar) => { for (let k = 0; k < LK; k += b.w + b.d > 60 ? 4 : 6) { const p = loftPt(b, k, f, -.6); B.box(conc, .5, h, .5, p[0], p[1], p[2]); if (rebar) B.box(col('#5a3d2b', .8, .4), .12, 1.1, .12, p[0], p[1] + h, p[2]); } B.box(M_.conc2(), Math.min(6, b.w * .32), h + (rebar ? 2.4 : 0), Math.min(6, b.d * .32), x, y0 + f * fh, z, (lf.a || 0) + (lf.tw || 0) * f / n); };
    for (let f = nf; f < nb; f++) colm(f, fh - .26, false);
    if (nb < n) colm(nb, (fh - .26) * clamp(builtF - nb, .15, 1), true);
    if (nb - nf >= 1) { const a = Math.max(nf, nb - 6), rows = []; for (let f = a; f <= nb; f++) rows.push([f, f === nb ? 1.1 : 0, 1]); const g = loftGeo(b, rows, { ur: 26, vr: 1 }); ownMesh(S, g, M_.net(1, 1), false); for (let k = 0; k < LK; k += 3) for (let f = a; f < nb; f++) B.rod(M_.steel(), loftPt(b, k, f, .95), loftPt(b, k, f + 1, .95), .05); }
    if (y0 + nb * fh > (S.topY || 0)) { S.topY = y0 + nb * fh; S.topV = b; }
  }
  if (!full) return;
  const yr = y0 + n * fh, s1 = lf.s ? lf.s(1) : 1, w = b.w * s1, d = b.d * s1;
  ownMesh(S, loftGeo(b, null, { cap: [n, .02, 0, 1] }), M_.roof());
  if (lf.tac === 'egik') {
    // Eğik kesim cam taç
    const H = lf.tacH || 10, hh = (k) => 1.4 + H * (.5 + .5 * unitRing(lf.e).p[((k % LK) + LK) % LK][0]), up = [], cm = mat('tacg' + (pal.g1 || pal.wall) + (nt ? 1 : 0), () => new T.MeshStandardMaterial({ color: pal.g0 || pal.wall, roughness: .1, metalness: .75, side: T.DoubleSide, emissive: nt ? '#9fc8ff' : '#000', emissiveIntensity: nt ? .16 : 0 }));
    const g = loftGeo(b, [[n, 0, 0], [n, 1, 0]]), a = g.attributes.position; for (let k = 0; k <= LK; k++) a.setY(LK + 1 + k, yr + hh(k)); ownMesh(S, g, cm);
    for (let k = 0; k < LK; k += 2) { const p = loftPt(b, k, n, .1), q = [p[0], yr + hh(k), p[2]], t = loftPt(b, k + 2, n, .1); B.rod(ribM, p, q, .09); B.rod(ribM, q, [t[0], yr + hh(k + 2), t[2]], .16); }
    B.box(col('#4a545d', .6, .5), w * .42, 3, d * .42, x, yr, z);
  } else if (lf.tac === 'kanat') {
    // Burularak süren cam taç ve anten
    const H = lf.tacH || 13, m = LK / 2, a1 = (lf.tw || 0) / n * (H / fh), tip = (k, q) => { const p = loftPt(b, k, n, .1), c = Math.cos(a1 * q), s = Math.sin(a1 * q), dx = (p[0] - x) * (1 - .34 * q), dz = (p[2] - z) * (1 - .34 * q); return [x + dx * c + dz * s, yr + H * q * (.62 + .38 * Math.cos(k / LK * Math.PI * 4)), z - dx * s + dz * c]; };
    const fm = shine ? ribM : col(ribC, .25, .8, nt ? { emissive: lf.isik || '#ffe2ac', emissiveIntensity: 1.1 } : null);
    for (let i = 0; i < m; i++) { const k = i * 2; B.rod(fm, tip(k, 0), tip(k, .5), .16); B.rod(fm, tip(k, .5), tip(k, 1), .13); for (const q of [.5, 1]) B.rod(fm, tip(k, q), tip(k + 2, q), .13); }
    const gm = mat('kanat' + (pal.g0 || pal.wall) + (nt ? 1 : 0), () => new T.MeshStandardMaterial({ color: pal.g0 || pal.wall, roughness: .08, metalness: .5, transparent: true, opacity: .5, side: T.DoubleSide, emissive: nt ? '#ffd998' : '#000', emissiveIntensity: nt ? .35 : 0 })), g = new T.BufferGeometry(), pos = [], idx = [];
    for (let k = 0; k <= LK; k++) for (const q of [0, .5, 1]) pos.push(...tip(k, q)); for (let k = 0; k < LK; k++) for (const j of [0, 1]) { const A = k * 3 + j; idx.push(A, A + 3, A + 4, A, A + 4, A + 1); }
    g.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); g.setIndex(idx); g.computeVertexNormals(); ownMesh(S, g, gm, false);
    const st = M_.steel(), A = lf.anten || 20; B.cyl(col('#55606a', .5, .6), w * .2, H * .5, x, yr, z); B.cyl(st, .55, H * .5 + A * .35, x, yr + H * .4, z); B.cyl(st, .3, A * .4, x, yr + H * .9 + A * .35, z); B.cyl(st, .14, A * .3, x, yr + H * .9 + A * .75, z);
    const ty = yr + H * .9 + A * 1.05; mesh(S.g, 'sph', col('#ff2b2b', .4, 0, { emissive: '#ff1a1a', emissiveIntensity: nt ? 4 : .4 }), .7, .7, .7, x, ty, z, false);
    if (nt) { S.glows.push([x, ty, z, 5, '#ff3b3b', .9]); S.glows.push([x, yr + H * .5, z, w * 2.6, lf.isik || '#ffd998', .4]); }
  } else {
    const ph = b.parapet ?? 1.1, pm = lf.tac === 'cam' ? M_.rail() : col(pal.wall || pal.sp, .8), g = loftGeo(b, null, { bands: [[n, 0, ph, 0]] }), g2 = loftGeo(b, null, { bands: [[n, 0, ph, -.3]] });
    ownMesh(S, g, pm); if (lf.tac !== 'cam') { const i = g2.index.array; for (let j = 0; j < i.length; j += 3) { const t = i[j]; i[j] = i[j + 1]; i[j + 1] = t; } const q = g2.attributes.normal; for (let j = 0; j < q.count; j++) q.setXYZ(j, -q.getX(j), 0, -q.getZ(j)); ownMesh(S, g2, pm); } else g2.dispose();
    ownMesh(S, loftGeo(b, null, { bands: [[n, ph - .12, ph + .04, .1]] }), col(pal.mull || pal.frame, .4, .6), false);
    if (!b.noStuff) { B.box(col('#5b656e', .6, .4), w * .4, 2.6, d * .36, x, yr, z); for (let i = 0; i < 2; i++) B.box(col('#d9dcde', .6, .3), 1.6, 1.1, 1.2, x - w * .28, yr, z - 1 + i * 2.2); }
  }
}
/* Üst üste yükselen kulelerde görünen boy: 30 kattan sonra kat yüksekliği yumuşar, çerçeve boş kalmaz */
const kuleH = (n) => (n <= 30 ? n * 3.6 : 108 + (n - 30) * 1.35);
function suHavuz(S, x, z, w, d, isik = '#59d7ff') {
  const B = S.B, wm = mat('waterm', () => new T.MeshStandardMaterial({ map: TX.water(), roughness: .06, metalness: .3, envMapIntensity: 1.6 }));
  B.box(col('#e4e0d6', .8), w + 1, .5, d + 1, x, 0, z); mesh(S.g, 'plane', wm, w, 1, d, x, .53, z, false);
  if (S.L.night > .3) { S.pools.push([x, z, Math.max(w, d) * 1.25, isik, .55]); }
}
function fiskiye(S, x, z, h) { const B = S.B, m = col('#eaf7ff', .2, 0, { transparent: true, opacity: .55 }); B.put('cone', m, .7, h, .7, x, .5 + h / 2, z); B.put('sph', m, .9, .5, .9, x, .5 + h, z); B.put('cyl', m, 2.4, .06, 2.4, x, .57, z); }
function bus(B, x, z, ry, color) {
  B.at(x, 0, z, ry); const c = col(color, .35, .35), g = M_.glassDark(), k = M_.dark();
  B.box(c, 11, 1.3, 2.5, 0, .45, 0); B.box(g, 10.8, 1.05, 2.44, .05, 1.75, 0); B.box(c, 10.9, .3, 2.46, 0, 2.8, 0); B.box(M_.white(), 3, .25, 1.6, -1, 3.1, 0);
  for (let i = 0; i < 6; i++) B.box(c, .12, 1.05, 2.5, -5 + i * 1.9, 1.75, 0); B.box(M_.white(), 10.9, .16, 2.54, 0, 1.25, 0); B.box(g, .1, 1.4, 2.2, 5.48, 1.35, 0);
  for (const wx of [3.6, -3.4]) for (const wz of [1.15, -1.15]) { B.put('cyl', k, 1, .3, 1, wx, .5, wz, Math.PI / 2, 0, 0); B.put('cyl', M_.steel(), .5, .34, .5, wx, .5, wz, Math.PI / 2, 0, 0); }
  B.box(col('#fff6d6', .4, 0, { emissive: '#fff2c0', emissiveIntensity: .6 }), .06, .2, 2, 5.52, .75, 0); B.at();
}
function flama(S, x, z, h, color) { const B = S.B; B.cyl(M_.steel(), .09, h, x, 0, z); B.put('sph', col('#d8b25c', .3, .8), .34, .34, .34, x, h, z); B.box(col(color, .8), 1.5, h * .42, .05, x + .85, h * .54, z); B.box(col('#ffffff', .8), 1.5, h * .05, .06, x + .85, h * .62, z); }
/* Dalgalı büyük çatı */
function dalgaCati(S, D) {
  const nx = 60, nz = 6, pos = [], uv = [], idx = [], add = (dy) => { const st = pos.length / 3; for (let j = 0; j <= nz; j++) for (let i = 0; i <= nx; i++) { const px = D.x - D.w / 2 + D.w * i / nx, pz = D.z - D.d / 2 + D.d * j / nz; pos.push(px, D.y(px, pz) + dy, pz); uv.push(i / nx * D.w / 2.2, j / nz); } return st; };
  const kare = (a, b, c, d) => idx.push(a, b, c, a, c, d), m = nx + 1, a = add(0), b = add(-.8);
  for (let j = 0; j < nz; j++) for (let i = 0; i < nx; i++) { const p = j * m + i; kare(a + p, a + p + m, a + p + m + 1, a + p + 1); kare(b + p, b + p + 1, b + p + m + 1, b + p + m); }
  const g = new T.BufferGeometry(); g.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new T.Float32BufferAttribute(uv, 2)); g.setIndex(idx); g.computeVertexNormals();
  ownMesh(S, g, mat('dalgam', () => new T.MeshStandardMaterial({ map: ptex('dikis', 64, 8, (c, w, h) => { c.fillStyle = '#eef1f3'; c.fillRect(0, 0, w, h); c.fillStyle = 'rgba(40,55,70,.32)'; c.fillRect(0, 0, 4, h); c.fillStyle = 'rgba(255,255,255,.8)'; c.fillRect(4, 0, 3, h); }, [1, 1]), roughness: .38, metalness: .35 })));
  const nt = S.L.night > .3, km = D.kenar || col('#d7dde1', .4, .5), sm = nt ? col('#fff0c8', .4, 0, { emissive: '#ffdf9c', emissiveIntensity: 2.2 }) : km, N = 40;
  for (const s of [1, -1]) for (let i = 0; i < N; i++) { const p = D.x - D.w / 2 + D.w * i / N, q = p + D.w / N, pz = D.z + s * D.d / 2; for (const [dy, r, mm] of [[-.4, .48, km], [-.95, .1, sm]]) S.B.rod(mm, [p, D.y(p, pz) + dy, pz], [q, D.y(q, pz) + dy, pz], r); }
  for (const s of [1, -1]) { const p = D.x + s * D.w / 2; for (let j = 0; j < nz; j++) { const u = D.z - D.d / 2 + D.d * j / nz, v = u + D.d / nz; S.B.rod(km, [p, D.y(p, u) - .4, u], [p, D.y(p, v) - .4, v], .48); } }
}
function cocuk(B, R, x, z, o = {}) {
  const s = o.s || .62; B.at(x, o.y || 0, z, o.ry ?? R() * 6); const ten = col(pick(R, ['#e0b48f', '#d9a57c', '#f0c8a4']), 1);
  B.box(col(pick(R, ['#2c5a8c', '#6b4a7a', '#37474f', '#a04a3a']), 1), .34 * s, .8 * s, .24 * s, 0, 0, 0); B.box(col(o.c || pick(R, ['#f1c40f', '#e74c3c', '#3fa7d6', '#ff8a3d', '#8e5bd0', '#2ecc71']), .9), .46 * s, .66 * s, .3 * s, 0, .8 * s, 0);
  for (const q of [-1, 1]) B.put('box', ten, .12 * s, .56 * s, .14 * s, q * .31 * s, (o.el ? 1.5 : 1.15) * s, 0, 0, 0, q * (o.el ? -.5 : .22));
  B.put('sph', ten, .42 * s, .44 * s, .42 * s, 0, 1.68 * s, 0); B.put('sph', col(pick(R, ['#3b2a1e', '#1f1a17', '#8a5a2b']), 1), .45 * s, .3 * s, .46 * s, 0, 1.8 * s, -.03 * s); B.at();
}
const bank = (B, x, z, ry) => { B.at(x, 0, z, ry); const w = M_.wood(), k = col('#3f474e', .5, .6); B.box(w, 2, .1, .55, 0, .46, 0); B.box(w, 2, .5, .08, 0, .6, -.27); for (const q of [-.8, .8]) B.box(k, .1, .46, .5, q, 0, 0); B.at(); };

/* ---------- Çocuk parkı (kamu ihalesi) ---------- */
function parkScene(S, P) {
  const B = S.B, R = S.R, done = S.done, k = done ? 1 : clamp(S.pct), W = P.w, D = P.d, nt = S.L.night > .3, var2 = S.sd % 2;
  const K = { kir: col('#e4483a', .5), sari: col('#f7c325', .5), mavi: col('#2b8fd6', .5), yes: col('#3cb067', .5), tur: col('#ff8a2b', .5), mor: col('#8d62cf', .5), bey: M_.white() }, kum = col('#e6cf9a', 1), st = K.sari;
  const var3 = (a) => k >= a;
  if (var3(.3)) { mesh(S.g, 'plane', M_.tex('grass'), W - .6, 1, D - .6, 0, .07, 0, false); }
  if (var3(.3)) {
    // Kauçuk zemin daireleri ve yol
    const dk = (x, z, r, c, y) => mesh(S.g, 'disc', col(c, .95), r * 2, 1, r * 2, x, y, z, false);
    dk(-7.4, -1, 6.6, '#d9674f', .1); dk(-7.4, -1, 5.2, '#e88a5e', .12); dk(6.6, -4, 5.6, '#3f8fc4', .11); dk(6.6, -4, 4.3, '#63aedb', .13); dk(-.4, -5, 2.6, '#e8b93a', .14); dk(1.4, 1.6, 1.5, '#5fb87a', .14);
    mesh(S.g, 'plane', mat('pav3', () => new T.MeshStandardMaterial({ map: repTex(TX.paver(), 8, 1), roughness: .95 })), W - 1, 1, 2.6, 0, .1, 8.2, false); mesh(S.g, 'plane', mat('pav4', () => new T.MeshStandardMaterial({ map: repTex(TX.paver(), 1, 2), roughness: .95 })), 3, 1, 3.4, 0, .1, D / 2 - 1.6, false);
  }
  if (var3(.42)) {
    // Kum havuzu
    const cx = 7.6, cz = 4, rr = 3.1; B.cyl(kum, rr, .22, cx, .06, cz);
    for (let i = 0; i < 8; i++) { const a = (i + .5) / 8 * Math.PI * 2; B.box([K.kir, K.sari, K.mavi, K.yes][i % 4], 2.55, .45, .42, cx + Math.sin(a) * rr, .05, cz + Math.cos(a) * rr, a); }
    if (done) { B.put('cone', kum, 1.5, .8, 1.5, cx - .9, .6, cz - .5); B.put('cone', kum, .9, .5, .9, cx + .3, .5, cz - 1.2); B.put('cyl', K.kir, .5, .5, .5, cx + 1.1, .5, cz + .5); B.box(K.mavi, .8, .3, .4, cx - .4, .3, cz + 1.3, .4); cocuk(B, R, cx + .4, cz + .9, { y: .2, s: .52, ry: 1 }); cocuk(B, R, cx - 1.6, cz + .5, { y: .2, s: .5, ry: 2.4 }); }
  }
  const kule = (x, z, h, cati, dir) => { for (const a of [-1, 1]) for (const c of [-1, 1]) B.cyl(st, .13, h + 2.3, x + a, 0, z + c); B.box(M_.wood(), 2.3, .16, 2.3, x, h, z); if (k >= .8) { for (const q of [-1, 1]) B.box(dir ? K.mavi : K.yes, 2, .75, .08, x, h + .2, z + q); const p = mesh(S.g, 'pyr', cati, 3.5, 1.5, 3.5, x, h + 3, z); p.rotation.y = Math.PI / 4; } };
  if (var3(.55)) {
    // Oyun kulesi: iki kule, köprü, kaydırak, tırmanma
    const ax = -10, az = -3, h1 = 2.5, bx = -5.6, h2 = 1.7; kule(ax, az, h1, K.kir, 1); kule(bx, az, h2, K.mavi, 0);
    if (k >= .8) {
      for (let i = 0; i < 6; i++) { const t = (i + .5) / 6; B.put('box', M_.wood(), .36, .1, 1.5, lerp(ax + 1.1, bx - 1.1, t), lerp(h1, h2, t) + .1 - Math.sin(t * Math.PI) * .22, az, 0, 0, -.3); } for (const q of [-.75, .75]) B.rod(K.kir, [ax + 1, h1 + .8, az + q], [bx - 1, h2 + .8, az + q], .05);
      // Kaydırak: eğri oluk
      const oluk = (x0, y0, z0, dx, dz, len, c) => { const N = 9, y = (t) => y0 * (1 - t) * (1 - t * .55) + .35 * t; for (let i = 0; i < N; i++) { const t = i / N, u = (i + 1) / N, a = [x0 + dx * len * t, y(t), z0 + dz * len * t], b = [x0 + dx * len * u, y(u), z0 + dz * len * u], hl = Math.hypot(len / N, b[1] - a[1]), pit = Math.atan2(b[1] - a[1], len / N), ry = -Math.atan2(dz, dx); B.at((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2, ry); B.put('box', c, hl + .06, .1, 1.05, 0, 0, 0, 0, 0, pit); for (const q of [-.52, .52]) B.put('box', c, hl + .06, .42, .09, 0, .16, q, 0, 0, pit); B.at(); } };
      oluk(ax, h1 + .15, az + 1.1, 0, 1, 5.4, K.sari); oluk(bx + 1.1, h2 + .15, az, .55, .835, 3.7, K.tur);
      // Merdiven ve tırmanma ağı
      for (const q of [-.5, .5]) B.rod(K.mavi, [ax - 2.3, 0, az + q], [ax - 1.1, h1 + .1, az + q], .06); for (let i = 1; i < 7; i++) B.box(K.mavi, .1, .08, 1, ax - 2.3 + 1.2 * i / 7, h1 * i / 7, az);
      for (let i = 0; i <= 4; i++) B.rod(K.bey, [bx - .9 + i * .45, 0, az - 2.4], [bx - .9 + i * .45, h2, az - 1.15], .035); for (let i = 1; i < 5; i++) B.box(K.bey, 1.9, .06, .06, bx, h2 * i / 5, az - 2.4 + 1.25 * i / 5);
      if (done) { cocuk(B, R, ax, az, { y: h1 + .16, ry: 0, el: 1, c: '#3fa7d6' }); cocuk(B, R, ax, az + 3.6, { y: .95, ry: 0, s: .52, el: 1, c: '#ff5f8f' }); cocuk(B, R, bx, az - .1, { y: h2 + .16, ry: 1.2 }); }
    }
  }
  if (var3(.5)) {
    // Salıncak
    const sx = 6.6, sz = -4, h = 3.3; for (const q of [-3, 3]) { B.rod(K.kir, [sx + q, h, sz], [sx + q, 0, sz + 1.5], .1); B.rod(K.kir, [sx + q, h, sz], [sx + q, 0, sz - 1.5], .1); B.box(K.kir, .1, .1, 1.7, sx + q, 1.35, sz); } B.rod(K.kir, [sx - 3.2, h, sz], [sx + 3.2, h, sz], .11);
    if (k >= .8) for (let i = 0; i < 3; i++) { const g = new T.Group(), b2 = new Batch(), cc = [K.sari, K.mavi, K.yes][i]; for (const q of [-.38, .38]) b2.cyl(M_.steel(), .025, h - .75, q, -(h - .75), 0); b2.box(cc, .95, .1, .45, 0, -(h - .72), 0); if (done && i !== 1) { const o = -(h - .72) + .05; const R2 = R; cocuk(b2, R2, 0, 0, { y: o - .28, ry: 0, s: .55, el: 1 }); } b2.flush(g); g.position.set(sx - 1.9 + i * 1.9, h, sz); g.rotation.x = [.42, 0, -.36][i]; S.g.add(g); if (done && i !== 1) S.anim.push((t) => { g.rotation.x = Math.sin(t * 1.9 + i * 1.3) * .5; }); }
  }
  if (var3(.7)) {
    // Tahterevalli, yaylı at, dönence
    B.put('cyl', K.mor, .9, .8, .9, -.4, .4, -5); B.put('box', K.yes, 4.6, .16, .42, -.4, .95, -5, 0, .3, .16); for (const q of [-1, 1]) { B.put('cyl', K.bey, .07, .5, .07, -.4 + q * 1.75 * .95, .95 + q * .3 + .25, -5 - q * .52); }
    B.cyl(M_.steel(), .16, .5, 1.4, .1, 1.6); B.put('sph', K.tur, 1.4, .7, .5, 1.4, .95, 1.6, 0, .5, 0); B.put('sph', K.tur, .5, .55, .4, 2, 1.4, 1.28); if (done) { cocuk(B, R, -2.1, -4.48, { y: .55, ry: 1.9, s: .55 }); cocuk(B, R, 1.3, 1.66, { y: .75, ry: 2, s: .5 }); }
  }
  // Çit, giriş, ağaç, bank, aileler
  if (k > .88) {
    const hw = W / 2 - .3, hd = D / 2 - .3, cz = [K.sari, K.mavi, K.yes, K.kir], cit = (x1, z1, x2, z2) => { const L = Math.hypot(x2 - x1, z2 - z1), n = Math.round(L / .62), ry = -Math.atan2(z2 - z1, x2 - x1); for (let i = 0; i <= n; i++) { const t = i / n; B.box(i % 4 ? K.bey : cz[(i / 4) % 4], .2, i % 4 ? .95 : 1.2, .09, lerp(x1, x2, t), .05, lerp(z1, z2, t), ry); } for (const y of [.3, .74]) B.box(K.bey, L, .09, .06, (x1 + x2) / 2, y, (z1 + z2) / 2, ry); };
    cit(-hw, -hd, hw, -hd); cit(-hw, -hd, -hw, hd); cit(hw, -hd, hw, hd); cit(-hw, hd, -1.9, hd); cit(1.9, hd, hw, hd);
    for (const q of [-2, 2]) B.box(K.mavi, .32, 3.5, .32, q, 0, hd); sign(S, 'ÇOCUK PARKI', 4.6, 1.05, 0, 3.75, hd, 0, '#f08a24');
    for (const [tx, tz, s] of [[-14.2, -8.4, 1.15], [-9, -9.2, .9], [-1.6, -9.4, 1.1], [4.4, -9.2, .95], [11, -9, 1.15], [14.4, -3.2, .95], [-14.6, 2.6, .9], [-14.4, 9.6, .75], [14.4, 9.8, .75]]) if (!(var2 && s === .9)) tree(B, R, tx, tz, s, false);
    for (const [bx, r] of [[-9.5, Math.PI], [-5, Math.PI], [5.4, Math.PI], [11, Math.PI]]) bank(B, bx, 6.3 + .2, r + Math.PI); for (const lx of [-12.4, 3.4, 13]) { B.cyl(col('#3f474e', .5, .6), .07, 3.4, lx, 0, 6.6); B.put('sph', col(nt ? '#fff3cf' : '#f4f4f0', .3, 0, nt ? { emissive: '#ffe9b0', emissiveIntensity: 2.6 } : null), .55, .55, .55, lx, 3.6, 6.6); if (nt) { S.glows.push([lx, 3.6, 6.6, 3.4, '#ffe3a0', .9]); S.pools.push([lx, 5.2, 13, '#ffd98a', .55]); } }
    if (nt) S.pools.push([-7, -2, 15, '#ffd98a', .35], [6.6, -4, 13, '#ffd98a', .35]);
    for (let i = 0; i < 14; i++) { const fx = -14 + R() * 28; B.put('sph', col(pick(R, ['#ff6f91', '#ffd54a', '#ffffff', '#b58cff']), 1), .3, .3, .3, fx, .3, -8.2 - R() * 1.6); }
    // aile: anne, baba, çocuk, bebek arabası
    const buyuk = (x, z, c, ry) => cocuk(B, R, x, z, { s: 1, c, ry }); buyuk(-1.3, 8, '#c0395b', .4); buyuk(1.2, 8.3, '#2f5f8f', -.5); cocuk(B, R, -.1, 8.4, { s: .6, ry: 0 }); buyuk(9.2, 7.7, '#4a7d59', 2.8); buyuk(3.9, 5.3, '#7a5aa0', 2.4); buyuk(-3.6, 1.4, '#d08a2e', 4);
    B.box(K.mavi, .95, .5, .6, 10.4, .55, 7.8, .3); B.put('cyl', K.mavi, .62, .6, .62, 10.65, 1.05, 7.86, Math.PI / 2, .3, 0); for (const q of [-.35, .35]) for (const e of [-.26, .26]) B.put('cyl', M_.dark(), .3, .07, .3, 10.4 + q, .2, 7.8 + e, Math.PI / 2, 0, 0);
    cocuk(B, R, -2.9, 5, { s: .55, el: 1 }); cocuk(B, R, 1.2, 4.6, { s: .6 }); B.put('sph', K.kir, .5, .5, .5, -.8, .35, 4.9);
  }
}

/* ---------- Vinç ---------- */
function crane(S, x, z, H, jib, a0) {
  const g = new T.Group(); g.position.set(x, 0, z); S.g.add(g);
  mesh(g, 'box', M_.concrete(), 4.4, .9, 4.4, 0, .45, 0);
  mesh(g, 'box', M_.lattice(1, Math.round(H / 1.6)), 1.6, H, 1.6, 0, .9 + H / 2, 0);
  const sl = new T.Group(); sl.position.y = .9 + H; sl.rotation.y = a0; g.add(sl);
  mesh(sl, 'cyl', M_.steel(), 2.2, .5, 2.2, 0, .25, 0);
  mesh(sl, 'box', M_.white(), 1.7, 1.9, 1.5, 1.2, 1.3, 1.25); mesh(sl, 'box', M_.glassDark(), 1.72, .9, 1.2, 1.25, 1.55, 1.42, false);
  mesh(sl, 'box', M_.lattice(1, 4), 1.1, 6.4, 1.1, 0, 3.7, 0);
  const cj = jib * .34;
  mesh(sl, 'box', M_.lattice(Math.round(jib / 1.2), 1), jib, 1.15, 1.15, jib / 2 + .5, 1.1, 0);
  mesh(sl, 'box', M_.lattice(Math.round(cj / 1.1), 1), cj, .9, 1.15, -cj / 2 - .5, 1, 0);
  for (let i = 0; i < 3; i++) mesh(sl, 'box', M_.conc2(), 1.15, 1.5, 1.6, -cj + i * 1.25 - .2, .1, 0);
  const rod = (a, b) => { const d = new T.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2]), len = d.length(), m = new T.Mesh(GEO.cyl, M_.steel()); m.scale.set(.09, len, .09); m.position.set((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2); m.quaternion.setFromUnitVectors(_up, d.normalize()); m.castShadow = true; sl.add(m); };
  rod([0, 6.9, 0], [jib * .72, 1.7, 0]); rod([0, 6.9, 0], [jib * .36, 1.7, 0]); rod([0, 6.9, 0], [-cj, 1.5, 0]);
  const tr = new T.Group(); tr.position.set(jib * .62, .45, 0); sl.add(tr);
  mesh(tr, 'box', M_.dark(), 1.3, .3, 1, 0, 0, 0);
  const cab = mesh(tr, 'cyl', M_.dark(), .06, 1, .06, 0, -.5, 0), hook = new T.Group(); tr.add(hook);
  mesh(hook, 'box', col('#f2b705', .5, .3), .5, .6, .4, 0, -.3, 0); mesh(hook, 'box', M_.wood(), 2.2, .16, 1.4, 0, -1.6, 0); mesh(hook, 'box', M_.tex('bricks'), 1.8, .9, 1.1, 0, -1.07, 0);
  for (const sx of [-.9, .9]) { const c = new T.Mesh(GEO.cyl, M_.dark()); c.scale.set(.03, 1.25, .03); c.position.set(sx * .5, -.95, 0); c.rotation.z = sx * .7; hook.add(c); }
  mesh(sl, 'sph', col('#ff2b2b', .4, 0, { emissive: '#ff1a1a', emissiveIntensity: S.L.night > .3 ? 4 : .4 }), .32, .32, .32, 0, 7.1, 0, false);
  const setCable = (len) => { cab.scale.y = len; cab.position.y = -len / 2; hook.position.y = -len; };
  setCable(H * .35);
  S.anim.push((t) => { sl.rotation.y = a0 + Math.sin(t * .13) * .85; tr.position.x = jib * (.5 + .26 * Math.sin(t * .21 + 1)); setCable(H * (.3 + .16 * Math.sin(t * .17 + 2))); });
  if (S.L.night > .3) S.glows.push([x, .9 + H + 7.1, z, 2.2, '#ff3b3b', .9]);
}

/* ---------- Bina planları ---------- */
function plan(spec, S) {
  const R = S.R, t = ({ rezidans: 'plaza', otel: 'plaza', butikotel: 'villa', tatilkoyu: 'site', yurt: 'apartman', lojistik: 'fabrika', teknopark: 'plaza' }[spec.type] || spec.type), q = S.q, fl = (def, max) => clamp(Number(spec.floors) || def, 1, max);
  const aptPal = q === 'luks' ? pick(R, PAL.lux) : q === 'ekonomik' ? pick(R, PAL.eco) : pick(R, PAL.apt);
  const P = { vols: [], deco: null, crane: true };
  if (t === 'villa') {
    const n = fl(2, 3), pal = pick(R, PAL.villa);
    P.vols.push({ x: 1.5, z: -1, w: 12, d: 9, floors: n, fh: 3.1, style: 'apt', pal, roof: 'gable', gf: 'door', balc: false });
    P.vols.push({ x: -7.6, z: .5, w: 6, d: 6.4, floors: 1, fh: 3, style: 'apt', pal, roof: q === 'luks' ? 'flat' : 'gable', noStuff: true, parapet: .4 });
    P.w = 30; P.d = 24; P.h = n * 3.1 + 3.5; P.crane = false;
    P.deco = () => {
      const B = S.B; mesh(S.g, 'plane', M_.tex('grass'), 30, 1, 24, 0, .06, 0, false);
      B.box(col('#d9d4c8', .9), 9.4, .12, 5.4, 6, .05, 7.6); const wm = mat('waterm', () => new T.MeshStandardMaterial({ map: TX.water(), roughness: .06, metalness: .3, envMapIntensity: 1.6 })); mesh(S.g, 'plane', wm, 8, 1, 4, 6, .2, 7.6, false);
      B.box(col('#c9c4b8', .9), 4, .08, 10, -7.6, .04, 8.6); car(B, R, -7.6, 8.2, Math.PI / 2, pick(R, ['#1c2833', '#f4f4f2', '#7b241c']));
      B.box(M_.wood(), 5, .1, 3.6, 10.6, 2.5, 1.5); for (const [ax, az] of [[8.3, 0], [12.9, 0], [8.3, 3], [12.9, 3]]) B.box(M_.wood(), .14, 2.5, .14, ax, 0, az); B.box(M_.wood(), 5, .08, 3.6, 10.6, .08, 1.5);
      hedge(B, -15, -12, 15, -12); hedge(B, -15, -12, -15, 12); hedge(B, 15, -12, 15, 12); hedge(B, -15, 12, -11, 12); hedge(B, -4, 12, 15, 12);
      for (const [tx, tz, pn] of [[-12, -8, 1], [12, -9, 0], [-12, 3, 0], [13, 8, 1], [0, -10, 0]]) tree(B, R, tx, tz, .85 + R() * .3, !!pn && R() < .7);
      if (S.L.night > .3) S.pools.push([6, 7.6, 9, '#59d7ff', .5]);
    };
  } else if (t === 'site') {
    const n = fl(6, 12), sz = n > 8 ? 15 : 13.5;
    for (const [bx, bz] of [[-19, -3], [0, -9], [19, -3]]) P.vols.push({ x: bx, z: bz, w: sz, d: sz, floors: n, fh: 3, style: 'apt', pal: aptPal, roof: 'flat', gf: 'door', balc: true });
    P.w = 56; P.d = 36; P.h = n * 3 + 3;
    P.deco = () => {
      const B = S.B; mesh(S.g, 'plane', M_.tex('grass'), 30, 1, 14, 0, .06, 9, false);
      const wm = mat('waterm', () => new T.MeshStandardMaterial({ map: TX.water(), roughness: .06, metalness: .3, envMapIntensity: 1.6 })); B.box(col('#d9d4c8', .9), 11, .12, 6, -6, .05, 9); mesh(S.g, 'plane', wm, 9.6, 1, 4.6, -6, .2, 9, false);
      B.box(col('#c86a44', .9), 7, .06, 6, 8, .05, 9); B.box(col('#e74c3c', .6), .2, 2.2, .2, 6, 0, 8); B.box(col('#e74c3c', .6), .2, 2.2, .2, 8.4, 0, 8); B.box(col('#f1c40f', .6), 2.8, .14, .2, 7.2, 2.2, 8); B.put('box', col('#3498db', .5), 1, .08, 3, 10, 1.1, 9.6, -.5, 0, 0);
      { /* güvenlik kulübesi: taş kuşak, cam, kapı ve bariyer */
        const gk = S.L.night > .3, cam = gk ? col('#ffd98a', .4, 0, { emissive: '#e8b667', emissiveIntensity: .9 }) : M_.glassDark(), ker = col('#5f6b73', .6, .3);
        B.box(col('#e9e4d8', .9), 4, 2.7, 2.8, 0, 0, 16.5); B.box(col('#8d8478', .95), 4.08, .75, 2.88, 0, 0, 16.5); B.box(M_.dark(), 5, .22, 3.8, 0, 2.7, 16.6); B.box(col('#d2a94e', .5, .3), 5.04, .07, 3.84, 0, 2.92, 16.6);
        B.box(ker, 2.3, 1.3, .06, -.65, .95, 17.92); B.box(cam, 2.1, 1.12, .06, -.65, 1.04, 17.95); B.box(ker, .06, 1.12, .08, -.65, 1.04, 17.97);
        B.box(ker, .98, 2.2, .06, 1.25, .06, 17.92); B.box(col('#3f5b70', .5, .2), .82, 2.05, .06, 1.25, .1, 17.95);
        for (const q of [-1, 1]) { B.box(ker, .06, 1.2, 1.7, q * 2.02, .95, 16.5); B.box(cam, .06, 1.02, 1.5, q * 2.05, 1.04, 16.5); }
        B.box(col('#e2b23a', .5), .36, 1.05, .36, 3, 0, 17.4); for (let i = 0; i < 6; i++) B.box(col(i % 2 ? '#f4f4f2' : '#c9372c', .6), .72, .12, .1, 3.5 + i * .72, .92, 17.4);
      }
      for (let i = 0; i < 9; i++) tree(B, R, -24 + i * 6 + R() * 2, 15 + R() * 2, .8 + R() * .4, R() < .25);
      for (const [tx, tz] of [[-27, -14], [27, -14], [-9, -1], [10, -2], [-27, 4], [27, 5]]) tree(B, R, tx, tz, 1);
    };
  } else if (t === 'plaza') {
    const n = fl(12, 30), pal = pick(R, PAL.glass), tn = Math.max(3, n - 2);
    P.vols.push({ x: 0, z: 0, w: 32, d: 26, floors: 2, fh: 4.6, style: 'glass', pal, roof: 'flat', gf: 'door', noStuff: true, parapet: .6, litK: 1.4 });
    P.vols.push({ x: 0, z: -1, w: 20, d: 19, floors: tn, fh: 3.7, y0: 9.2, style: 'glass', pal, roof: 'flat', noStuff: true, parapet: 1.4, litK: 1.2 });
    P.w = 44; P.d = 38; P.h = 9.2 + tn * 3.7 + 8;
    P.deco = () => {
      const B = S.B, top = 9.2 + tn * 3.7;
      B.box(col('#39424b', .5, .6), 11, 3.4, 10, 0, top, -1); B.cyl(M_.steel(), .14, 9, 3, top + 3.4, -3); mesh(S.g, 'sph', col('#ff2b2b', .4, 0, { emissive: '#ff1a1a', emissiveIntensity: S.L.night > .3 ? 4 : .4 }), .5, .5, .5, 3, top + 12.5, -3, false);
      if (S.L.night > .3) S.glows.push([3, top + 12.5, -3, 3, '#ff3b3b', .9]);
      if (q === 'luks' || n >= 18) mesh(S.g, 'disc', M_.tex('heli', .8), 8, 1, 8, -5.5, top + .06, 4.5, false);
      B.box(col('#cfc9bd', .9), 44, .1, 38, 0, 0, 0); for (let i = 0; i < 6; i++) { tree(B, R, -19 + i * 7.6, 16.5, .8); B.box(col('#8d8a84', .9), 1.6, .5, 1.6, -19 + i * 7.6, 0, 16.5); }
      B.box(M_.steel(), 8, .2, 3.4, 0, 4.2, 14.6); B.box(M_.steel(), .2, 4.2, .2, -3.8, 0, 16.1); B.box(M_.steel(), .2, 4.2, .2, 3.8, 0, 16.1);
      for (let i = 0; i < 3; i++) B.cyl(col('#3a4047', .4, .7), .09, 9, -19, 0, -13 + i * 3);
    };
  } else if (t === 'avm') {
    const n = fl(3, 6), pal = pick(R, PAL.mall), h = n * 5.2;
    P.vols.push({ x: 0, z: -2, w: 48, d: 30, floors: n, fh: 5.2, style: 'ribbon', pal, roof: 'flat', few: true, noStuff: true, parapet: 1.2 });
    P.vols.push({ x: 0, z: 15.5, w: 16, d: 6, floors: Math.min(n, 2), fh: 5.2, style: 'glass', pal: PAL.glass[0], roof: 'flat', gf: 'door', noStuff: true, parapet: .5, litK: 2 });
    P.w = 76; P.d = 62; P.h = h + 3;
    P.deco = () => {
      const B = S.B; sign(S, 'AVM', 11, 2.8, 0, Math.min(n, 2) * 5.2 + 1.9, 18.3, 0, pal.accent);
      mesh(S.g, 'prism', col('#a9d2e8', .08, .5, { transparent: true, opacity: .75 }), 26, 2.6, 9, 0, h, -2); for (let i = 0; i < 5; i++) B.box(col('#d9dcde', .6, .3), 2.2, 1.4, 1.8, -18 + i * 2.8, h, -11);
      mesh(S.g, 'plane', mat('asphalt1', () => new T.MeshStandardMaterial({ map: repTex(TX.asphalt(), 8, 4), roughness: .95 })), 72, 1, 14, 0, .04, 25, false);
      for (let i = 0; i < 20; i++) { B.box(M_.white(), .14, .02, 4.6, -34 + i * 3.6, .05, 25.6); if (R() < .62) car(B, R, -32.2 + i * 3.6, 25.6, Math.PI / 2 * (R() < .5 ? 1 : -1)); }
      for (let i = 0; i < 4; i++) { B.cyl(M_.steel(), .07, 9, -27 + i * 2.4, 0, 19.5); B.put('box', col(pick(R, ['#c0392b', '#2e86c1', '#f1c40f', '#27ae60']), .8), 1.5, .9, .04, -26.2 + i * 2.4, 8.3, 19.5); }
      for (let i = 0; i < 7; i++) tree(B, R, -33 + i * 11, 33, .9);
    };
  } else if (t === 'dukkan') {
    const n = fl(2, 5), pal = pick(R, PAL.apt);
    P.vols.push({ x: 0, z: 0, w: 24, d: 12, floors: n, fh: 3.3, style: 'apt', pal, roof: 'flat', gf: 'shop', balc: false });
    P.w = 34; P.d = 24; P.h = n * 3.3 + 3;
    P.deco = () => { const B = S.B; B.box(col('#cfc9bd', .9), 34, .1, 8, 0, 0, 10); for (let i = 0; i < 4; i++) { tree(B, R, -13 + i * 8.6, 11, .7); B.box(M_.wood(), 1.8, .45, .5, -9 + i * 8.6, 0, 9.2); } for (let i = 0; i < 4; i++) person(B, R, -9 + R() * 18, 0, 8 + R() * 3, false); };
  } else if (t === 'okul') {
    const n = fl(3, 4), pal = pick(R, PAL.school), o = { floors: n, fh: 3.5, style: 'ribbon', pal, roof: 'hip', noStuff: true };
    P.vols.push(Object.assign({ x: 0, z: -6, w: 40, d: 11, gf: 'door' }, o, { roof: 'gable' })); P.vols.push(Object.assign({ x: -14.5, z: 4.5, w: 11, d: 10 }, o)); P.vols.push(Object.assign({ x: 14.5, z: 4.5, w: 11, d: 10 }, o));
    P.w = 60; P.d = 46; P.h = n * 3.5 + 5;
    P.deco = () => {
      const B = S.B; B.box(col('#cfc9bd', .9), 60, .08, 46, 0, 0, 2); mesh(S.g, 'plane', M_.tex('court', .9), 22, 1, 12.4, 0, .1, 12, false);
      for (const sx of [-10.4, 10.4]) { B.cyl(M_.steel(), .08, 3.2, sx, 0, 12); B.box(M_.white(), .08, 1.1, 1.8, sx * .97, 2.6, 12); }
      B.cyl(M_.steel(), .09, 11, -22, 0, 16); const f = new T.Mesh(new T.PlaneGeometry(4.2, 2.8), mat('flagm', () => new T.MeshStandardMaterial({ map: TX.flag(), side: T.DoubleSide, roughness: .8 }))); f.position.set(-19.85, 9.5, 16); f.castShadow = true; S.g.add(f); S.anim.push((tt) => { f.rotation.y = Math.sin(tt * 1.7) * .12; });
      B.box(M_.steel(), 9, .18, 3, 0, 3.6, .9); B.box(M_.steel(), .18, 3.6, .18, -4.2, 0, 2.2); B.box(M_.steel(), .18, 3.6, .18, 4.2, 0, 2.2);
      hedge(B, -30, 24.5, -4, 24.5); hedge(B, 4, 24.5, 30, 24.5); for (let i = 0; i < 6; i++) tree(B, R, -27 + i * 10.8, 21, .9); for (let i = 0; i < 6; i++) person(B, R, -8 + R() * 16, 0, 8 + R() * 8, false);
    };
  } else if (t === 'hastane') {
    const n = fl(6, 10), pal = PAL.hosp[0];
    P.vols.push({ x: 0, z: -5, w: 44, d: 16, floors: n, fh: 3.8, style: 'ribbon', pal, roof: 'flat', noStuff: true, parapet: 1.1, tint: '#6aa9c9' });
    P.vols.push({ x: 0, z: 9.5, w: 28, d: 13, floors: 2, fh: 4, style: 'ribbon', pal, roof: 'flat', gf: 'door', noStuff: true, parapet: .8 });
    P.w = 66; P.d = 52; P.h = n * 3.8 + 4;
    P.deco = () => {
      const B = S.B, top = n * 3.8; mesh(S.g, 'disc', M_.tex('heli', .8), 11, 1, 11, 11, top + .08, -5, false); for (let i = 0; i < 4; i++) B.box(col('#d9dcde', .6, .3), 2.2, 1.5, 1.8, -17 + i * 3, top, -8);
      sign(S, 'HASTANE', 12, 2.4, 0, 8 + 1.7, 15.2, 0, '#1f6fb2'); sign(S, 'ACİL', 4.6, 1.5, 9.6, 4.9, 17.2, 0, '#c0392b');
      B.box(col('#c0392b', .6), 9, .25, 5, 9.6, 3.9, 18.4); B.box(M_.steel(), .2, 3.9, .2, 5.6, 0, 20.6); B.box(M_.steel(), .2, 3.9, .2, 13.6, 0, 20.6);
      B.box(col('#cfc9bd', .9), 66, .08, 52, 0, 0, 1); B.at(9.6, 0, 19.4, 0); B.box(M_.white(), 5.2, 2.1, 2.1, 0, .5, 0); B.box(col('#c0392b', .6), 5.22, .32, 2.12, 0, 1.3, 0); B.box(M_.glassDark(), 1.1, .8, 1.9, 2.1, 1.7, 0); for (const wx of [1.6, -1.6]) for (const wz of [1, -1]) B.put('cyl', M_.dark(), .8, .26, .8, wx, .4, wz, Math.PI / 2, 0, 0); B.at();
      for (let i = 0; i < 9; i++) { B.box(M_.white(), .14, .02, 4.6, -30 + i * 3.4, .1, 23.6); if (R() < .6) car(B, R, -28.3 + i * 3.4, 23.6, Math.PI / 2); }
      for (let i = 0; i < 6; i++) tree(B, R, -30 + i * 12, -20, 1, R() < .4);
    };
  } else if (t === 'fabrika') {
    const n = fl(1, 3), pal = pick(R, PAL.metal), hh = 8.5 + (n - 1) * 3;
    P.vols.push({ x: 4, z: -3, w: 46, d: 26, floors: 1, fh: hh, style: 'metal', pal, roof: 'saw', gf: 'door' });
    P.vols.push({ x: -25, z: 5, w: 11, d: 12, floors: 2, fh: 3.4, style: 'ribbon', pal: PAL.mall[1], roof: 'flat', gf: 'door', noStuff: true });
    P.w = 78; P.d = 54; P.h = hh + 14;
    P.deco = () => {
      const B = S.B; B.box(col('#bdb8ae', .95), 78, .08, 54, 0, 0, 0);
      for (const [cx, cz, chh] of [[22, -12, 24], [26.5, -12, 20]]) { const st = mat('stripem', () => new T.MeshStandardMaterial({ map: repTex(TX.stripe(), 1, 2), roughness: .8 })); mesh(S.g, 'cyl', st, 1.9, chh, 1.9, cx, chh / 2, cz); mesh(S.g, 'cyl', M_.dark(), 2.1, .4, 2.1, cx, chh, cz); S.smoke.push([cx, chh + .6, cz]); }
      for (let i = 0; i < 3; i++) { B.cyl(col('#c9cfd4', .35, .8), 2.3, 11, -14 + i * 5.2, 0, -19.5); B.put('cone', col('#aab2b8', .35, .8), 4.6, 1.8, 4.6, -14 + i * 5.2, 11.9, -19.5); }
      truck(B, R, 0, 15.5, Math.PI / 2 + .02, 'box'); truck(B, R, 14, 15.5, Math.PI / 2, 'box', '#2f6fae'); truck(B, R, 30, 20, .1, 'dump');
      for (let i = 0; i < 7; i++) B.box(col(pick(R, ['#c0392b', '#1f6fb2', '#2e8b57', '#d68910', '#7f8c8d']), .7, .3), 6, 2.6, 2.4, -30 + (i % 4) * 6.3, i > 3 ? 2.6 : 0, 21);
      for (let i = 0; i < 6; i++) B.box(M_.tex('bricks'), 1.2, 1, 1.2, 22 + (i % 3) * 1.6, 0, 6 + Math.floor(i / 3) * 1.6);
      B.at(0, 0, 0, 0); for (let i = 0; i < 26; i++) { B.box(M_.steel(), .08, 2.2, .08, -39 + i * 3.12, 0, 27); } B.box(M_.steel(), 78, .06, .06, 0, 2.1, 27); B.box(M_.steel(), 78, .06, .06, 0, 1.1, 27);
      for (let i = 0; i < 5; i++) tree(B, R, -36 + i * 5, 24, .8, true); for (let i = 0; i < 4; i++) person(B, R, 8 + R() * 14, 0, 11 + R() * 5);
    };
  } else if (t === 'karma') {
    const n = fl(14, 25), pn = n >= 20 ? 4 : 3, mall = pick(R, PAL.mall), cam = PAL.glass[Math.floor(R() * 3)], ev = q === 'luks' ? pick(R, PAL.lux) : q === 'ekonomik' ? pick(R, PAL.eco) : PAL.apt[[0, 2, 3, 5][Math.floor(R() * 4)]], tk = [.3, 1], tn = n - pn, fz = 4.3, ys = 4.8 + (pn - 1) * fz;
    P.vols.push({ x: 0, z: 0, w: 50, d: 30, floors: 1, fh: 4.8, style: 'apt', pal: q === 'luks' ? PAL.lux[0] : mall, roof: 'flat', gf: 'shop', noStuff: true, parapet: .3, litK: 1.6, k: [0, .1] });
    P.vols.push({ x: 0, z: -.6, w: 48, d: 28, floors: pn - 1, fh: fz, y0: 4.8, style: 'ribbon', pal: mall, litK: 1.7, k: [.1, .3], roof: 'flat', noStuff: true, parapet: 1.1, tint: '#6aa9c9' });
    P.vols.push({ x: -13.5, z: -4.5, w: 15, d: 15, floors: tn, fh: 3.15, y0: ys, style: 'apt', pal: ev, roof: 'flat', balc: true, k: tk, parapet: 1 });
    P.vols.push({ x: 13, z: -4, w: 16, d: 14.5, floors: Math.max(2, Math.round(tn * .74)), fh: 3.4, y0: ys, style: 'glass', pal: cam, k: tk, loft: { e: 3.6, ribs: 12, tac: 'egik', tacH: 4, ribR: .16 } });
    if (n >= 12) P.vols.push({ x: 0, z: -8, w: 9.6, d: 10, floors: Math.max(2, Math.round(tn * .46)), fh: 3.15, y0: ys, style: 'apt', pal: ev, roof: 'flat', balc: false, k: tk, noStuff: true });
    P.w = 62; P.d = 46; P.h = ys + tn * 3.15 + 4; P.camH = 21;
    P.deco = () => {
      const B = S.B, nt = S.L.night > .3, at = (x, z, f) => { B.at(x, ys, z); f(); B.at(); };
      B.box(col('#cfc9bd', .9), 62, .1, 46, 0, 0, 0);
      // Teras bahçe
      mesh(S.g, 'plane', M_.tex('grass'), 45.6, 1, 25.6, 0, ys + .06, -.6, false); B.box(M_.wood(), 15, .16, 6.4, 0, ys + .06, 8.6); mesh(S.g, 'plane', mat('waterm', () => new T.MeshStandardMaterial({ map: TX.water(), roughness: .06, metalness: .3, envMapIntensity: 1.6 })), 8, 1, 3.2, -1.6, ys + .3, 8.9, false); B.box(col('#e9e4d8', .8), 8.8, .16, 4, -1.6, ys + .1, 8.9);
      for (const [x, z, s] of [[-21, 7, .75], [-16.4, 9.8, .6], [-10.6, 8, .7], [10.4, 9.4, .65], [15.2, 7.6, .75], [20.4, 9, .65], [22, -10, .7], [-22, -10, .6], [2, 2.6, .6]]) at(x, z, () => tree(B, R, 0, 0, s));
      for (const [ax, az] of [[4.6, 6], [8, 6], [4.6, 10.6], [8, 10.6]]) B.box(M_.wood(), .16, 2.6, .16, ax, ys, az); for (let i = 0; i < 7; i++) B.box(M_.wood(), .12, .14, 5.2, 4.4 + i * .63, ys + 2.6, 8.3); for (let i = 0; i < 4; i++) at(-5 + i * 3.4 + R(), 6.4 + R() * 1.2, () => person(B, R, 0, 0, 0, false));
      for (let i = 0; i < 10; i++) B.box(col('#3d7a3a', 1), 3.6, .7, .8, -20 + i * 4.45, ys + .1, 12);
      // Çarşı girişi, meydan
      B.box(col('#39424b', .4, .6), 11, .3, 4.4, 0, 4.7, 16.4); for (const q of [-4.8, 4.8]) B.box(col('#39424b', .4, .6), .3, 4.7, .3, q, 0, 18.2); { const cam = P.vols[3].pal, hol = { x: 0, z: 13.2, w: 17, d: 7, floors: 1, fh: ys + 1.2, pal: cam, loft: { e: 2.6 } }, mm = col(cam.mull, .35, .7); ownMesh(S, loftGeo(hol, [[0, 0, 0], [1, 0, 0]], { ur: 2, vr: .3, renk: 1 }), facade('glass', 7, 4, cam, S.sd + 5, { lit: S.L.lit * 2, px: 48 })); ownMesh(S, loftGeo(hol, null, { bands: [[1, 0, .45, .5, 1]] }), mm); for (let k = 0; k < LK; k += 2) B.rod(mm, loftPt(hol, k, 0, .1), loftPt(hol, k, 1, .1), .08); }
      sign(S, 'ÇARŞI', 8, 2, 0, 6.1, 18.3, 0, mall.accent); for (const [x, c] of [[-16.5, '#1f6fb2'], [16.5, '#d9822b']]) { B.box(M_.dark(), 9.4, 5.4, .3, x, 6.6, 13.6); B.box(col(c, .5, 0, nt ? { emissive: c, emissiveIntensity: .9 } : null), 9, 5, .1, x, 6.8, 13.8); B.put('cyl', col('#ffffff', .5, 0, nt ? { emissive: '#ffffff', emissiveIntensity: .6 } : null), 2.6, .1, 2.6, x - 2, 9.3, 13.86, Math.PI / 2, 0, 0); for (let i = 0; i < 3; i++) B.box(col('#ffffff', .5), 3.2 - i * .7, .34, .1, x + 1.9, 10 - i * .8, 13.84); }
      suHavuz(S, -17, 19.6, 9, 2.6); fiskiye(S, -19, 19.6, 1.8); fiskiye(S, -15, 19.6, 1.8); for (const x of [-28, -9, 9, 16, 23, 28]) { B.box(col('#8d8a84', .9), 1.7, .5, 1.7, x, 0, 20); tree(B, R, x, 20, .7); } for (const x of [12.4, 19.6]) bank(B, x, 19.2, 0);
      for (const x of [22, 25.4]) { B.cyl(M_.steel(), .05, 2.5, x - 8, 0, 17.4); B.put('cone', col('#c94f3d', .9), 2.8, .7, 2.8, x - 8, 2.6, 17.4); B.cyl(M_.wood(), .6, .75, x - 8, 0, 17.4); } for (let i = 0; i < 9; i++) person(B, R, -22 + R() * 44, 0, 17 + R() * 5, false);
      car(B, R, 28.4, 6, Math.PI / 2); car(B, R, 28.4, -2, Math.PI / 2); for (const x of [-28, 28]) tree(B, R, x, -16, 1); if (nt) { S.pools.push([0, 18, 22, '#ffd98a', .5], [18, 18, 16, '#ffd98a', .4]); S.glows.push([-1.6, ys + 1, 8.9, 14, '#59d7ff', .35]); }
    };
  } else if (t === 'gokdelen') {
    const n = fl(40, 60), pal = q === 'luks' ? PAL.glass[Math.floor(R() * 2) * 3] : PAL.glass[Math.floor(R() * 3)], H = kuleH(n) * (S.bare ? .8 : 1), fh = H / n, yon = R() < .5 ? 1 : -1, tw = yon * (1.15 + R() * .35), A = S.bare ? 11 : 17, isik = pick(R, ['#ffe0a6', '#a8d4ff', '#ffd08a']);
    P.vols.push({ x: 0, z: 0, w: 32, d: 32, floors: n, fh, style: 'glass', pal, k: [.06, 1], loft: { e: 4.2, a: .1, tw, s: (u) => 1 - .36 * Math.pow(u, 1.3) + .13 * Math.exp(-u * 26), ribs: 8, rib0: 6, ribR: .3, tac: 'kanat', tacH: 17, anten: A, isik } });
    P.vols.push({ x: -21.5, z: -4, w: 15, d: 22, floors: 2, fh: 4.6, style: 'glass', pal, noStuff: true, parapet: .8, litK: 1.8, k: [0, .12], loft: { e: 8 } });
    P.w = 66; P.d = 50; P.h = H + 16 + A * 1.05; P.camH = 22; P.kule = true;
    P.deco = () => {
      const B = S.B, nt = S.L.night > .3, tas = col('#d3cdc1', .85);
      B.box(tas, 66, .1, 50, 0, 0, 0); mesh(S.g, 'disc', col('#e6e1d6', .8), 46, 1, 46, 0, .13, 1, false); mesh(S.g, 'disc', col('#b9b2a4', .85), 42.5, 1, 42.5, 0, .15, 1, false);
      // Giriş saçağı
      const cm = col('#e8edf0', .3, .5); B.put('cyl', cm, 17, .4, 9, 0, 6.2, 18.4); B.put('cyl', col(nt ? '#fff0c8' : '#f3efe4', .4, 0, nt ? { emissive: '#ffdf9c', emissiveIntensity: 2.4 } : null), 15.6, .1, 7.8, 0, 5.94, 18.4); for (const x of [-6, 6]) B.rod(M_.steel(), [x, 0, 20.6], [x * .8, 6.2, 19.6], .2); B.box(M_.glassDark(), 9, 5, 1.4, 0, .1, 17.4); for (let i = 0; i < 5; i++) B.box(cm, .14, 5, 1.6, -4.4 + i * 2.2, .1, 17.45);
      for (const s of [-1, 1]) { suHavuz(S, s * 19, 21, 13, 4, isik); for (let i = 0; i < 4; i++) fiskiye(S, s * 19 - 4.6 + i * 3.1, 21, 1.6 + (i % 2) * .8); }
      for (const x of [20, 25, 30]) for (const z of [-15, -7.5, 0, 7.5]) { B.box(col('#e0dbcf', .85), 3, .55, 3, x + 1, 0, z); tree(B, R, x + 1, z, .85); } for (const x of [-28, -23, -10, 10]) tree(B, R, x, x < -20 ? 11 : -19, .95);
      for (let i = 0; i < 10; i++) person(B, R, -14 + R() * 28, .1, 18 + R() * 4.4 * (R() < .5 ? -1 : 1) + 1, false); car(B, '', 5.4, 23.6, 0, '#14181d'); car(B, '', -5.4, 23.6, 0, '#f4f4f2'); for (const x of [-26, 25]) bank(B, x, 13.4, 0);
      if (nt) { S.pools.push([0, 17, 30, isik, .55], [-12, 0, 30, isik, .35], [14, 0, 30, isik, .35]); for (const x of [-10, 10]) { S.glows.push([x, 1, 17, 4, isik, .8]); } }
    };
  } else if (t === 'fuar') {
    const n = fl(2, 3), fh = [9.5, 6.4, 5.4][n - 1], hf = n * fh, pal = PAL.glass[Math.floor(R() * 3)], ren = pick(R, ['#e8743b', '#1f8fb5', '#c0395b', '#3b9a63']), C = { x: 0, z: -4, w: 80, d: 42 }, faz = R() < .5 ? 0 : Math.PI, dy = (x, z) => hf + 5.3 + 2.5 * Math.sin(x / 80 * Math.PI * 3.1 + faz) + 1.7 * Math.sin((z + 4) / 42 * Math.PI) + (z + 4) * .06;
    P.vols.push({ x: 0, z: -6, w: 68, d: 30, floors: n, fh, style: 'glass', pal, roof: 'flat', noStuff: true, parapet: .2, litK: 1.9 });
    P.w = 88; P.d = 66; P.h = hf + 9.5; P.camH = 17; P.dim = { w: 80, d: 44, h: hf + 8, cx: 0, cz: -1 }; P.dimB = { w: 86, d: 54, h: hf + 9, cx: 0, cz: 0 }; P.crane = false;
    const direk = (x, m) => { const B = S.B; for (const s of [-1, 1]) { const z = s > 0 ? 15.4 : -23.4, y = dy(x, z) - .8; B.rod(m, [x, 0, z - s * 1.6], [x - 1.5, y, z], .24); B.rod(m, [x, 0, z - s * 1.6], [x + 1.5, y, z], .24); } }, makas = (x) => { const B = S.B, m = col('#d6a02c', .5, .5), N = 9; for (let i = 0; i < N; i++) { const a = -24 + i * 40 / N, b = a + 40 / N, y1 = dy(x, a), y2 = dy(x, b); B.rod(m, [x, y1 - .9, a], [x, y2 - .9, b], .14); B.rod(m, [x, y1 - 2.3, a], [x, y2 - 2.3, b], .14); B.rod(m, [x, i % 2 ? y1 - .9 : y1 - 2.3, a], [x, i % 2 ? y2 - 2.3 : y2 - .9, b], .08); } };
    const cati = () => {
      const pal = P.vols[0].pal, pm = col(pal.g0, .1, .7), B = S.B, sk = S.sk; dalgaCati(S, { ...C, y: dy, kenar: sk && sk.edge.length ? col(sk.edge[0], .35, .4, sk.shine ? { emissive: sk.edge[0], emissiveIntensity: sk.shine } : null) : null });
      // Çatı ile gövde arası cam bant
      const g = new T.BufferGeometry(), pos = [], idx = [], per = [[-34, 9], [34, 9], [34, -21], [-34, -21], [-34, 9]]; for (let e = 0; e < 4; e++) { const N = e % 2 ? 8 : 26, st = pos.length / 3; for (let i = 0; i <= N; i++) { const x = lerp(per[e][0], per[e + 1][0], i / N), z = lerp(per[e][1], per[e + 1][1], i / N); pos.push(x, hf, z, x, dy(x, z) - .7, z); if (i) { const a = st + i * 2 - 2; idx.push(a, a + 2, a + 3, a, a + 3, a + 1); } if (!S.bare) B.box(col(pal.mull, .35, .7), .16, dy(x, z) - .7 - hf, .16, x, hf, z); } }
      g.setAttribute('position', new T.Float32BufferAttribute(pos, 3)); g.setIndex(idx); g.computeVertexNormals(); const nt = S.L.night > .3; ownMesh(S, g, nt ? col('#8a7a58', .2, .4, { emissive: '#ffd48a', emissiveIntensity: .75 }) : pm);
      for (let i = 0; i < 9; i++) direk(-36 + i * 9, M_.white());
    };
    P.always = () => { // inşaatta çelik makaslar sırayla kurulur
      if (S.done) return cati(); const b = S.built, m = col('#d6a02c', .5, .5); if (S.fin > .45) return cati();
      const k = Math.floor(b * 9 + .01); for (let i = 0; i < k; i++) { const x = -36 + i * 9; direk(x, m); makas(x); if (i) for (const z of [-22, -10, 2, 14]) S.B.rod(m, [x - 9, dy(x - 9, z) - .9, z], [x, dy(x, z) - .9, z], .1); }
    };
    P.deco = () => {
      const B = S.B, nt = S.L.night > .3; B.box(col('#d3cdc1', .85), 88, .1, 66, 0, 0, 0); for (let i = 0; i < 9; i++) B.box(col('#b9b2a4', .85), .5, .02, 20, -32 + i * 8, .1, 22);
      // Cam giriş holü
      const pal = P.vols[0].pal, h2 = Math.min(hf - .6, 8), hol = { x: 0, z: 9, w: 24, d: 14, floors: 1, fh: h2, style: 'glass', pal, loft: { e: 2.2 } }; ownMesh(S, loftGeo(hol, [[0, 0, 0], [1, 0, 0]], { ur: 2, vr: .5, renk: 1 }), facade('glass', 9, 2, pal, S.sd + 3, { lit: S.L.lit * 2, px: 48 })); ownMesh(S, loftGeo(hol, null, { bands: [[1, 0, .5, 1.2, 2]] }), col('#eef1f3', .4, .3)); for (let k = 0; k < LK; k += 2) B.rod(col(pal.mull, .35, .7), loftPt(hol, k, 0, .1), loftPt(hol, k, 1, .1), .08);
      B.box(M_.glassDark(), 6, 3.4, .6, 0, .1, 16); for (const x of [-3, -1, 1, 3]) B.box(M_.white(), .14, 3.4, .7, x, .1, 16.05); sign(S, 'FUAR', 9, 2.3, 0, h2 + 1.8, 16.4, 0, ren);
      for (let i = 0; i < 10; i++) if (Math.abs(i - 4.5) > 1) flama(S, -36 + i * 8, 21.4, 11, [ren, '#f2f2ee', '#2d5f8a'][i % 3]);
      for (let i = 0; i < 4; i++) bus(B, i < 2 ? -33 + i * 13.5 : 7 + i * 6.8 + (i - 2) * 6.7, 28.6, i % 2 ? 0 : 0, ['#f4f4f2', '#1f6fb2', ren, '#f4f4f2'][i]);
      suHavuz(S, -20, 16.8, 14, 3); suHavuz(S, 20, 16.8, 14, 3); for (const x of [-25, -20, -15, 15, 20, 25]) fiskiye(S, x, 16.8, 2.2);
      for (let i = 0; i < 20; i++) person(B, R, -26 + R() * 52, .1, 19.4 + R() * 6.4, false); for (const x of [-41, -33, 33, 41]) tree(B, R, x, x % 2 ? 24.4 : 25, .9); for (let i = 0; i < 7; i++) tree(B, R, -39 + i * 13, -29.4, 1); for (const x of [-41, 41]) for (const z of [-16, -4, 8]) tree(B, R, x, z, .85);
      if (nt) { S.pools.push([0, 20, 34, '#ffd98a', .6], [-26, 14, 26, '#ffd98a', .4], [26, 14, 26, '#ffd98a', .4]); S.glows.push([0, h2 + 2, 18, 18, '#ffdf9c', .28]); }
    };
  } else if (t === 'finans') {
    const n = fl(32, 50), H = kuleH(n) * (S.bare ? .74 : .82), fh = H / n, i0 = Math.floor(R() * 3), pl3 = (i) => PAL.glass[(i0 + i) % 3], n2 = Math.max(4, Math.round(n * .8)), n3 = Math.max(3, Math.round(n * .6)), isik = '#bfe0ff';
    P.vols.push({ x: -25, z: -3, w: 20, d: 20, floors: n, fh, style: 'glass', pal: pl3(0), loft: { e: 5, s: (u) => 1 - .16 * u * u, ribs: 16, ribR: .17, tac: 'egik', tacH: 13, isik } });
    P.vols.push({ x: -3, z: -14, w: 25, d: 14, floors: n2, fh, style: 'glass', pal: pl3(1), loft: { e: 2.1, a: -.25, ribs: 8, ribR: .2, tac: 'egik', tacH: 8, isik } });
    P.vols.push({ x: 29, z: 1, w: 20, d: 20, floors: n3, fh, style: 'glass', pal: pl3(2), loft: { e: 'uc', a: .5, tw: .7, s: (u) => 1 - .14 * u, ribs: 6, ribR: .26, tac: 'kanat', tacH: 8, anten: 7, isik } });
    P.w = 84; P.d = 54; P.h = H + 14; P.camH = 34; P.kule = true;
    const kopru = (a, b, f) => { // a ile b kulesi arasında cam köprü
      const B = S.B, y = f * fh, dx = b.x - a.x, dz = b.z - a.z, L = Math.hypot(dx, dz), ry = -Math.atan2(dz, dx), st = col('#e2e8ec', .35, .6), nt = S.L.night > .3; B.at((a.x + b.x) / 2, 0, (a.z + b.z) / 2, ry);
      const l = L - 12; B.box(st, l, .5, 4.4, 0, y - .5, 0); B.box(col(nt ? '#e9d3a0' : '#7fb0cc', .1, .5, nt ? { emissive: '#ffd690', emissiveIntensity: 1 } : null), l, 3, 3.8, 0, y, 0); B.box(st, l, .4, 4.4, 0, y + 3, 0); for (let i = 0; i <= 8; i++) { const u = -l / 2 + l * i / 8; for (const s of [-2, 2]) { B.box(st, .16, 3, .16, u, y, s); if (i) B.rod(st, [u - l / 8, y + (i % 2) * 3, s], [u, y + 3 - (i % 2) * 3, s], .08); } } B.at();
    };
    P.always = () => { const [a, b, c] = P.vols, var_ = (v, f) => S.done || Math.floor(S.fin * v.floors) > f + 1 || (S.fin === 0 && Math.floor(S.built * v.floors) > f + 1); const f1 = Math.round(n2 * .62), f2 = Math.round(n3 * .5); if (var_(a, f1) && var_(b, f1)) kopru(a, b, f1); if (var_(b, f2) && var_(c, f2)) kopru(b, c, f2); };
    P.deco = () => {
      const B = S.B, nt = S.L.night > .3; B.box(col('#d3cdc1', .85), 84, .1, 54, 0, 0, 0);
      mesh(S.g, 'disc', col('#e8e3d8', .8), 24, 1, 24, 2, .13, 11, false); mesh(S.g, 'disc', col('#aca596', .85), 21, 1, 21, 2, .15, 11, false);
      // Havuzlu meydan
      const wm = mat('waterm', () => new T.MeshStandardMaterial({ map: TX.water(), roughness: .06, metalness: .3, envMapIntensity: 1.6 })); B.cyl(col('#f0ece2', .7), 7.4, .55, 2, 0, 11); mesh(S.g, 'disc', wm, 13.6, 1, 13.6, 2, .58, 11, false); B.cyl(col('#f0ece2', .7), 1.7, 1.1, 2, 0, 11); fiskiye(S, 2, 11, 4.6); for (let i = 0; i < 8; i++) { const a = i / 8 * Math.PI * 2; fiskiye(S, 2 + Math.sin(a) * 4.6, 11 + Math.cos(a) * 4.6, 1.7); }
      // Girişler
      const cm = col('#eef1f3', .35, .4), lm = col(nt ? '#fff0c8' : '#f3efe4', .4, 0, nt ? { emissive: '#ffdf9c', emissiveIntensity: 2.4 } : null); for (const [x, z, ry] of [[-25, 8.6, 0], [-3, -5.6, 0], [27.6, 11.4, 0]]) { B.at(x, 0, z, ry); B.box(M_.glassDark(), 6, 4, 2.6, 0, .1, -1.4); B.box(cm, 8.4, .35, 4.6, 0, 4.4, .2); B.box(lm, 7.6, .08, 3.8, 0, 4.3, .2); for (const s of [-3.7, 3.7]) B.cyl(cm, .14, 4.4, s, 0, 2); for (const s of [-1, 1]) B.box(cm, .12, 4, .1, s * 1.4, .1, 0); B.at(); }
      for (const [x, z] of [[-37, 9], [-37, 0], [-37, -9], [-30, 16], [-23, 16], [-15, 16], [39.4, -9], [39.4, -17], [27, -18], [-20, -21], [-31, -21], [36, 21], [18, 22], [-12, 22.6], [-31, 22.6]]) { B.box(col('#e0dbcf', .85), 2.4, .5, 2.4, x, 0, z); tree(B, R, x, z, .85); }
      for (const [x, z, r] of [[-7.6, 11, Math.PI / 2], [2, 21, Math.PI], [11.6, 11, -Math.PI / 2]]) bank(B, x, z, r); for (let i = 0; i < 12; i++) person(B, R, -22 + R() * 40, .1, 18.6 + R() * 5, false); sign(S, 'FİNANS', 8, 1.8, -20, 1.2, 21.4, 0, '#143a5c');
      if (nt) { S.pools.push([2, 11, 26, '#59d7ff', .7], [-23, 11, 22, '#ffd98a', .5], [23, 13, 20, '#ffd98a', .5], [-1, -3, 18, '#ffd98a', .4]); for (let i = 0; i < 6; i++) { const a = i / 6 * Math.PI * 2; S.glows.push([2 + Math.sin(a) * 7.6, .9, 11 + Math.cos(a) * 7.6, 2, '#9fe4ff', .9]); } }
    };
  } else if (t === 'park') {
    P.w = 32; P.d = 22; P.h = 5; P.crane = false; P.camH = 9.5; P.always = () => parkScene(S, P);
  } else if (t === 'yol') {
    P.road = true; P.w = 64; P.d = 22; P.h = 8; P.crane = false; P.camH = 15;
  } else {
    const n = fl(t === 'apartman' ? 5 : 3, 14), w = 15 + Math.floor(R() * 3) * 2, d = 13 + Math.floor(R() * 2) * 1.5;
    P.vols.push({ x: 0, z: 0, w, d, floors: n, fh: 3, style: 'apt', pal: aptPal, roof: n <= 3 && q !== 'luks' ? 'hip' : 'flat', gf: q === 'luks' ? 'door' : (R() < .55 ? 'shop' : 'door'), balc: true });
    P.w = w + 14; P.d = d + 13; P.h = n * 3 + 3;
    P.deco = () => {
      const B = S.B; mesh(S.g, 'plane', M_.tex('grass'), P.w - 1, 1, 5, 0, .06, -d / 2 - 3.6, false); mesh(S.g, 'plane', M_.tex('grass'), 5, 1, P.d - 1, -w / 2 - 4, .06, 0, false);
      B.box(col('#cfc9bd', .9), P.w, .08, P.d, 0, 0, 0); tree(B, R, -w / 2 - 4, d / 2 + 2, .9); tree(B, R, -w / 2 - 4.4, -d / 2 + 1, 1, R() < .4); tree(B, R, w / 2 + 4, -d / 2 - 3, 1); tree(B, R, 0, -d / 2 - 4, .9, R() < .4);
      hedge(B, w / 2 + 1.2, d / 2 + 4, w / 2 + 6.4, d / 2 + 4); car(B, R, w / 2 + 4, 0, Math.PI / 2); if (R() < .6) car(B, R, w / 2 + 4, 5.2, Math.PI / 2);
      B.box(M_.wood(), 1.8, .45, .5, -w / 2 - 3.6, 0, d / 2 + 4.6); for (let i = 0; i < 2; i++) person(B, R, -3 + R() * 6, 0, d / 2 + 2 + R() * 3, false);
    };
  }
  return P;
}
function roadScene(S, P) {
  const B = S.B, R = S.R, done = S.done, k = done ? 1 : clamp(S.pct), LEN = S.bare ? 62 : 260, x0 = -LEN / 2, xe = done ? LEN / 2 : -34 + 68 * k, len = xe - x0, xm = (x0 + xe) / 2;
  mesh(S.g, 'box', mat('roadbase', () => new T.MeshStandardMaterial({ map: repTex(TX.soil(), 30, 3), roughness: 1 })), LEN, .12, 21, 0, .06, 0, false);
  const am = mat('asphalt2', () => new T.MeshStandardMaterial({ map: repTex(TX.asphalt(), 36, 3), roughness: .9 })), yl = col('#f4d21f', .8), curb = col('#c9c6bd', .9);
  mesh(S.g, 'box', am, len, .26, 17, xm, .2, 0);
  B.box(curb, len, .34, 1.7, xm, .2, 0); B.box(col('#5f8f45', 1), len - .6, .1, 1.2, xm, .52, 0);
  for (const sz of [8.7, -8.7]) { B.box(M_.white(), len, .02, .2, xm, .34, sz * .94); B.box(yl, len, .02, .16, xm, .34, Math.sign(sz) * 1.15); for (let x = x0 + 2; x < xe - 3; x += 7) B.box(M_.white(), 3, .02, .16, x, .34, Math.sign(sz) * 4.6); B.box(M_.steel(), len, .32, .08, xm, .78, sz); for (let x = x0; x < xe; x += 4) B.box(M_.steel(), .12, .8, .12, x, .3, sz); }
  for (let x = x0 + 8; x < xe - 2; x += 22) { B.cyl(col('#4a4f55', .5, .7), .09, 8.5, x, .5, 0); B.box(col('#4a4f55', .5, .7), .1, .1, 5.4, x, 8.9, 0); const on = S.L.night > .3; for (const sz of [2.5, -2.5]) { B.box(col(on ? '#fff3cf' : '#d9dde0', .3, 0, on ? { emissive: '#ffe9b0', emissiveIntensity: 3 } : null), .26, .1, .6, x, 8.82, sz); if (on) { S.glows.push([x, 8.7, sz, 3.4, '#ffe3a0', .9]); S.pools.push([x, sz * 1.8, 15, '#ffd98a', .45 * S.L.night]); } } if (done || x < xe - 12) tree(B, R, x + 11, 0, .5); }
  for (const sz of [11.2, -11.2]) { mesh(S.g, 'box', mat('pav2', () => new T.MeshStandardMaterial({ map: repTex(TX.paver(), 70, 1), roughness: .95 })), LEN, .2, 3, 0, .1, sz); for (let i = 0; i < 12; i++) { const tx = x0 + 14 + i * 21, k1 = R(), k2 = R(); if (tx < LEN / 2 - 3 && !S.clear(tx, sz, 3)) tree(B, R, tx, sz, .85 + k1 * .3, k2 < .2); } }
  if (done) {
    // Yaya üst geçidi ve yön tabelası
    const bx = 12, st = col('#7d8790', .5, .6);
    B.box(st, 3, .4, 26, bx, 6.2, 0); B.box(col('#2f6fae', .6, .3), 3.3, .16, 26.4, bx, 9.1, 0); for (const sz of [12.6, -12.6, 0]) { B.box(st, .5, 6.2, .5, bx - 1.1, 0, sz * (sz ? 1 : 0)); B.box(st, .5, 6.2, .5, bx + 1.1, 0, sz); } for (const sx of [-1.45, 1.45]) { B.box(M_.rail(), .06, 1.1, 26, bx + sx, 6.6, 0); for (let z = -12; z <= 12; z += 3) B.box(st, .1, 2.6, .1, bx + sx, 6.6, z); }
    for (const sz of [1, -1]) for (let i = 0; i < 12; i++) B.box(st, 2.6, .28, .9, bx + 3.3 + i * .0, 6 - i * .5, sz * (13.4 + i * .86));
    B.box(st, .4, 8, .4, -22, 0, 9.6); B.box(st, .4, 8, .4, -22, 0, -9.6); B.box(st, .4, .5, 19.6, -22, 7.7, 0); sign(S, 'ANKARA', 6.4, 2, -22.2, 9.2, -4.6, -Math.PI / 2, '#1e8449'); sign(S, 'İSTANBUL', 6.4, 2, -22.2, 9.2, 4.6, -Math.PI / 2, '#1e8449');
    for (let i = 0; i < 9; i++) { const kx = R(), kz = R(), cx = -70 + i * 16 + kx * 6; if (Math.abs(cx) < LEN / 2 - 4) car(B, R, cx, kz < .5 ? 2.9 : 6.3, 0); } for (let i = 0; i < 8; i++) { const kx = R(), kz = R(), cx = -64 + i * 17 + kx * 6; if (Math.abs(cx) < LEN / 2 - 4) car(B, R, cx, kz < .5 ? -2.9 : -6.3, Math.PI); }
    truck(B, R, -6, -6.3, Math.PI, 'box'); B.at(34, 0, 6.3, 0); B.box(col('#c0392b', .4, .3), 11, 2.7, 2.5, 0, .55, 0); B.box(M_.glassDark(), 10.4, 1, 2.54, 0, 1.75, 0); for (const wx of [3.8, -3.6]) for (const wz of [1.2, -1.2]) B.put('cyl', M_.dark(), .96, .3, .96, wx, .48, wz, Math.PI / 2, 0, 0); B.at();
    if (!S.bare) { moving(S, '#c0392b', 2.9, 1); moving(S, '#f4f4f2', 6.3, 1); moving(S, '#1c2833', -2.9, -1); moving(S, '#2471a3', -6.3, -1); }
  } else {
    B.at(xe + 3, .2, 3.5, 0); B.box(col('#f2b705', .5, .3), 4.6, 1.5, 2.6, 0, .9, 0); B.box(M_.glassDark(), 1.6, 1.3, 2, -.6, 2.4, 0); B.put('cyl', M_.steel(), 1.5, 2.5, 1.5, 2.2, .75, 0, Math.PI / 2, 0, 0); B.put('cyl', M_.steel(), 1.5, 2.5, 1.5, -2, .75, 0, Math.PI / 2, 0, 0); B.at();
    B.at(xe + 2, .2, -4.5, 0); B.box(col('#e67e22', .5, .3), 5.4, 1.6, 3, 0, .6, 0); B.box(M_.dark(), 1.2, .5, 7.6, -3, .3, 0); B.box(M_.glassDark(), 1.4, 1.2, 1.6, .6, 2.2, 0); B.at();
    truck(B, R, xe + 13, -4.5, Math.PI, 'dump'); truck(B, R, xe + 24, 4, .1, 'mixer');
    for (let i = 0; i < 9; i++) B.put('cone', col('#e67e22', .7), .5, .8, .5, xe - 1 + R() * 2, .7, -8 + i * 2); for (let i = 0; i < 8; i++) person(B, R, xe - 2 + R() * 12, .3, -7 + R() * 14);
    B.put('cone', col('#5a5d60', 1), 6, 2.2, 6, xe + 36, 1.1, 5); B.put('cone', col('#8b7355', 1), 7, 2.6, 7, xe + 44, 1.3, -4);
  }
}
function moving(S, color, z, dir) {
  const g = new T.Group(), B = new Batch(); car(B, S.R, 0, 0, dir > 0 ? 0 : Math.PI, color); B.flush(g); g.position.set(0, 0, z); S.g.add(g);
  const sp = 7 + S.R() * 5, off = S.R() * 200; S.anim.push((t) => { g.position.x = (((t * sp * dir + off) % 240) + 240) % 240 - 120; });
  return g;
}

/* ---------- Işık ve gökyüzü ---------- */
const KEYS = [
  [0, 40, '#b4c6ff', .95, '#070d26', '#1b2748', '#4a5f96', '#141a26', .95, 1.45, .5, 1],
  [4.8, 40, '#b4c6ff', .95, '#0b1434', '#2a3660', '#4a5f96', '#141a26', .95, 1.45, .3, 1],
  [6.3, 9, '#ffcfa6', 2.6, '#4169ae', '#efd0b4', '#b8c6ea', '#625649', .78, 1.04, .16, .35],
  [8.5, 30, '#fff0da', 3.1, '#3c7dd0', '#cfe3f4', '#bcd7ff', '#70695b', .9, 1, 0, 0],
  [13, 58, '#ffffff', 3.3, '#2e73cf', '#cde5f7', '#c4dcff', '#77705f', 1, 1, 0, 0],
  [16.8, 30, '#ffe6c0', 3.1, '#386fc2', '#eeddbf', '#bcd0f5', '#6f6654', .9, 1, .04, 0],
  [18.6, 10, '#ffc58c', 2.9, '#3b5aa8', '#f1cba4', '#adb7e2', '#5e534a', .78, 1.06, .28, .4],
  [20, 32, '#b4c6ff', .95, '#0c1638', '#2e3466', '#4a5f96', '#141a26', .95, 1.45, .62, 1],
  [24, 40, '#b4c6ff', .95, '#070d26', '#1b2748', '#4a5f96', '#141a26', .95, 1.45, .5, 1]];
function lighting(hour, overcast, azFix) {
  const h = ((hour % 24) + 24) % 24; let i = 0; while (i < KEYS.length - 2 && h >= KEYS[i + 1][0]) i++;
  const a = KEYS[i], b = KEYS[i + 1], t = clamp((h - a[0]) / (b[0] - a[0])), c = (k) => new T.Color(a[k]).lerp(new T.Color(b[k]), t), n = (k) => lerp(a[k], b[k], t);
  const L = { hour: h, el: n(1), sunCol: c(2), sunInt: n(3), top: c(4), hor: c(5), hs: c(6), hg: c(7), hi: n(8), ex: n(9), lit: n(10), night: n(11) };
  L.az = azFix != null ? azFix : L.night > .9 ? 35 : lerp(-52, 52, clamp((h - 6) / 13));
  if (overcast) { const grey = new T.Color('#8d99a6'); L.sunInt *= L.night > .5 ? .7 : .32; L.hi *= 1.5; L.top.lerp(grey, .7); L.hor.lerp(new T.Color('#aab3bb'), .7); L.overcast = true; }
  L.dir = new T.Vector3(Math.sin(L.az * D2R) * Math.cos(L.el * D2R), Math.sin(L.el * D2R), Math.cos(L.az * D2R) * Math.cos(L.el * D2R));
  L.key = Math.round(h * 2) + (overcast ? 'o' : '');
  return L;
}
const SKY = new Map();
function skyTex(L) {
  let t = SKY.get(L.key); if (t) return t;
  t = canvasTex(2048, 1024, (g, w, h) => {
    const hx = (c) => '#' + c.getHexString(), gr = g.createLinearGradient(0, 0, 0, h / 2);
    gr.addColorStop(0, hx(L.top)); gr.addColorStop(.5, hx(L.top.clone().lerp(L.hor, .2))); gr.addColorStop(.82, hx(L.top.clone().lerp(L.hor, .66))); gr.addColorStop(1, hx(L.hor)); g.fillStyle = gr; g.fillRect(0, 0, w, h / 2);
    g.fillStyle = hx(L.hor.clone().lerp(L.hg, .55)); g.fillRect(0, h / 2, w, h / 2);
    const R = rng(hash(L.key) + 5);
    if (L.night > .5) for (let i = 0; i < 900; i++) { g.fillStyle = `rgba(255,255,255,${(.25 + R() * .7) * L.night})`; const s = R() < .08 ? 2.4 : 1.3; g.fillRect(R() * w, R() * h * .46, s, s); }
    const dusk = L.el < 14 && L.night < .7, cc = L.night > .7 ? [86, 100, 146] : dusk ? [255, 214, 184] : [255, 255, 255], sh = L.night > .7 ? [30, 38, 70] : dusk ? [168, 128, 140] : [158, 176, 200];
    const sd = hash(L.key) | 0, H2 = (x, y) => { let n = Math.imul(x, 374761393) + Math.imul(y, 668265263) + sd | 0; n = Math.imul(n ^ (n >>> 13), 1274126177); return ((n ^ (n >>> 16)) >>> 0) / 4294967296; };
    const vn = (x, y) => { const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi, u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf); return lerp(lerp(H2(xi, yi), H2(xi + 1, yi), u), lerp(H2(xi, yi + 1), H2(xi + 1, yi + 1), u), v); };
    const fbm = (x, y) => { let a = .5, sum = 0, f = 1; for (let o = 0; o < 5; o++) { sum += a * vn(x * f, y * f); f *= 2.03; a *= .5; } return sum; };
    const ss = (a, b, x) => { const t2 = clamp((x - a) / (b - a)); return t2 * t2 * (3 - 2 * t2); };
    const cw = 1024, chh = 256, tc = document.createElement('canvas'); tc.width = cw; tc.height = chh; const tg = tc.getContext('2d'), img = tg.createImageData(cw, chh), dt = img.data, cover = L.overcast ? .4 : .53, na = L.night > .7 ? .55 : 1;
    for (let py = 0; py < chh; py++) {
      const el = (1 - py / chh) * 90; if (el < 2.5) continue; const cot = Math.min(1 / Math.tan(el * D2R), 9), fade = ss(2.5, 11, el);
      for (let px = 0; px < cw; px++) {
        const az = px / cw * Math.PI * 2, x = Math.cos(az) * cot * 1.5 + 31.7, z = Math.sin(az) * cot * 1.5 + 17.3, d = fbm(x, z), a = ss(cover, cover + .17, d);
        if (a <= 0) continue; const thick = ss(cover + .06, cover + .34, d) * (L.overcast ? .9 : .6), i = (py * cw + px) * 4;
        dt[i] = lerp(cc[0], sh[0], thick); dt[i + 1] = lerp(cc[1], sh[1], thick); dt[i + 2] = lerp(cc[2], sh[2], thick); dt[i + 3] = 255 * a * fade * na * .96;
      }
    }
    tg.putImageData(img, 0, 0); g.imageSmoothingEnabled = true; g.imageSmoothingQuality = 'high'; g.drawImage(tc, 0, 0, w, h / 2);
  });
  SKY.set(L.key, t); if (SKY.size > 6) { const k = SKY.keys().next().value; SKY.get(k).dispose(); SKY.delete(k); }
  return t;
}
function envFor(rd, L) {
  rd.envs = rd.envs || new Map(); let e = rd.envs.get(L.key); if (e) return e.texture;
  const sc = new T.Scene(), dome = new T.Mesh(new T.SphereGeometry(50, 32, 16), new T.MeshBasicMaterial({ map: skyTex(L), side: T.BackSide })); sc.add(dome);
  const sun = new T.Mesh(new T.SphereGeometry(L.night > .7 ? 2 : 4, 12, 8), new T.MeshBasicMaterial({ color: L.sunCol.clone().multiplyScalar(L.night > .7 ? 2 : 9) })); sun.position.copy(L.dir).multiplyScalar(45); sc.add(sun);
  rd.pmrem = rd.pmrem || new T.PMREMGenerator(rd.r); e = rd.pmrem.fromScene(sc, .03); dome.geometry.dispose(); dome.material.dispose(); sun.geometry.dispose(); sun.material.dispose();
  rd.envs.set(L.key, e); if (rd.envs.size > 6) { const k = rd.envs.keys().next().value; rd.envs.get(k).dispose(); rd.envs.delete(k); }
  return e.texture;
}

/* ---------- Sahne ---------- */
function buildScene(spec, view) {
  const st = spec.st || 'done', building = st === 'build', pct = clamp((spec.pct ?? 100) / 100), dmg = st === 'dmg', sd = spec.seed | 0;
  const L = lighting(spec.hour ?? 11, dmg, spec.sunAz), scene = new T.Scene(), g = new T.Group(); scene.add(g);
  const S = { scene, g, B: new Batch(), R: rng(hash(spec.type + '|' + sd + '|' + (spec.floors || 0)) + 3), sd, q: spec.q || 'standart', L, dmg, done: !building, pct, built: building ? clamp((pct - .28) / .37) : 1, fin: building ? clamp((pct - .65) / .27) : 1, anim: [], glows: [], pools: [], smoke: [], bare: !!spec.bare };
  const B = S.B, R = S.R, P = plan(spec, S), W = P.w, Dp = P.d, bare = S.bare;
  S.P = P; S.site = { w: W, d: Dp };
  const hFull = P.vols.length ? Math.max(...P.vols.map((v) => (v.y0 || 0) + v.floors * v.fh)) : P.h;
  S.topNow = building ? Math.max(0, ...P.vols.map((v) => (v.y0 || 0) + Math.max(Math.floor(volK(v, S.fin) * v.floors + 1e-6), Math.floor(volK(v, S.built) * v.floors + 1e-6)) * v.fh)) : hFull;
  S.hasCrane = building && P.crane && hFull > 8 && pct > .1 && pct < .95; S.craneH = Math.max(S.topNow, 3) + 11;
  if (P.vols.length) { let x1 = 1e9, x2 = -1e9, z1 = 1e9, z2 = -1e9; for (const v of P.vols) { x1 = Math.min(x1, (v.x || 0) - v.w / 2); x2 = Math.max(x2, (v.x || 0) + v.w / 2); z1 = Math.min(z1, (v.z || 0) - v.d / 2); z2 = Math.max(z2, (v.z || 0) + v.d / 2); } S.dim = { w: x2 - x1 + (building ? 12 : 5), d: z2 - z1 + (building ? 10 : 5), h: building ? (S.hasCrane ? S.craneH + 8 : Math.max(S.topNow + 5, 9)) : P.h, cx: (x1 + x2) / 2, cz: (z1 + z2) / 2 }; }
  else S.dim = { w: W, d: Dp, h: P.h, cx: 0, cz: 0 };
  if (building ? P.dimB : P.dim) S.dim = building ? P.dimB : P.dim;
  if (bare) { const rr = Math.max(W, Dp) * .64; S.rr = rr; S.dim = { w: rr * 1.74, d: rr * 1.74, h: P.h, cx: 0, cz: 0 }; }
  if (spec.kam && !bare) { const v0 = P.vols.length; S.bgR = rng(hash('cevre' + spec.type + sd)); if (building) { if (v0) S.dim = { w: S.dim.w - 7, d: S.dim.d - 5, h: P.h, cx: S.dim.cx, cz: S.dim.cz }; S.done = true; } } /* teslimde yükselme: bütün aşamalar aynı kamerayla */
  S.cam = view && view.thumb ? thumbCam(S, view) : null; if (building) S.done = false;
  const cp = S.cam && !bare ? S.cam.pos : null, cw = Math.max(S.dim.w, S.dim.d) * .5 + 7;
  S.clear = (x, z, pad = 0) => { if (!cp) return false; const ax = cp.x - S.dim.cx, az = cp.z - S.dim.cz, px = x - S.dim.cx, pz = z - S.dim.cz, t = (px * ax + pz * az) / (ax * ax + az * az); if (Math.hypot(x - cp.x, z - cp.z) < 26 + pad * 1.4) return true; return t > .1 && t < 1.2 && Math.hypot(px - ax * t, pz - az * t) < (cw + pad) * (1 - t * .55) + 3; };
  if (P.road) roadScene(S, P); else {
    S.sk = S.done && !dmg && !bare ? SKIN[spec.skin] || null : null;
    const b0 = S.built, f0 = S.fin;
    for (const v of P.vols) { if (S.sk && S.sk.pal) v.pal = v.pal && v.pal.g0 ? S.sk.glass : S.sk.pal; S.built = volK(v, b0); S.fin = volK(v, f0); if (v.loft) addLoft(S, v); else { addBlock(S, v); if (S.sk) skinDeco(S, v, S.sk); } }
    S.built = b0; S.fin = f0;
    if (P.always) P.always();
    const landscape = S.done || pct > .9;
    if (landscape && P.deco) P.deco();
    if (!S.done) {
      mesh(g, 'plane', M_.tex('soil'), W + 4, 1, Dp + 4, 0, .05, 0, false);
      const hb = Math.max(...P.vols.map((v) => (v.y0 || 0) + v.floors * v.fh));
      if (pct < .28) { for (const v of P.vols) { if (v.y0) continue; B.box(col('#6b563f', 1), v.w + 3, .5, v.d + 3, v.x || 0, -.38, v.z || 0); if (pct > .1) { B.box(M_.concrete(), v.w + .8, .3, v.d + .8, v.x || 0, .1, v.z || 0); for (let i = 0; i < Math.round(v.w / 5.5) + 1; i++) for (let j = 0; j < Math.round(v.d / 5.5) + 1; j++) B.box(col('#5a3d2b', .8, .4), .12, 1 + pct * 3, .12, (v.x || 0) - v.w / 2 + .6 + i * (v.w - 1.2) / Math.max(1, Math.round(v.w / 5.5)), .4, (v.z || 0) - v.d / 2 + .6 + j * (v.d - 1.2) / Math.max(1, Math.round(v.d / 5.5))); } }
        B.put('cone', col('#7a644a', 1), 8, 3, 8, -W / 2 + 6, 1.5, -Dp / 2 + 6); B.at(W / 2 - 7, 0, Dp / 2 - 6, -.6); B.box(M_.dark(), 3.6, .7, 2.6, 0, 0, 0); B.box(col('#f2b705', .5, .3), 3, 1.3, 2.3, 0, .7, 0); B.box(M_.glassDark(), 1.2, 1.3, 1.1, .5, 2, .5); B.put('box', col('#f2b705', .5, .3), 4.4, .36, .4, 2.6, 3.1, -.6, 0, 0, .5); B.put('box', col('#f2b705', .5, .3), 3.2, .3, .34, 5.5, 2.9, -.6, 0, 0, -.9); B.put('box', M_.dark(), 1.1, .8, .9, 6.5, 1.4, -.6, 0, 0, .3); B.at(); truck(B, R, W / 2 - 16, Dp / 2 - 5, .3, 'dump'); }
      else if (pct < .7) truck(B, R, W / 2 - 9, Dp / 2 - 4.5, .2, 'mixer');
      // Şantiye çiti, konteyner, malzeme
      const hw = W / 2 + 2, hd = Dp / 2 + 2, hm = M_.hoard();
      const fence = (x1, z1, x2, z2) => { const len = Math.hypot(x2 - x1, z2 - z1), n = Math.max(1, Math.round(len / 3)), ry = -Math.atan2(z2 - z1, x2 - x1); for (let i = 0; i < n; i++) { const t = (i + .5) / n; B.put('box', hm, len / n - .04, 2.2, .07, lerp(x1, x2, t), 1.1, lerp(z1, z2, t), 0, ry, 0); } };
      fence(-hw, -hd, hw, -hd); fence(-hw, -hd, -hw, hd); fence(hw, -hd, hw, hd); fence(-hw, hd, -3.5, hd); fence(3.5, hd, hw, hd);
      B.box(M_.white(), 6, 2.6, 2.5, -hw + 4.4, 0, -hd + 2.4); B.box(M_.glassDark(), 1.2, .9, .06, -hw + 3, 1.2, -hd + 3.68); B.box(col('#1f5fae', .6, .3), 6, 2.6, 2.5, -hw + 4.4, 2.6, -hd + 2.4); B.box(col('#2e8b57', .6, .3), 6, 2.6, 2.5, -hw + 11, 0, -hd + 2.4);
      for (let i = 0; i < 5; i++) B.box(M_.tex('bricks'), 1.3, 1 + (i % 2) * .9, 1.1, -hw + 3 + i * 1.7, 0, hd - 2.4); B.box(col('#5a3d2b', .7, .5), 6, .35, 1.1, hw - 5, 0, -hd + 2); B.box(col('#5a3d2b', .7, .5), 6, .35, 1.1, hw - 5, .35, -hd + 2.3);
      B.put('cone', col('#cdbb8f', 1), 4.6, 1.7, 4.6, hw - 4.5, .85, hd - 3.5); B.box(col('#2a7fb8', .6), 1.1, 2.3, 1.1, -hw + 1.6, 0, hd - 6);
      for (let i = 0; i < 7; i++) person(B, R, -W / 2 + 2 + R() * (W - 4), 0, Dp / 2 - 1 - R() * 4); if (S.topY) for (let i = 0; i < 4; i++) { const v = S.topV || P.vols[0], kk = v.loft ? .5 : 1; person(B, R, (v.x || 0) + (R() - .5) * (v.w - 3) * kk, S.topY, (v.z || 0) + (R() - .5) * (v.d - 3) * kk); }
      if (S.hasCrane) { const v = P.vols.reduce((a, c) => ((c.y0 || 0) + c.floors * c.fh > (a.y0 || 0) + a.floors * a.fh ? c : a)); crane(S, (v.x || 0) - v.w / 2 - 3.4, (v.z || 0) - v.d / 4, S.craneH, Math.max(v.w, v.d) * .8 + 9, -.5 + R() * .5); }
    }
    if (dmg && P.vols.length) { for (let i = 0; i < 26; i++) { const v = P.vols[0]; B.put('box', R() < .5 ? M_.concrete() : M_.conc2(), .5 + R() * 1.6, .3 + R() * .8, .5 + R() * 1.4, (v.x || 0) - v.w / 2 + R() * v.w, .2 + R() * .5, (v.z || 0) + v.d / 2 + 1 + R() * 3.4, R(), R() * 3, R()); } for (let i = 0; i < 6; i++) { B.put('cone', col('#e67e22', .7), .5, .8, .5, -W / 2 + 3 + i * (W - 6) / 5, .4, Dp / 2 + 1); } }
  }
  // Zemin, yol, çevre
  if (bare) { const rr = S.rr; mesh(g, 'cyl', col('#7f8a72', 1), rr * 2, 1.2, rr * 2, 0, -.62, 0); mesh(g, 'disc', P.road ? col('#8aa070', 1) : M_.tex('paver'), rr * 1.95, 1, rr * 1.95, 0, .0, 0, false); S.smoke.length = 0; }
  else {
    mesh(g, 'disc', M_.tex('ground', 1), 1500, 1, 1500, 0, -.02, 0, false);
    if (!P.road) {
      const zf = Dp / 2 + 2.2, pv = mat('pav1', () => new T.MeshStandardMaterial({ map: repTex(TX.paver(), 90, 1.4), roughness: .95 })), am = mat('asphalt3', () => new T.MeshStandardMaterial({ map: repTex(TX.asphalt(), 50, 2), roughness: .92 }));
      mesh(g, 'box', pv, 360, .18, 3, 0, .09, zf + 1.5); mesh(g, 'box', am, 360, .06, 9.4, 0, .03, zf + 7.7); mesh(g, 'box', pv, 360, .18, 3, 0, .09, zf + 13.9);
      for (let x = -170; x < 170; x += 7) B.box(M_.white(), 3, .02, .16, x, .06, zf + 7.7);
      for (let i = -5; i <= 5; i++) { if (i && !S.clear(i * 21, zf + .7)) lamp(S, i * 21, zf + .7, -Math.PI / 2); const tx = i * 21 + 10, k1 = R(), k2 = R(); if ((Math.abs(tx) > W / 2 - 4 || S.done) && !S.clear(tx, zf + 1.6, 3)) tree(B, R, tx, zf + 1.6, .75 + k1 * .25); if (!S.clear(i * 17 + 5, zf + 14.2, 4)) tree(B, R, i * 17 + 5, zf + 14.2, .8 + k2 * .3); }
      for (let i = 0; i < 9; i++) { const cx = -44 + i * 11 + R() * 3, k = R(); if (k < .6 && !S.clear(cx, zf + 4.4, 2)) car(B, R, cx, zf + 4.4, 0); } for (let i = 0; i < 9; i++) { const cx = -46 + i * 11 + R() * 3, k = R(); if (k < .5 && !S.clear(cx, zf + 11, 2)) car(B, R, cx, zf + 11, Math.PI); }
      moving(S, pick(R, CARS), zf + 6.4, 1); moving(S, pick(R, CARS), zf + 9, -1);
      for (let i = 0; i < 5; i++) person(B, R, -30 + R() * 60, .18, zf + 1 + R() * 1.4, false);
    }
  }
  B.flush(g);
  return S;
}
function dressScene(S, rd) {
  const { scene, L, g } = S, R = S.bgR || S.R, W = S.site.w, Dp = S.site.d, camDist = S.camDist, r0 = camDist * 1.3;
  if (!S.bare) {
    const B = new Batch(), hx = W / 2 + 11, hz = S.P.road ? Dp / 2 + 20 : Dp / 2 + 9.9, lim = Math.min(560, Math.max(300, camDist * 4.5));
    const amx = mat('asphalt4', () => new T.MeshStandardMaterial({ map: repTex(TX.asphalt(), 60, 2), roughness: .93 })), amz = mat('asphalt5', () => new T.MeshStandardMaterial({ map: repTex(TX.asphalt(), 2, 60), roughness: .93 }));
    for (let k = -8; k <= 7; k++) { const x = (2 * k + 1) * hx; if (Math.abs(x) < lim) mesh(g, 'box', amz, 9, .05, lim * 2.4, x, .02, 0, false); const z = (2 * k + 1) * hz; if (Math.abs(z) < lim && !(k === 0 && !S.P.road)) mesh(g, 'box', amx, lim * 2.4, .05, 9, 0, .02, z, false); }
    const V = [['apt', 4, PAL.apt[0]], ['apt', 6, PAL.apt[1]], ['apt', 9, PAL.apt[2]], ['apt', 6, PAL.apt[3]], ['apt', 5, PAL.apt[4]], ['glass', 10, PAL.glass[0]], ['glass', 14, PAL.glass[2]], ['apt', 2, PAL.villa[0]]].map(([st, n, pal]) => ({ st, n, pal, arr: [] }));
    const roofs = [], pave = col('#a7a398', 1), lawn = col('#6f9455', 1), blocks = [], nI = Math.ceil(lim / (2 * hx)), nJ = Math.ceil(lim / (2 * hz)); let count = 0;
    for (let i = -nI; i <= nI; i++) for (let j = -nJ; j <= nJ; j++) if (i || j) { const cx = 2 * i * hx, cz = 2 * j * hz, dist = Math.hypot(cx, cz); if (dist <= lim) blocks.push([cx, cz, dist]); }
    blocks.sort((a, b) => a[2] - b[2]);
    for (const [cx, cz] of blocks) {
      const bw = 2 * hx - 12, bd = 2 * hz - 12, nx = Math.max(1, Math.round(bw / 27)), nz = Math.max(1, Math.round(bd / 27));
      B.box(pave, bw + 5, .12, bd + 5, cx, 0, cz); if (R() < .55) B.box(lawn, bw * (.3 + R() * .5), .16, bd * (.3 + R() * .5), cx + (R() - .5) * bw * .2, 0, cz + (R() - .5) * bd * .2);
      for (let a = 0; a < nx; a++) for (let b = 0; b < nz; b++) {
        const x = cx - bw / 2 + (a + .5) * bw / nx, z = cz - bd / 2 + (b + .5) * bd / nz, dd = Math.hypot(x, z), k = R(), k2 = R(), k3 = R(), k4 = R(), k5 = R();
        if (count > 240 || S.clear(x, z, 16)) continue;
        const low = !S.cam && dd < (S.P.kule ? 62 : r0 + 14), far = clamp((dd - 60) / 220); let vi = low ? 7 : k < .1 + far * .22 ? 5 + Math.floor(k2 * 2) : Math.floor(k2 * 5); if (!low && far > .5 && vi === 0) vi = 2;
        if (S.P.kule && !S.cam && !low && dd < 170 && V[vi].n > 6) vi = k2 < .5 ? 1 : 3;
        if (S.cam && dd < 190) { const maxH = Math.max(6, S.dim.h * (dd < 110 ? .62 : .85)); if (V[vi].n * 3 > maxH) vi = maxH >= 18 ? (k2 < .5 ? 1 : 3) : maxH >= 15 ? 4 : maxH >= 12 ? 0 : 7; }
        if (k5 < .07 && !low) { tree(B, R, x, z, 1.2); tree(B, R, x + 5, z + 3, 1); tree(B, R, x - 4, z + 5, 1.1, true); continue; }
        const v = V[vi], w = Math.min(bw / nx - 5, 15 + k3 * 9), d = Math.min(bd / nz - 5, 14 + k4 * 8), h = v.n * 3 * (vi >= 5 ? 1.15 : 1), ry = Math.floor(k * 97) % 2 * Math.PI / 2;
        _e.set(0, ry, 0); v.arr.push(new T.Matrix4().compose(new T.Vector3(x, h / 2, z), new T.Quaternion().setFromEuler(_e), new T.Vector3(w, h, d))); count++;
        if (vi === 7) roofs.push(new T.Matrix4().compose(new T.Vector3(x, h, z), new T.Quaternion().setFromEuler(_e), new T.Vector3(w + 1, 3, d + 1)));
        if (dd < lim * .6 && k5 < .75) { const tx = x + (w / 2 + 3) * (k3 < .5 ? 1 : -1), tz = z + (d / 2 + 2.5) * (k4 < .5 ? 1 : -1); if (!S.clear(tx, tz, 5)) tree(B, R, tx, tz, .9 + k * .5, k2 < .25); }
      }
    }
    for (const v of V) if (v.arr.length) { const f = facade(v.st, 5, v.n, v.pal, 0, { lit: L.lit * .6, balc: v.st === 'apt' && v.n > 2, top: true }), im = new T.InstancedMesh(GEO.box, [f, f, M_.roof(), M_.roof(), f, f], v.arr.length); v.arr.forEach((mm, i) => im.setMatrixAt(i, mm)); im.castShadow = true; im.receiveShadow = true; g.add(im); }
    if (roofs.length) { const im = new T.InstancedMesh(GEO.prism, M_.tile(), roofs.length); roofs.forEach((mm, i) => im.setMatrixAt(i, mm)); im.castShadow = true; g.add(im); }
    for (let i = 0; i < 80; i++) { const a = R() * Math.PI * 2, rr = lim * (1.02 + R() * 1.2), h = 14 + R() * 64; B.box(col(pick(R, ['#c9c4b8', '#b9c0c6', '#d6cdbd', '#aeb7bf', '#9fb0be']), .9), 16 + R() * 18, h, 16 + R() * 16, Math.sin(a) * rr, 0, Math.cos(a) * rr, Math.floor(R() * 2) * 1.57); }
    B.flush(g);
    const dome = new T.Mesh(new T.SphereGeometry(1800, 32, 16), new T.MeshBasicMaterial({ map: skyTex(L), side: T.BackSide, fog: false, depthWrite: false, toneMapped: false })); dome.renderOrder = -10; scene.add(dome); S.dome = dome;
    scene.fog = new T.Fog(L.hor.clone().lerp(L.top, .3), camDist * 1.4, Math.max(camDist * (L.overcast ? 4.6 : 9), 560));
    if (L.el > 3 || L.night > .7) { const sp = new T.Sprite(new T.SpriteMaterial({ map: TX.glow(), color: L.night > .7 ? '#dfe8ff' : L.sunCol, blending: T.AdditiveBlending, depthWrite: false, fog: false, toneMapped: false, opacity: L.overcast ? .25 : 1 })); const sz = L.night > .7 ? 120 : 380; sp.scale.set(sz, sz, 1); sp.position.copy(L.dir).multiplyScalar(1600); scene.add(sp); }
  }
  const gm = (c, o) => new T.SpriteMaterial({ map: TX.glow(), color: c, blending: T.AdditiveBlending, depthWrite: false, opacity: o, toneMapped: false });
  for (const [x, y, z, s, c, o] of S.glows) { const sp = new T.Sprite(gm(c, o)); sp.scale.set(s, s, 1); sp.position.set(x, y, z); scene.add(sp); }
  for (const [x, z, s, c, o] of S.pools) { const m = new T.Mesh(GEO.plane, new T.MeshBasicMaterial({ map: TX.glow(), color: c, transparent: true, opacity: o, blending: T.AdditiveBlending, depthWrite: false, toneMapped: false })); m.scale.set(s, 1, s); m.position.set(x, .24, z); scene.add(m); }
  for (const [x, y, z] of S.smoke) { const ps = []; for (let i = 0; i < 7; i++) { const sp = new T.Sprite(new T.SpriteMaterial({ map: TX.puff(), depthWrite: false, transparent: true, opacity: .5 })); scene.add(sp); ps.push(sp); } const up = (t) => ps.forEach((sp, i) => { const k = ((t * .11 + i / 7) % 1 + 1) % 1; sp.position.set(x + k * 9 + Math.sin(i * 3 + t * .4) * k * 1.5, y + k * 15, z + Math.cos(i * 2.2) * k * 2); const s = 3 + k * 10; sp.scale.set(s, s, 1); sp.material.opacity = .55 * (1 - k) * (1 - k * .3); }); up(3.3); S.anim.push(up); }
  // Işıklar
  const sun = new T.DirectionalLight(L.sunCol, L.sunInt), tgt = new T.Vector3(S.dim.cx, S.dim.h * .35, S.dim.cz), rad = Math.max(S.site.w, S.site.d, S.dim.h) * .8 + 22;
  sun.position.copy(tgt).addScaledVector(L.dir, 300); sun.target.position.copy(tgt); scene.add(sun, sun.target);
  sun.castShadow = true; sun.shadow.mapSize.set(rd.shadow, rd.shadow); const sc = sun.shadow.camera; sc.left = -rad; sc.right = rad; sc.top = rad; sc.bottom = -rad; sc.near = 50; sc.far = 600; sc.updateProjectionMatrix(); sun.shadow.bias = -.0005; sun.shadow.normalBias = .06;
  scene.add(new T.HemisphereLight(L.hs, L.hg, L.hi * 1.35));
  scene.environment = envFor(rd, L); scene.environmentIntensity = L.night > .7 ? .5 : .85;
  rd.r.toneMappingExposure = L.ex * (S.bare ? 1.08 : 1);
}
function camFit(dim, az, el, aspect, fov, margin, yBias = .5) {
  const dir = new T.Vector3(Math.sin(az) * Math.cos(el), Math.sin(el), Math.cos(az) * Math.cos(el)), right = new T.Vector3().crossVectors(_up, dir).normalize(), cu = new T.Vector3().crossVectors(dir, right);
  const tv = Math.tan(fov * D2R / 2), th = tv * aspect, c = new T.Vector3(dim.cx || 0, dim.h * yBias, dim.cz || 0); let dist = 0;
  for (const sx of [-1, 1]) for (const sy of [0, 1]) for (const sz of [-1, 1]) { const v = new T.Vector3(sx * dim.w / 2, sy * dim.h - dim.h * yBias, sz * dim.d / 2), x = Math.abs(v.dot(right)), y = Math.abs(v.dot(cu)), zz = v.dot(dir); dist = Math.max(dist, zz + x / th * margin, zz + y / tv * margin); }
  return { pos: c.clone().addScaledVector(dir, dist), target: c, dist };
}
function freeScene(S) {
  S.scene.traverse((o) => { if (o.isInstancedMesh || (o.isLight && o.dispose)) o.dispose(); if (o.isSprite) o.material.dispose(); if (o.isMesh && o.material && o.material.isMeshBasicMaterial && o !== S.dome) o.material.dispose(); if (o === S.dome) { o.geometry.dispose(); o.material.dispose(); } if (o.isMesh && o.geometry && !Object.values(GEO).includes(o.geometry) && o !== S.dome) o.geometry.dispose(); });
}

/* ---------- Çizici ---------- */
function mkRenderer(canvas, shadow) {
  const r = new T.WebGLRenderer({ canvas, antialias: true, alpha: true, powerPreference: 'high-performance' });
  r.shadowMap.enabled = true; r.shadowMap.type = T.PCFSoftShadowMap; r.toneMapping = T.ACESFilmicToneMapping; r.setClearColor(0x000000, 0);
  const rd = { r, shadow, lost: false }; canvas.addEventListener('webglcontextlost', (e) => { e.preventDefault(); rd.lost = true; });
  return rd;
}
const B3D = { ok: true, kam: 1, slow: false, times: [], version: T.REVISION };
let TR = null; const QUEUE = []; let busy = false;
function specKey(s) { return [s.type, s.floors || 0, s.q || '', s.st || '', s.pct ?? '', s.seed || 0, s.hour ?? '', s.bare ? 1 : 0, s.skin || ''].join('|'); }
function thumbCam(S, view) {
  const bare = S.bare, fov = bare ? 24 : 32, az = (bare ? 38 : 30) * D2R; let el = bare ? 27 * D2R : 0, cf = camFit(S.dim, az, el, view.aspect, fov, bare ? 1.04 : 1.06, bare ? .42 : .5);
  if (!bare) for (let i = 0; i < 3; i++) { const hc = S.P.camH || Math.max(lerp(5, 13, clamp(S.dim.h / 90)) + Math.max(0, 10 - S.dim.h) * .45, S.done ? 0 : Math.min(S.topNow + 17, 34)); el = Math.asin(clamp((hc - S.dim.h * .5) / cf.dist, -.5, .5)); cf = camFit(S.dim, az, el, view.aspect, fov, 1.06, .5); }
  cf.fov = fov; return cf;
}
function renderThumb(spec, w, h) {
  if (!TR || TR.lost) { const c = document.createElement('canvas'); TR = mkRenderer(c, 1024); TR.r.setPixelRatio(1); }
  const hr = spec.hour ?? 11;
  if (!spec.bare && spec.sunAz == null) spec = Object.assign({}, spec, { sunAz: hr > 20 || hr < 5 ? 62 : hr > 16 ? 60 : -24 });
  const S = buildScene(spec, { thumb: true, aspect: w / h }), cf = S.cam; S.camDist = cf.dist;
  dressScene(S, TR);
  const cam = new T.PerspectiveCamera(cf.fov, w / h, 1, 6000); cam.position.copy(cf.pos); cam.lookAt(cf.target);
  for (const f of S.anim) f((spec.seed || 0) * 7.3 + 2);
  TR.r.setSize(w, h, false); TR.r.render(S.scene, cam);
  const url = TR.r.domElement.toDataURL(S.bare ? 'image/png' : 'image/jpeg', .9);
  freeScene(S);
  return url;
}
function pump() {
  if (busy || !QUEUE.length) return; busy = true;
  if (Date.now() - (window.__b3busy || 0) < 650) { busy = false; setTimeout(pump, 300); return; }
  const job = QUEUE.shift(), run = () => {
    try { const t0 = performance.now(), url = renderThumb(job.spec, job.w, job.h), ms = performance.now() - t0, mp = job.w * job.h / 1e6; if (mp > .1) B3D.times.push(ms / mp); if (B3D.times.length >= 3) { const a = B3D.times.slice(-3).sort((x, y) => x - y)[1]; B3D.lowres = a > 3500; } job.res(url); }
    catch (e) { job.rej(e); }
    busy = false; if (QUEUE.length) setTimeout(pump, 220);
  };
  (window.requestIdleCallback || ((f) => setTimeout(f, 16)))(run, { timeout: 400 });
}
B3D.thumb = (spec, w, h, prio) => new Promise((res, rej) => { const j = { spec, w, h, res, rej }; if (prio) QUEUE.unshift(j); else QUEUE.push(j); pump(); });
B3D.cancel = () => { QUEUE.splice(0).forEach((j) => j.rej(new Error('cancel'))); };

/* ---------- Canlı görünüm ---------- */
let LV = null;
B3D.mount = (el, spec, opts = {}) => {
  if (!LV || LV.rd.lost) {
    const canvas = document.createElement('canvas'); canvas.className = 'b3d-live';
    const rd = mkRenderer(canvas, opts.shadow || 1024); rd.r.setPixelRatio(Math.min(window.devicePixelRatio || 1, opts.maxDpr || 2));
    LV = { rd, canvas, az: 34, el: 21, zoom: 1, auto: true, t0: performance.now(), raf: 0, key: '', S: null, cam: new T.PerspectiveCamera(30, 1, 1, 6000), w: 0, h: 0, vis: true };
    const st = { id: null, x: 0, y: 0 }, pts = new Map(); let pd = 0, pz = 1;
    const pdist = () => { const a = [...pts.values()]; return Math.hypot(a[0].x - a[1].x, a[0].y - a[1].y); };
    canvas.addEventListener('pointerdown', (e) => { pts.set(e.pointerId, { x: e.clientX, y: e.clientY }); if (pts.size === 2) { pd = pdist(); pz = LV.zoom; st.id = null; } else { st.id = e.pointerId; st.x = e.clientX; st.y = e.clientY; } LV.auto = false; try { canvas.setPointerCapture(e.pointerId); } catch (_) { /* yok */ } });
    canvas.addEventListener('pointermove', (e) => { if (pts.has(e.pointerId)) pts.set(e.pointerId, { x: e.clientX, y: e.clientY }); if (pts.size === 2 && pd > 0) { LV.zoom = clamp(pz * pd / Math.max(20, pdist()), .5, 1.15); return; } if (st.id !== e.pointerId) return; LV.az -= (e.clientX - st.x) * .35; if (e.pointerType === 'mouse') LV.el = clamp(LV.el + (e.clientY - st.y) * .2, 9, 60); st.x = e.clientX; st.y = e.clientY; });
    const end = (e) => { pts.delete(e.pointerId); pd = 0; if (st.id === e.pointerId) st.id = null; }; canvas.addEventListener('pointerup', end); canvas.addEventListener('pointercancel', end);
    canvas.addEventListener('wheel', (e) => { e.preventDefault(); LV.zoom = clamp(LV.zoom * (e.deltaY > 0 ? 1.08 : .93), .5, 1.15); LV.auto = false; }, { passive: false });
    new ResizeObserver(() => { LV.w = 0; }).observe(canvas);
  }
  const lv = LV; lv.el_ = el; if (lv.canvas.parentNode !== el) el.appendChild(lv.canvas);
  const key = specKey(spec);
  if (key !== lv.key) {
    if (lv.S) freeScene(lv.S);
    lv.S = buildScene(spec); lv.key = key; lv.spec = spec;
    const S2 = lv.S; lv.fit = { w: Math.max(S2.site.w * .9, S2.dim.w), d: Math.max(S2.site.d * .9, S2.dim.d), h: S2.dim.h, cx: 0, cz: 0 }; if (lv.auto) lv.el = S2.done ? 17 : lerp(30, 19, clamp(S2.topNow / 30)); const cf = camFit(lv.fit, 34 * D2R, lv.el * D2R, 1.25, 30, 1.03, .4); lv.base = cf.dist; S2.camDist = cf.dist; dressScene(S2, lv.rd); lv.w = 0;
  }
  if (opts.bg) { lv.bg = true; lv.auto = true; lv.zoom = opts.zoom || 1; lv.el = opts.el ?? lv.el; lv.sway = opts.sway || 26; lv.ty = opts.ty ?? .4; }
  else if (lv.bg) { lv.bg = false; lv.auto = true; lv.zoom = 1; lv.sway = 26; lv.ty = .4; lv.el = lv.S.done ? 17 : lerp(30, 19, clamp(lv.S.topNow / 30)); }
  cancelAnimationFrame(lv.raf); let last = 0;
  function loop(now) {
    if (!lv.el_ || !lv.canvas.isConnected) { lv.el_ = null; return; }
    lv.raf = requestAnimationFrame(loop);
    const busy = Date.now() - (window.__b3busy || 0) < 400, drag = !lv.auto;
    if (document.hidden || (now - last) < (drag ? 30 : busy ? 200 : 55)) return;
    const rc = lv.canvas.getBoundingClientRect(); if (rc.bottom < 0 || rc.top > innerHeight) return;
    last = now;
    const cw = lv.canvas.clientWidth, chh = lv.canvas.clientHeight; if (!cw || !chh) return;
    if (cw !== lv.w || chh !== lv.h) { lv.w = cw; lv.h = chh; lv.rd.r.setSize(cw, chh, false); lv.cam.aspect = cw / chh; const cf = camFit(lv.fit, 34 * D2R, (lv.S.done ? 17 : lerp(30, 19, clamp(lv.S.topNow / 30))) * D2R, cw / chh, 30, 1.03, .4); lv.base = Math.min(cf.dist, lv.S.camDist * 1.22); lv.cam.updateProjectionMatrix(); }
    const t = (now - lv.t0) / 1000; if (lv.auto) lv.az = 34 + Math.sin(t * .12) * (lv.sway || 26);
    const a = lv.az * D2R, e = lv.el * D2R, d = lv.base * lv.zoom, c = new T.Vector3(0, lv.fit.h * (lv.ty ?? .4), 0);
    lv.cam.position.set(c.x + Math.sin(a) * Math.cos(e) * d, Math.max(1.7, c.y + Math.sin(e) * d), c.z + Math.cos(a) * Math.cos(e) * d); lv.cam.lookAt(c);
    for (const f of lv.S.anim) f(t + 10);
    lv.fr = (lv.fr || 0) + 1; const sm = lv.rd.r.shadowMap; sm.autoUpdate = false; if (lv.fr % (lv.lowq ? 8 : 2) === 1) sm.needsUpdate = true;
    const r0 = performance.now(); lv.rd.r.render(lv.S.scene, lv.cam);
    lv.ft = (lv.ft || 0) * .9 + (performance.now() - r0) * .1; if (!lv.lowq && lv.fr > 30 && lv.ft > 22) { lv.lowq = true; lv.rd.r.setPixelRatio(Math.min(1.5, window.devicePixelRatio || 1)); lv.w = 0; }
  }
  lv.raf = requestAnimationFrame(loop);
  return { unmount() { cancelAnimationFrame(lv.raf); lv.el_ = null; if (lv.canvas.parentNode) lv.canvas.parentNode.removeChild(lv.canvas); } };
};
B3D._debug = { buildScene, dressScene, camFit, lighting, skyTex, T };
export default B3D;
