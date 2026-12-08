// Game rules: a faithful JavaScript port of the Unity project's tested C# core
// (BoardModel, MatchFinder, MoveResolver, ScoreRules, GameSession, ProgressData).
// Board coordinates: x = column (left to right), y = row with y = 0 at the BOTTOM.

export const NONE = 'none', LINE_H = 'lineH', LINE_V = 'lineV', BOMB = 'bomb', RAINBOW = 'rainbow';
export const EMPTY_COLOR = -1, RAINBOW_COLOR = 99;
export const BOOSTERS = ['potion', 'broom', 'pumpkinBomb', 'ghostHand'];
export const POTION_MOVES = 5;

const piece = (c, s = NONE) => ({ c, s });
const EMPTY = piece(EMPTY_COLOR);
const isEmpty = (p) => p.c === EMPTY_COLOR;
const isMatchable = (p) => p.c >= 0 && p.c !== RAINBOW_COLOR;
const isSpecial = (p) => p.s !== NONE;
const key = (x, y) => x * 64 + y;
const cellOf = (k) => ({ x: Math.floor(k / 64), y: k % 64 });
export const adjacent = (a, b) => Math.abs(a.x - b.x) + Math.abs(a.y - b.y) === 1;

/** Small fast seeded RNG (mulberry32). next(n) -> integer in [0, n). */
export function makeRng(seed) {
  let s = seed >>> 0;
  return {
    next(n) {
      s = (s + 0x6d2b79f5) >>> 0;
      let t = s;
      t = Math.imul(t ^ (t >>> 15), t | 1);
      t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
      return Math.floor((((t ^ (t >>> 14)) >>> 0) / 4294967296) * n);
    },
  };
}

// ------------------------------------------------------------------ scoring

export const Score = {
  group: (size) => (size <= 3 ? 60 : size === 4 ? 120 : size === 5 ? 200 : 200 + (size - 5) * 60),
  BLAST_CELL: 40,
  BOOSTER_CELL: 20,
  createBonus: (s) => (s === LINE_H || s === LINE_V ? 60 : s === BOMB ? 120 : s === RAINBOW ? 200 : 0),
  chain: (points, chain) => (chain <= 1 ? points : Math.floor((points * (chain + 1)) / 2)),
  LEFTOVER_MOVE: 150,
};

// ------------------------------------------------------------------ board

export class Board {
  constructor(mask, colors, seed) {
    this.w = mask.length;
    this.h = mask[0].length;
    this.colors = colors;
    this.mask = mask;
    this.rng = makeRng(seed);
    this.grid = Array.from({ length: this.w }, () => Array.from({ length: this.h }, () => EMPTY));
  }

  static fromLayout(layout, colors, seed) {
    const h = layout.length, w = layout[0].length;
    const mask = Array.from({ length: w }, (_, x) => Array.from({ length: h }, (_, y) => layout[h - 1 - y][x] === '#'));
    return new Board(mask, colors, seed);
  }

  inBounds(x, y) { return x >= 0 && y >= 0 && x < this.w && y < this.h; }
  active(x, y) { return this.inBounds(x, y) && this.mask[x][y]; }
  get(x, y) { return this.grid[x][y]; }
  set(x, y, p) { this.grid[x][y] = p; }
  randomPiece() { return piece(this.rng.next(this.colors)); }

  activeCount() {
    let n = 0;
    for (let x = 0; x < this.w; x++) for (let y = 0; y < this.h; y++) if (this.mask[x][y]) n++;
    return n;
  }

  sameColor(x, y, c) { return this.active(x, y) && isMatchable(this.grid[x][y]) && this.grid[x][y].c === c; }

