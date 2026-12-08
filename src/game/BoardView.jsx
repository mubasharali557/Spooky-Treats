import { forwardRef, useCallback, useEffect, useImperativeHandle, useRef, useState } from 'react';
import { NONE, LINE_H, LINE_V, BOMB, RAINBOW, RAINBOW_COLOR } from './engine.js';
import { play } from './sound.js';

export const TREAT_COLORS = ['#ff8a1a', '#ffc21a', '#b57cff', '#6bcb3a', '#6f7de0', '#e0283a'];
const ORB_COLOR = '#c99bff';
const IMG = (n) => `/game/${n}.webp`;
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
const frames = () => new Promise((r) => requestAnimationFrame(() => requestAnimationFrame(r)));
const k = (x, y) => x * 64 + y;
const COMBO_WORDS = ['Sweet!', 'Spooky!', 'Wicked!', 'Ghoulish!', 'Hauntastic!', 'Boo-tiful!'];
export const HINT_DELAY = 5000;

const spriteFor = (p) => (p.s === RAINBOW || p.c === RAINBOW_COLOR ? IMG('orb') : IMG('treat' + p.c));
const colorOf = (c) => (c >= 0 && c < TREAT_COLORS.length ? TREAT_COLORS[c] : '#ffd27a');

// ------------------------------------------------------------------ particle canvas

class Particles {
  constructor(canvas) {
    this.canvas = canvas;
    this.list = [];
    this.running = false;
    this.dots = new Map();
  }

  dot(color) {
    let d = this.dots.get(color);
    if (!d) {
      d = document.createElement('canvas');
      d.width = d.height = 64;
      const g = d.getContext('2d');
      const grd = g.createRadialGradient(32, 32, 0, 32, 32, 32);
      grd.addColorStop(0, '#fff');
      grd.addColorStop(0.25, color);
      grd.addColorStop(1, 'rgba(0,0,0,0)');
      g.fillStyle = grd;
      g.fillRect(0, 0, 64, 64);
      this.dots.set(color, d);
    }
    return d;
  }

  burst(x, y, color, count, speed, size) {
    if (this.low) count = Math.max(2, Math.round(count * 0.4));
    for (let i = 0; i < count; i++) {
      const a = Math.random() * Math.PI * 2, sp = speed * (0.35 + Math.random() * 0.65);
      this.list.push({ x, y, vx: Math.cos(a) * sp, vy: Math.sin(a) * sp - speed * 0.25, life: 0.35 + Math.random() * 0.35, age: 0, size: size * (0.7 + Math.random() * 0.6), img: this.dot(Math.random() < 0.25 ? '#ffffff' : color), g: 2.4 });
    }
    this.start();
  }

  confetti(w, count) {
    const cols = ['#ff9b2e', '#b86cff', '#7ee04a', '#ffe14a', '#ff6ad5', '#6fd0ff'];
    if (this.low) count = Math.round(count * 0.4);
    for (let i = 0; i < count; i++) {
      this.list.push({ x: Math.random() * w, y: -Math.random() * w * 0.3, vx: (Math.random() - 0.5) * 0.25 * w, vy: w * (0.08 + Math.random() * 0.25), life: 2.4 + Math.random() * 1.2, age: 0, size: w * 0.022, color: cols[i % cols.length], spin: Math.random() * 6, conf: true, g: 0.15 });
    }
    this.start();
  }

