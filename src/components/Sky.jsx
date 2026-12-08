/** Night sky: gradient, stars, full moon. */
function seeded(seed) {
  let s = seed;
  return () => ((s = (s * 16807) % 2147483647) - 1) / 2147483646;
}

const rand = seeded(42);
const STARS = Array.from({ length: 70 }, () => ({
  x: rand() * 360,
  y: rand() * 330,
  r: 0.35 + rand() * 0.9,
  d: rand() * 4,
}));

export default function Sky() {
  return (
    <g>
      <rect width="360" height="640" fill="url(#skyGrad)" />
      <rect width="360" height="640" fill="url(#skyGlow)" />

      <g fill="#fff">
        {STARS.map((s, i) => (
          <circle key={i} className="star" cx={s.x} cy={s.y} r={s.r} style={{ animationDelay: `${s.d}s` }} />
        ))}
      </g>

      {/* Moon */}
      <circle className="moon-halo" cx="178" cy="90" r="128" fill="url(#moonHalo)" />
      <circle cx="178" cy="90" r="75" fill="url(#moonGrad)" />
      <g fill="#b8a9e3" opacity="0.28">
        <circle cx="150" cy="70" r="9" />
        <circle cx="205" cy="58" r="6" />
        <circle cx="214" cy="108" r="11" />
        <circle cx="140" cy="112" r="5" />
        <circle cx="178" cy="40" r="4" />
      </g>
    </g>
  );
}
