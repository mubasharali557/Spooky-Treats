// Screenshots of every screen (title, settings, level select, gameplay, pause) at several viewport sizes,
// in headless Edge / Chrome, and a report of broken images and console errors.
// Usage: (dev server running)  node scripts/screens.mjs [outDir] [url]
import { spawn } from 'node:child_process';
import { mkdtempSync, mkdirSync, writeFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const OUT = process.argv[2] || 'screens';
const URL = process.argv[3] || 'http://localhost:5173/';
const VIEWS = [
  { name: 'phone', width: 390, height: 844, scale: 2, mobile: true },
  { name: 'small-phone', width: 320, height: 568, scale: 2, mobile: true },
  { name: 'tablet', width: 820, height: 1180, scale: 1, mobile: true },
  { name: 'desktop', width: 1440, height: 900, scale: 1, mobile: false },
  { name: 'phone-landscape', width: 844, height: 390, scale: 2, mobile: true },
];
const BROWSERS = [
  'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Microsoft/Edge/Application/msedge.exe',
  'C:/Program Files/Google/Chrome/Application/chrome.exe',
];
const exe = BROWSERS.find((p) => existsSync(p));
const PORT = 9300 + Math.floor(Math.random() * 600);
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
mkdirSync(OUT, { recursive: true });

const browser = spawn(exe, [
  '--headless=new', '--disable-gpu', `--remote-debugging-port=${PORT}`, '--window-size=1440,1200',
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
async function waitFor(expr, ms = 8000) {
  const end = Date.now() + ms;
  while (Date.now() < end) {
    if (await evaluate(expr)) return true;
    await sleep(100);
  }
  return false;
}
async function tap(selector) {
  const b = await evaluate(`(() => { const e = document.querySelector(${JSON.stringify(selector)}); if (!e) return null; const r = e.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
  if (!b) throw new Error('missing ' + selector);
  await send('Input.dispatchMouseEvent', { type: 'mouseMoved', x: b.x, y: b.y });
  await send('Input.dispatchMouseEvent', { type: 'mousePressed', x: b.x, y: b.y, button: 'left', buttons: 1, clickCount: 1 });
  await send('Input.dispatchMouseEvent', { type: 'mouseReleased', x: b.x, y: b.y, button: 'left', buttons: 0, clickCount: 1 });
}
const imagesReady = () => evaluate(`Promise.all([...document.images].map((i) => i.complete ? 0 : new Promise((r) => { i.onload = i.onerror = r; })))`);
let broken = new Set();
async function shot(name) {
  await imagesReady();
  await sleep(700);
  for (const b of await evaluate(`[...document.images].filter((i) => !i.naturalWidth).map((i) => i.getAttribute('src'))`)) broken.add(b);
  const r = await send('Page.captureScreenshot', { format: 'png' });
  writeFileSync(join(OUT, name + '.png'), Buffer.from(r.data, 'base64'));
  console.log('saved ' + name);
}

// Some progress so the level grid shows every state: 1-6 cleared with 1-3 stars, 7 current, 8+ locked.
const SAVE = { unlocked: 7, stars: [0, 3, 2, 3, 1, 2, 3, ...new Array(45).fill(0)], best: new Array(51).fill(0), boosters: [3, 3, 3, 3], sound: false, music: false, sfxVolume: 1, musicVolume: 0.8, vibration: true, quality: 'high' };

try {
  for (let i = 0; i < 100; i++) { try { await (await fetch(`http://127.0.0.1:${PORT}/json/version`)).json(); break; } catch { await sleep(200); } }
  const targets = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
  ws = new WebSocket(targets.find((t) => t.type === 'page').webSocketDebuggerUrl);
  await new Promise((r) => ws.addEventListener('open', r));
  ws.addEventListener('message', (m) => {
    const msg = JSON.parse(m.data);
    if (msg.id && pending.has(msg.id)) { const p = pending.get(msg.id); pending.delete(msg.id); msg.error ? p.rej(new Error(msg.error.message)) : p.res(msg.result); }
    if (msg.method === 'Runtime.exceptionThrown') errors.push(msg.params.exceptionDetails.exception?.description || msg.params.exceptionDetails.text);
    if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error') errors.push(msg.params.args.map((a) => a.value ?? a.description).join(' '));
  });
  await send('Runtime.enable');
  await send('Page.enable');
  await send('Page.navigate', { url: URL });
  await waitFor(`location.href.startsWith('http') && document.readyState === 'complete'`, 15000);

  for (const v of VIEWS) {
    await send('Emulation.setDeviceMetricsOverride', { width: v.width, height: v.height, deviceScaleFactor: v.scale, mobile: v.mobile });
    await send('Emulation.setTouchEmulationEnabled', { enabled: v.mobile });
    await evaluate(`localStorage.setItem('spooky_treats_progress_v1', ${JSON.stringify(JSON.stringify(SAVE))})`);
    await send('Page.navigate', { url: URL });
    await waitFor(`!!document.querySelector('.play-btn')`, 10000);
    await sleep(2600);
    if (await evaluate(`(() => { const e = document.querySelector('.rotate-hint'); return !!e && getComputedStyle(e).display !== 'none'; })()`)) {
      await shot(`${v.name}-hint`);
      await tap('.rotate-hint button');
    }
    await shot(`${v.name}-title`);
    if (v.name === 'phone' || v.name === 'desktop' || v.name === 'phone-landscape') {
      await tap('.menu-right');
      await waitFor(`!!document.querySelector('.settings .popup-panel')`);
      await sleep(500);
      await shot(`${v.name}-settings`);
      await tap('.settings .gem-btn');
      await sleep(400);
    }
    await tap('.menu-left');
    await waitFor(`!!document.querySelector('.level-select .lvl')`);
    await sleep(1200);
    await shot(`${v.name}-levels`);
    if (v.name === 'phone') {
      await tap('.lvl[aria-label^="Level 9,"]');
      await sleep(200);
      await shot(`${v.name}-levels-locked`);
      await evaluate(`document.querySelector('.ls-scroll').scrollTop = 99999`);
      await sleep(400);
      await shot(`${v.name}-levels-bottom`);
    }
    await evaluate(`document.querySelector('.lvl.current').scrollIntoView({ block: 'center' })`);
    await sleep(300);
    await tap('.lvl.current');
    await waitFor(`!!window.__spooky && window.__spooky.ready`, 10000);
    await sleep(1800);
    await shot(`${v.name}-game`);
    if (v.name === 'phone') {
      await tap('.gear-btn');
      await sleep(600);
      await shot(`${v.name}-pause`);
      await tap('.popup-panel [aria-label="Settings"]');
      await sleep(600);
      await shot(`${v.name}-game-settings`);
    }
  }
  console.log(broken.size ? 'BROKEN IMAGES: ' + [...broken].join(', ') : 'all images loaded');
  console.log(errors.length ? 'CONSOLE ERRORS:\n' + errors.join('\n') : 'no console errors');
  if (broken.size || errors.length) process.exitCode = 1;
} catch (e) {
  console.log('screens failed: ' + e.message);
  process.exitCode = 1;
} finally {
  try { ws && ws.close(); } catch {}
  browser.kill();
}
process.exit(process.exitCode || 0);