  fillInitial() {
    for (let attempt = 0; attempt < 200; attempt++) {
      for (let y = 0; y < this.h; y++)
        for (let x = 0; x < this.w; x++) {
          if (!this.mask[x][y]) { this.grid[x][y] = EMPTY; continue; }
          let c, guard = 0;
          do { c = this.rng.next(this.colors); guard++; }
          while (guard < 20 && ((x >= 2 && this.sameColor(x - 1, y, c) && this.sameColor(x - 2, y, c)) ||
                                (y >= 2 && this.sameColor(x, y - 1, c) && this.sameColor(x, y - 2, c))));
          this.grid[x][y] = piece(c);
        }
      if (!this.hasAnyMatch() && this.hasPossibleMove()) return;
    }
  }

  /** Fills from rows (top to bottom) of colour digits; false if they don't fit, match already or offer no move. */
  fillFromRows(rows) {
    if (!rows || rows.length !== this.h) return false;
    for (let row = 0; row < this.h; row++) {
      if (rows[row].length !== this.w) return false;
      const y = this.h - 1 - row;
      for (let x = 0; x < this.w; x++) {
        if (!this.mask[x][y]) { this.grid[x][y] = EMPTY; continue; }
        const c = rows[row].charCodeAt(x) - 48;
        if (!(c >= 0 && c < this.colors)) return false;
        this.grid[x][y] = piece(c);
      }
    }
    return !this.hasAnyMatch() && this.hasPossibleMove();
  }

  hasMatchAt(x, y) {
    if (!this.active(x, y)) return false;
    const p = this.grid[x][y];
    if (!isMatchable(p)) return false;
    const c = p.c;
    let h = 1;
    for (let i = x - 1; this.sameColor(i, y, c); i--) h++;
    for (let i = x + 1; this.sameColor(i, y, c); i++) h++;
    if (h >= 3) return true;
    let v = 1;
    for (let j = y - 1; this.sameColor(x, j, c); j--) v++;
    for (let j = y + 1; this.sameColor(x, j, c); j++) v++;
    return v >= 3;
  }

  hasAnyMatch() {
    for (let x = 0; x < this.w; x++) for (let y = 0; y < this.h; y++) if (this.hasMatchAt(x, y)) return true;
    return false;
  }

  swap(a, b) {
    const t = this.grid[a.x][a.y];
    this.grid[a.x][a.y] = this.grid[b.x][b.y];
    this.grid[b.x][b.y] = t;
  }

  isLegalSwap(a, b) {
    if (!this.active(a.x, a.y) || !this.active(b.x, b.y) || !adjacent(a, b)) return false;
    const pa = this.grid[a.x][a.y], pb = this.grid[b.x][b.y];
    if (isEmpty(pa) || isEmpty(pb)) return false;
    if (pa.s === RAINBOW || pb.s === RAINBOW) return true;
    if (isSpecial(pa) && isSpecial(pb)) return true;
    this.swap(a, b);
    const ok = this.hasMatchAt(a.x, a.y) || this.hasMatchAt(b.x, b.y);
    this.swap(a, b);
    return ok;
  }

  findHint() {
    for (let x = 0; x < this.w; x++)
      for (let y = 0; y < this.h; y++) {
        const c = { x, y };
        if (this.isLegalSwap(c, { x: x + 1, y })) return [c, { x: x + 1, y }];
        if (this.isLegalSwap(c, { x, y: y + 1 })) return [c, { x, y: y + 1 }];
      }
    return null;
  }

  hasPossibleMove() { return this.findHint() !== null; }

  shuffle() {
    const cells = [], pieces = [];
    for (let x = 0; x < this.w; x++)
      for (let y = 0; y < this.h; y++)
        if (this.mask[x][y] && !isEmpty(this.grid[x][y])) { cells.push({ x, y }); pieces.push(this.grid[x][y]); }
    for (let attempt = 0; attempt < 100; attempt++) {
      for (let i = pieces.length - 1; i > 0; i--) {
        const j = this.rng.next(i + 1);
        [pieces[i], pieces[j]] = [pieces[j], pieces[i]];
      }
      cells.forEach((c, i) => { this.grid[c.x][c.y] = pieces[i]; });
      if (!this.hasAnyMatch() && this.hasPossibleMove()) return;
    }
    this.fillInitial();
  }
}