  start() {
    if (this.running) return;
    this.running = true;
    let last = performance.now();
    const tick = (now) => {
      const dt = Math.min(0.05, (now - last) / 1000);
      last = now;
      const c = this.canvas;
      if (!c) { this.running = false; return; }
      // low graphics: draw at 1x; otherwise cap at 2x (3x phones gain nothing visible for 2.25x the fill cost)
      const dpr = this.low ? 1 : Math.min(2, window.devicePixelRatio || 1);
      const w = c.clientWidth, h = c.clientHeight;
      if (c.width !== Math.round(w * dpr) || c.height !== Math.round(h * dpr)) { c.width = Math.round(w * dpr); c.height = Math.round(h * dpr); }
      const g = c.getContext('2d');
      g.setTransform(dpr, 0, 0, dpr, 0, 0);
      g.clearRect(0, 0, w, h);
      g.globalCompositeOperation = 'lighter';
      this.list = this.list.filter((p) => (p.age += dt) < p.life);
      for (const p of this.list) {
        p.vy += p.g * w * dt;
        p.vx *= Math.exp(-2 * dt);
        if (p.conf) p.vx += Math.sin(p.age * 4 + p.spin) * w * 0.3 * dt;
        p.x += p.vx * dt;
        p.y += p.vy * dt;
        const k2 = p.age / p.life;
        const alpha = Math.min(1, k2 * 12) * (1 - Math.max(0, (k2 - 0.55) / 0.45));
        g.globalAlpha = alpha;
        if (p.conf) {
          g.globalCompositeOperation = 'source-over';
          g.save();
          g.translate(p.x, p.y);
          g.rotate(p.age * p.spin);
          g.scale(Math.cos(p.age * 9 + p.spin), 1);
          g.fillStyle = p.color;
          g.fillRect(-p.size / 2, -p.size * 0.3, p.size, p.size * 0.6);
          g.restore();
          g.globalCompositeOperation = 'lighter';
        } else {
          const s = p.size * (1 - k2 * 0.8);
          g.drawImage(p.img, p.x - s / 2, p.y - s / 2, s, s);
        }
      }
      g.globalAlpha = 1;
      if (this.list.length) requestAnimationFrame(tick);
      else { g.clearRect(0, 0, w, h); this.running = false; }
    };
    requestAnimationFrame(tick);
  }
}

// ------------------------------------------------------------------ piece element

function PieceEl({ pc, W, H, hint, selected }) {
  const p = pc.p;
  const style = {
    width: `${100 / W}%`,
    height: `${100 / H}%`,
    transform: `translate(${pc.x * 100}%, ${-pc.y * 100}%)`,
    transitionDuration: `${pc.dur}ms`,
    transitionTimingFunction: pc.ease,
    transitionDelay: `${pc.delay || 0}ms`,
    zIndex: selected ? 3 : pc.mode === 'pop' ? 2 : 1,
  };
  const special = p.s !== NONE;
  const cls = ['piece', pc.mode, hint ? 'hint' : '', selected ? 'selected' : '', special ? 'special' : '', p.s === RAINBOW ? 'rainbow' : ''].join(' ');
  return (
    <div className={cls} style={style}>
      <div className={`piece-inner anim-${pc.anim || 'none'}`} key={pc.bump || 0} style={{ '--glow': p.s === RAINBOW ? ORB_COLOR : colorOf(p.c) }}>
        {special && <span className="piece-glow" />}
        <img className="piece-img" src={spriteFor(p)} alt="" draggable={false} />
        {(p.s === LINE_H || p.s === LINE_V) && <img className={`piece-overlay ${p.s === LINE_V ? 'vertical' : ''}`} src={IMG('line')} alt="" draggable={false} />}
        {p.s === BOMB && <img className="piece-overlay" src={IMG('bomb')} alt="" draggable={false} />}
      </div>
    </div>
  );
}

// ------------------------------------------------------------------ board

/**
 * Playable board. Owns input; all rules run in the Session. Replays each recorded cascade step:
 * effects -> clears (+particles, score popups) -> new specials -> gravity & refill.
 */
