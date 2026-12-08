/** Halloween treats: wrapped candies, lollipops, candy canes, candy corn and skulls. */
export function WrappedCandy({ x, y, r = 6, rotate = 0, c1, c2 }) {
  return (
    <g transform={`translate(${x} ${y}) rotate(${rotate})`}>
      <path d={`M${-r * 0.8} 0 L${-r * 2} ${-r * 0.85} L${-r * 1.75} 0 L${-r * 2} ${r * 0.85} Z`} fill={c2} />
      <path d={`M${r * 0.8} 0 L${r * 2} ${-r * 0.85} L${r * 1.75} 0 L${r * 2} ${r * 0.85} Z`} fill={c2} />
      <ellipse rx={r * 1.05} ry={r} fill={c1} />
      <path d={`M${-r * 0.4} ${-r * 0.95} Q0 0 ${-r * 0.4} ${r * 0.95} M${r * 0.35} ${-r * 0.95} Q${r * 0.75} 0 ${r * 0.35} ${r * 0.95}`}
        stroke={c2} strokeWidth={r * 0.3} fill="none" />
      <ellipse rx={r * 1.05} ry={r} fill="url(#candyShine)" />
    </g>
  );
}

function spiral(r, turns = 2.5) {
  const pts = [];
  const max = turns * Math.PI * 2;
  for (let t = 0; t <= max; t += 0.25) {
    const rr = (r * 0.92 * t) / max;
    pts.push(`${(Math.cos(t) * rr).toFixed(2)} ${(Math.sin(t) * rr).toFixed(2)}`);
  }
  return `M${pts.join(' L')}`;
}

export function Lollipop({ x, y, r = 7, rotate = 0, c1, c2, stick = true }) {
  return (
    <g transform={`translate(${x} ${y}) rotate(${rotate})`}>
      {stick && <rect x={-1} y={r * 0.6} width="2" height={r * 2.2} rx="1" fill="#f4eefc" />}
      <circle r={r} fill={c1} />
      <path d={spiral(r)} stroke={c2} strokeWidth={r * 0.32} fill="none" strokeLinecap="round" />
      <circle r={r} fill="url(#candyShine)" />
    </g>
  );
}

export function CandyCane({ x, y, s = 1, rotate = 0 }) {
  const d = 'M0 30 L0 4 A7 7 0 0 1 14 4 L14 8';
  return (
    <g transform={`translate(${x} ${y}) rotate(${rotate}) scale(${s})`} fill="none" strokeLinecap="round">
      <path d={d} stroke="#fff6f6" strokeWidth="5" />
      <path d={d} stroke="#e8203d" strokeWidth="5" strokeDasharray="3 3.2" />
    </g>
  );
}

export function CandyCorn({ x, y, s = 1, rotate = 0 }) {
  return (
    <g transform={`translate(${x} ${y}) rotate(${rotate}) scale(${s})`}>
      <path d="M-5 5 Q0 7 5 5 L0 -7 Z" fill="#ffd23a" />
      <path d="M-3.4 1 Q0 2 3.4 1 L0 -7 Z" fill="#ff8a1a" />
      <path d="M-1.6 -3 Q0 -2.6 1.6 -3 L0 -7 Z" fill="#fff" />
    </g>
  );
}

export function Skull({ x, y, s = 1, rotate = 0 }) {
  return (
    <g transform={`translate(${x} ${y}) rotate(${rotate}) scale(${s})`}>
      <ellipse cx="0" cy="13" rx="11" ry="2.5" fill="#08040f" opacity="0.5" />
      <path d="M-11 0 C-11 -12 11 -12 11 0 C11 5 8 7 7 8 L7 12 L-7 12 L-7 8 C-8 7 -11 5 -11 0 Z"
        fill="url(#skullGrad)" stroke="#5c4d80" strokeWidth="0.6" />
      <ellipse cx="-4.4" cy="1" rx="3.3" ry="3.6" fill="#2a1838" />
      <ellipse cx="4.4" cy="1" rx="3.3" ry="3.6" fill="#2a1838" />
      <path d="M0 4.5 L-1.6 7.5 L1.6 7.5 Z" fill="#2a1838" />
      <path d="M-3.5 9 V12 M-1.2 9 V12 M1.2 9 V12 M3.5 9 V12" stroke="#5c4d80" strokeWidth="0.7" />
    </g>
  );
}
