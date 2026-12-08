/** Puffy night clouds built from overlapping circles. */
export const Cloud = ({ x, y, s = 1, fill = 'url(#cloudGrad)', opacity = 1, className = '' }) => (
  <g className={className} transform={`translate(${x} ${y}) scale(${s})`} opacity={opacity} fill={fill}>
    <circle cx="-30" cy="6" r="16" />
    <circle cx="-10" cy="-6" r="22" />
    <circle cx="16" cy="-2" r="19" />
    <circle cx="36" cy="8" r="13" />
    <rect x="-46" y="6" width="96" height="16" rx="8" />
  </g>
);

export function BackClouds() {
  return (
    <g>
      <Cloud x={40} y={18} s={0.9} fill="url(#cloudGradDark)" opacity={0.55} className="cloud-drift" />
      <Cloud x={330} y={30} s={1.1} fill="url(#cloudGradDark)" opacity={0.5} className="cloud-drift slow" />
      <Cloud x={20} y={225} s={1.4} opacity={0.75} className="cloud-drift slow" />
      <Cloud x={95} y={250} s={1.1} fill="url(#cloudGradDark)" opacity={0.7} />
      <Cloud x={340} y={215} s={1.5} opacity={0.75} className="cloud-drift" />
      <Cloud x={265} y={250} s={1.1} fill="url(#cloudGradDark)" opacity={0.7} />
    </g>
  );
}

export function MidClouds() {
  return (
    <g>
      <Cloud x={40} y={420} s={1.6} opacity={0.85} />
      <Cloud x={150} y={428} s={1.4} fill="url(#cloudGradDark)" opacity={0.9} className="cloud-drift slow" />
      <Cloud x={250} y={418} s={1.5} opacity={0.8} className="cloud-drift" />
      <Cloud x={345} y={425} s={1.4} opacity={0.85} />
    </g>
  );
}
