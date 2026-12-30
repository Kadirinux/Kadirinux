// dotnet çıktısını ve sayfa dosyalarını tek bir statik klasöre toplar: node pack.mjs <publish klasörü> <hedef klasör>
import { readFileSync, writeFileSync, readdirSync, mkdirSync, copyFileSync } from 'node:fs';
import { gzipSync } from 'node:zlib';
import { join, dirname } from 'node:path';
import { fileURLToPath } from 'node:url';

const PART_LENGTH = 60000, PAGE_FILE = /\.(html|css|js)$/;
const [, , source, target] = process.argv;
if (!source || !target) throw new Error('Kullanım: node pack.mjs <publish klasörü> <hedef klasör>');
const here = dirname(fileURLToPath(import.meta.url)), framework = join(source, 'wwwroot/_framework');
mkdirSync(target, { recursive: true });
const header = [], parts = [];
let offset = 0;
for (const name of readdirSync(framework)) {
  if (name.endsWith('.js')) { copyFileSync(join(framework, name), join(target, name)); continue; }
  const bytes = readFileSync(join(framework, name));
  header.push([name, offset, bytes.length]);
  parts.push(bytes);
  offset += bytes.length;
}
const head = Buffer.from(JSON.stringify(header)), size = Buffer.alloc(4);
size.writeUInt32LE(head.length);
const raw = Buffer.concat([size, head, ...parts]), text = gzipSync(raw, { level: 9 }).toString('base64');
const rows = [];
for (let i = 0; i < text.length; i += PART_LENGTH) rows.push(JSON.stringify({ size: raw.length, part: text.slice(i, i + PART_LENGTH) }));
writeFileSync(join(target, 'runtime.json'), '[\n' + rows.join(',\n') + '\n]\n');
for (const name of readdirSync(here).filter(file => PAGE_FILE.test(file))) copyFileSync(join(here, name), join(target, name));
