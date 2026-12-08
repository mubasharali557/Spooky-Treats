import { PUMPKINS_GROUND, PUMPKINS_SIDE } from '../data/scene.js';
import { Cloud } from './Clouds.jsx';

/** Soft god-rays fanning out from the moon. */
export function MoonRays() {
  const rays = [
    [-150, 26], [-118, 18], [-82, 30], [-40, 16], [-8, 24], [30, 20], [62, 28], [100, 16], [140, 22], [185, 26], [230, 20],
  ];
  return (
    <g className="moon-rays" style={{ mixBlendMode: 'screen' }}>
      {rays.map(([a, w], i) => {
        const rad = (a * Math.PI) / 180;
        const L = 430;
        const ex = 178 + Math.cos(rad) * L, ey = 90 + Math.sin(rad) * L;
        const nx = -Math.sin(rad) * w, ny = Math.cos(rad) * w;
        return (
          <path key={i} className="ray" style={{ animationDelay: `${-i * 1.7}s` }}
            d={`M178 90 L${ex + nx} ${ey + ny} L${ex - nx} ${ey - ny} Z`} fill="url(#rayGrad)" />
        );
      })}
    </g>
  );
}

/** Thin clouds drifting across the face of the moon. */
export function MoonWisps() {
  return (
    <g opacity="0.32" style={{ mixBlendMode: 'multiply' }}>
      <g className="moon-wisp"><Cloud x={120} y={112} s={0.7} fill="#6b5cc0" /></g>
      <g className="moon-wisp late"><Cloud x={230} y={60} s={0.5} fill="#6b5cc0" /></g>
    </g>
  );
}

/** Warm glow behind the logo. */
export const TitleBacklight = () => (
  <ellipse className="title-backlight" cx="185" cy="225" rx="170" ry="90" fill="url(#titleBacklight)" />
);

/** Flickering light pools the lanterns cast on the ground and in the air. */
export function LightPools() {
  return (
    <g style={{ mixBlendMode: 'screen' }}>
      {PUMPKINS_GROUND.map((p, i) => (
        <ellipse key={i} className="light-pool" style={{ animationDelay: `${-i * 0.73}s` }}
          cx={p.x} cy={p.y + 38 * p.size} rx={110 * p.size} ry={32 * p.size} fill="url(#lightPool)" />
      ))}
      {PUMPKINS_SIDE.map((p, i) => (
        <circle key={`s${i}`} className="light-pool" style={{ animationDelay: `${-i * 1.1}s` }}
          cx={p.x} cy={p.y} r={95 * p.size} fill="url(#lightPool)" opacity="0.6" />
      ))}
    </g>
  );
}

/** Low fog that rolls in front of the pumpkin patch. */
export function FrontFog() {
  return (
    <g opacity="0.35" pointerEvents="none">
      <rect className="fog-drift" x="-80" y="596" width="520" height="50" fill="url(#fogGrad)" />
    </g>
  );
}

/** Cool moonlight from above, warm lantern light from below. */
export const AmbientLight = () => (
  <rect width="360" height="640" fill="url(#ambientTop)" pointerEvents="none" style={{ mixBlendMode: 'screen' }} />
);
