/**
 * Tiny canvas particle engine. Additive glow sprites are pre-rendered once per colour,
 * so each particle costs a single drawImage. Coordinates are in "view units"
 * (cfg.viewWidth wide) or CSS pixels when viewWidth is omitted.
 */
const TAU = Math.PI * 2;
const sprites = new Map();

function rgba(hex, a) {
  const n = parseInt(hex.slice(1), 16);
  return `rgba(${(n >> 16) & 255},${(n >> 8) & 255},${n & 255},${a})`;
}

function sprite(color) {
  let s = sprites.get(color);
  if (s) return s;
  s = document.createElement('canvas');
  s.width = s.height = 64;
  const g = s.getContext('2d');
  const grd = g.createRadialGradient(32, 32, 0, 32, 32, 32);
  grd.addColorStop(0, 'rgba(255,255,255,1)');
  grd.addColorStop(0.16, rgba(color, 1));
  grd.addColorStop(0.42, rgba(color, 0.32));
  grd.addColorStop(1, rgba(color, 0));
  g.fillStyle = grd;
  g.fillRect(0, 0, 64, 64);
  sprites.set(color, s);
  return s;
}

export const rand = (a, b) => a + Math.random() * (b - a);
export const pick = (arr) => arr[(Math.random() * arr.length) | 0];
const fade = (k) => Math.min(1, k * 5) * Math.min(1, (1 - k) * 2.2); // quick in, soft out

function step(p, dt, t, W, H) {
  switch (p.kind) {
    case 'mote':
      p.x += (p.vx + Math.sin(t * p.sf + p.ph) * 3) * dt;
      p.y += p.vy * dt;
      if (p.x > p.x1 + 5) p.x = p.x0 - 5;
      if (p.y > p.y1 + 5) p.y = p.y0 - 5;
      p.alpha = p.a * (0.55 + 0.45 * Math.sin(t * p.tw + p.ph));
      return true;
    case 'firefly': {
      p.dir += (Math.sin(t * p.sf + p.ph) * 1.6 + Math.sin(t * 0.37 + p.ph * 2)) * dt;
      const cx = (p.x0 + p.x1) / 2, cy = (p.y0 + p.y1) / 2;
      if (p.x < p.x0 || p.x > p.x1 || p.y < p.y0 || p.y > p.y1) {
        const want = Math.atan2(cy - p.y, cx - p.x);
        p.dir += Math.sin(want - p.dir) * dt * 3;
      }
      p.x += Math.cos(p.dir) * p.sp * dt;
      p.y += Math.sin(p.dir) * p.sp * dt;
      const b = Math.max(0, Math.sin(t * p.bf + p.ph));
      p.alpha = p.a * (0.08 + 0.92 * b * b * b);
      return true;
    }
    case 'ember':
      p.age += dt;
      p.x += Math.sin(p.age * p.sf + p.ph) * p.sa * dt;
      p.y += p.vy * dt;
      p.vy *= 1 - 0.15 * dt;
      p.alpha = p.a * fade(p.age / p.life) * (0.75 + 0.25 * Math.sin(p.age * 17 + p.ph));
      return p.age < p.life;
    case 'spark':
      p.age += dt;
      p.vx *= 1 - p.drag * dt;
      p.vy = p.vy * (1 - p.drag * dt) + p.g * dt;
      p.x += p.vx * dt;
      p.y += p.vy * dt;
      p.alpha = p.a * fade(p.age / p.life);
      return p.age < p.life;
    case 'ring':
    case 'glint':
      p.age += dt;
      return p.age < p.life;
    default:
      return false;
  }
}

function draw(ctx, p) {
  if (p.kind === 'ring') {
    const k = p.age / p.life;
    const e = 1 - (1 - k) ** 3;
    ctx.globalAlpha = (1 - k) * 0.7;
    ctx.strokeStyle = p.color;
    ctx.lineWidth = 3 * (1 - k) + 0.4;
    ctx.beginPath();
    ctx.arc(p.x, p.y, p.r * e, 0, TAU);
    ctx.stroke();
    return;
  }
  if (p.kind === 'glint') {
    const k = p.age / p.life;
    const s = Math.sin(k * Math.PI);
    const L = p.r * s;
    ctx.globalAlpha = s * 0.9;
    ctx.strokeStyle = '#fff7d6';
    ctx.lineWidth = 0.7;
    ctx.beginPath();
    ctx.moveTo(p.x - L, p.y); ctx.lineTo(p.x + L, p.y);
    ctx.moveTo(p.x, p.y - L); ctx.lineTo(p.x, p.y + L);
    ctx.stroke();
    ctx.drawImage(sprite(p.color), p.x - L * 0.6, p.y - L * 0.6, L * 1.2, L * 1.2);
    return;
  }
  if (p.alpha <= 0.01) return;
  ctx.globalAlpha = Math.min(1, p.alpha);
  const d = p.r * 4;
  ctx.drawImage(sprite(p.color), p.x - d / 2, p.y - d / 2, d, d);
}

export function createFx(canvas, cfg, { animate = true } = {}) {
  const ctx = canvas.getContext('2d');
  const parts = [];
  let dpr = 1, scale = 1, W = 0, H = 0, raf = 0, last = performance.now(), t = 0;
  const spawn = (p) => parts.push(p);

  const resize = () => {
    const r = canvas.getBoundingClientRect();
    if (!r.width) return;
    dpr = Math.min(2, window.devicePixelRatio || 1);
    canvas.width = Math.round(r.width * dpr);
    canvas.height = Math.round(r.height * dpr);
    scale = cfg.viewWidth ? r.width / cfg.viewWidth : 1;
    const firstSize = !W;
    W = r.width / scale;
    H = r.height / scale;
    if (firstSize) cfg.seed?.(spawn, W, H);
  };
  const ro = new ResizeObserver(resize);
  ro.observe(canvas);
  resize();

  const frame = (now) => {
    const dt = Math.min(0.05, (now - last) / 1000);
    last = now;
    t += dt;
    cfg.emit?.(dt, t, spawn, W, H);
    ctx.setTransform(dpr * scale, 0, 0, dpr * scale, 0, 0);
    ctx.clearRect(0, 0, W, H);
    ctx.globalCompositeOperation = 'lighter';
    for (let i = parts.length - 1; i >= 0; i--) {
      const p = parts[i];
      if (!step(p, dt, t, W, H)) { parts.splice(i, 1); continue; }
      draw(ctx, p);
    }
    raf = requestAnimationFrame(frame);
  };
  if (animate) raf = requestAnimationFrame(frame);

  return {
    burst: (...args) => animate && cfg.burst?.(spawn, ...args),
    destroy: () => { cancelAnimationFrame(raf); ro.disconnect(); },
  };
}
