// Shared game UI kit: outlined text, icon / gem buttons, popups. Laid out in 1080x1920 frame units
// (1 unit = var(--u)), so anything inside a `.game` container scales with the stage.
import { play } from './sound.js';

export const IMG = (n) => `/game/${n}.webp`;
export const U = (n) => `calc(${n} * var(--u))`;
/** Absolute box in 1080x1920 frame units (top-left origin). */
export const box = (left, top, w, h) => ({ left: U(left), top: U(top), width: U(w), height: U(h) });

/** Outlined, gradient-filled game text (outline drawn by a pseudo-element behind the fill). */
export function Txt({ children, className = '', style }) {
  return <span className={`txt ${className}`} data-text={children} style={style}>{children}</span>;
}

export function IconButton({ icon, onClick, style, label, className = '' }) {
  return (
    <button type="button" className={`icon-btn ${className}`} style={style} aria-label={label} onClick={() => { play('button'); onClick(); }}>
      <img src={IMG('roundbutton')} alt="" draggable={false} />
      <img className="icon" src={IMG(icon)} alt="" draggable={false} />
    </button>
  );
}

export function GemButton({ gem = 'gemGreen', label, onClick, style, size = 'md', breathe }) {
  return (
    <button type="button" className={`gem-btn gem-${gem} ${size} ${breathe ? 'breathe' : ''}`} style={style} onClick={() => { play('button'); onClick(); }}>
      <Txt className="gold">{label}</Txt>
    </button>
  );
}

/** Modal window: dimmed backdrop, stone panel, ribbon title, optional close (X) button. */
export function Popup({ title, width = 820, height = 900, children, onClose, className = '' }) {
  return (
    <div className={`popup-layer ${className}`} role="dialog" aria-label={title}>
      <div className="popup-dim" onClick={onClose} />
      <div className="popup-panel" style={{ width: U(width), height: U(height) }}>
        <div className="popup-ribbon" style={{ width: U(Math.min(width + 80, 900)) }}>
          <Txt className="gold">{title}</Txt>
        </div>
        {onClose && <IconButton icon="iconClose" label="Close" className="popup-close" onClick={onClose} />}
        <div className="popup-body">{children}</div>
      </div>
    </div>
  );
}

export function ToggleRow({ label, on, iconOn, iconOff, onToggle }) {
  return (
    <div className="toggle-row">
      <Txt className="cream">{label}</Txt>
      <IconButton icon={on ? iconOn : iconOff} onClick={onToggle} label={label} style={{ position: 'relative', width: U(130), height: U(130) }} />
    </div>
  );
}