// ------------------------------------------------------------------ matching

/** Connected same-colour runs (lines, L and T shapes) with the special each one earns. */
export function findMatches(board) {
  const runs = [];
  const scan = (horizontal, line) => {
    const length = horizontal ? board.w : board.h;
    let start = 0;
    while (start < length) {
      const sx = horizontal ? start : line, sy = horizontal ? line : start;
      if (!board.active(sx, sy) || !isMatchable(board.get(sx, sy))) { start++; continue; }
      const color = board.get(sx, sy).c;
      let end = start + 1;
      while (end < length) {
        const ex = horizontal ? end : line, ey = horizontal ? line : end;
        if (!board.active(ex, ey) || !isMatchable(board.get(ex, ey)) || board.get(ex, ey).c !== color) break;
        end++;
      }
      if (end - start >= 3) {
        const cells = [];
        for (let i = start; i < end; i++) cells.push(horizontal ? { x: i, y: line } : { x: line, y: i });
        runs.push({ cells, horizontal, parent: runs.length });
      }
      start = end;
    }
  };
  for (let y = 0; y < board.h; y++) scan(true, y);
  for (let x = 0; x < board.w; x++) scan(false, x);

  const root = (i) => { while (runs[i].parent !== i) { runs[i].parent = runs[runs[i].parent].parent; i = runs[i].parent; } return i; };
  const owner = new Map();
  runs.forEach((r, i) => r.cells.forEach((c) => {
    const k = key(c.x, c.y);
    if (owner.has(k)) { const ra = root(i), rb = root(owner.get(k)); if (ra !== rb) runs[rb].parent = ra; }
    else owner.set(k, i);
  }));

  const groups = new Map(), ordered = [];
  runs.forEach((r, i) => {
    const ro = root(i);
    let g = groups.get(ro);
    if (!g) {
      g = { cells: [], keys: new Set(), color: board.get(r.cells[0].x, r.cells[0].y).c, longestH: 0, longestV: 0 };
      groups.set(ro, g);
      ordered.push(g);
    }
    if (r.horizontal) g.longestH = Math.max(g.longestH, r.cells.length);
    else g.longestV = Math.max(g.longestV, r.cells.length);
    r.cells.forEach((c) => { const k = key(c.x, c.y); if (!g.keys.has(k)) { g.keys.add(k); g.cells.push(c); } });
  });
  ordered.forEach((g) => {
    g.reward = g.longestH >= 5 || g.longestV >= 5 ? RAINBOW
      : g.longestH >= 3 && g.longestV >= 3 ? BOMB
      : g.longestH === 4 ? LINE_H : g.longestV === 4 ? LINE_V : NONE;
  });
  return ordered;
}

// ------------------------------------------------------------------ move resolution

/**
 * Resolves swaps and boosters, recording every cascade step so the view can replay it:
 * step = { chain, score, cleared:[{x,y,p,fromMatch}], created:[{x,y,p}], effects:[{type,x,y,color}], falls:[{x,fromY,toY,p,spawned}], popups:[{x,y,points,color}] }
 */
export class Resolver {
  constructor(board, pointScale = 1) {
    this.board = board;
    this.pointScale = pointScale;
  }

  scaled(points) { return Math.round((points * this.pointScale) / 10) * 10; }

