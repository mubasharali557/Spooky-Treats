import FxCanvas from './FxCanvas.jsx';
import { BACKDROP_FX } from '../fx/configs.js';

function seeded(seed) {
  let s = seed;
  return () => ((s = (s * 16807) % 2147483647) - 1) / 2147483646;
}
const r = seeded(99);
const STARS = Array.from({ length: 140 }, () => ({ x: r() * 1600, y: r() * 520, s: 0.5 + r() * 1.4, d: r() * 5 }));

const DeadTree = ({ x, y, s = 1, flip = false }) => (
  <g transform={`translate(${x} ${y}) scale(${flip ? -s : s} ${s})`} fill="none" stroke="currentColor" strokeLinecap="round">
    <path d="M0 0 C-6 -60 4 -120 -8 -190" strokeWidth="18" />
    <path d="M-6 -120 C-40 -140 -70 -138 -100 -170" strokeWidth="8" />
    <path d="M-70 -145 C-80 -165 -78 -180 -92 -196" strokeWidth="4" />
    <path d="M-4 -150 C30 -170 50 -200 80 -210" strokeWidth="7" />
    <path d="M50 -195 C60 -215 58 -228 72 -240" strokeWidth="3" />
    <path d="M-8 -190 C-12 -215 -2 -235 -14 -260" strokeWidth="5" />
    <path d="M-2 -80 C30 -90 55 -85 75 -100" strokeWidth="6" />
  </g>
);

/**
 * Themed scenery behind the game frame: moonlit sky, distant graveyard hills,
 * dead-tree silhouettes, rolling fog and fireflies. All dimmed so the game stays the focus.
 */
export default function Backdrop({ fx = true }) {
  return (
    <div className="backdrop" aria-hidden="true">
      <svg className="bd-stars" viewBox="0 0 1600 900" preserveAspectRatio="xMidYMin slice">
        {STARS.map((st, i) => (
          <circle key={i} className={i % 3 ? undefined : 'star'} cx={st.x} cy={st.y} r={st.s}
            fill="#fff" opacity={0.25 + (i % 5) * 0.08} style={{ animationDelay: `${st.d}s` }} />
        ))}
      </svg>
      <div className="bd-moonlight" />
      <svg className="bd-scene" viewBox="0 0 1600 900" preserveAspectRatio="xMidYMax slice">
        <path d="M0 640 C200 590 380 620 560 600 C760 580 900 620 1080 600 C1280 580 1420 610 1600 590 V900 H0 Z" fill="#2a2160" />
        <g color="#1c1442">
          <DeadTree x={140} y={720} s={1.3} />
          <DeadTree x={1460} y={720} s={1.4} flip />
          <DeadTree x={360} y={740} s={0.8} flip />
          <DeadTree x={1250} y={740} s={0.85} />
        </g>
        <g fill="#1c1442">
          {[260, 420, 470, 1130, 1180, 1340].map((x, i) => (
            <path key={x} d={`M${x} 760 v-${34 + (i % 3) * 8} a16 16 0 0 1 32 0 v${34 + (i % 3) * 8} Z`} />
          ))}
          <path d="M520 770 v-60 h-14 v-10 h14 v-16 h10 v16 h14 v10 h-14 v60 Z" />
          <path d="M1060 770 v-52 h-12 v-9 h12 v-14 h9 v14 h12 v9 h-12 v52 Z" />
        </g>
        <path d="M0 740 C220 700 420 735 640 720 C860 705 1000 740 1220 720 C1400 705 1500 730 1600 715 V900 H0 Z" fill="#160f33" />
        <g stroke="#120b28" strokeWidth="5">
          {Array.from({ length: 34 }, (_, i) => i * 22 + 10).map((x) => (
            <path key={x} d={`M${x} 790 V${742 - (x % 44 ? 0 : 6)}`} />
          ))}
          {Array.from({ length: 34 }, (_, i) => 1600 - i * 22 - 10).map((x) => (
            <path key={x} d={`M${x} 790 V${742 - (x % 44 ? 0 : 6)}`} />
          ))}
          <path d="M0 756 H750 M850 756 H1600" strokeWidth="4" />
        </g>
        <path d="M0 800 C300 780 600 810 800 800 C1000 790 1300 815 1600 795 V900 H0 Z" fill="#0d081e" />
      </svg>
      <div className="bd-fog bd-fog-1" />
      <div className="bd-fog bd-fog-2" />
      {fx && <FxCanvas className="bd-fx" config={BACKDROP_FX} />}
      <div className="bd-glow" />
      <div className="bd-vignette" />
    </div>
  );
}
