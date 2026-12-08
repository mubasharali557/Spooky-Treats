/** Thorny bramble branches framing the bottom corners. */
const Branch = ({ d, w }) => <path d={d} strokeWidth={w} />;
const thorn = (x, y, a) => (
  <path key={`${x}-${y}`} d="M-1.6 0 L0 -5.5 L1.6 0 Z" transform={`translate(${x} ${y}) rotate(${a})`} />
);

export default function Thorns() {
  return (
    <g fill="#0b0517">
      <g fill="none" stroke="#0b0517" strokeLinecap="round">
        <Branch d="M-6 612 C20 596 52 606 80 626 C92 634 102 640 114 646" w={4.5} />
        <Branch d="M-6 638 C16 622 36 622 58 642" w={3.5} />
        <Branch d="M30 604 C34 592 44 588 52 580" w={2} />
        <Branch d="M366 596 C340 606 320 622 298 646" w={4.5} />
        <Branch d="M366 624 C350 628 336 638 330 646" w={3} />
        <Branch d="M330 618 C326 606 332 598 328 588" w={2} />
      </g>
      {[thorn(14, 602, -40), thorn(40, 600, 10), thorn(62, 612, 60), thorn(88, 630, 20), thorn(100, 638, 130),
        thorn(22, 627, -30), thorn(44, 628, 70), thorn(348, 602, -20), thorn(326, 616, 40), thorn(310, 630, -60),
        thorn(352, 627, -10), thorn(42, 589, -60), thorn(329, 600, 90)]}
    </g>
  );
}