  trySwap(a, b) {
    const B = this.board;
    if (!B.active(a.x, a.y) || !B.active(b.x, b.y) || !adjacent(a, b)) return { valid: false };
    const pa = B.get(a.x, a.y), pb = B.get(b.x, b.y);
    if (isEmpty(pa) || isEmpty(pb)) return { valid: false };
    const forced = new Set(), effects = [];

    if (pa.s === RAINBOW || pb.s === RAINBOW) {
      const orb = pa.s === RAINBOW ? a : b;
      const other = orb === a ? b : a;
      const op = B.get(other.x, other.y);
      B.swap(a, b);
      const orbNow = other, otherNow = orb;
      if (op.s === RAINBOW) {
        for (let x = 0; x < B.w; x++) for (let y = 0; y < B.h; y++) if (B.active(x, y)) forced.add(key(x, y));
        effects.push({ type: 'rainbow', x: orbNow.x, y: orbNow.y, color: -1 });
      } else {
        const color = op.c;
        effects.push({ type: 'rainbow', x: orbNow.x, y: orbNow.y, color });
        forced.add(key(orbNow.x, orbNow.y));
        forced.add(key(otherNow.x, otherNow.y));
        let toggle = false;
        for (let x = 0; x < B.w; x++)
          for (let y = 0; y < B.h; y++) {
            if (!B.active(x, y)) continue;
            const p = B.get(x, y);
            if (!isMatchable(p) || p.c !== color) continue;
            if (op.s === LINE_H || op.s === LINE_V) { B.set(x, y, piece(color, toggle ? LINE_H : LINE_V)); toggle = !toggle; }
            else if (op.s === BOMB) B.set(x, y, piece(color, BOMB));
            forced.add(key(x, y));
          }
      }
      B.set(orbNow.x, orbNow.y, piece(RAINBOW_COLOR, NONE));
      return this.cascade(forced, effects, null, null, false);
    }

    if (isSpecial(pa) && isSpecial(pb)) {
      const aLine = pa.s === LINE_H || pa.s === LINE_V, bLine = pb.s === LINE_H || pb.s === LINE_V;
      B.swap(a, b);
      forced.add(key(a.x, a.y));
      forced.add(key(b.x, b.y));
      if (aLine && bLine) {
        effects.push({ type: 'cross', x: b.x, y: b.y, color: pa.c });
        this.addRow(forced, b.y);
        this.addColumn(forced, b.x);
      } else if (aLine || bLine) {
        effects.push({ type: 'cross', x: b.x, y: b.y, color: pa.c });
        for (let d = -1; d <= 1; d++) { this.addRow(forced, b.y + d); this.addColumn(forced, b.x + d); }
      } else {
        effects.push({ type: 'bigBomb', x: b.x, y: b.y, color: pa.c });
        this.addArea(forced, b, 2);
      }
      B.set(a.x, a.y, piece(pb.c));
      B.set(b.x, b.y, piece(pa.c));
      return this.cascade(forced, effects, null, null, false);
    }

    B.swap(a, b);
    if (!B.hasMatchAt(a.x, a.y) && !B.hasMatchAt(b.x, b.y)) {
      B.swap(a, b);
      return { valid: false };
    }
    return this.cascade(null, null, a, b, false);
  }

  applyBooster(kind, t) {
    if (kind === 'potion' || !this.board.active(t.x, t.y)) return { valid: false };
    const forced = new Set(), effects = [];
    if (kind === 'broom') { this.addRow(forced, t.y); effects.push({ type: 'boosterRow', x: t.x, y: t.y, color: -1 }); }
    else if (kind === 'pumpkinBomb') { this.addArea(forced, t, 1); effects.push({ type: 'boosterBomb', x: t.x, y: t.y, color: -1 }); }
    else { forced.add(key(t.x, t.y)); effects.push({ type: 'boosterSingle', x: t.x, y: t.y, color: -1 }); }
    return this.cascade(forced, effects, null, null, true);
  }

