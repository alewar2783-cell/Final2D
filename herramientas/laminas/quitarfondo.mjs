// Uso: node quitarfondo.mjs <imagen.png> [tolerancia]
// Vuelve transparente el fondo negro liso que queda en el compuesto de algunos PSB (sin canal alfa).
// Relleno por inundación desde los bordes: solo se borra el negro conectado al borde, no las sombras del personaje.
import fs from 'fs'; import { PNG } from 'pngjs';
const [, , f, tol = '10'] = process.argv; const t = +tol;
const png = PNG.sync.read(fs.readFileSync(f)); const { width: w, height: h, data: d } = png;
const negro = i => d[i * 4 + 3] > 0 && Math.max(d[i * 4], d[i * 4 + 1], d[i * 4 + 2]) <= t;
const visto = new Uint8Array(w * h); const pila = [];
for (let x = 0; x < w; x++) pila.push(x, (h - 1) * w + x);
for (let y = 0; y < h; y++) pila.push(y * w, y * w + w - 1);
let n = 0;
while (pila.length) { const i = pila.pop(); if (visto[i] || !negro(i)) continue; visto[i] = 1; d[i * 4 + 3] = 0; n++;
  const x = i % w, y = (i / w) | 0; if (x > 0) pila.push(i - 1); if (x < w - 1) pila.push(i + 1); if (y > 0) pila.push(i - w); if (y < h - 1) pila.push(i + w); }
fs.writeFileSync(f, PNG.sync.write(png)); console.log(`${f}: ${n} px de fondo quitados`);
