// Oyunun C# kodunu tarayıcıda açar. Dosyalar tek pakette gelir: [4 bayt başlık boyu][başlık JSON][dosyalar].
async function unpack(onProgress) {
  const response = await fetch('runtime.json');
  if (!response.ok) throw new Error('runtime ' + response.status);
  const rows = await response.json();
  onProgress(.4);
  const packed = Uint8Array.from(atob(rows.map(row => row.part).join('')), c => c.charCodeAt(0));
  const bytes = new Uint8Array(await new Response(new Blob([packed]).stream().pipeThrough(new DecompressionStream('gzip'))).arrayBuffer());
  if (bytes.length !== rows[0].size) throw new Error('runtime eksik indi');
  const size = new DataView(bytes.buffer).getUint32(0, true), header = JSON.parse(new TextDecoder().decode(bytes.subarray(4, 4 + size)));
  return Object.fromEntries(header.map(([name, offset, length]) => [name, bytes.subarray(4 + size + offset, 4 + size + offset + length)]));
}

export async function openGame(onProgress) {
  const files = await unpack(onProgress);
  onProgress(.6);
  const { dotnet } = await import('./dotnet.js');
  const runtime = await dotnet.withResourceLoader((type, name, uri) => {
    if (type === 'dotnetjs') return new URL('./' + name, import.meta.url).href;
    const bytes = files[name];
    if (!bytes) return uri;
    const mime = name.endsWith('.wasm') ? 'application/wasm' : name.endsWith('.json') ? 'application/json' : 'application/octet-stream';
    return Promise.resolve(new Response(bytes, { headers: { 'Content-Type': mime } }));
  }).create();
  onProgress(.8);
  return (await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName)).Game;
}
