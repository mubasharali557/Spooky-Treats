/** Haunted castle silhouette on its hill, in front of the moon. */
const Tower = ({ x, w, top, roofH, flag }) => {
  const cx = x + w / 2;
  return (
    <g>
      <rect x={x} y={top} width={w} height={160 - top} />
      <path d={`M${x - 3} ${top + 1} L${cx} ${top - roofH} L${x + w + 3} ${top + 1} Z`} />
      {flag && (
        <g>
          <line x1={cx} y1={top - roofH} x2={cx} y2={top - roofH - 9} stroke="#1c1336" strokeWidth="1" />
          <path d={`M${cx} ${top - roofH - 9} l7 2 l-7 2.5 Z`} />
        </g>
      )}
    </g>
  );
};

const Window = ({ x, y, w = 4, h = 7 }) => (
  <g className="window-light" style={{ animationDelay: `${-((x * 7 + y * 3) % 50) / 10}s` }}>
    <circle cx={x + w / 2} cy={y + h / 2} r={w * 1.8} fill="url(#windowGlow)" />
    <path d={`M${x} ${y + h} V${y + w / 2} a${w / 2} ${w / 2} 0 0 1 ${w} 0 V${y + h} Z`} fill="#ffc048" />
  </g>
);

export default function Castle() {
  return (
    <g>
      <g fill="url(#castleGrad)" filter="url(#rimLight)">
        {/* hill */}
        <path d="M100 168 C125 150 150 146 185 147 C220 146 248 150 272 168 Z" />
        {/* main hall with battlements */}
        <path d="M132 160 V118 h6 v-5 h5 v5 h6 v-5 h5 v5 h6 v-5 h5 v5 h40 v-5 h5 v5 h6 v-5 h5 v5 h6 v-5 h5 v5 h6 V160 Z" />
        <Tower x={126} w={12} top={112} roofH={22} />
        <Tower x={144} w={15} top={88} roofH={30} flag />
        <Tower x={175} w={20} top={64} roofH={42} flag />
        <Tower x={209} w={15} top={84} roofH={32} flag />
        <Tower x={233} w={12} top={108} roofH={22} />
        <Tower x={198} w={8} top={100} roofH={16} />
        <Tower x={164} w={8} top={104} roofH={15} />
      </g>
      <Window x={183} y={78} w={4} h={8} />
      <Window x={183} y={100} w={4} h={8} />
      <Window x={149.5} y={100} />
      <Window x={214.5} y={96} />
      <Window x={214.5} y={114} />
      <Window x={130} y={124} w={3.5} h={6} />
      <Window x={237} y={120} w={3.5} h={6} />
      <Window x={160} y={130} />
      <Window x={200} y={128} />
      <Window x={180} y={128} w={10} h={18} />
    </g>
  );
}
