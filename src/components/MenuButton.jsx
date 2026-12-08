/** Round gold-rimmed menu button (Levels / Settings) beside the PLAY button, in the same gold + purple style. */
export default function MenuButton({ kind, icon, label, onClick, className = '' }) {
  const id = `mb-${kind}`;
  return (
    <button type="button" className={`menu-btn ${className}`} aria-label={label} onClick={onClick}>
      <span className="menu-glow" aria-hidden="true" />
      <svg viewBox="0 0 100 100" className="menu-svg" aria-hidden="true">
        <defs>
          <linearGradient id={`${id}-gold`} x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor="#fff0a8" />
            <stop offset="0.35" stopColor="#ffc63d" />
            <stop offset="0.7" stopColor="#f08d12" />
            <stop offset="1" stopColor="#b85a06" />
          </linearGradient>
          <radialGradient id={`${id}-purple`} cx="0.5" cy="0.3" r="0.75">
            <stop offset="0" stopColor="#b56cff" />
            <stop offset="0.55" stopColor="#7a2fe0" />
            <stop offset="1" stopColor="#3a1080" />
          </radialGradient>
          <linearGradient id={`${id}-gloss`} x1="0" y1="0" x2="0" y2="1">
            <stop offset="0" stopColor="#fff" stopOpacity="0.5" />
            <stop offset="1" stopColor="#fff" stopOpacity="0" />
          </linearGradient>
        </defs>
        <circle cx="50" cy="52.5" r="46" fill="#3a1250" opacity="0.75" />
        <circle cx="50" cy="50" r="46" fill={`url(#${id}-gold)`} stroke="#6b2a06" strokeWidth="1.5" />
        <circle cx="50" cy="50" r="38" fill="#8a3a06" />
        <circle cx="50" cy="50" r="36" fill={`url(#${id}-purple)`} />
        <path d="M20 44 A31 31 0 0 1 80 44 Q50 54 20 44 Z" fill={`url(#${id}-gloss)`} />
        <image href={icon} x="21" y="21" width="58" height="58" />
        <circle cx="50" cy="7" r="1.8" fill="#fff6c4" />
      </svg>
      <span className="menu-label">{label}</span>
    </button>
  );
}
