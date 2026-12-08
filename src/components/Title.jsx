import Pumpkin from './Pumpkin.jsx';

/** "SPOOKY TREATS" logo: candy-orange letters, thick purple outline, slime drips, pumpkin "O". */
const WORDS = [
  { text: 'SP', x: 60, y: 216, w: 70, size: 84 },
  { text: 'OKY', x: 197, y: 216, w: 118, size: 84 },
  { text: 'TREATS', x: 92, y: 277, w: 200, size: 74 },
];

const DRIPS = [
  [76, 210, 4, 14], [119, 212, 3.5, 9], [209, 210, 3.5, 12], [247, 208, 3, 8], [293, 210, 4, 15],
  [106, 268, 3.5, 12], [140, 270, 3, 8], [178, 268, 4, 16], [214, 270, 3, 9], [251, 268, 3.5, 13], [282, 270, 3, 7],
];
const dripPath = ([x, y, w, len]) =>
  `M${x - w} ${y} V${y + len} A${w} ${w} 0 0 0 ${x + w} ${y + len} V${y} Z`;

const Words = (props) =>
  WORDS.map((wd) => (
    <text key={wd.text} x={wd.x} y={wd.y} fontSize={wd.size} textLength={wd.w}
      lengthAdjust="spacingAndGlyphs" {...props}>{wd.text}</text>
  ));

export default function Title() {
  return (
    <g className="intro-title">
      <g className="title-float" fontFamily="'Luckiest Guy', 'Arial Black', sans-serif">
        <defs>
          <clipPath id="titleClip"><Words /></clipPath>
        </defs>
        <g filter="url(#titleShadow)">
          {/* outer outline */}
          <g stroke="#2a0f45" strokeWidth="11" strokeLinejoin="round" fill="#2a0f45">
            <Words />
            {DRIPS.map((d, i) => <path key={i} d={dripPath(d)} strokeWidth="5" />)}
          </g>
          {/* inner orange rim */}
          <g stroke="#b8400a" strokeWidth="4" strokeLinejoin="round" fill="none">
            <Words />
          </g>
          {/* fills */}
          {DRIPS.map((d, i) => <path key={i} d={dripPath(d)} fill="url(#dripFill)" />)}
          <Words fill="url(#titleFill)" />
          {/* light sweeping across the candy surface */}
          <g clipPath="url(#titleClip)" style={{ mixBlendMode: 'screen' }}>
            <path className="title-shine" d="M-30 130 H0 L-40 300 H-70 Z" fill="url(#shineGrad)" opacity="0.8" />
          </g>
          {/* drips: slow ooze + glossy highlight */}
          {DRIPS.map(([x, y, w, len], i) => (
            <g key={i} className="drip" style={{ animationDelay: `${-i * 0.9}s` }}>
              <circle cx={x} cy={y + len + w * 0.6} r={w * 0.55} fill="url(#dripFill)" />
              <circle cx={x - w * 0.35} cy={y + len - w * 0.1} r={w * 0.3} fill="#fff1b8" opacity="0.7" />
            </g>
          ))}
        </g>
        <Pumpkin x={164} y={186} size={0.55} halo={false} shadow={false} delay={0.4} />
      </g>
    </g>
  );
}
