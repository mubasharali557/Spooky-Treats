import { useRef, useState } from 'react';

/** Gem-shaped purple PLAY button with gold frame. Positioned over the scene in % units. */
const OUTER = 'M3 38 L22 10 Q26 4 34 4 L166 4 Q174 4 178 10 L197 38 L178 66 Q174 72 166 72 L34 72 Q26 72 22 66 Z';
const INNER = 'M15 38 L30 16 Q33 12 39 12 L161 12 Q167 12 170 16 L185 38 L170 60 Q167 64 161 64 L39 64 Q33 64 30 60 Z';

const Sparkle = ({ x, y, s, delay }) => (
  <path className="btn-sparkle" style={{ animationDelay: `${delay}s` }}
    d={`M${x} ${y - s} Q${x} ${y} ${x + s} ${y} Q${x} ${y} ${x} ${y + s} Q${x} ${y} ${x - s} ${y} Q${x} ${y} ${x} ${y - s} Z`}
    fill="#fff6c4" />
);

export default function PlayButton({ onPlay }) {
  const [ripples, setRipples] = useState([]);
  const [pressed, setPressed] = useState(false);
  const id = useRef(0);

  const down = (e) => {
    const r = e.currentTarget.getBoundingClientRect();
    const rip = { id: id.current++, x: ((e.clientX - r.left) / r.width) * 100, y: ((e.clientY - r.top) / r.height) * 100 };
    setRipples((list) => [...list, rip]);
  };

  const click = () => {
    setPressed(false);
    requestAnimationFrame(() => setPressed(true));
    onPlay?.();
  };

  return (
    <button type="button" className={`play-btn${pressed ? ' is-pressed' : ''}`} aria-label="Play"
      onPointerDown={down} onClick={click} onAnimationEnd={(e) => e.animationName === 'btn-pop' && setPressed(false)}>
      <span className="play-glow" aria-hidden="true" />
      <svg viewBox="0 0 200 76" className="play-svg" aria-hidden="true">
        <defs>
          <linearGradient id="btnGold" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor="#fff0a8" />
            <stop offset="0.35" stopColor="#ffc63d" />
            <stop offset="0.7" stopColor="#f08d12" />
            <stop offset="1" stopColor="#b85a06" />
          </linearGradient>
          <linearGradient id="btnPurple" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor="#b56cff" />
            <stop offset="0.45" stopColor="#7a2fe0" />
            <stop offset="1" stopColor="#4a159c" />
          </linearGradient>
          <radialGradient id="btnInnerLight" cx="0.5" cy="1" r="0.7">
            <stop offset="0" stopColor="#e3a6ff" stopOpacity="0.55" />
            <stop offset="1" stopColor="#e3a6ff" stopOpacity="0" />
          </radialGradient>
          <linearGradient id="btnText" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor="#fff6c4" />
            <stop offset="0.45" stopColor="#ffd24a" />
            <stop offset="1" stopColor="#ff9a1a" />
          </linearGradient>
          <linearGradient id="btnGloss" x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor="#fff" stopOpacity="0.55" />
            <stop offset="1" stopColor="#fff" stopOpacity="0" />
          </linearGradient>
          <clipPath id="btnClip"><path d={INNER} /></clipPath>
        </defs>

        <path d={OUTER} fill="#3a1250" transform="translate(0 2.5)" opacity="0.75" />
        <path d={OUTER} fill="url(#btnGold)" stroke="#6b2a06" strokeWidth="1.5" />
        <path d="M24 8 Q27 6 34 6 L166 6 Q173 6 176 8" stroke="#fffbe0" strokeWidth="1.4" fill="none" opacity="0.8" />
        <path d={INNER} fill="#8a3a06" stroke="#8a3a06" strokeWidth="3" />
        <path d={INNER} fill="url(#btnPurple)" />
        <g clipPath="url(#btnClip)">
          <path d={INNER} fill="url(#btnInnerLight)" />
          <path d="M10 14 H190 V34 Q100 44 10 34 Z" fill="url(#btnGloss)" />
          <path className="btn-shine" d="M-40 0 H-18 L-46 76 H-68 Z" fill="#fff" opacity="0.35" />
        </g>

        <text x="100" y="51" textAnchor="middle" fontSize="36" textLength="96" lengthAdjust="spacingAndGlyphs"
          fontFamily="'Luckiest Guy', 'Arial Black', sans-serif" fill="#4a1a06" stroke="#4a1a06"
          strokeWidth="6" strokeLinejoin="round">PLAY</text>
        <text x="100" y="51" textAnchor="middle" fontSize="36" textLength="96" lengthAdjust="spacingAndGlyphs"
          fontFamily="'Luckiest Guy', 'Arial Black', sans-serif" fill="url(#btnText)">PLAY</text>

        <circle cx="12" cy="38" r="2" fill="#fff6c4" />
        <circle cx="188" cy="38" r="2" fill="#fff6c4" />
        <Sparkle x={30} y={10} s={4} delay={0} />
        <Sparkle x={170} y={66} s={3.5} delay={1.3} />
        <Sparkle x={150} y={9} s={2.6} delay={2.1} />
      </svg>
      <span className="ripple-clip" aria-hidden="true">
        {ripples.map((r) => (
          <span key={r.id} className="ripple" style={{ left: `${r.x}%`, top: `${r.y}%` }}
            onAnimationEnd={() => setRipples((list) => list.filter((x) => x.id !== r.id))} />
        ))}
      </span>
    </button>
  );
}
