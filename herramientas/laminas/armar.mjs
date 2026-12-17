// Uso: node armar.mjs <carpeta de capas> <carpeta de salida>
// Lee cada manifiesto.json (lo escribe laminas2.ps1) y arma un PSD por lámina:
// un grupo por asset con su caja, la imagen y el epígrafe, y estilos de capa editables.
import fs from 'fs';
import path from 'path';
import { createRequire } from 'module';
const require = createRequire(import.meta.url);
const { writePsdBuffer } = require('ag-psd');
const { PNG } = require('pngjs');

const [, , capasDir, salida] = process.argv;
fs.mkdirSync(salida, { recursive: true });

const px = v => ({ units: 'Pixels', value: v });
const efectos = {
  sombra: { dropShadow: [{ enabled: true, present: true, showInDialog: true, color: { r: 0, g: 0, b: 0 }, opacity: 0.65, angle: 120, useGlobalLight: false, distance: px(10), size: px(24), choke: px(0), blendMode: 'multiply' }] },
  sombraInterior: { innerShadow: [{ enabled: true, present: true, showInDialog: true, color: { r: 0, g: 0, b: 0 }, opacity: 0.5, angle: 120, useGlobalLight: false, distance: px(6), size: px(20), choke: px(0), blendMode: 'multiply' }] },
  resplandor: { outerGlow: { enabled: true, present: true, showInDialog: true, color: { r: 196, g: 120, b: 64 }, opacity: 0.45, size: px(16), choke: px(0), blendMode: 'screen' } },
};

const leer = f => {
  const p = PNG.sync.read(fs.readFileSync(f));
  return { width: p.width, height: p.height, data: new Uint8ClampedArray(p.data.buffer, p.data.byteOffset, p.data.length) };
};

for (const d of fs.readdirSync(capasDir).sort()) {
  const man = path.join(capasDir, d, 'manifiesto.json');
  if (!fs.existsSync(man)) continue;
  const m = JSON.parse(fs.readFileSync(man, 'utf8').replace(/^﻿/, ''));
  const capas = Array.isArray(m.capas) ? m.capas : [m.capas];

  // Grupos en el orden en que aparecen: el primero queda abajo de todo.
  const grupos = new Map();
  for (const c of capas) {
    const capa = { name: c.nombre, left: c.x, top: c.y, imageData: leer(c.archivo) };
    if (c.fx && efectos[c.fx]) capa.effects = efectos[c.fx];
    if (!grupos.has(c.grupo)) grupos.set(c.grupo, []);
    grupos.get(c.grupo).push(capa);
  }
  const children = [...grupos].map(([nombre, hijos]) => ({ name: nombre, opened: false, children: hijos }));

  const psd = { width: m.ancho, height: m.alto, children, imageData: leer(m.compuesto) };
  const buf = writePsdBuffer(psd, { generateThumbnail: false });
  const dest = path.join(salida, m.nombre + '.psd');
  fs.writeFileSync(dest, buf);
  console.log(`${m.nombre}.psd  ${capas.length} capas en ${children.length} grupos  ${(buf.length / 1e6).toFixed(1)} MB`);
}
