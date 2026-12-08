import { rand, pick } from './particles.js';
import { PUMPKINS_GROUND, PUMPKINS_SIDE, TREATS } from '../data/scene.js';

const mote = (x0, x1, y0, y1, color = '#e9e2ff') => ({
  kind: 'mote', x: rand(x0, x1), y: rand(y0, y1), x0, x1, y0, y1,
  vx: rand(1, 4), vy: rand(1.5, 5), r: rand(0.5, 1.1), a: rand(0.15, 0.45),
  sf: rand(0.3, 0.9), tw: rand(0.6, 2), ph: rand(0, 6.28), color, alpha: 0,
});

const firefly = (x0, x1, y0, y1, r = [1, 1.6]) => ({
  kind: 'firefly', x: rand(x0, x1), y: rand(y0, y1), x0, x1, y0, y1,
  dir: rand(0, 6.28), sp: rand(5, 11), r: rand(...r), a: rand(0.6, 0.95),
  sf: rand(0.4, 1.2), bf: rand(0.9, 1.8), ph: rand(0, 6.28),
  color: pick(['#d8ff6a', '#ffe27a', '#ffd04a']), alpha: 0,
});

/* Ember sources: just above each lantern's face. */
const SOURCES = [...PUMPKINS_GROUND, ...PUMPKINS_SIDE, { x: 164, y: 186, size: 0.55 }].map((p) => ({
  x: p.x, y: p.y - 10 * p.size, w: 22 * p.size, rate: 0.5 + p.size * 0.9,
}));
const GLINTS = TREATS.filter((t) => t.type !== 'skull');

const SPARK_COLORS = ['#ffd24a', '#ff9a1a', '#ffe9a0', '#b56cff', '#ff6ad5', '#7dffb0'];

/** Inside the 360×640 game frame. */
export const STAGE_FX = {
  viewWidth: 360,
  seed(spawn) {
    for (let i = 0; i < 22; i++) spawn(mote(20, 340, 0, 330));
    for (let i = 0; i < 9; i++) spawn(firefly(10, 350, 390, 610));
  },
  emit(dt, t, spawn) {
    for (const s of SOURCES) {
      if (Math.random() < s.rate * dt) {
        spawn({
          kind: 'ember', x: s.x + rand(-s.w, s.w), y: s.y, vy: rand(-26, -14), sa: rand(4, 10),
          sf: rand(2, 4), ph: rand(0, 6.28), r: rand(0.6, 1.3), a: rand(0.6, 1), age: 0,
          life: rand(1.6, 3.2), color: pick(['#ffb347', '#ff8a1a', '#ffd36b']), alpha: 0,
        });
      }
    }
    if (Math.random() < 1.4 * dt) {
      const c = pick(GLINTS);
      spawn({ kind: 'glint', x: c.x + rand(-3, 3), y: c.y + rand(-3, 2), r: rand(3, 5.5), age: 0, life: rand(0.5, 0.8), color: '#fff2b0' });
    }
  },
  burst(spawn, x, y, size = 'big') {
    const big = size === 'big';
    spawn({ kind: 'ring', x, y, r: big ? 120 : 40, age: 0, life: big ? 0.8 : 0.55, color: big ? '#ffd98a' : '#ffb347' });
    const n = big ? 46 : 16;
    for (let i = 0; i < n; i++) {
      const a = rand(0, Math.PI * 2), sp = big ? rand(50, 190) : rand(30, 90);
      spawn({
        kind: 'spark', x: x + Math.cos(a) * (big ? 30 : 6), y: y + Math.sin(a) * (big ? 12 : 6),
        vx: Math.cos(a) * sp, vy: Math.sin(a) * sp - (big ? 40 : 30), g: big ? 150 : 110, drag: 1.6,
        r: rand(0.8, big ? 2.2 : 1.5), a: 1, age: 0, life: rand(0.7, 1.4),
        color: big ? pick(SPARK_COLORS) : pick(['#ffd24a', '#ff9a1a', '#ffe9a0']), alpha: 0,
      });
    }
    for (let i = 0; i < (big ? 8 : 3); i++) {
      spawn({ kind: 'glint', x: x + rand(-80, 80) * (big ? 1 : 0.3), y: y + rand(-30, 30) * (big ? 1 : 0.5),
        r: rand(4, 8), age: -rand(0, 0.3), life: rand(0.5, 0.9), color: '#fff2b0' });
    }
  },
};

/** Full-screen backdrop behind the frame (CSS pixel units). */
export const BACKDROP_FX = {
  seed(spawn, W, H) {
    const n = Math.round(Math.min(60, (W * H) / 30000));
    for (let i = 0; i < n; i++) spawn({ ...mote(0, W, 0, H * 0.75), r: rand(0.8, 1.8), a: rand(0.1, 0.3) });
    const f = Math.round(Math.min(18, W / 90));
    for (let i = 0; i < f; i++) spawn({ ...firefly(0, W, H * 0.6, H * 0.97, [1.6, 2.6]), sp: rand(10, 22), a: rand(0.35, 0.6) });
  },
};