  cascade(forced, initialEffects, swapA, swapB, booster) {
    const B = this.board;
    const result = { valid: true, score: 0, shuffled: false, collected: [0, 0, 0, 0, 0, 0, 0, 0], steps: [] };
    let chain = 0;
    for (;;) {
      const groups = findMatches(B);
      const clear = new Set(), matched = new Set();
      const step = { chain: 0, score: 0, cleared: [], created: [], effects: [], falls: [], popups: [] };
      if (forced) forced.forEach((k) => { const c = cellOf(k); if (B.active(c.x, c.y) && !isEmpty(B.get(c.x, c.y))) clear.add(k); });
      if (initialEffects) step.effects.push(...initialEffects);

      for (const g of groups) {
        g.cells.forEach((c) => { clear.add(key(c.x, c.y)); matched.add(key(c.x, c.y)); });
        if (g.reward !== NONE) {
          let at = g.cells[Math.floor(g.cells.length / 2)];
          if (swapB && g.keys.has(key(swapB.x, swapB.y))) at = swapB;
          else if (swapA && g.keys.has(key(swapA.x, swapA.y))) at = swapA;
          step.created.push({ x: at.x, y: at.y, p: g.reward === RAINBOW ? piece(RAINBOW_COLOR, RAINBOW) : piece(g.color, g.reward) });
        }
      }
      if (clear.size === 0) break;
      chain++;
      step.chain = chain;

      // Chain-react specials caught in the clear.
      const pending = [], fired = new Set();
      clear.forEach((k) => { const c = cellOf(k); if (isSpecial(B.get(c.x, c.y))) pending.push(k); });
      while (pending.length) {
        const k = pending.shift();
        if (fired.has(k)) continue;
        fired.add(k);
        const c = cellOf(k), p = B.get(c.x, c.y), area = [];
        if (p.s === LINE_H) { step.effects.push({ type: 'lineH', x: c.x, y: c.y, color: p.c }); for (let x = 0; x < B.w; x++) area.push({ x, y: c.y }); }
        else if (p.s === LINE_V) { step.effects.push({ type: 'lineV', x: c.x, y: c.y, color: p.c }); for (let y = 0; y < B.h; y++) area.push({ x: c.x, y }); }
        else if (p.s === BOMB) {
          step.effects.push({ type: 'bomb', x: c.x, y: c.y, color: p.c });
          for (let dx = -1; dx <= 1; dx++) for (let dy = -1; dy <= 1; dy++) area.push({ x: c.x + dx, y: c.y + dy });
        } else if (p.s === RAINBOW) {
          const color = this.mostCommonColor();
          step.effects.push({ type: 'rainbow', x: c.x, y: c.y, color });
          for (let x = 0; x < B.w; x++) for (let y = 0; y < B.h; y++)
            if (B.active(x, y) && isMatchable(B.get(x, y)) && B.get(x, y).c === color) area.push({ x, y });
        }
        for (const t of area) {
          if (!B.active(t.x, t.y) || isEmpty(B.get(t.x, t.y))) continue;
          const tk = key(t.x, t.y);
          const added = !clear.has(tk);
          clear.add(tk);
          if (isSpecial(B.get(t.x, t.y)) && (added || !fired.has(tk))) pending.push(tk);
        }
      }

      step.created.forEach((cp) => clear.delete(key(cp.x, cp.y)));

      let score = 0;
      for (const g of groups) {
        const pts = this.scaled(Score.chain(Score.group(g.cells.length), chain));
        score += pts;
        let sx = 0, sy = 0;
        g.cells.forEach((c) => { sx += c.x; sy += c.y; });
        step.popups.push({ x: sx / g.cells.length, y: sy / g.cells.length, points: pts, color: g.color });
      }
      const extraPoints = booster && chain === 1 ? Score.BOOSTER_CELL : Score.BLAST_CELL;
      let extra = 0;
      clear.forEach((k) => { if (!matched.has(k)) extra += Score.chain(extraPoints, chain); });
      extra = this.scaled(extra);
      step.created.forEach((cp) => { score += this.scaled(Score.createBonus(cp.p.s)); });
      if (extra > 0) {
        score += extra;
        if (step.popups.length === 0 && step.effects.length > 0)
          step.popups.push({ x: step.effects[0].x, y: step.effects[0].y, points: extra, color: -1 });
      }
      step.score = score;
      result.score += score;

      clear.forEach((k) => {
        const c = cellOf(k), p = B.get(c.x, c.y);
        step.cleared.push({ x: c.x, y: c.y, p, fromMatch: matched.has(k) });
        if (isMatchable(p) && p.c < result.collected.length) result.collected[p.c]++;
        B.set(c.x, c.y, EMPTY);
      });
      step.created.forEach((cp) => B.set(cp.x, cp.y, cp.p));

      this.gravity(step.falls);
      result.steps.push(step);
      forced = null; initialEffects = null; swapA = null; swapB = null; booster = false;
      if (chain > 60) break;
    }

    for (let x = 0; x < B.w; x++)
      for (let y = 0; y < B.h; y++)
        if (B.active(x, y) && B.get(x, y).c === RAINBOW_COLOR && B.get(x, y).s === NONE) B.set(x, y, B.randomPiece());

    if (!B.hasPossibleMove()) { B.shuffle(); result.shuffled = true; }
    return result;
  }