const BoardView = forwardRef(function BoardView({ session, inputEnabled, boosterKind, hintDelay = HINT_DELAY, lowFx = false, onBoosterApplied, onMoveStart, onStep, onMoveEnd }, ref) {
  const W = session.board.w, H = session.board.h;
  const [pieces, setPieces] = useState([]);
  const [effects, setEffects] = useState([]);
  const [selected, setSelected] = useState(null);
  const [hint, setHint] = useState(null);
  const list = useRef([]);
  const map = useRef(new Map());
  const nextId = useRef(1);
  const fxId = useRef(1);
  const busy = useRef(false);
  const drag = useRef(null);
  const lastInput = useRef(performance.now());
  const boardEl = useRef(null);
  const shellEl = useRef(null);
  const shakeIt = (power = 1) => {
    const el = shellEl.current;
    if (!el || !el.animate) return;
    const a = 0.6 * power;
    el.animate([
      { transform: 'translate(0,0)' }, { transform: `translate(${-a}%, ${a * 0.6}%)` }, { transform: `translate(${a}%, ${-a * 0.4}%)` },
      { transform: `translate(${-a * 0.6}%, ${-a * 0.5}%)` }, { transform: `translate(${a * 0.4}%, ${a * 0.3}%)` }, { transform: 'translate(0,0)' },
    ], { duration: 260 + power * 80, easing: 'ease-out' });
  };
  const canvasEl = useRef(null);
  const particles = useRef(null);
  const alive = useRef(true);
  const props = useRef({});
  props.current = { inputEnabled, boosterKind, onBoosterApplied, onMoveStart, onStep, onMoveEnd };

  const commit = useCallback(() => { if (alive.current) setPieces(list.current.slice()); }, []);

  const make = (x, y, p, extra = {}) => {
    const pc = { id: nextId.current++, x, y, p, mode: 'idle', dur: 0, ease: 'linear', delay: 0, bump: 0, anim: 'none', ...extra };
    list.current.push(pc);
    return pc;
  };

  const rebuildMap = () => {
    map.current = new Map();
    for (const pc of list.current) if (pc.mode !== 'pop') map.current.set(k(pc.x, pc.y), pc);
  };

  const addFx = useCallback((fx, ttl) => {
    const id = fxId.current++;
    setEffects((l) => [...l, { ...fx, id }]);
    setTimeout(() => { if (alive.current) setEffects((l) => l.filter((e) => e.id !== id)); }, ttl);
  }, []);

  /** Particle burst at a board cell (in cell units, y up). */
  const burstAt = (x, y, color, count = 10, power = 1) => {
    const c = canvasEl.current;
    if (!c || !particles.current) return;
    const w = c.clientWidth, h = c.clientHeight;
    // canvas covers the board plus a 15% margin on every side
    const bw = w / 1.3, bh = h / 1.3;
    const px = w * 0.15 / 1.3 + ((x + 0.5) / W) * bw;
    const py = h * 0.15 / 1.3 + (1 - (y + 0.5) / H) * bh;
    particles.current.burst(px, py, color, count, bw * 0.55 * power, bw / W * 0.32);
  };

  useEffect(() => { if (particles.current) particles.current.low = lowFx; }, [lowFx]);

  // ---- setup / intro
  useEffect(() => {
    alive.current = true;
    particles.current = new Particles(canvasEl.current);
    particles.current.low = lowFx;
    list.current = [];
    const B = session.board;
    for (let x = 0; x < W; x++)
      for (let y = 0; y < H; y++)
        if (B.active(x, y)) make(x, y + H + 1, B.get(x, y), { targetY: y });
    rebuildMap();
    commit();
    busy.current = true;
    (async () => {
      await frames();
      for (const pc of list.current) {
        const dist = pc.y - pc.targetY;
        pc.dur = 160 + Math.sqrt(dist) * 110;
        pc.ease = 'cubic-bezier(.5,0,.75,0)';
        pc.delay = pc.targetY * 45 + pc.x * 22 + 120;
        pc.y = pc.targetY;
      }
      rebuildMap();
      commit();
      await sleep(900);
      play('land', 1);
      for (const pc of list.current) { pc.delay = 0; pc.anim = 'land'; pc.bump++; }
      commit();
      busy.current = false;
      lastInput.current = performance.now();
    })();
    return () => { alive.current = false; };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [session]);

  // ---- idle hint
  useEffect(() => {
    const t = setInterval(() => {
      const { inputEnabled: on, boosterKind: bk } = props.current;
      if (busy.current || !on || bk || session.state !== 'playing') { lastInput.current = performance.now(); return; }
      if (!hint && performance.now() - lastInput.current > hintDelay) {
        const h = session.board.findHint();
        if (h) setHint(h);
      }
    }, 300);
    return () => clearInterval(t);
  }, [session, hint, hintDelay]);

  const clearHint = () => { lastInput.current = performance.now(); setHint(null); };

  // ---- effects
  const playEffect = (e, step) => {
    const c = colorOf(e.color);
    switch (e.type) {
      case 'lineH': addFx({ type: 'beam', dir: 'h', y: e.y, color: c }, 500); shakeIt(); play('line'); break;
      case 'lineV': addFx({ type: 'beam', dir: 'v', x: e.x, color: c }, 500); shakeIt(); play('line'); break;
      case 'bomb':
        addFx({ type: 'flash', x: e.x, y: e.y, size: 4.5, color: '#ffc066' }, 450);
        addFx({ type: 'ring', x: e.x, y: e.y, size: 3.6, color: c }, 500);
        burstAt(e.x, e.y, c, 18, 1.4); shakeIt(); play('bomb'); break;
      case 'bigBomb':
        addFx({ type: 'flash', x: e.x, y: e.y, size: 7, color: '#ffb54a' }, 600);
        addFx({ type: 'ring', x: e.x, y: e.y, size: 6, color: c }, 650);
        burstAt(e.x, e.y, c, 30, 2); shakeIt(2.2); play('bomb', 0.8); break;
      case 'cross':
        addFx({ type: 'beam', dir: 'h', y: e.y, color: c }, 500);
        addFx({ type: 'beam', dir: 'v', x: e.x, color: c }, 500);
        addFx({ type: 'flash', x: e.x, y: e.y, size: 3, color: '#ffffff' }, 400);
        shakeIt(); play('line', 0.85); play('bomb', 1.2); break;
      case 'rainbow': {
        addFx({ type: 'flash', x: e.x, y: e.y, size: 5, color: ORB_COLOR }, 600);
        addFx({ type: 'ring', x: e.x, y: e.y, size: 4, color: ORB_COLOR }, 550);
        let i = 0;
        for (const cl of step.cleared) {
          if (cl.x === e.x && cl.y === e.y) continue;
          if (e.color >= 0 && cl.p.c !== e.color) continue;
          addFx({ type: 'bolt', x: e.x, y: e.y, x2: cl.x, y2: cl.y, color: e.color >= 0 ? c : ORB_COLOR, delay: i++ * 15 }, 650);
        }
        shakeIt(); play('orb'); break;
      }
      case 'boosterRow': addFx({ type: 'beam', dir: 'h', y: e.y, color: '#c08aff' }, 500); shakeIt(); play('booster'); break;
      case 'boosterBomb':
        addFx({ type: 'flash', x: e.x, y: e.y, size: 4.5, color: '#ff9a2e' }, 450);
        addFx({ type: 'ring', x: e.x, y: e.y, size: 3.6, color: '#ff9a2e' }, 500);
        burstAt(e.x, e.y, '#ff9a2e', 22, 1.5); shakeIt(); play('bomb'); break;
      default:
        addFx({ type: 'ring', x: e.x, y: e.y, size: 2, color: '#9fd8ff' }, 450); play('booster', 1.15); break;
    }
  };

  // ---- playback of one resolved move
  const playResult = async (r) => {
    const fire = props.current;
    for (const step of r.steps) {
      if (!alive.current) return;
      if (step.chain >= 2) {
        const i = Math.min(step.chain - 2, COMBO_WORDS.length - 1);
        addFx({ type: 'banner', text: COMBO_WORDS[i], tone: i % 4 }, 1300);
      }
      step.effects.forEach((e) => playEffect(e, step));
      if (step.effects.length) await sleep(160);

      for (const cl of step.cleared) {
        const pc = map.current.get(k(cl.x, cl.y));
        if (!pc) continue;
        map.current.delete(k(cl.x, cl.y));
        pc.mode = 'pop';
        pc.anim = 'pop';
        pc.bump++;
        burstAt(cl.x, cl.y, cl.p.c >= 0 && cl.p.c < 6 ? TREAT_COLORS[cl.p.c] : ORB_COLOR, cl.fromMatch ? 9 : 6);
      }
      commit();
      if (step.cleared.length) play('match', 1 + Math.min(step.chain - 1, 8) * 0.07);
      step.popups.forEach((p) => addFx({ type: 'float', x: p.x, y: p.y, text: '+' + p.points, color: p.color >= 0 ? TREAT_COLORS[p.color] : '#ffb34a', big: p.points >= 500 }, 1000));
      fire.onStep && fire.onStep(step);
      await sleep(200);
      list.current = list.current.filter((pc) => pc.mode !== 'pop');

      for (const cp of step.created) {
        let pc = map.current.get(k(cp.x, cp.y));
        if (!pc) { pc = make(cp.x, cp.y, cp.p); map.current.set(k(cp.x, cp.y), pc); }
        pc.p = cp.p;
        pc.anim = 'boing';
        pc.bump++;
        addFx({ type: 'ring', x: cp.x, y: cp.y, size: 2.2, color: cp.p.s === RAINBOW ? ORB_COLOR : colorOf(cp.p.c) }, 500);
        play('special');
      }
      commit();
      if (step.created.length) await sleep(120);

      if (step.falls.length) {
        const moved = [];
        for (const f of step.falls) {
          if (f.spawned) continue;
          const pc = map.current.get(k(f.x, f.fromY));
          if (pc) moved.push([pc, f]);
        }
        const spawned = [];
        for (const f of step.falls) if (f.spawned) spawned.push([make(f.x, f.fromY, f.p), f]);
        commit();
        await frames();
        let longest = 0;
        const col = new Array(W).fill(0);
        for (const [pc, f] of [...moved, ...spawned]) {
          const dist = Math.abs(pc.y - f.toY);
          pc.dur = 110 + Math.sqrt(dist) * 95;
          pc.ease = 'cubic-bezier(.5,0,.75,0)';
          pc.delay = f.x * 12 + (f.spawned ? 30 + col[f.x]++ * 10 : 0);
          pc.y = f.toY;
          pc.anim = 'none';
          longest = Math.max(longest, pc.dur + pc.delay);
        }
        rebuildMap();
        commit();
        await sleep(longest);
        for (const [pc] of [...moved, ...spawned]) { pc.delay = 0; pc.dur = 0; pc.anim = 'land'; pc.bump++; }
        commit();
        play('land', 0.95 + Math.random() * 0.12);
        await sleep(90);
      }
    }
    if (r.shuffled) {
      addFx({ type: 'banner', text: 'Shuffle!', tone: 3 }, 1300);
      play('booster');
      await sleep(450);
    }
    sync();
  };

  /** Makes the visuals match the model exactly (after shuffles, and as a safety net). */
  const sync = () => {
    const B = session.board;
    const keep = [];
    const seen = new Set();
    for (const pc of list.current) {
      const key = k(pc.x, pc.y);
      if (pc.mode === 'pop' || seen.has(key) || !B.active(pc.x, pc.y) || B.get(pc.x, pc.y).c < 0) continue;
      seen.add(key);
      const p = B.get(pc.x, pc.y);
      if (pc.p.c !== p.c || pc.p.s !== p.s) { pc.p = p; pc.anim = 'boing'; pc.bump++; }
      pc.delay = 0;
      keep.push(pc);
    }
    list.current = keep;
    for (let x = 0; x < W; x++)
      for (let y = 0; y < H; y++)
        if (B.active(x, y) && B.get(x, y).c >= 0 && !seen.has(k(x, y))) make(x, y, B.get(x, y), { anim: 'boing', bump: 1 });
    rebuildMap();
    commit();
  };

  const runMove = async (r) => {
    busy.current = true;
    props.current.onMoveStart && props.current.onMoveStart();
    try {
      await playResult(r);
    } finally {
      busy.current = false;
      lastInput.current = performance.now();
      if (alive.current && props.current.onMoveEnd) props.current.onMoveEnd(r);
    }
  };

  const doSwap = async (a, b) => {
    const pa = map.current.get(k(a.x, a.y)), pb = map.current.get(k(b.x, b.y));
    if (!pa || !pb) return;
    busy.current = true;
    clearHint();
    play('swap');
    const r = session.swap(a, b);
    for (const [pc, t] of [[pa, b], [pb, a]]) { pc.x = t.x; pc.y = t.y; pc.dur = 170; pc.ease = 'ease-in-out'; pc.delay = 0; pc.anim = 'none'; }
    commit();
    await sleep(180);
    if (!r.valid) {
      play('invalid');
      for (const [pc, t] of [[pa, a], [pb, b]]) { pc.x = t.x; pc.y = t.y; pc.dur = 200; pc.ease = 'cubic-bezier(.34,1.56,.64,1)'; }
      commit();
      await sleep(210);
      pa.anim = pb.anim = 'nope';
      pa.bump++; pb.bump++;
      commit();
      busy.current = false;
      return;
    }
    rebuildMap();
    await runMove(r);
  };

  useImperativeHandle(ref, () => ({
    isBusy: () => busy.current,
    confetti: () => { const c = canvasEl.current; if (c && particles.current) particles.current.confetti(c.clientWidth, 110); },
    banner: (text, tone = 0) => addFx({ type: 'banner', text, tone, big: true }, 1700),
  }));

  // ---- input
  const cellAt = (e) => {
    const r = boardEl.current.getBoundingClientRect();
    const x = Math.floor(((e.clientX - r.left) / r.width) * W);
    const y = H - 1 - Math.floor(((e.clientY - r.top) / r.height) * H);
    return { x, y };
  };

  const canInput = () => props.current.inputEnabled && !busy.current && session.state === 'playing';

  const onPointerDown = (e) => {
    lastInput.current = performance.now();
    if (hint) setHint(null);
    if (!canInput()) return;
    const c = cellAt(e);
    if (!session.board.active(c.x, c.y)) return;
    const { boosterKind: bk } = props.current;
    if (bk) {
      const r = session.useBooster(bk, c);
      if (r.valid) {
        setSelected(null);
        props.current.onBoosterApplied && props.current.onBoosterApplied(bk);
        runMove(r);
      }
      return;
    }
    if (selected && Math.abs(selected.x - c.x) + Math.abs(selected.y - c.y) === 1) {
      const from = selected;
      setSelected(null);
      doSwap(from, c);
      return;
    }
    if (selected && selected.x === c.x && selected.y === c.y) { setSelected(null); return; }
    setSelected(c);
    play('pop', 1.2);
    drag.current = { c, x: e.clientX, y: e.clientY };
    try { e.currentTarget.setPointerCapture(e.pointerId); } catch { /* not supported */ }
  };

  const onPointerMove = (e) => {
    const d = drag.current;
    if (!d || !canInput()) return;
    const r = boardEl.current.getBoundingClientRect();
    const cell = r.width / W;
    const dx = e.clientX - d.x, dy = e.clientY - d.y;
    if (Math.hypot(dx, dy) < cell * 0.38) return;
    drag.current = null;
    const t = Math.abs(dx) > Math.abs(dy) ? { x: d.c.x + Math.sign(dx), y: d.c.y } : { x: d.c.x, y: d.c.y - Math.sign(dy) };
    setSelected(null);
    if (session.board.active(t.x, t.y)) doSwap(d.c, t);
  };

  const onPointerUp = () => { drag.current = null; };

  // ---- render helpers
  const pos = (x, y) => ({ left: `${((x + 0.5) / W) * 100}%`, bottom: `${((y + 0.5) / H) * 100}%` });
  const tiles = [];
  for (let x = 0; x < W; x++)
    for (let y = 0; y < H; y++)
      if (session.board.active(x, y))
        tiles.push(<img key={k(x, y)} className="tile" src={IMG((x + y) % 2 === 0 ? 'tileA' : 'tileB')} alt="" draggable={false}
          style={{ left: `${(x / W) * 100}%`, bottom: `${(y / H) * 100}%`, width: `${100 / W}%`, height: `${100 / H}%` }} />);
  const isHint = (pc) => hint && hint.some((c) => c.x === pc.x && c.y === pc.y);

  return (
    <div className="board-shell" ref={shellEl}>
      <div className="board-backing" />
      <div className="board-frame" />
      <div className="board" ref={boardEl} onPointerDown={onPointerDown} onPointerMove={onPointerMove} onPointerUp={onPointerUp} onPointerCancel={onPointerUp}>
        <div className="tiles">{tiles}</div>
        <div className="pieces">
          {selected && <img className="selection" src={IMG('selection')} alt="" style={{ ...pos(selected.x, selected.y), width: `${115 / W}%`, height: `${115 / H}%` }} />}
          {pieces.map((pc) => (
            <PieceEl key={pc.id} pc={pc} W={W} H={H} hint={isHint(pc)} selected={selected && selected.x === pc.x && selected.y === pc.y && pc.mode !== 'pop'} />
          ))}
        </div>
        <div className="fx-layer">
          {effects.map((e) => {
            if (e.type === 'beam')
              return <div key={e.id} className={`fx-beam ${e.dir}`} style={{ '--c': e.color, ...(e.dir === 'h' ? { bottom: `${((e.y + 0.5) / H) * 100}%` } : { left: `${((e.x + 0.5) / W) * 100}%` }) }} />;
            if (e.type === 'ring' || e.type === 'flash')
              return <div key={e.id} className={`fx-${e.type}`} style={{ '--c': e.color, ...pos(e.x, e.y), width: `${(e.size / W) * 100}%` }} />;
            if (e.type === 'bolt') {
              const r = boardEl.current ? boardEl.current.getBoundingClientRect() : { width: 1, height: 1 };
              const dx = ((e.x2 - e.x) / W) * r.width, dy = -((e.y2 - e.y) / H) * r.height;
              return <div key={e.id} className="fx-bolt" style={{ '--c': e.color, ...pos(e.x, e.y), width: `${Math.hypot(dx, dy)}px`, transform: `rotate(${Math.atan2(dy, dx)}rad)`, animationDelay: `${e.delay}ms` }} />;
            }
            if (e.type === 'float')
              return <div key={e.id} className={`fx-float ${e.big ? 'big' : ''}`} style={{ '--c': e.color, ...pos(e.x, e.y) }}>{e.text}</div>;
            if (e.type === 'banner')
              return <div key={e.id} className={`fx-banner tone-${e.tone} ${e.big ? 'big' : ''}`}><span>{e.text}</span></div>;
            return null;
          })}
        </div>
        <canvas className="fx-canvas" ref={canvasEl} />
      </div>
      {['tl', 'tr', 'bl', 'br'].map((c) => <img key={c} className={`cobweb ${c}`} src={IMG('cobweb')} alt="" draggable={false} />)}
    </div>
  );
});

export default BoardView;
