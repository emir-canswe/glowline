// AKIM - SVG -> PNG sprite renderer
// Kullanim:  node render.mjs            (hepsini render eder)
//            node render.mjs craft_     (sadece ismi 'craft_' ile baslayanlari)
//
// Kaynak SVG'ler:  <proje>/art-source/svg/*.svg
// Cikti PNG'ler:   <proje>/Assets/_Project/Art/Generated/Sprites/*.png
//
// Her SVG 2x supersample ile render edilir (resvg zaten yuksek kaliteli AA yapar),
// hedef boyut art-source/manifest.json icinde tanimlanir.

import { Resvg } from '@resvg/resvg-js';
import { readFileSync, writeFileSync, readdirSync, mkdirSync, existsSync } from 'node:fs';
import { join, dirname, basename } from 'node:path';
import { fileURLToPath } from 'node:url';

const HERE = dirname(fileURLToPath(import.meta.url));
const ROOT = join(HERE, '..', '..');
const SRC_DIR = join(ROOT, 'art-source', 'svg');
const OUT_DIR = join(ROOT, 'Assets', '_Project', 'Art', 'Generated', 'Sprites');
const MANIFEST = join(ROOT, 'art-source', 'manifest.json');

const SUPERSAMPLE = 2;

let manifest = { default: 256, sizes: {} };
if (existsSync(MANIFEST)) {
  manifest = { ...manifest, ...JSON.parse(readFileSync(MANIFEST, 'utf8')) };
}

function targetSize(name) {
  if (manifest.sizes && manifest.sizes[name] != null) return manifest.sizes[name];
  for (const [prefix, size] of Object.entries(manifest.prefixes ?? {})) {
    if (name.startsWith(prefix)) return size;
  }
  return manifest.default;
}

mkdirSync(OUT_DIR, { recursive: true });

const filter = process.argv[2] ?? '';
const files = readdirSync(SRC_DIR)
  .filter((f) => f.toLowerCase().endsWith('.svg'))
  .filter((f) => f.startsWith(filter))
  .sort();

if (files.length === 0) {
  console.log(`Render edilecek SVG bulunamadi (${SRC_DIR}, filtre: "${filter}")`);
  process.exit(0);
}

let ok = 0;
const failures = [];

for (const file of files) {
  const name = basename(file, '.svg');
  const size = targetSize(name);
  try {
    const svg = readFileSync(join(SRC_DIR, file), 'utf8');
    const resvg = new Resvg(svg, {
      fitTo: { mode: 'width', value: size * SUPERSAMPLE },
      background: 'rgba(0,0,0,0)',
      shapeRendering: 2, // geometricPrecision
      imageRendering: 0, // optimizeQuality
    });
    writeFileSync(join(OUT_DIR, `${name}.png`), resvg.render().asPng());
    console.log(`  ok  ${name}.png  (${size * SUPERSAMPLE}px -> ${size}px hedef)`);
    ok++;
  } catch (err) {
    failures.push(`${name}: ${err.message}`);
    console.log(`  HATA ${name}: ${err.message}`);
  }
}

console.log(`\n${ok}/${files.length} sprite render edildi -> ${OUT_DIR}`);
if (failures.length) {
  console.log('Basarisiz:');
  for (const f of failures) console.log('  - ' + f);
  process.exit(1);
}