  gravity(falls) {
    const B = this.board;
    for (let x = 0; x < B.w; x++) {
      const slots = [];
      for (let y = 0; y < B.h; y++) if (B.active(x, y)) slots.push(y);
      if (!slots.length) continue;
      let k = 0;
      for (const y of slots) {
        if (isEmpty(B.get(x, y))) continue;
        const to = slots[k++];
        if (to !== y) {
          falls.push({ x, fromY: y, toY: to, p: B.get(x, y), spawned: false });
          B.set(x, to, B.get(x, y));
          B.set(x, y, EMPTY);
        }
      }
      for (let i = k; i < slots.length; i++) {
        const p = B.randomPiece();
        falls.push({ x, fromY: B.h + (i - k), toY: slots[i], p, spawned: true });
        B.set(x, slots[i], p);
      }
    }
  }

  mostCommonColor() {
    const B = this.board, counts = new Array(B.colors).fill(0);
    for (let x = 0; x < B.w; x++) for (let y = 0; y < B.h; y++) {
      const p = B.get(x, y);
      if (B.active(x, y) && isMatchable(p) && p.c < counts.length) counts[p.c]++;
    }
    let best = 0;
    for (let i = 1; i < counts.length; i++) if (counts[i] > counts[best]) best = i;
    return best;
  }

  addRow(set, y) { for (let x = 0; x < this.board.w; x++) if (this.board.active(x, y)) set.add(key(x, y)); }
  addColumn(set, x) { for (let y = 0; y < this.board.h; y++) if (this.board.active(x, y)) set.add(key(x, y)); }
  addArea(set, c, r) {
    for (let dx = -r; dx <= r; dx++) for (let dy = -r; dy <= r; dy++)
      if (this.board.active(c.x + dx, c.y + dy)) set.add(key(c.x + dx, c.y + dy));
  }
}

// ------------------------------------------------------------------ session

export const pointScale = (n) => 1 + (n - 1) * 0.04;
export const baseSeed = (n) => 7919 * n + 104729;

/** One attempt at a level: board, moves, score, objectives, win/loss. */
let sessionCounter = 0;

export class Session {
  constructor(level, seed) {
    this.id = ++sessionCounter;
    this.level = level;
    this.board = Board.fromLayout(level.layout, level.colors, seed);
    // Hand-made opening board (level 1) when there is one; refills stay random.
    if (!level.startBoard || !this.board.fillFromRows(level.startBoard)) this.board.fillInitial();
    this.resolver = new Resolver(this.board, pointScale(level.number));
    this.score = 0;
    this.movesLeft = level.moves;
    this.movesGranted = level.moves;
    this.movesAtWin = 0;
    this.leftoverBonus = 0;
    this.state = 'playing';
    this.objectives = level.objectives.map((o) => ({ color: o.color, required: o.count, collected: 0 }));
  }

  get targetReached() { return this.score >= this.level.target; }
  get objectivesDone() { return this.objectives.every((o) => o.collected >= o.required); }

  get stars() {
    if (this.state !== 'won') return 0;
    const spare = this.movesAtWin / this.movesGranted;
    return spare >= 0.25 ? 3 : spare >= 0.1 ? 2 : 1;
  }

  swap(a, b) {
    if (this.state !== 'playing') return { valid: false };
    const r = this.resolver.trySwap(a, b);
    if (!r.valid) return r;
    this.movesLeft--;
    this.absorb(r);
    this.evaluate();
    return r;
  }

