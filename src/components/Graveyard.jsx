/** Misty hills, wrought-iron fences with gate posts, ground and fog. */
function Fence({ from, to, top, bottom, step = 8.5, tilt = 0 }) {
  const bars = [];
  for (let x = from; x <= to; x += step) bars.push(x);
  return (
    <g fill="#120a24" stroke="#120a24" transform={`skewY(${tilt})`}>
      {bars.map((x, i) => {
        const t = top + (i % 2 ? 4 : 0);
        return (
          <g key={x}>
            <rect x={x - 1} y={t} width="2" height={bottom - t} stroke="none" />
            <path d={`M${x - 2.6} ${t + 1} L${x} ${t - 6} L${x + 2.6} ${t + 1} Z`} stroke="none" />
          </g>
        );
      })}
      <rect x={from - 2} y={top + 9} width={to - from + 4} height="2.6" stroke="none" />
      <rect x={from - 2} y={bottom - 14} width={to - from + 4} height="2.6" stroke="none" />
    </g>
  );
}

function GatePost({ x, top, bottom, arch }) {
  return (
    <g fill="#110920">
      <rect x={x - 4} y={top} width="8" height={bottom - top} />
      <rect x={x - 6} y={top - 3} width="12" height="4" rx="1" />
      <circle cx={x} cy={top - 7} r="4.5" />
      <path d={`M${x} ${top - 11.5} l0 -4`} stroke="#110920" strokeWidth="1.5" />
      <path d={arch} fill="none" stroke="#110920" strokeWidth="2.4" strokeLinecap="round" />
    </g>
  );
}

export function MistyHills() {
  return (
    <g>
      <path d="M0 448 C70 432 150 446 220 440 C280 435 320 442 360 432 L360 500 L0 500 Z" fill="url(#hillGrad)" />
      <rect className="fog-drift" x="-60" y="440" width="480" height="40" fill="url(#fogGrad)" />
    </g>
  );
}

export function Fences() {
  return (
    <g>
      <Fence from={2} to={118} top={420} bottom={492} tilt={1.5} />
      <GatePost x={126} top={410} bottom={496}
        arch="M130 420 C145 410 152 425 146 432 C140 438 134 430 140 426" />
      <Fence from={276} to={358} top={446} bottom={500} tilt={-2} />
      <GatePost x={270} top={428} bottom={504}
        arch="M274 436 C300 418 330 424 358 442 M282 434 C285 424 295 424 292 431" />
    </g>
  );
}

export function Ground() {
  return (
    <g>
      <path d="M0 482 C60 470 120 478 180 484 C240 490 300 470 360 478 L360 640 L0 640 Z" fill="url(#groundGrad)" />
      <rect className="fog-drift reverse" x="-80" y="478" width="520" height="46" fill="url(#fogGrad)"
        opacity="0.8" />
      <path d="M0 568 C70 548 150 566 220 570 C285 574 320 552 360 560 L360 640 L0 640 Z" fill="#0f0820" />
    </g>
  );
}
