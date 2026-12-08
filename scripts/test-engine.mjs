// Rule tests for src/game/engine.js (mirrors the Unity project's C# tests) + a bot playthrough of all 50 levels.
// Run: node scripts/test-engine.mjs
import { Board, Resolver, Session, findMatches, Score, LINE_H, BOMB, RAINBOW, NONE, RAINBOW_COLOR, POTION_MOVES, freshProgress, recordWin } from '../src/game/engine.js';
import { LEVELS } from '../src/game/data/levels.js';

let failed = 0;
const check = (ok, name) => { console.log((ok ? 'PASS ' : 'FAIL ') + name); if (!ok) failed++; };

function fromRows(colors, ...rows) {
  const h = rows.length, w = rows[0].length;
  const mask = Array.from({ length: w }, (_, x) => Array.from({ length: h }, (_, y) => rows[h - 1 - y][x] !== '#'));
  const b = new Board(mask, colors, 1);
  for (let r = 0; r < h; r++) for (let x = 0; x < w; x++) {
    const ch = rows[r][x], y = h - 1 - r;
    if (ch === '#') continue;
    if (ch === '*') b.set(x, y, { c: RAINBOW_COLOR, s: RAINBOW });
    else if (ch >= 'a' && ch <= 'f') b.set(x, y, { c: ch.charCodeAt(0) - 97, s: LINE_H });
    else if (ch >= 'A' && ch <= 'F') b.set(x, y, { c: ch.charCodeAt(0) - 65, s: BOMB });
    else b.set(x, y, { c: +ch, s: NONE });
  }
  return b;
}
const full = (b) => { for (let x = 0; x < b.w; x++) for (let y = 0; y < b.h; y++) if (b.active(x, y) && b.get(x, y).c < 0) return false; return true; };
const dump = (b) => JSON.stringify(b.grid);

let b = fromRows(5, '12040', '00120', '34201', '21430');
let r = new Resolver(b).trySwap({ x: 2, y: 2 }, { x: 2, y: 3 });
check(r.valid, 'valid swap accepted');
check(r.steps[0].cleared.length === 3, 'three treats cleared');
check(r.steps[0].score === 60, '3-match scores 60');
check(full(b), 'board refilled after clear');

b = fromRows(5, '12340', '43021', '34201', '21430');
const before = dump(b);
r = new Resolver(b).trySwap({ x: 0, y: 0 }, { x: 1, y: 0 });
check(!r.valid && dump(b) === before, 'invalid swap reverted');
check(!new Resolver(b).trySwap({ x: 0, y: 0 }, { x: 2, y: 0 }).valid, 'non-adjacent swap rejected');

b = fromRows(5, '34023', '00104', '21342', '43211');
r = new Resolver(b).trySwap({ x: 2, y: 2 }, { x: 2, y: 3 });
check(r.valid && r.steps[0].created.length === 1 && r.steps[0].created[0].p.s === LINE_H, '4-match creates line treat');

b = fromRows(5, '34043', '00100', '21342', '43211');
r = new Resolver(b).trySwap({ x: 2, y: 2 }, { x: 2, y: 3 });
check(r.valid && r.steps[0].created.length === 1 && r.steps[0].created[0].p.s === RAINBOW, '5-match creates spirit orb');

const gs = findMatches(fromRows(5, '02341', '04312', '03421', '00012'));
check(gs.length === 1 && gs[0].reward === BOMB, 'L-shape earns bomb');

b = fromRows(5, '12040', 'a0120', '34201', '21434');
r = new Resolver(b).trySwap({ x: 2, y: 2 }, { x: 2, y: 3 });
check(r.valid && r.steps[0].cleared.length >= 5, 'line treat clears row');

b = fromRows(5, '12342', '*1201', '34210', '21433');
let ones = 0;
for (let x = 0; x < b.w; x++) for (let y = 0; y < b.h; y++) if (b.get(x, y).c === 1) ones++;
r = new Resolver(b).trySwap({ x: 0, y: 2 }, { x: 1, y: 2 });
check(r.valid && r.collected[1] >= ones, 'orb clears every treat of a colour');

b = fromRows(5, '12340', 'ab021', '34201', '21430');
r = new Resolver(b).trySwap({ x: 0, y: 2 }, { x: 1, y: 2 });
check(r.valid && r.steps[0].effects[0].type === 'cross' && r.steps[0].cleared.length >= 8 && full(b), 'special + special swap makes a cross blast');

check(Score.chain(60, 2) === 90 && Score.chain(60, 3) === 120 && Score.group(4) === 120, 'chain multiplier and big-match score');