  useBooster(kind, target) {
    if (this.state !== 'playing') return { valid: false };
    if (kind === 'potion') {
      this.movesLeft += POTION_MOVES;
      this.movesGranted += POTION_MOVES;
      return { valid: true, steps: [], score: 0 };
    }
    const r = this.resolver.applyBooster(kind, target);
    if (!r.valid) return r;
    this.absorb(r);
    this.evaluate();
    return r;
  }

  continueWith(extra) {
    if (this.state !== 'lost') return;
    this.movesLeft += extra;
    this.movesGranted += extra;
    this.state = 'playing';
  }

  absorb(r) {
    this.score += r.score;
    this.objectives.forEach((o) => { o.collected += r.collected[o.color] || 0; });
  }

  evaluate() {
    if (this.targetReached && this.objectivesDone) {
      this.state = 'won';
      this.movesAtWin = this.movesLeft;
      this.leftoverBonus = Math.round((this.movesLeft * Score.LEFTOVER_MOVE * pointScale(this.level.number)) / 10) * 10;
      this.score += this.leftoverBonus;
    } else if (this.movesLeft <= 0) {
      this.state = 'lost';
    }
  }
}

// ------------------------------------------------------------------ progress (localStorage)

const SAVE_KEY = 'spooky_treats_progress_v1';
export const LEVEL_COUNT = 50;

/** Low graphics by default only on weak devices (little memory, 2 cores, or a touch phone with 4 or fewer cores). */
export function defaultQuality() {
  if (typeof navigator === 'undefined') return 'high';
  const cores = navigator.hardwareConcurrency || 8, mem = navigator.deviceMemory || 8;
  const touch = typeof matchMedia !== 'undefined' && matchMedia('(pointer: coarse)').matches;
  return mem <= 2 || cores <= 2 || (touch && cores <= 4) ? 'low' : 'high';
}

export function freshProgress() {
  return {
    unlocked: 1, stars: new Array(LEVEL_COUNT + 1).fill(0), best: new Array(LEVEL_COUNT + 1).fill(0), boosters: [3, 3, 3, 3],
    sound: true, music: true, sfxVolume: 1, musicVolume: 0.8, vibration: true, quality: defaultQuality(),
  };
}

const clamp01 = (v, d) => (typeof v === 'number' && isFinite(v) ? Math.min(1, Math.max(0, v)) : d);

export function loadProgress() {
  try {
    const raw = typeof localStorage !== 'undefined' && localStorage.getItem(SAVE_KEY);
    if (!raw) return freshProgress();
    const p = JSON.parse(raw);
    const f = freshProgress();
    if (!p || typeof p.unlocked !== 'number' || !Array.isArray(p.stars) || !Array.isArray(p.boosters)) return f;
    return {
      ...f, ...p,
      unlocked: Math.min(Math.max(1, p.unlocked | 0), LEVEL_COUNT),
      sound: p.sound !== false, music: p.music !== false, vibration: p.vibration !== false,
      sfxVolume: clamp01(p.sfxVolume, f.sfxVolume), musicVolume: clamp01(p.musicVolume, f.musicVolume),
      quality: p.quality === 'low' || p.quality === 'high' ? p.quality : f.quality,
    };
  } catch {
    return freshProgress();
  }
}

export function saveProgress(p) {
  try { localStorage.setItem(SAVE_KEY, JSON.stringify(p)); } catch { /* private mode: ignore */ }
}

/** Records a win; returns { firstClear, newBest }. */
export function recordWin(p, level, stars, score) {
  const firstClear = p.stars[level] === 0;
  const newBest = p.best[level] > 0 && score > p.best[level];
  p.stars[level] = Math.max(p.stars[level], stars);
  p.best[level] = Math.max(p.best[level], score);
  if (level + 1 > p.unlocked && level < LEVEL_COUNT) p.unlocked = level + 1;
  return { firstClear, newBest };
}
