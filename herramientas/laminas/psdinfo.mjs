// Uso: node psdinfo.mjs <archivo.psd|psb> <salida.png>
// Lista el árbol de capas y exporta el compuesto reducido a PNG.
import fs from 'fs'; import zlib from 'zlib';
const [, , inp, outp] = process.argv;
const b = fs.readFileSync(inp); let p = 0;
const u8 = () => b[p++], u16 = () => { const v = b.readUInt16BE(p); p += 2; return v; },
  i16 = () => { const v = b.readInt16BE(p); p += 2; return v; },
  u32 = () => { const v = b.readUInt32BE(p); p += 4; return v; },
  i32 = () => { const v = b.readInt32BE(p); p += 4; return v; };
if (b.toString('ascii', 0, 4) !== '8BPS') throw 'no psd';
p = 4; const ver = u16(); const big = ver === 2; const len = () => big ? Number(b.readBigUInt64BE((p += 8) - 8)) : u32();
p += 6; const ch = u16(), H = u32(), W = u32(), depth = u16(), mode = u16();
console.log(`version ${ver} ${W}x${H} canales ${ch} depth ${depth} mode ${mode}`);
{ const a = u32(); p += a; } { const a = u32(); p += a; }
const lmLen = len(); const lmEnd = p + lmLen;
const liLen = len(); const liEnd = p + liLen;
let names = [];
if (liLen) {
  let cnt = Math.abs(i16());
  for (let i = 0; i < cnt; i++) {
    const t = i32(), l = i32(), bt = i32(), r = i32(); const nc = u16();
    p += nc * (big ? 10 : 6); p += 4; const blend = b.toString('ascii', p, p + 4); p += 4;
    p += 1; p += 1; const flags = u8(); p += 1;
    const ex = u32(); const exEnd = p + ex;
    { const a = u32(); p += a; } { const a = u32(); p += a; }
    const nl = u8(); let name = b.toString('latin1', p, p + nl); p += nl; p = p + ((4 - ((nl + 1) % 4)) % 4);
    let kind = 0; const keys=[]; const op=b[p-12-0];
    while (p < exEnd - 12) {
      const sig = b.toString('ascii', p, p + 4); const key = b.toString('ascii', p + 4, p + 8); p += 8;
      const l64 = big && ['LMsk', 'Lr16', 'Lr32', 'Layr', 'Mt16', 'Mt32', 'Mtrn', 'Alph', 'FMsk', 'lnk2', 'FEid', 'FXid', 'PxSD'].includes(key);
      keys.push(key); const kl = l64 ? Number(b.readBigUInt64BE((p += 8) - 8)) : u32(); const s = p;
      if (key === 'luni') { const n = b.readUInt32BE(p); name = ''; for (let k = 0; k < n; k++) name += String.fromCharCode(b.readUInt16BE(p + 4 + k * 2)); }
      if (key === 'lsct' || key === 'lsdk') kind = b.readUInt32BE(p);
      p = s + kl; if (sig === '8BIM' && (kl % 2)) { }
    }
    p = exEnd;
    names.push({ keys, blend, mask: 0, name, kind, hidden: !!(flags & 2), w: r - l, h: bt - t });
  }
}
// árbol (orden inverso: de arriba hacia abajo)
let depthI = 0; const out = [];
for (const n of names.slice().reverse()) {
  if (n.kind === 3) continue;
  if (n.kind === 1 || n.kind === 2) { out.push('  '.repeat(depthI) + '[G] ' + n.name + (n.hidden ? ' (oculta)' : '')); depthI++; continue; }
  out.push('  '.repeat(depthI) + n.name + (n.hidden ? ' (oculta)' : '') + ` ${n.w}x${n.h}`);
}
// corregir: los divisores de cierre (kind 3) aparecen antes en orden inverso
depthI = 0; const out2 = [];
for (const n of names.slice().reverse()) {
  if (n.kind === 3) { depthI = Math.max(0, depthI - 1); continue; }
  const pre = '  '.repeat(depthI);
  if (n.kind === 1 || n.kind === 2) { out2.push(pre + '[G] ' + n.name + (n.hidden ? ' (oculta)' : '')); depthI++; }
  else out2.push(pre + n.name + (n.hidden ? ' (oculta)' : '') + ` ${n.w}x${n.h}`);
}
console.log(`capas: ${names.length}`); const st={}; for(const n of names){ if(n.kind===3) continue; st["blend:"+n.blend]=(st["blend:"+n.blend]||0)+1; for(const k of n.keys) st[k]=(st[k]||0)+1;} console.log("TECNICAS", JSON.stringify(st)); if(process.env.ONLYSTATS) process.exit(0); console.log(out2.join('\n'));
// compuesto
p = lmEnd; const comp = u16(); if (depth !== 8 || !outp) process.exit(0);
const planeSize = W * H; const nPl = Math.min(ch, 4); const planes = [];
if (comp === 1) {
  const counts = []; for (let i = 0; i < ch * H; i++) counts.push(big ? u32() : u16());
  for (let c = 0; c < ch; c++) {
    const pl = Buffer.alloc(planeSize); let o = 0;
    for (let y = 0; y < H; y++) { const end = p + counts[c * H + y];
      while (p < end) { let n = b.readInt8(p++); if (n >= 0) { b.copy(pl, o, p, p + n + 1); p += n + 1; o += n + 1; } else if (n !== -128) { pl.fill(b[p++], o, o + 1 - n); o += 1 - n; } } }
    planes.push(pl);
  }
} else if (comp === 0) { for (let c = 0; c < ch; c++) { planes.push(b.subarray(p, p + planeSize)); p += planeSize; } }
else { console.log('compresion compuesto', comp); process.exit(0); }
const sc = Math.max(1, Math.ceil(Math.max(W, H) / 1200)); const w = Math.floor(W / sc), h = Math.floor(H / sc);
const raw = Buffer.alloc((w * 4 + 1) * h);
for (let y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; for (let x = 0; x < w; x++) { const si = y * sc * W + x * sc; const di = y * (w * 4 + 1) + 1 + x * 4;
  raw[di] = planes[0][si]; raw[di + 1] = planes[1][si]; raw[di + 2] = planes[2][si]; raw[di + 3] = ch > 3 ? planes[3][si] : 255; } }
const crcT = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crcT[n] = c >>> 0; }
const crc = buf => { let c = 0xffffffff; for (const x of buf) c = crcT[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (t, d) => { const L = Buffer.alloc(4); L.writeUInt32BE(d.length); const td = Buffer.concat([Buffer.from(t), d]); const C = Buffer.alloc(4); C.writeUInt32BE(crc(td)); return Buffer.concat([L, td, C]); };
const ih = Buffer.alloc(13); ih.writeUInt32BE(w, 0); ih.writeUInt32BE(h, 4); ih[8] = 8; ih[9] = 6;
fs.writeFileSync(outp, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ih), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]));
console.log('png', outp, w, h);
