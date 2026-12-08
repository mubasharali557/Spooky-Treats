import Pumpkin from './Pumpkin.jsx';
import { WrappedCandy, Lollipop, CandyCane, CandyCorn, Skull } from './Candy.jsx';
import { PUMPKINS_GROUND, TREATS } from '../data/scene.js';

const RENDER = {
  wrap: (t) => <WrappedCandy {...t} />,
  lolli: (t) => <Lollipop {...t} />,
  cane: (t) => <CandyCane {...t} />,
  corn: (t) => <CandyCorn {...t} />,
  skull: (t) => <Skull {...t} />,
};

/** Pumpkin patch and the pile of treats at the bottom of the screen. */
export default function Foreground({ onPoke }) {
  const [smallRight, mid, bigLeft, bigRight] = PUMPKINS_GROUND;
  const treat = (t, i) => (
    <g key={i} className="treat-in" style={{ animationDelay: `${1.25 + (i % 9) * 0.05}s` }}>{RENDER[t.type](t)}</g>
  );
  return (
    <g>
      <Pumpkin {...smallRight} delay={0.9} intro={1.05} onPoke={onPoke} />
      {TREATS.slice(14, 21).map((t, i) => treat(t, i + 14))}
      <Pumpkin {...mid} delay={0.2} intro={0.95} onPoke={onPoke} />
      <Pumpkin {...bigLeft} delay={0.6} intro={0.85} onPoke={onPoke} />
      {TREATS.slice(0, 14).map(treat)}
      <Pumpkin {...bigRight} delay={1.3} intro={1.0} onPoke={onPoke} />
      {TREATS.slice(21).map((t, i) => treat(t, i + 21))}
    </g>
  );
}