const tiny = (target) => ({ number: 1, colors: 4, moves: 3, target, layout: LEVELS[0].layout, objectives: [] });
let s = new Session(tiny(1), 5);
let h = s.board.findHint();
s.swap(h[0], h[1]);
check(s.state === 'won' && s.stars === 3 && s.leftoverBonus === 2 * Score.LEFTOVER_MOVE, 'win on target with stars and bonus');
s = new Session(tiny(1e9), 5);
for (let i = 0; i < 3; i++) { h = s.board.findHint(); s.swap(h[0], h[1]); }
check(s.state === 'lost' && s.movesLeft === 0, 'lose when moves run out');
s.continueWith(POTION_MOVES);
check(s.state === 'playing' && s.movesLeft === POTION_MOVES, 'potion continue grants moves');

const p = freshProgress();
recordWin(p, 1, 3, 4200);
check(p.unlocked === 2 && p.stars[1] === 3 && p.best[1] === 4200, 'win unlocks next level and records stars');

let allOk = LEVELS.length === 50;
for (const l of LEVELS) {
  const ss = new Session(l, 1000 + l.number);
  if (ss.board.hasAnyMatch() || !ss.board.hasPossibleMove()) allOk = false;
}
check(allOk, 'all 50 levels start valid');

// Greedy bot: plays the move that scores most (plus objective progress) on a cloned board.
function cloneBoard(src, seed) {
  const c = new Board(src.mask, src.colors, seed);
  c.grid = src.grid.map((col) => col.slice());
  return c;
}
function playGreedy(level, seed) {
  const ss = new Session(level, seed);
  let guard = 0;
  while (ss.state === 'playing' && guard++ < 400) {
    let best = null, bestVal = -1;
    for (let x = 0; x < ss.board.w; x++) for (let y = 0; y < ss.board.h; y++)
      for (const t of [{ x: x + 1, y }, { x, y: y + 1 }]) {
        if (!ss.board.isLegalSwap({ x, y }, t)) continue;
        const res = new Resolver(cloneBoard(ss.board, seed + guard), ss.resolver.pointScale).trySwap({ x, y }, t);
        let v = res.score;
        ss.objectives.forEach((o) => { if (o.collected < o.required) v += (res.collected[o.color] || 0) * 60; });
        if (v > bestVal) { bestVal = v; best = [{ x, y }, t]; }
      }
    if (!best) return ss;
    ss.swap(best[0], best[1]);
  }
  return ss;
}

let unwinnable = [];
const runs = +(process.argv[2] || 12);
for (const l of LEVELS) {
  let wins = 0;
  for (let i = 0; i < runs; i++) if (playGreedy(l, 5000 + i * 97).state === 'won') wins++;
  if (wins === 0) unwinnable.push(l.number);
  if (l.number % 10 === 0 || wins === 0) console.log(`  level ${l.number}: bot won ${wins}/${runs}`);
}
check(unwinnable.length === 0, 'bot beat every one of the 50 levels' + (unwinnable.length ? ' (never won: ' + unwinnable.join(', ') + ')' : ''));

// Level 1 is beginner-easy: hand-made opening board, tiny target, and always taking the
// first legal swap still wins with more than half of the moves left.
{
  const l1 = LEVELS[0];
  const s1 = new Session(l1, 4242);
  let same = true;
  for (let row = 0; row < 7; row++) for (let x = 0; x < 7; x++) if (s1.board.get(x, 6 - row).c !== l1.startBoard[row].charCodeAt(x) - 48) same = false;
  let movesOnBoard = 0;
  for (let x = 0; x < 7; x++) for (let y = 0; y < 7; y++) {
    if (s1.board.isLegalSwap({ x, y }, { x: x + 1, y })) movesOnBoard++;
    if (s1.board.isLegalSwap({ x, y }, { x, y: y + 1 })) movesOnBoard++;
  }
  check(same && movesOnBoard >= 30, `level 1 opens on the hand-made board (${movesOnBoard} legal swaps)`);
  while (s1.state === 'playing') { const h = s1.board.findHint(); s1.swap(h[0], h[1]); }
  check(s1.state === 'won' && s1.movesLeft > l1.moves / 2 && l1.target <= 1000, `level 1 won with ${s1.movesLeft} of ${l1.moves} moves to spare (target ${l1.target})`);
  check(LEVELS.slice(1, 5).every((l) => l.target > l1.target), 'levels 2-5 ask for more than level 1');
}

console.log(failed === 0 ? 'ALL ENGINE TESTS PASSED' : failed + ' TEST(S) FAILED');
process.exit(failed ? 1 : 0);
