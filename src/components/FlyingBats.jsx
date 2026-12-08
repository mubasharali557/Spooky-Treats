import { forwardRef, useEffect, useImperativeHandle, useMemo, useRef } from 'react';
import useReducedMotion from '../hooks/useReducedMotion.js';

/*
 * Bats with independent wings, driven by one requestAnimationFrame loop that writes
 * SVG transforms straight to the DOM (no React re-renders per frame).
 *
 * Each bat:
 *  - wanders around its home spot on layered sine paths (organic, never repeating exactly)
 *  - flaps with a fast downstroke / slower upstroke, and every so often stops flapping to glide
 *  - its body bobs against the wing beat, banks into turns and squeezes horizontally while turning
 *  - scatters when startled (PLAY), then springs back home
 */

// Right wing, shoulder at the origin. Left wing is the same path mirrored.
const WING =
  'M1 -2.4 C5.5 -9.5 13.5 -12.8 23.5 -9.6 C20.6 -6.8 20 -3.2 21 0.6 ' +
  'C17.4 -1.6 14.2 -0.6 13.2 2.6 C10.2 0 7.4 0.8 6.2 4.2 C4.4 2.6 2.6 3 1 3.2 Z';
const BONES = 'M1.3 -1.8 L23 -9.4 M1.6 -0.8 L20.8 0.4 M1.6 0.4 L13 2.4 M1.4 1.4 L6.2 4';

function seeded(seed) {
  let s = seed;
  return () => ((s = (s * 16807) % 2147483647) - 1) / 2147483646;
}

const smooth = (x) => x * x * (3 - 2 * x);
const clamp = (v, a, b) => Math.max(a, Math.min(b, v));

function Wing({ setRef, mirror }) {
  return (
    <g ref={setRef}>
      <g transform={mirror ? 'scale(-1 1)' : undefined}>
        <path d={WING} fill="url(#batWing)" />
        <path d={BONES} stroke="#3b2a6a" strokeWidth="0.45" fill="none" strokeLinecap="round" opacity="0.85" />
      </g>
    </g>
  );
}

