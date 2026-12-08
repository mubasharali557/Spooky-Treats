// Settings panel (main menu and in-game): music / sound on-off + volume, vibration, graphics quality.
// Every change is applied immediately and saved with the rest of the progress.
import { applySettings, play, setMusic, unlockAudio, vibrate } from './sound.js';
import { U, Txt, GemButton, Popup } from './ui.jsx';

function Switch({ label, on, onToggle }) {
  return (
    <button type="button" role="switch" aria-checked={on} aria-label={label} className={`switch ${on ? 'on' : ''}`}
      onClick={() => { play('button'); onToggle(!on); }}>
      <span className="switch-text">{on ? 'ON' : 'OFF'}</span>
      <span className="switch-knob" />
    </button>
  );
}

function Slider({ label, value, disabled, onChange, onCommit }) {
  const pct = Math.round(value * 100);
  return (
    <div className={`slider-row ${disabled ? 'disabled' : ''}`}>
      <input type="range" min="0" max="100" step="5" value={pct} aria-label={label} disabled={disabled}
        style={{ '--pct': `${pct}%` }}
        onChange={(e) => onChange(Number(e.target.value) / 100)}
        onPointerUp={onCommit} onKeyUp={onCommit} />
      <Txt className="cream val">{`${pct}%`}</Txt>
    </div>
  );
}

function Row({ label, children }) {
  return (
    <div className="set-row">
      <Txt className="cream">{label}</Txt>
      {children}
    </div>
  );
}

/** `update(fn)` mutates a copy of the progress and saves it; `onClose` closes the panel. */
export default function Settings({ progress, update, onClose }) {
  const change = (fn) => {
    const p = update(fn);
    applySettings(p);
    return p;
  };
  const toggleMusic = (on) => {
    const p = change((d) => { d.music = on; });
    if (on) unlockAudio(p.sound, true); else setMusic(false);
  };

  return (
    <Popup title="Settings" width={880} height={1200} onClose={onClose} className="settings">
      <div className="settings-list">
        <Row label="Music"><Switch label="Music" on={progress.music} onToggle={toggleMusic} /></Row>
        <Slider label="Music volume" value={progress.musicVolume} disabled={!progress.music}
          onChange={(v) => change((d) => { d.musicVolume = v; })} />
        <Row label="Sound FX"><Switch label="Sound effects" on={progress.sound} onToggle={(on) => change((d) => { d.sound = on; })} /></Row>
        <Slider label="Sound effects volume" value={progress.sfxVolume} disabled={!progress.sound}
          onChange={(v) => change((d) => { d.sfxVolume = v; })} onCommit={() => play('pop')} />
        <Row label="Vibration">
          <Switch label="Vibration" on={progress.vibration} onToggle={(on) => { change((d) => { d.vibration = on; }); if (on) vibrate(40); }} />
        </Row>
        <Row label="Graphics">
          <div className="segmented" role="radiogroup" aria-label="Graphics quality">
            {['low', 'high'].map((q) => (
              <button key={q} type="button" role="radio" aria-checked={progress.quality === q}
                className={progress.quality === q ? 'sel' : ''} onClick={() => { play('button'); change((d) => { d.quality = q; }); }}>
                {q === 'low' ? 'LOW' : 'HIGH'}
              </button>
            ))}
          </div>
        </Row>
        <Txt className="cream hint" style={{ fontSize: U(34) }}>{progress.quality === 'low' ? 'Fewer effects: smoother on older phones' : 'Full effects and animations'}</Txt>
      </div>
      <GemButton label="CLOSE" gem="gemGreen" size="lg" onClick={onClose} />
    </Popup>
  );
}
