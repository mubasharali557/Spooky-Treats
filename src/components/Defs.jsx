/** Shared gradients and filters for the whole scene (referenced by id). */
export default function Defs() {
  return (
    <defs>
      {/* Sky */}
      <linearGradient id="skyGrad" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#221a52" />
        <stop offset="0.18" stopColor="#33287a" />
        <stop offset="0.38" stopColor="#3a2d82" />
        <stop offset="0.55" stopColor="#2c2263" />
        <stop offset="0.68" stopColor="#3b3887" />
        <stop offset="0.8" stopColor="#2a2058" />
        <stop offset="1" stopColor="#140c26" />
      </linearGradient>
      <radialGradient id="skyGlow" cx="0.5" cy="0.14" r="0.55">
        <stop offset="0" stopColor="#8f7fe0" stopOpacity="0.55" />
        <stop offset="0.5" stopColor="#5a48b0" stopOpacity="0.18" />
        <stop offset="1" stopColor="#5a48b0" stopOpacity="0" />
      </radialGradient>

      {/* Moon */}
      <radialGradient id="moonGrad" cx="0.42" cy="0.38" r="0.65">
        <stop offset="0" stopColor="#ffffff" />
        <stop offset="0.45" stopColor="#f1ecff" />
        <stop offset="0.8" stopColor="#d6cbf6" />
        <stop offset="1" stopColor="#b6a5ea" />
      </radialGradient>
      <radialGradient id="moonHalo" cx="0.5" cy="0.5" r="0.5">
        <stop offset="0.45" stopColor="#d9cfff" stopOpacity="0.55" />
        <stop offset="0.7" stopColor="#9d8be8" stopOpacity="0.2" />
        <stop offset="1" stopColor="#7a66d6" stopOpacity="0" />
      </radialGradient>

      {/* Castle */}
      <linearGradient id="castleGrad" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#2b1f4d" />
        <stop offset="1" stopColor="#170f2e" />
      </linearGradient>
      <radialGradient id="windowGlow" cx="0.5" cy="0.5" r="0.5">
        <stop offset="0" stopColor="#ffd36b" stopOpacity="0.9" />
        <stop offset="1" stopColor="#ff8a1e" stopOpacity="0" />
      </radialGradient>

      {/* Clouds */}
      <linearGradient id="cloudGrad" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#6c62c4" />
        <stop offset="1" stopColor="#3a2f7c" />
      </linearGradient>
      <linearGradient id="cloudGradDark" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#4b3f99" />
        <stop offset="1" stopColor="#2a2060" />
      </linearGradient>
      <linearGradient id="fogGrad" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#7d7ad0" stopOpacity="0" />
        <stop offset="0.5" stopColor="#7d7ad0" stopOpacity="0.55" />
        <stop offset="1" stopColor="#4a4596" stopOpacity="0" />
      </linearGradient>

      {/* Ground */}
      <linearGradient id="hillGrad" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#3d3780" />
        <stop offset="1" stopColor="#272055" />
      </linearGradient>
      <linearGradient id="groundGrad" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#2e2560" />
        <stop offset="0.5" stopColor="#1e1640" />
        <stop offset="1" stopColor="#0f0920" />
      </linearGradient>

      {/* Pumpkins */}
      <radialGradient id="pumpkinBody" cx="0.42" cy="0.35" r="0.75">
        <stop offset="0" stopColor="#ffb547" />
        <stop offset="0.45" stopColor="#ff8a1a" />
        <stop offset="0.85" stopColor="#d65a06" />
        <stop offset="1" stopColor="#9c3a04" />
      </radialGradient>
      <radialGradient id="pumpkinLobeOuter" cx="0.5" cy="0.4" r="0.7">
        <stop offset="0" stopColor="#f47a12" />
        <stop offset="0.8" stopColor="#c04c05" />
        <stop offset="1" stopColor="#7e2e03" />
      </radialGradient>
      <radialGradient id="faceFire" cx="0.5" cy="0.35" r="0.8">
        <stop offset="0" stopColor="#fffbe0" />
        <stop offset="0.35" stopColor="#ffe36a" />
        <stop offset="0.75" stopColor="#ffab1f" />
        <stop offset="1" stopColor="#ff7300" />
      </radialGradient>
      <radialGradient id="pumpkinHalo" cx="0.5" cy="0.5" r="0.5">
        <stop offset="0" stopColor="#ff9d2e" stopOpacity="0.55" />
        <stop offset="0.55" stopColor="#ff7a1a" stopOpacity="0.18" />
        <stop offset="1" stopColor="#ff6a00" stopOpacity="0" />
      </radialGradient>
      <linearGradient id="stemGrad" x1="0" y1="0" x2="1" y2="0">
        <stop offset="0" stopColor="#3f5e16" />
        <stop offset="0.5" stopColor="#7aa332" />
        <stop offset="1" stopColor="#3a5512" />
      </linearGradient>

      {/* Title */}
      <linearGradient id="titleFill" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#fff3a6" />
        <stop offset="0.3" stopColor="#ffc93d" />
        <stop offset="0.65" stopColor="#ff9416" />
        <stop offset="1" stopColor="#f0560a" />
      </linearGradient>
      <linearGradient id="dripFill" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#ff8a12" />
        <stop offset="1" stopColor="#e24f06" />
      </linearGradient>

      {/* Skull / candy */}
      <radialGradient id="skullGrad" cx="0.4" cy="0.35" r="0.7">
        <stop offset="0" stopColor="#ffffff" />
        <stop offset="0.6" stopColor="#e4dcf2" />
        <stop offset="1" stopColor="#a497c2" />
      </radialGradient>
      <radialGradient id="candyShine" cx="0.35" cy="0.3" r="0.6">
        <stop offset="0" stopColor="#ffffff" stopOpacity="0.85" />
        <stop offset="1" stopColor="#ffffff" stopOpacity="0" />
      </radialGradient>


      {/* Bats */}
      <linearGradient id="batWing" x1="0" y1="0" x2="1" y2="0">
        <stop offset="0" stopColor="#2c1c50" />
        <stop offset="0.6" stopColor="#1b1034" />
        <stop offset="1" stopColor="#120a24" />
      </linearGradient>
      <radialGradient id="batBody" cx="0.4" cy="0.3" r="0.8">
        <stop offset="0" stopColor="#3a2862" />
        <stop offset="1" stopColor="#140b26" />
      </radialGradient>

      {/* Lighting */}
      <radialGradient id="rayGrad" gradientUnits="userSpaceOnUse" cx="178" cy="90" r="430">
        <stop offset="0.15" stopColor="#e9e2ff" stopOpacity="0.5" />
        <stop offset="0.55" stopColor="#b9a8ff" stopOpacity="0.12" />
        <stop offset="1" stopColor="#b9a8ff" stopOpacity="0" />
      </radialGradient>
      <radialGradient id="lightPool" cx="0.5" cy="0.5" r="0.5">
        <stop offset="0" stopColor="#ffb04a" stopOpacity="0.55" />
        <stop offset="0.45" stopColor="#ff8a1a" stopOpacity="0.2" />
        <stop offset="1" stopColor="#ff6a00" stopOpacity="0" />
      </radialGradient>
      <radialGradient id="titleBacklight" cx="0.5" cy="0.5" r="0.5">
        <stop offset="0" stopColor="#ff9d3a" stopOpacity="0.28" />
        <stop offset="0.5" stopColor="#c15cff" stopOpacity="0.12" />
        <stop offset="1" stopColor="#7a4dff" stopOpacity="0" />
      </radialGradient>
      <linearGradient id="shineGrad" x1="0" y1="0" x2="1" y2="0">
        <stop offset="0" stopColor="#fff" stopOpacity="0" />
        <stop offset="0.5" stopColor="#fff" stopOpacity="0.75" />
        <stop offset="1" stopColor="#fff" stopOpacity="0" />
      </linearGradient>
      <linearGradient id="ambientTop" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stopColor="#b8a6ff" stopOpacity="0.12" />
        <stop offset="0.4" stopColor="#b8a6ff" stopOpacity="0" />
        <stop offset="0.75" stopColor="#ff8a2a" stopOpacity="0" />
        <stop offset="1" stopColor="#ff8a2a" stopOpacity="0.1" />
      </linearGradient>
      <filter id="rimLight" x="-10%" y="-15%" width="120%" height="130%">
        <feMorphology in="SourceAlpha" operator="dilate" radius="0.9" result="d" />
        <feGaussianBlur in="d" stdDeviation="1.1" result="b" />
        <feFlood floodColor="#d6caff" floodOpacity="0.85" />
        <feComposite in2="b" operator="in" result="glow" />
        <feMerge>
          <feMergeNode in="glow" />
          <feMergeNode in="SourceGraphic" />
        </feMerge>
      </filter>

      {/* Vignette */}
      <radialGradient id="vignette" cx="0.5" cy="0.45" r="0.75">
        <stop offset="0.6" stopColor="#000" stopOpacity="0" />
        <stop offset="1" stopColor="#05020d" stopOpacity="0.65" />
      </radialGradient>

      <filter id="softBlur" x="-20%" y="-20%" width="140%" height="140%">
        <feGaussianBlur stdDeviation="3" />
      </filter>
      <filter id="heavyBlur" x="-50%" y="-50%" width="200%" height="200%">
        <feGaussianBlur stdDeviation="8" />
      </filter>
      <filter id="glow" x="-50%" y="-50%" width="200%" height="200%">
        <feGaussianBlur stdDeviation="2.2" result="b" />
        <feMerge>
          <feMergeNode in="b" />
          <feMergeNode in="SourceGraphic" />
        </feMerge>
      </filter>
      <filter id="titleShadow" x="-10%" y="-10%" width="120%" height="140%">
        <feDropShadow dx="0" dy="4" stdDeviation="3" floodColor="#12062a" floodOpacity="0.8" />
      </filter>
    </defs>
  );
}