const FlyingBats = forwardRef(function FlyingBats({ bats, seed = 7, wander = 1 }, ref) {
  const nodes = useRef([]);
  const reduced = useReducedMotion();

  const state = useMemo(() => {
    const r = seeded(seed);
    const R = (a, b) => a + r() * (b - a);
    return bats.map((b) => {
      const small = b.size < 0.5;
      return {
        ...b,
        ax: (b.ax ?? R(8, 20)) * wander, ay: (b.ay ?? R(4, 10)) * wander,
        f: [R(0.18, 0.4), R(0.45, 0.9), R(0.15, 0.35), R(0.5, 1.1)],
        p: [R(0, 6.3), R(0, 6.3), R(0, 6.3), R(0, 6.3)],
        hz: small ? R(4.2, 5.6) : R(2.9, 3.9),
        gf: R(0.12, 0.3), gp: R(0, 6.3),
        phase: R(0, 6.3), face: b.flip ? -1 : 1,
        ox: 0, oy: 0, vx: 0, vy: 0, panic: 0, px: b.x, py: b.y,
      };
    });
  }, [bats, seed, wander]);

  useImperativeHandle(ref, () => ({
    scatter(cx, cy) {
      for (const b of state) {
        const dx = b.px - cx, dy = b.py - cy;
        const d = Math.hypot(dx, dy) || 1;
        const force = clamp(260 - d * 0.6, 90, 240) * (0.7 + Math.random() * 0.6);
        b.vx += (dx / d) * force + (Math.random() - 0.5) * 60;
        b.vy += (dy / d) * force * 0.7 - 40 - Math.random() * 40;
        b.panic = 1;
      }
    },
  }), [state]);

  useEffect(() => {
    let raf = 0;
    let last = performance.now();
    let t = Math.random() * 100;

    const render = (dt) => {
      state.forEach((b, i) => {
        const n = nodes.current[i];
        if (!n?.root) return;

        // Wander + startle spring
        const wx = b.ax * (Math.sin(t * b.f[0] + b.p[0]) + 0.45 * Math.sin(t * b.f[1] + b.p[1]));
        const wy = b.ay * (Math.sin(t * b.f[2] + b.p[2]) + 0.4 * Math.sin(t * b.f[3] + b.p[3]));
        if (dt) {
          b.vx += (-b.ox * 3.2 - b.vx * 1.9) * dt;
          b.vy += (-b.oy * 3.2 - b.vy * 1.9) * dt;
          b.ox += b.vx * dt;
          b.oy += b.vy * dt;
          b.panic = Math.max(0, b.panic - dt * 0.45);
        }
        const x = b.x + wx + b.ox;
        const y = b.y + wy + b.oy;
        const vx = dt ? (x - b.px) / dt : 0;
        const vy = dt ? (y - b.py) / dt : 0;
        b.px = x; b.py = y;

        // Flap energy: glides now and then, works harder when climbing or startled
        const glide = smooth(clamp(0.5 + 0.9 * Math.sin(t * b.gf + b.gp), 0, 1));
        const energy = clamp(0.15 + glide + clamp(-vy / 25, 0, 0.4) + b.panic, 0, 1.2);
        b.phase += dt * b.hz * Math.PI * 2 * (0.75 + 0.45 * energy + b.panic * 0.6);
        // Asymmetric stroke: quick downstroke, slower recovery
        const raw = Math.sin(b.phase);
        const s = raw - 0.25 * Math.sin(2 * b.phase);
        const amp = clamp(energy, 0, 1);
        const held = 0.38; // glide pose: wings spread, slightly raised
        const sy = held * (1 - amp) + (0.18 + 0.82 * s) * amp; // 1 = up, about -0.6 = fully down
        const sx = 1 - 0.18 * (1 - Math.abs(sy));
        const bob = Math.cos(b.phase) * 1.5 * amp;

        // Facing / banking
        if (Math.abs(vx) > 4) b.face += (Math.sign(vx) - b.face) * clamp(dt * 2.5, 0, 1);
        const turnSquash = 0.72 + 0.28 * Math.abs(b.face);
        const bank = clamp(vx * 0.35, -18, 18) + clamp(vy * 0.25, -10, 10);
        const depth = 1 + 0.05 * Math.sin(t * b.f[2] + b.p[2]);
        const sz = b.size * depth;

        n.root.setAttribute('transform',
          `translate(${x.toFixed(2)} ${y.toFixed(2)}) rotate(${((b.rotate || 0) + bank).toFixed(2)}) ` +
          `scale(${(sz * turnSquash * Math.sign(b.face || 1)).toFixed(3)} ${sz.toFixed(3)})`);
        n.body.setAttribute('transform', `translate(0 ${bob.toFixed(2)})`);
        n.wr.setAttribute('transform', `scale(${sx.toFixed(3)} ${sy.toFixed(3)})`);
        n.wl.setAttribute('transform', `scale(${sx.toFixed(3)} ${sy.toFixed(3)})`);
      });
    };

    if (reduced) { render(0); return undefined; }
    const loop = (now) => {
      const dt = Math.min(0.05, (now - last) / 1000);
      last = now;
      t += dt;
      render(dt);
      raf = requestAnimationFrame(loop);
    };
    raf = requestAnimationFrame(loop);
    return () => cancelAnimationFrame(raf);
  }, [state, reduced]);

  return (
    <g>
      {bats.map((b, i) => {
        const set = (k) => (el) => { (nodes.current[i] ||= {})[k] = el; };
        return (
          <g key={i} ref={set('root')} transform={`translate(${b.x} ${b.y}) scale(${b.size})`}>
            <g ref={set('body')}>
              <Wing setRef={set('wr')} />
              <Wing setRef={set('wl')} mirror />
              {/* body, head, ears, feet */}
              <path d="M-2.6 -4 L-3.4 -8.6 L-1 -5.6 Z M2.6 -4 L3.4 -8.6 L1 -5.6 Z" fill="#160c2b" />
              <ellipse cx="0" cy="1.2" rx="3" ry="5" fill="url(#batBody)" />
              <circle cx="0" cy="-3.6" r="2.7" fill="url(#batBody)" />
              <path d="M-1 6 L-1.8 8.4 M1 6 L1.8 8.4" stroke="#160c2b" strokeWidth="0.7" strokeLinecap="round" />
              <circle cx="-1" cy="-3.9" r="0.45" fill="#ff7a4a" opacity="0.9" />
              <circle cx="1" cy="-3.9" r="0.45" fill="#ff7a4a" opacity="0.9" />
            </g>
          </g>
        );
      })}
    </g>
  );
});

export default FlyingBats;
