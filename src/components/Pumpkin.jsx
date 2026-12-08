/**
 * Glowing jack-o'-lantern. Drawn in a unit box ~104 wide (x -52..52, y -58..46),
 * then placed with x / y / size / rotate.
 * - `intro` delays its pop-in on load
 * - `onPoke` makes it interactive (hover wobble + brighter flame, click callback)
 */
export default function Pumpkin({ x, y, size = 1, rotate = 0, halo = true, shadow = true, delay = 0, intro, onPoke }) {
  const interactive = Boolean(onPoke);
  return (
    <g transform={`translate(${x} ${y}) rotate(${rotate}) scale(${size})`}>
      <g className={intro != null ? 'pop-in' : undefined} style={intro != null ? { animationDelay: `${intro}s` } : undefined}>
        {halo && (
          <ellipse className="pumpkin-halo" cx="0" cy="4" rx="82" ry="70" fill="url(#pumpkinHalo)"
            style={{ animationDelay: `${-delay}s` }} />
        )}
        {shadow && <ellipse cx="0" cy="44" rx="48" ry="8" fill="#08040f" opacity="0.6" />}

        <g className={interactive ? 'pumpkin-hit' : undefined}
          onClick={interactive ? () => onPoke(x, y, size) : undefined}>
          <g className="pumpkin-wobble">
            {/* body lobes */}
            <g stroke="#7a2c04" strokeWidth="1.3">
              <ellipse cx="-29" cy="5" rx="23" ry="37" fill="url(#pumpkinLobeOuter)" />
              <ellipse cx="29" cy="5" rx="23" ry="37" fill="url(#pumpkinLobeOuter)" />
              <ellipse cx="-14" cy="3" rx="24" ry="41" fill="url(#pumpkinBody)" />
              <ellipse cx="14" cy="3" rx="24" ry="41" fill="url(#pumpkinBody)" />
              <ellipse cx="0" cy="2" rx="19" ry="42" fill="url(#pumpkinBody)" />
            </g>
            {/* moon rim light + specular highlights */}
            <path d="M-46 -12 C-40 -32 -22 -40 -6 -39" fill="none" stroke="#e8dcff" strokeWidth="1.6"
              strokeLinecap="round" opacity="0.35" />
            <ellipse cx="-17" cy="-20" rx="5" ry="12" fill="#fff2c8" opacity="0.35" transform="rotate(18 -17 -20)" />
            <ellipse cx="3" cy="-27" rx="3" ry="7" fill="#fff2c8" opacity="0.3" />
            {/* inner light bleeding through the skin */}
            <ellipse className="pumpkin-inner" cx="0" cy="12" rx="40" ry="26" fill="url(#pumpkinHalo)" />

            {/* stem + vine */}
            <path d="M-6 -36 C-7 -45 -4 -54 3 -59 L10 -55 C5 -50 4 -44 6 -36 Z"
              fill="url(#stemGrad)" stroke="#2c420c" strokeWidth="1.2" />
            <path d="M6 -42 C16 -50 25 -43 19 -37 C15 -34 13 -38 16 -40" fill="none"
              stroke="#6f9a2b" strokeWidth="2" strokeLinecap="round" />

            {/* glowing face */}
            <g className="pumpkin-face" style={{ animationDelay: `${-delay}s` }}>
              <g filter="url(#glow)" fill="url(#faceFire)" stroke="#8c3304" strokeWidth="1">
                <path d="M-33 -3 L-10 -5 L-18 -24 Z" />
                <path d="M33 -3 L10 -5 L18 -24 Z" />
                <path d="M-5 7 L5 7 L0 -1 Z" />
                <path d="M-38 10 Q-19 19 0 16 Q19 19 38 10 Q31 36 0 39 Q-31 36 -38 10 Z" />
              </g>
              <g fill="#f07a12" stroke="#8c3304" strokeWidth="0.8">
                <path d="M-17 17 L-7 16.5 L-8 25 L-16 25 Z" />
                <path d="M7 16.5 L17 17 L16 25 L8 25 Z" />
                <path d="M-5 38.6 L5 38.6 L4 30 L-4 30 Z" />
              </g>
            </g>
          </g>
        </g>
      </g>
    </g>
  );
}
