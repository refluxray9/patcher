// symbol.mjs <Arbeitsordner>: rendert symbol.svg in allen Groessen fuer symbol.ico, ohne Fenster (bauen.py symbol)
import { spawn } from 'node:child_process'; import { writeFileSync, readFileSync, rmSync } from 'node:fs'; import { fileURLToPath, pathToFileURL } from 'node:url';
const ort = fileURLToPath(new URL('../logo/', import.meta.url)), profil = process.argv[2] + '/profil_symbol', port = 9336, pause = ms => new Promise(r => setTimeout(r, ms));
const c = spawn('C:/Program Files/Google/Chrome/Application/chrome.exe', ['--headless=new', '--disable-gpu', '--no-first-run', '--remote-debugging-port=' + port, '--user-data-dir=' + profil, 'about:blank'], { stdio: 'ignore' });
try {
  let t; for (let i = 0; i < 40 && !t; i++) { await pause(250); t = await fetch(`http://127.0.0.1:${port}/json`).then(r => r.json()).then(l => l.find(x => x.type === 'page')).catch(() => 0); }
  const w = new WebSocket(t.webSocketDebuggerUrl); await new Promise(r => w.onopen = r); let n = 0; const offen = new Map(); w.onmessage = e => { const m = JSON.parse(e.data); if (m.id) { offen.get(m.id)(m.result ?? m.error); offen.delete(m.id); } };
  const ruf = (method, params = {}) => new Promise(r => { offen.set(++n, r); w.send(JSON.stringify({ id: n, method, params })); }); await ruf('Page.enable'); await ruf('Emulation.setDefaultBackgroundColorOverride', { color: { r: 0, g: 0, b: 0, a: 0 } });
  const svg = d => 'data:text/html;base64,' + Buffer.from('<style>body{margin:0}svg{display:block;width:100vw;height:100vw}</style>' + readFileSync(ort + d, 'utf8')).toString('base64');
  for (const g of [16, 20, 24, 32, 40, 48, 64, 128, 256]) { const datei = process.argv[2] + '/s' + g + '.png', url = svg('symbol.svg'), b = g, h = g;
    await ruf('Emulation.setDeviceMetricsOverride', { width: b, height: h, deviceScaleFactor: 1, mobile: false }); await ruf('Page.navigate', { url }); await pause(200);
    const s = await ruf('Page.captureScreenshot', { format: 'png', clip: { x: 0, y: 0, width: b, height: h, scale: 1 } }); writeFileSync(datei, Buffer.from(s.data, 'base64'));
  } w.close();
} finally { c.kill(); await pause(600); try { rmSync(profil, { recursive: true, force: true, maxRetries: 5 }); } catch {} }
