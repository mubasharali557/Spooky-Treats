// End-to-end test of the PLAY button and gameplay in a real browser (headless Microsoft Edge / Chrome),
// driven through the DevTools protocol with genuine mouse and touch input events.
// Usage: (dev server running)  node scripts/play-test.mjs [url] [screenshotDir]
import { spawn } from 'node:child_process';
import { mkdtempSync, writeFileSync, existsSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';

const URL = process.argv[2] || 'http://localhost:5173/';
const OUT = process.argv[3] || '.';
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
  // ---- connect
  let version = null;
  for (let i = 0; i < 100 && !version; i++) { try { version = await (await fetch(`http://127.0.0.1:${PORT}/json/version`)).json(); } catch { await sleep(200); } }
  const targets = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
  const page = targets.find((t) => t.type === 'page');
  ws = new WebSocket(page.webSocketDebuggerUrl);
  await new Promise((r) => ws.addEventListener('open', r));
  ws.addEventListener('message', (m) => {
    const msg = JSON.parse(m.data);
    if (msg.id && pending.has(msg.id)) { const p = pending.get(msg.id); pending.delete(msg.id); msg.error ? p.rej(new Error(msg.error.message)) : p.res(msg.result); }
    if (msg.method === 'Runtime.exceptionThrown') errors.push(msg.params.exceptionDetails.exception?.description || msg.params.exceptionDetails.text);
    if (msg.method === 'Runtime.consoleAPICalled' && msg.params.type === 'error') errors.push(msg.params.args.map((a) => a.value || a.description).join(' '));
  });
  await send('Runtime.enable');
  await send('Page.enable');
  await send('Emulation.setDeviceMetricsOverride', { width: 450, height: 800, deviceScaleFactor: 1, mobile: true });
  await send('Emulation.setTouchEmulationEnabled', { enabled: true, maxTouchPoints: 5 });
  await evaluate(`localStorage.clear()`).catch(() => {});
  await send('Page.navigate', { url: URL });
  await sleep(2500);
  await evaluate(`localStorage.clear()`);

  // ---- 1. title screen + PLAY button reachable
  check(await waitFor(`!!document.querySelector('.play-btn')`), 'title screen shows the PLAY button');
  const btn = await evaluate(`(() => { const r = document.querySelector('.play-btn').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
  const topEl = await evaluate(`(() => { const e = document.elementFromPoint(${btn.x}, ${btn.y}); return !!(e && e.closest('.play-btn')); })()`);
  check(topEl, 'nothing covers the PLAY button (it is the top element under the pointer)');
  await shot('e2e-1-title.png');

  // ---- 2. double-click PLAY
  await click(btn.x, btn.y);
  await sleep(60);
  await click(btn.x, btn.y);
  check(await waitFor(`!!window.__spooky && document.querySelectorAll('.game').length === 1`, 5000), 'clicking PLAY opened the gameplay screen');
  await sleep(300);
  let st = await evaluate(STATE_JS);
  check(st.games === 1, 'exactly one game started despite the double click');
  check(!(await evaluate(`!!document.querySelector('.play-btn')`)), 'title screen was replaced by the game');
  check(st.level === 1, 'started the first unlocked level (level 1 on a fresh save)');
  check(await waitFor(`window.__spooky.ready`, 5000), 'board finished its intro and accepts input');
  st = await evaluate(STATE_JS);
  check(st.pieces === st.active && st.pieces > 0, `board shows every treat (${st.pieces}/${st.active})`);
  check(st.hudScore.includes('Target') && st.hudScore.includes(st.target.toLocaleString('en-US')), 'HUD shows the score target (' + st.target + ')');
  check(st.hudScore.includes('Score') && st.hudScore.includes('0'), 'HUD shows the current score (0)');
  check(st.movesText === String(st.moves) && st.moves === 30, `HUD shows the moves counter (${st.movesText} moves on the easy first level)`);
  await shot('e2e-2-game.png');

  await waitFor(`window.__spooky.ready`, 8000);
  // ---- 3. invalid swap is rejected
  const invalid = await evaluate(`(() => {
    const s = window.__spooky.session, B = s.board, r = document.querySelector('.board').getBoundingClientRect();
    for (let x = 0; x < B.w - 1; x++) for (let y = 0; y < B.h; y++)
      if (B.active(x, y) && B.active(x + 1, y) && !B.isLegalSwap({ x, y }, { x: x + 1, y })) {
        const p = (c) => ({ x: r.left + (c.x + 0.5) / B.w * r.width, y: r.top + (B.h - 1 - c.y + 0.5) / B.h * r.height });
        return { a: p({ x, y }), b: p({ x: x + 1, y }) };
      }
    return null; })()`);
  if (invalid) {
    const m3 = (await evaluate(STATE_JS)).moves;
    await mouseSwipe(invalid.a, invalid.b);
    await sleep(700);
    check((await evaluate(STATE_JS)).moves === m3, 'invalid swap bounces back without using a move');
  }

  // ---- 4. pause / resume (before any move: level 1 is easy enough to be won within a few moves)
  const pause = await evaluate(`(() => { const r = document.querySelector('[aria-label="Pause and settings"]').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
  await click(pause.x, pause.y);
  check(await waitFor(`!!document.querySelector('.popup-panel') && document.body.innerText.includes('Paused')`, 2000), 'gear button opens the pause popup');
  await sleep(600); // let the popup finish scaling in before reading button positions
  check(!(await evaluate('window.__spooky.inputEnabled')), 'board input is blocked while paused');
  await shot('e2e-4-paused.png');
  const resume = await evaluate(`(() => { const b = [...document.querySelectorAll('.gem-btn')].find(b => b.textContent.includes('RESUME')); const r = b.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
  await click(resume.x, resume.y);
  check(await waitFor(`!document.querySelector('.popup-panel') && window.__spooky.ready`, 3000), 'Resume closes the popup and play continues');


  // ---- 5. play level 1 to the end with the hint bot to reach Level Complete / Failed
  let h;
  await waitFor(`window.__spooky.ready`, 5000);
  for (let i = 0; i < 40; i++) {
    const s = await evaluate(`window.__spooky.session.state`);
    if (s !== 'playing') break;
    if (!(await waitFor(`window.__spooky.ready || window.__spooky.session.state !== 'playing'`, 15000))) break;
    if ((await evaluate(`window.__spooky.session.state`)) !== 'playing') break;
    await sleep(150);
    h = await evaluate(HINT_JS);
    await mouseSwipe(h.a, h.b);
    await sleep(400);
  }
  const ended = await waitFor(`!!document.querySelector('.popup-panel')`, 15000);
  await sleep(600);
  const endText = await evaluate(`document.querySelector('.popup-panel')?.innerText || ''`);
  check(ended && /NEXT|RETRY/.test(endText), 'level ends with the Level Complete or Level Failed popup');
  check(/NEXT/.test(endText), 'level 1 is beginner-easy: always taking the first hinted swap wins it');
  await sleep(1800);
  await shot('e2e-5-end.png');
  if (/NEXT/.test(endText)) {
    const next = await evaluate(`(() => { const b = [...document.querySelectorAll('.gem-btn')].find(b => b.textContent.includes('NEXT')); const r = b.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
    await click(next.x, next.y);
    check(await waitFor(`window.__spooky.session.level.number === 2`, 3000), 'NEXT starts level 2');
    check(await evaluate(`JSON.parse(localStorage.getItem('spooky_treats_progress_v1')).unlocked === 2`), 'progress saved: level 2 unlocked');
  } else {
    const retry = await evaluate(`(() => { const b = [...document.querySelectorAll('.gem-btn')].find(b => b.textContent.includes('RETRY')); const r = b.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
    await click(retry.x, retry.y);
    check(await waitFor(`window.__spooky.session.movesLeft === window.__spooky.session.level.moves && !document.querySelector('.popup-panel')`, 3000), 'RETRY restarts the level');
  }

  // ---- 6. input methods on level 2 (level 1 is usually won within three moves)
  await waitFor(`window.__spooky.ready`, 8000);
  st = await evaluate(STATE_JS);
  // mouse swipe a legal move
  h = await evaluate(HINT_JS);
  const before = st;
  await mouseSwipe(h.a, h.b);
  await sleep(200);
  check(await waitFor(`window.__spooky.session.movesLeft === ${before.moves - 1}`, 3000), 'mouse swipe made a move');
  check(await waitFor(`window.__spooky.ready && document.querySelectorAll('.piece').length === window.__spooky.session.board.activeCount()`, 8000), 'cascade finished and board refilled');
  st = await evaluate(STATE_JS);
  check(st.score > 0 && st.hudScore.includes(st.score.toLocaleString('en-US')), `match scored and HUD score updated (${st.score})`);
  check(st.movesText === String(st.moves), `moves counter updated (${st.movesText})`);
  await shot('e2e-3-after-mouse-move.png');

  // touch swipe (Android-style)
  await sleep(300);
  h = await evaluate(HINT_JS);
  const movesBefore = st.moves;
  await touchSwipe(h.a, h.b);
  check(await waitFor(`window.__spooky.session.movesLeft === ${movesBefore - 1}`, 3000), 'touch swipe made a move');
  await waitFor(`window.__spooky.ready && document.querySelectorAll('.piece').length === window.__spooky.session.board.activeCount()`, 8000);

  // tap-to-select then tap neighbour
  h = await evaluate(HINT_JS);
  const m2 = (await evaluate(STATE_JS)).moves;
  await click(h.a.x, h.a.y);
  await sleep(120);
  await click(h.b.x, h.b.y);
  check(await waitFor(`window.__spooky.session.movesLeft === ${m2 - 1}`, 3000), 'tap one treat then its neighbour makes a move');
  await waitFor(`window.__spooky.ready && document.querySelectorAll('.piece').length === window.__spooky.session.board.activeCount()`, 8000);
  await sleep(800);

  // ---- 7. Home, then PLAY again works (continues at the highest unlocked level)
  await click(pause.x, pause.y);
  await waitFor(`!!document.querySelector('.popup-panel')`, 2000);
  await sleep(600);
  const home = await evaluate(`(() => { const r = document.querySelector('[aria-label="Home"]').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
  await click(home.x, home.y);
  check(await waitFor(`!!document.querySelector('.play-btn') && !document.querySelector('.game')`, 3000), 'Home returns to the title screen');
  await sleep(1500);
  const btn2 = await evaluate(`(() => { const r = document.querySelector('.play-btn').getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2 }; })()`);
  await send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: btn2.x, y: btn2.y }] });
  await send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  check(await waitFor(`document.querySelectorAll('.game').length === 1`, 4000), 'tapping PLAY with touch starts the game again');
  check(await waitFor(`window.__spooky && window.__spooky.session.level.number === 2`, 3000), 'PLAY continues at level 2 after level 1 was beaten');

  // ---- 8. main menu: Levels and Settings buttons beside PLAY
  const center = (sel) => evaluate(`(() => { const e = document.querySelector(${JSON.stringify(sel)}); if (!e) return null; const r = e.getBoundingClientRect(); return { x: r.left + r.width / 2, y: r.top + r.height / 2, w: r.width, h: r.height, left: r.left }; })()`);
  const tapSel = async (sel) => { const c = await center(sel); if (!c) throw new Error('missing ' + sel); await click(c.x, c.y); return c; };
  const saved = () => evaluate(`JSON.parse(localStorage.getItem('spooky_treats_progress_v1'))`);
  await waitFor(`window.__spooky.ready`, 5000);
  await tapSel('.gear-btn');
  await waitFor(`!!document.querySelector('.popup-panel')`, 2000);
  await sleep(500);
  await tapSel('.popup-panel [aria-label="Home"]');
  check(await waitFor(`!!document.querySelector('.play-btn') && !document.querySelector('.game')`, 3000), 'back on the title screen');
  await sleep(2200); // menu buttons finish their entrance
  const playBox = await center('.play-btn'), lvBox = await center('.menu-left'), setBox = await center('.menu-right');
  check(lvBox && setBox && lvBox.x < playBox.x && setBox.x > playBox.x && Math.abs(lvBox.y - playBox.y) < playBox.h, 'Levels and Settings buttons sit either side of PLAY');
  check(lvBox.w >= 44 && setBox.w >= 44, `menu buttons are tap-friendly (${Math.round(lvBox.w)}px)`);
  check(await evaluate(`[...document.querySelectorAll('.menu-btn')].every((b) => { const r = b.getBoundingClientRect(); return document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2)?.closest('.menu-btn') === b; })`), 'nothing covers the menu buttons');

  // ---- 9. level select
  await tapSel('.menu-left');
  check(await waitFor(`document.querySelectorAll('.level-select .lvl').length === 50`, 3000), 'Levels opens the level grid with all 50 levels');
  await sleep(1300);
  const grid = await evaluate(`[...document.querySelectorAll('.lvl')].slice(0, 4).map((b) => b.className)`);
  check(/done/.test(grid[0]) && /current/.test(grid[1]) && /locked/.test(grid[2]) && /locked/.test(grid[3]), 'level 1 completed, level 2 current, level 3+ locked');
  check(await evaluate(`document.querySelectorAll('.lvl')[0].querySelectorAll('.lvl-stars img').length === 3`), 'completed level shows its stars');
  check(await evaluate(`document.querySelector('.ls-count').textContent === '1/50'`), 'header shows the progress (1/50 cleared)');
  await tapSel('.lvl[aria-label^="Level 3,"]');
  check(await waitFor(`!!document.querySelector('.lvl.shake') && !!document.querySelector('.ls-toast')`, 1000), 'tapping a locked level shakes it and explains how to unlock it');
  await sleep(300);
  check(!(await evaluate(`!!window.__spooky && !!document.querySelector('.board')`)), 'a locked level does not start');
  await tapSel('.lvl[aria-label^="Level 1,"]');
  check(await waitFor(`!!window.__spooky && window.__spooky.session.level.number === 1 && !!document.querySelector('.board')`, 4000), 'tapping an unlocked level starts exactly that level (level 1)');
  st = await evaluate(STATE_JS);
  check(st.target === 1000 && st.moves === 30, `level 1 started with its own target and moves (${st.target}, ${st.moves})`);
  await waitFor(`window.__spooky.ready`, 5000);
  await tapSel('.gear-btn');
  await waitFor(`!!document.querySelector('.popup-panel')`, 2000);
  await sleep(500);
  await tapSel('.popup-panel [aria-label="Levels"]');
  check(await waitFor(`!!document.querySelector('.level-select') && !document.querySelector('.board')`, 3000), 'Levels button in the pause popup opens the level grid');
  await sleep(1300);
  await tapSel('.lvl.current');
  check(await waitFor(`!!window.__spooky && window.__spooky.session.level.number === 2`, 4000), 'the current level (2) starts from the grid');

  // ---- 10. settings in game (pause -> settings -> back to pause)
  await waitFor(`window.__spooky.ready`, 5000);
  await tapSel('.gear-btn');
  await waitFor(`!!document.querySelector('.popup-panel')`, 2000);
  await sleep(500);
  await tapSel('.popup-panel [aria-label="Settings"]');
  check(await waitFor(`!!document.querySelector('.settings .popup-panel')`, 2000), 'pause popup opens the settings panel');
  await sleep(500);
  await tapSel('.settings .popup-close');
  check(await waitFor(`!document.querySelector('.settings') && document.body.innerText.includes('Paused')`, 2000), 'closing settings returns to the pause popup');
  await tapSel('.popup-panel [aria-label="Home"]');
  await waitFor(`!!document.querySelector('.play-btn') && !document.querySelector('.game')`, 3000);
  await sleep(2200);

  // ---- 11. settings from the main menu: every control works and is saved
  await tapSel('.menu-right');
  check(await waitFor(`!!document.querySelector('.settings .popup-panel')`, 2000), 'Settings button opens the settings panel');
  await sleep(600);
  const sw = (label) => `document.querySelector('.settings [role="switch"][aria-label="${label}"]').getAttribute('aria-checked')`;
  const music0 = await evaluate(sw('Music'));
  await tapSel('.settings [aria-label="Music"]');
  check(await waitFor(`${sw('Music')} !== '${music0}'`, 1000) && (await saved()).music === (music0 !== 'true'), 'Music switch toggles and is saved');
  await tapSel('.settings [aria-label="Music"]');
  await tapSel('.settings [aria-label="Sound effects"]');
  check((await saved()).sound === false, 'Sound effects switch toggles and is saved');
  await tapSel('.settings [aria-label="Sound effects"]');
  const slider = await center('.settings input[aria-label="Music volume"]');
  await click(slider.left + slider.w * 0.25, slider.y);
  await sleep(200);
  const mv = (await saved()).musicVolume;
  check(mv > 0.1 && mv < 0.45, `music volume slider sets and saves the volume (${mv})`);
  const sfx = await center('.settings input[aria-label="Sound effects volume"]');
  await click(sfx.left + sfx.w * 0.6, sfx.y);
  await sleep(200);
  const sv = (await saved()).sfxVolume;
  check(sv > 0.4 && sv < 0.8, `sound effects volume slider sets and saves the volume (${sv})`);
  check(await evaluate(`(() => { const a = window.__spookyAudio?.(); return !a || (Math.abs(a.musicVolume - ${mv}) < 0.01 && Math.abs(a.sfxVolume - ${sv}) < 0.01); })()`), 'the audio engine uses the new volumes');
  await tapSel('.settings [aria-label="Vibration"]');
  check((await saved()).vibration === false, 'Vibration switch toggles and is saved');
  await tapSel('.settings [role="radio"]:not([aria-checked="true"])');
  const q = (await saved()).quality;
  check(await evaluate(`document.querySelector('.app').classList.contains('fx-low') === (${JSON.stringify(q)} === 'low')`), `graphics quality switches (${q}) and is applied at once`);
  await tapSel('.settings .gem-btn');
  check(await waitFor(`!document.querySelector('.settings')`, 2000), 'CLOSE closes the settings panel');
  await send('Page.reload');
  await waitFor(`!!document.querySelector('.menu-right')`, 8000);
  await sleep(2200);
  await tapSel('.menu-right');
  await waitFor(`!!document.querySelector('.settings .popup-panel')`, 2000);
  check(await evaluate(`${sw('Vibration')} === 'false' && document.querySelector('.settings [role="radio"][aria-checked="true"]').textContent.toLowerCase() === ${JSON.stringify(q)}`), 'settings are still there after a restart');
  check((await saved()).unlocked === 2, 'level progress survives the restart too');

  check(errors.length === 0, 'no JavaScript errors in the console' + (errors.length ? ': ' + errors.slice(0, 3).join(' | ') : ''));
} catch (e) {
  console.log('FAIL test crashed: ' + e.message);
  failures++;
} finally {
  console.log(failures === 0 ? `ALL ${checks} BROWSER CHECKS PASSED` : `${failures} CHECK(S) FAILED of ${checks}`);
  try { ws && ws.close(); } catch { /* closed */ }
  browser.kill();
  process.exit(failures ? 1 : 0);
}
