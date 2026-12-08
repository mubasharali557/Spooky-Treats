// Takes a full-resolution screenshot of the gameplay screen (1080x1920) in headless Edge / Chrome, after every
// image has loaded, and reports any image that failed to load. Used to compare the screen with the reference art.
// Usage: (dev server running)  node scripts/screenshot.mjs [url] [outFile]
import { spawn } from 'node:child_process';
import { mkdtempSync, writeFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const URL = process.argv[2] || 'http://localhost:5173/';
const OUT = process.argv[3] || 'gameplay.png';
const BROWSERS = [
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
];
const exe = BROWSERS.find((p) => existsSync(p));
const PORT = 9300 + Math.floor(Math.random() * 600);
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

let failures = 0, checks = 0;
const check = (ok, what) => { checks++; console.log((ok ? 'PASS ' : 'FAIL ') + what); if (!ok) failures++; };

const browser = spawn(exe, [
  '--headless=new', '--disable-gpu', `--remote-debugging-port=${PORT}`, '--window-size=540,960',
  `--user-data-dir=${mkdtempSync(join(tmpdir(), 'spooky-'))}`, '--autoplay-policy=no-user-gesture-required', 'about:blank',
], { stdio: 'ignore' });

let ws, nextId = 1;
const pending = new Map();
const errors = [];
function send(method, params = {}) {
  const id = nextId++;
  ws.send(JSON.stringify({ id, method, params }));
  return new Promise((res, rej) => pending.set(id, { res, rej }));
}
async function evaluate(expr) {
  const r = await send('Runtime.evaluate', { expression: expr, returnByValue: true, awaitPromise: true });
  if (r.exceptionDetails) throw new Error('evaluate failed: ' + JSON.stringify(r.exceptionDetails).slice(0, 300));
  return r.result.value;
}
async function shot(name) {
  const r = await send('Page.captureScreenshot', { format: 'png' });
  writeFileSync(join(OUT, name), Buffer.from(r.data, 'base64'));
}
async function waitFor(expr, ms = 8000) {
  const end = Date.now() + ms;
  while (Date.now() < end) {
    if (await evaluate(expr)) return true;
    await sleep(100);
  }
  return false;
}
const mouse = (type, x, y) => send('Input.dispatchMouseEvent', { type, x, y, button: 'left', buttons: type === 'mouseReleased' ? 0 : 1, clickCount: 1, pointerType: 'mouse' });
async function click(x, y) { await mouse('mouseMoved', x, y); await mouse('mousePressed', x, y); await mouse('mouseReleased', x, y); }
async function mouseSwipe(a, b) {
  await mouse('mousePressed', a.x, a.y);
  for (let i = 1; i <= 6; i++) { await mouse('mouseMoved', a.x + ((b.x - a.x) * i) / 6, a.y + ((b.y - a.y) * i) / 6); await sleep(16); }
  await mouse('mouseReleased', b.x, b.y);
}
async function touchSwipe(a, b) {
  await send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: a.x, y: a.y }] });
  for (let i = 1; i <= 6; i++) { await send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: a.x + ((b.x - a.x) * i) / 6, y: a.y + ((b.y - a.y) * i) / 6 }] }); await sleep(16); }
  await send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
}

/** Screen centres of the two cells of a legal move (board y = 0 is the bottom row). */
const HINT_JS = `(() => {
  const s = window.__spooky.session, h = s.board.findHint(), r = document.querySelector('.board').getBoundingClientRect();
  const W = s.board.w, H = s.board.h;
  const p = (c) => ({ x: r.left + (c.x + 0.5) / W * r.width, y: r.top + (H - 1 - c.y + 0.5) / H * r.height });
  return { a: p(h[0]), b: p(h[1]) };
})()`;
const STATE_JS = `(() => { const g = window.__spooky; if (!g) return null; const s = g.session; return {
  moves: s.movesLeft, score: s.score, state: s.state, level: s.level.number, active: s.board.activeCount(), input: g.inputEnabled,
  pieces: document.querySelectorAll('.piece').length, games: document.querySelectorAll('.game').length,
  hudScore: [...document.querySelectorAll('.game .txt')].map(t => t.textContent),
  movesText: document.querySelector('.moves-badge .txt')?.textContent, target: s.level.target }; })()`;

try {
  let version = null;
  for (let i = 0; i < 100 && !version; i++) { try { version = await (await fetch(`http://127.0.0.1:${PORT}/json/version`)).json(); } catch { await sleep(200); } }
  const targets = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
  ws = new WebSocket(targets.find((t) => t.type === 'page').webSocketDebuggerUrl);
  await new Promise((r) => ws.addEventListener('open', r));
  ws.addEventListener('message', (m) => {
    const msg = JSON.parse(m.data);
    if (msg.id && pending.has(msg.id)) { const p = pending.get(msg.id); pending.delete(msg.id); msg.error ? p.rej(new Error(msg.error.message)) : p.res(msg.result); }
  });
  await send('Runtime.enable');
  await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 540, height: 960, deviceScaleFactor: 2, mobile: true });
  await send('Page.navigate', { url: URL });
  await sleep(2000);
  await evaluate(`localStorage.clear()`);
  await send('Page.navigate', { url: URL });
  await waitFor(`!!document.querySelector('.play-btn')`, 10000);
  await sleep(1500);
  const b = await evaluate(`(() => { const r = document.querySelector('.play-btn').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
  await click(b.x, b.y);
  await waitFor(`!!window.__spooky && window.__spooky.ready`, 10000);
  await evaluate(`Promise.all([...document.images].map((i) => i.complete ? 0 : new Promise((r) => { i.onload = i.onerror = r; })))`);
  await sleep(2500);
  const broken = await evaluate(`[...document.images].filter((i) => !i.naturalWidth).map((i) => i.getAttribute('src'))`);
  console.log(broken.length ? 'BROKEN IMAGES: ' + broken.join(', ') : 'all images loaded');
  const r = await send('Page.captureScreenshot', { format: 'png' });
  writeFileSync(OUT, Buffer.from(r.data, 'base64'));
  console.log('saved ' + OUT);
} catch (e) {
  console.log('screenshot failed: ' + e.message);
  process.exitCode = 1;
} finally {
  try { ws && ws.close(); } catch {}
  browser.kill();
}
process.exit(process.exitCode || 0);
