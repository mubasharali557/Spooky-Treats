// Level selection: a scrollable 5-column grid of all 50 levels over the gameplay scenery.
// Completed levels show their stars, the next level to beat glows, locked levels shake when tapped.
import { useEffect, useRef, useState } from 'react';
import { LEVEL_COUNT } from './engine.js';
import { play } from './sound.js';
import { IMG, box, Txt, IconButton } from './ui.jsx';
import './game.css';

const SECTIONS = [
  { name: 'EASY', from: 1, to: 10, cls: 'green' },
  { name: 'MEDIUM', from: 11, to: 25, cls: 'gold' },
  { name: 'HARD', from: 26, to: 40, cls: 'label' },
  { name: 'NIGHTMARE', from: 41, to: 50, cls: 'red' },
];

function LevelTile({ n, state, stars, current, onPick, onLocked, delay, tileRef }) {
  const [shake, setShake] = useState(0);
  const locked = state === 'locked';
  const click = () => {
    if (locked) {
      setShake(1);
      onLocked(n);
    } else onPick(n);
  };
  return (
    <button type="button" ref={tileRef} className={`lvl ${state} ${current ? 'current' : ''} ${shake ? 'shake' : ''}`}
      style={{ animationDelay: `${delay}ms` }} onClick={click} onAnimationEnd={(e) => e.animationName === 'lvl-shake' && setShake(0)}
      aria-label={locked ? `Level ${n}, locked` : `Level ${n}${stars ? `, ${stars} star${stars > 1 ? 's' : ''}` : ''}`}>
      {current && <span className="lvl-glow" />}
      <img className="lvl-node" src={IMG(locked ? 'nodeLocked' : stars > 0 ? 'nodeDone' : 'nodeOpen')} alt="" draggable={false} />
      {locked ? <img className="lvl-lock" src={IMG('iconLock')} alt="" draggable={false} />
        : <Txt className="white lvl-num">{n}</Txt>}
      {stars > 0 && (
        <span className="lvl-stars">
          {[0, 1, 2].map((i) => <img key={i} className={`s${i}`} src={IMG(i < stars ? 'starOn' : 'starOff')} alt="" draggable={false} />)}
        </span>
      )}
      {current && <img className="lvl-marker" src={IMG('treat0')} alt="" draggable={false} />}
    </button>
  );
}

export default function LevelSelect({ progress, onPick, onBack, lowFx }) {
  const unlocked = Math.min(Math.max(1, progress.unlocked), LEVEL_COUNT);
  const totalStars = progress.stars.slice(1, LEVEL_COUNT + 1).reduce((a, b) => a + b, 0);
  const cleared = progress.stars.slice(1, LEVEL_COUNT + 1).filter((s) => s > 0).length;
  const currentRef = useRef(null);
  const scrollRef = useRef(null);
  const [toast, setToast] = useState(null);
  const toastTimer = useRef(0);
  const picked = useRef(false);

  useEffect(() => {
    const el = currentRef.current, sc = scrollRef.current;
    if (el && sc) sc.scrollTop = el.offsetTop - sc.clientHeight / 2 + el.offsetHeight / 2;
    return () => clearTimeout(toastTimer.current);
  }, []);

  const pick = (n) => {
    if (picked.current) return; // one tap starts one level
    picked.current = true;
    play('button');
    onPick(n);
  };
  const locked = (n) => {
    play('invalid');
    clearTimeout(toastTimer.current);
    setToast({ id: Date.now(), text: `Beat level ${n - 1} to unlock level ${n}` });
    toastTimer.current = setTimeout(() => setToast(null), 1800);
  };

  let tileIndex = 0;
  return (
    <div className={`game level-select ${lowFx ? 'fx-low' : ''}`}>
      <img className="game-bg-sky" src={IMG('sky')} alt="" />
      <img className="game-bg" src={IMG('scene')} alt="" />
      <div className="ls-shade" />

      <div className="ls-scroll" ref={scrollRef}>
        {SECTIONS.map((s) => (
          <section key={s.name} className="ls-section">
            <div className="ls-head"><span className="ls-line" /><Txt className={s.cls}>{s.name}</Txt><Txt className="cream ls-range">{`${s.from}-${s.to}`}</Txt><span className="ls-line" /></div>
            <div className="ls-grid">
              {Array.from({ length: s.to - s.from + 1 }, (_, k) => {
                const n = s.from + k;
                const stars = progress.stars[n] || 0;
                const state = n > unlocked ? 'locked' : stars > 0 ? 'done' : 'open';
                const current = n === unlocked && !(n === LEVEL_COUNT && stars > 0);
                return (
                  <LevelTile key={n} n={n} state={state} stars={stars} current={current} onPick={pick} onLocked={locked}
                    delay={Math.min(tileIndex++, 24) * 18} tileRef={current ? currentRef : undefined} />
                );
              })}
            </div>
          </section>
        ))}
      </div>

      {/* header */}
      <div className="ls-header">
        <img src={IMG('hudPlank')} alt="" className="hud-plank" style={box(10, -4, 1060, 220)} />
        <IconButton icon="iconBack" label="Back" onClick={onBack} style={box(52, 46, 130, 130)} />
        <div className="abs center-col" style={box(220, 28, 520, 170)}>
          <Txt className="label ls-title">LEVELS</Txt>
          <div className="ls-progress" aria-label={`${cleared} of ${LEVEL_COUNT} levels cleared`}>
            <span className="ls-bar"><span className="ls-bar-fill" style={{ width: `${(cleared / LEVEL_COUNT) * 100}%` }} /></span>
            <Txt className="cream ls-count">{`${cleared}/${LEVEL_COUNT}`}</Txt>
          </div>
        </div>
        <div className="abs ls-stars-total" style={box(760, 56, 280, 110)} aria-label={`${totalStars} stars`}>
          <img src={IMG('starOn')} alt="" />
          <Txt className="number">{`${totalStars}`}</Txt>
        </div>
      </div>

      {toast && <div className="ls-toast" key={toast.id}><img src={IMG('iconLock')} alt="" /><Txt className="cream">{toast.text}</Txt></div>}
    </div>
  );
}
