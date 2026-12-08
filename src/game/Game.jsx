import { useCallback, useEffect, useRef, useState } from 'react';
import BoardView, { TREAT_COLORS } from './BoardView.jsx';
import { Session, baseSeed, POTION_MOVES, LEVEL_COUNT, recordWin } from './engine.js';
import { LEVELS } from './data/levels.js';
import { play, setSound, setMusic } from './sound.js';
import { IMG, U, box, Txt, IconButton, GemButton, Popup, ToggleRow } from './ui.jsx';
import Settings from './Settings.jsx';
import './game.css';

const fmt = (n) => n.toLocaleString('en-US');
const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

const BOOSTER_KINDS = ['potion', 'broom', 'pumpkinBomb', 'ghostHand'];
const BOOSTER_NAMES = ['Potion', 'Broom', 'Pumpkin Bomb', 'Ghost Hand'];
const BOOSTER_HELP = ['', 'Tap a row to sweep it clean', 'Tap a treat to blast a 3x3 area', 'Tap any treat to snatch it'];
const BOOSTER_X = [146, 345, 540, 736];
/** Glowing eyes beside the board and among the graves, and bats in the sky (frame units), as in the reference. */
const PEEPERS = [[42, 1140], [57, 1275], [1032, 852], [1023, 1329], [397, 1645], [889, 1645]];
const BATS = [[250, 90, 16, false], [330, 64, 21, true], [190, 54, 25, false], [420, 72, 18, true], [600, 50, 23, false]];
/** Milestone markers on the target bar (candy corn, then skull + pumpkin), as in the reference. */
const MARKER_A = 0.3, MARKER_B = 0.75;

function StarsAndScore({ stars, score }) {
  const [shown, setShown] = useState(0);
  useEffect(() => {
    const timers = [];
    for (let i = 0; i < stars; i++) timers.push(setTimeout(() => play('star', 1 + i * 0.12), 450 + i * 300));
    const start = performance.now() + 450 + stars * 300;
    let raf;
    const tick = (now) => {
      const k = Math.min(1, Math.max(0, (now - start) / 900));
      setShown(Math.round(score * (1 - Math.pow(1 - k, 3))));
      if (k > 0 && k < 1 && Math.random() < 0.5) play('tick', 1 + k * 0.5);
      if (k < 1) raf = requestAnimationFrame(tick);
    };
    raf = requestAnimationFrame(tick);
    return () => { timers.forEach(clearTimeout); cancelAnimationFrame(raf); };
  }, [stars, score]);
  return (
    <>
      <div className="stars-row">
        {[0, 1, 2].map((i) => (
          <div key={i} className={`star-slot s${i}`}>
            <img src={IMG('starOff')} alt="" />
            {i < stars && <img className="star-on" src={IMG('starOn')} alt="" style={{ animationDelay: `${450 + i * 300}ms` }} />}
          </div>
        ))}
      </div>
      <Txt className="cream small">Score</Txt>
      <Txt className="gold score-big">{fmt(shown)}</Txt>
    </>
  );
}

export default function Game({ startLevel, progress, onProgress, onHome, onLevels = onHome, lowFx = false }) {
  const [levelNo, setLevelNo] = useState(startLevel);
  const [session, setSession] = useState(() => new Session(LEVELS[startLevel - 1], baseSeed(startLevel) + Math.floor(Math.random() * 100000)));
  const [score, setScore] = useState(0);
  const [moves, setMoves] = useState(session.movesLeft);
  const [collected, setCollected] = useState(session.objectives.map(() => 0));
  const [booster, setBooster] = useState(-1);
  const [help, setHelp] = useState('');
  const [popup, setPopup] = useState(null);
  const [ended, setEnded] = useState(false);
  const [intro, setIntro] = useState(true);
  const [punch, setPunch] = useState(0);
  const board = useRef(null);
  const helpTimer = useRef(null);
  const prog = useRef(progress);
  prog.current = progress;
  const level = session.level;

  // Dev-only hook used by the automated browser test (scripts/play-test.mjs). Not present in production builds.
  useEffect(() => {
    if (!import.meta.env.DEV) return;
    const inputEnabled = !intro && !popup && !ended;
    window.__spooky = {
      session, popup, inputEnabled,
      get busy() { return board.current ? board.current.isBusy() : true; },
      get ready() { return inputEnabled && !!board.current && !board.current.isBusy() && session.state === 'playing'; },
    };
  });

  const showHelp = useCallback((text, ms) => {
    setHelp(text);
    clearTimeout(helpTimer.current);
    if (ms) helpTimer.current = setTimeout(() => setHelp((h) => (h === text ? '' : h)), ms);
  }, []);

  const beginLevel = useCallback((n) => {
    const s = new Session(LEVELS[n - 1], baseSeed(n) + Math.floor(Math.random() * 100000));
    setLevelNo(n);
    setSession(s);
    setScore(0);
    setMoves(s.movesLeft);
    setCollected(s.objectives.map(() => 0));
    setBooster(-1);
    setPopup(null);
    setEnded(false);
    setIntro(true);
  }, []);

  // Level intro: banner + goal text, input unlocked after the treats have dropped in.
  useEffect(() => {
    const goal = `Score ${fmt(session.level.target)}${session.objectives.length ? ' + collect the treats' : ''} in ${session.level.moves} moves`;
    const t1 = setTimeout(() => { board.current && board.current.banner('Level ' + session.level.number, 0); showHelp(goal, 2600); }, 250);
    const t2 = setTimeout(() => setIntro(false), 1300);
    return () => { clearTimeout(t1); clearTimeout(t2); };
  }, [session, showHelp]);

  const updateProgress = (fn) => {
    const p = JSON.parse(JSON.stringify(prog.current));
    fn(p);
    onProgress(p);
    return p;
  };

  // ---- board events
  const onStep = (step) => {
    setScore((s) => s + step.score);
    setPunch((p) => p + 1);
    setCollected((c) => {
      const next = c.slice();
      session.objectives.forEach((o, i) => {
        const n = step.cleared.filter((cl) => cl.p.c === o.color).length;
        next[i] = Math.min(o.required, next[i] + n);
      });
      next.forEach((v, i) => { if (v >= session.objectives[i].required && c[i] < session.objectives[i].required) play('star', 1.3); });
      return next;
    });
  };

  const onMoveEnd = () => {
    setScore(session.state === 'won' ? session.score - session.leftoverBonus : session.score);
    setMoves(session.movesLeft);
    setCollected(session.objectives.map((o) => Math.min(o.required, o.collected)));
    if (session.state === 'won') winFlow();
    else if (session.state === 'lost') loseFlow();
  };

  const winFlow = async () => {
    const s = session;
    setEnded(true);
    setBooster(-1);
    await sleep(300);
    play('win');
    board.current && board.current.banner('Level Complete!', 1);
    board.current && board.current.confetti();
    await sleep(1300);
    let shownScore = s.score - s.leftoverBonus;
    const left = s.movesLeft;
    if (left > 0 && s.leftoverBonus > 0) {
      showHelp('Bonus for spare moves!', 0);
      const per = Math.floor(s.leftoverBonus / left);
      for (let i = left; i > 0; i--) {
        shownScore += i === 1 ? s.score - shownScore : per;
        setScore(shownScore);
        setMoves(i - 1);
        setPunch((p) => p + 1);
        play('tick', 1 + (left - i) * 0.05);
        await sleep(Math.min(140, Math.max(50, 1600 / left)));
      }
      setHelp('');
    }
    setScore(s.score);
    const stars = s.stars;
    let info;
    let reward = -1;
    updateProgress((p) => {
      info = recordWin(p, s.level.number, stars, s.score);
      if (info.firstClear || stars === 3) {
        reward = (s.level.number * 7 + stars) % 4;
        p.boosters[reward]++;
      }
    });
    await sleep(400);
    setPopup({ type: 'win', stars, score: s.score, newBest: info.newBest, reward });
  };

  const loseFlow = async () => {
    const s = session;
    setEnded(true);
    setBooster(-1);
    await sleep(500);
    play('lose');
    const reason = !s.targetReached ? `Only ${fmt(s.score)} of ${fmt(s.level.target)} points` : 'Some treats are still missing!';
    setPopup({ type: 'lose', reason });
  };

  const continueWithPotion = () => {
    if (prog.current.boosters[0] <= 0) return;
    updateProgress((p) => { p.boosters[0]--; });
    session.continueWith(POTION_MOVES);
    setMoves(session.movesLeft);
    setPopup(null);
    setEnded(false);
    play('booster', 1.1);
    board.current && board.current.banner(`+${POTION_MOVES} Moves!`, 2);
  };

  // ---- boosters
  const onBoosterClick = (i) => {
    if (ended || popup || session.state !== 'playing') return;
    if (booster === i) { setBooster(-1); setHelp(''); return; }
    setBooster(-1);
    if (prog.current.boosters[i] <= 0) {
      play('invalid');
      showHelp(`No ${BOOSTER_NAMES[i]}s left - win levels with 3 stars to earn more!`, 2500);
      return;
    }
    if (board.current && board.current.isBusy()) return;
    play('button');
    if (i === 0) {
      const r = session.useBooster('potion');
      if (!r.valid) return;
      updateProgress((p) => { p.boosters[0]--; });
      setMoves(session.movesLeft);
      play('booster', 1.1);
      board.current && board.current.banner(`+${POTION_MOVES} Moves!`, 2);
      return;
    }
    setBooster(i);
    showHelp(BOOSTER_HELP[i] + '  (tap the orb again to cancel)', 0);
  };

  const onBoosterApplied = (kind) => {
    const i = BOOSTER_KINDS.indexOf(kind);
    updateProgress((p) => { p.boosters[i] = Math.max(0, p.boosters[i] - 1); });
    setBooster(-1);
    setHelp('');
  };

  // ---- pause / settings / keyboard
  const openPause = () => { if (!popup && !ended) setPopup({ type: 'pause' }); };
  useEffect(() => {
    const onKey = (e) => {
      if (e.key !== 'Escape') return;
      if (booster >= 0) { setBooster(-1); setHelp(''); }
      else if (popup && popup.type === 'settings') setPopup({ type: 'pause' });
      else if (popup && popup.type === 'pause') setPopup(null);
      else openPause();
    };
    window.addEventListener('keydown', onKey);
    return () => window.removeEventListener('keydown', onKey);
  });

  const toggleSound = () => { const on = !prog.current.sound; setSound(on); updateProgress((p) => { p.sound = on; }); };
  const toggleMusic = () => { const on = !prog.current.music; setMusic(on); updateProgress((p) => { p.music = on; }); };

  const progressPct = Math.min(1, score / level.target);
  const lowMoves = session.state === 'playing' && moves <= 5;
  const nObj = session.objectives.length;
  const inputEnabled = !intro && !popup && !ended;

  return (
    <div className={`game ${lowFx ? 'fx-low' : ''}`}>
      <img className="game-bg-sky" src={IMG('sky')} alt="" />
      <img className="game-bg" src={IMG('scene')} alt="" />
      <div className="game-fog" />
      {PEEPERS.map(([x, y], i) => <img key={'e' + i} className="peeper" src={IMG('eyes')} alt="" style={{ ...box(x - 40, y - 20, 81, 40), animationDelay: `${-i * 1.7}s`, animationDuration: `${4 + (i % 3)}s` }} />)}
      {BATS.map(([y, size, secs, rev], i) => <span key={'b' + i} className={`bat ${rev ? 'rev' : ''}`} style={{ ...box(0, y, size, size * 0.56), animationDuration: `${secs}s`, animationDelay: `${-i * 3.1}s` }}><img src={IMG('bat0')} alt="" /></span>)}

      {/* ---------- HUD (positions follow the reference screen, frame units from the top-left) */}
      <img className="abs hud-plank" src={IMG('hudPlank')} alt="" style={box(10, -4, 1060, 220)} />
      <img className="abs" src={IMG('levelBadge')} alt="" style={box(76, 18, 220, 210)} />
      <div className="abs center-row" style={box(96, 32, 180, 50)}><Txt className="label" style={{ fontSize: U(40) }}>Level</Txt></div>
      <div className="abs center-row" style={box(130, 82, 140, 90)}><Txt className="number" style={{ fontSize: U(74) }}>{levelNo}</Txt></div>

      <div className="abs center-row" style={box(365, 32, 300, 60)}><Txt className="label" style={{ fontSize: U(46) }}>Target</Txt></div>
      <div className="bar-back" style={box(345, 92, 340, 58)} />
      <div className="bar-fill" style={box(355, 102, Math.max(34, 320 * Math.min(progressPct, MARKER_A)), 38)} />
      {progressPct > MARKER_A + 0.02 && (
        <div className="bar-fill orange" style={box(355 + 320 * MARKER_A - 19, 102, 320 * (progressPct - MARKER_A) + 19, 38)} />
      )}
      <span className="bar-shine" style={{ ...box(355 + Math.max(34, 320 * progressPct) - 40, 81, 80, 80), opacity: progressPct > 0.05 ? 1 : 0 }} />
      <img className={`abs bar-marker ${progressPct >= MARKER_A ? 'passed' : ''}`} src={IMG('treat1')} alt="" style={box(355 + 320 * MARKER_A - 23, 98, 46, 46)} />
      <img className={`abs bar-marker ${progressPct >= MARKER_B ? 'passed' : ''}`} src={IMG('treat5')} alt="" style={box(355 + 320 * MARKER_B - 20, 72, 40, 40)} />
      <img className="abs" src={IMG('treat0')} alt="" style={box(355 + 320 * MARKER_B - 16, 128, 32, 32)} />
      <div className="abs bar-target" style={box(520, 102, 150, 38)}><Txt className="white" style={{ fontSize: U(26) }}>{fmt(level.target)}</Txt></div>

      <div className="abs center-row" style={box(700, 32, 280, 60)}><Txt className="label" style={{ fontSize: U(46) }}>Score</Txt></div>
      <div className="score-pill" style={box(745, 96, 190, 56)} />
      <img className="abs score-pumpkin" src={IMG('treat0')} alt="" style={box(712, 84, 80, 80)} key={'p' + punch} />
      <div className="abs score-value" style={box(800, 96, 135, 56)}><Txt className="number" style={{ fontSize: U(48) }}>{fmt(score)}</Txt></div>
      <button type="button" className="gear-btn" style={box(948, 74, 88, 88)} aria-label="Pause and settings" onClick={() => { play('button'); openPause(); }}>
        <img src={IMG('gearButton')} alt="" draggable={false} />
      </button>

      {/* ---------- collection goals: slim pill under the score, clear of the moon and the house */}
      {nObj > 0 && (
        <div className="objectives" style={box(1056 - (40 + nObj * 150), 228, 40 + nObj * 150, 84)}>
          {session.objectives.map((o, i) => {
            const left = Math.max(0, o.required - collected[i]);
            return (
              <div className="goal" key={i}>
                <img src={IMG('treat' + o.color)} alt="" style={{ width: U(62), height: U(62) }} />
                {left > 0 ? <Txt className="white" style={{ fontSize: U(38) }}>{left}</Txt> : <img className="goal-check" src={IMG('iconCheck')} alt="done" />}
              </div>
            );
          })}
        </div>
      )}

      {/* ---------- board: 7x7 grid of 800 units inside the 880-unit stone frame */}
      <div className="board-holder" style={box(140, 522, 800, 800)}>
        <BoardView key={session.id} ref={board} session={session}
          inputEnabled={inputEnabled} boosterKind={booster > 0 ? BOOSTER_KINDS[booster] : null} hintDelay={levelNo <= 2 ? 2500 : 5000} lowFx={lowFx}
          onBoosterApplied={onBoosterApplied} onMoveStart={() => setMoves(session.movesLeft)} onStep={onStep} onMoveEnd={onMoveEnd} />
      </div>
      {help && <div className="help-text" style={box(40, 1388, 1000, 60)}><Txt className="cream" style={{ fontSize: U(40) }}>{help}</Txt></div>}

      {/* ---------- boosters + moves */}
      {BOOSTER_X.map((cx, i) => {
        const n = progress.boosters[i];
        return (
          <button type="button" key={i} className={`booster ${booster === i ? 'active' : ''} ${n > 0 ? '' : 'empty'}`} style={box(cx - 88, 1742, 176, 176)} onClick={() => onBoosterClick(i)} aria-label={BOOSTER_NAMES[i]}>
            <span className="booster-halo" />
            <img src={IMG('boosterOrb' + i)} alt="" draggable={false} />
            <img className="booster-icon" src={IMG('booster' + i)} alt="" draggable={false} />
            <span className="badge"><img src={IMG('badge')} alt="" /><Txt className="white">{n > 0 ? n : '+'}</Txt></span>
          </button>
        );
      })}
      <div className={`moves ${lowMoves ? 'low' : ''}`} style={box(830, 1712, 220, 220)} aria-label={`${moves} moves left`}>
        <span className="moves-glow" />
        <img src={IMG('treat0')} alt="" draggable={false} />
        <span className="moves-badge" key={'m' + moves}><img src={IMG('badge')} alt="" /><Txt className="white">{moves}</Txt></span>
      </div>

      {/* ---------- popups */}
      {popup && popup.type === 'pause' && (
        <Popup title="Paused" height={900}>
          <Txt className="cream sub">{`Level ${levelNo}`}</Txt>
          <ToggleRow label="Sound" on={progress.sound} iconOn="iconSoundOn" iconOff="iconSoundOff" onToggle={toggleSound} />
          <ToggleRow label="Music" on={progress.music} iconOn="iconMusicOn" iconOff="iconMusicOff" onToggle={toggleMusic} />
          <GemButton label="RESUME" gem="gemGreen" size="lg" breathe onClick={() => setPopup(null)} />
          <div className="btn-row">
            <IconButton icon="iconRestart" label="Restart" onClick={() => beginLevel(levelNo)} style={{ position: 'relative', width: U(130), height: U(130) }} />
            <IconButton icon="iconLevels" label="Levels" onClick={onLevels} style={{ position: 'relative', width: U(130), height: U(130) }} />
            <IconButton icon="iconGear" label="Settings" onClick={() => setPopup({ type: 'settings' })} style={{ position: 'relative', width: U(130), height: U(130) }} />
            <IconButton icon="iconHome" label="Home" onClick={onHome} style={{ position: 'relative', width: U(130), height: U(130) }} />
          </div>
        </Popup>
      )}
      {popup && popup.type === 'settings' && (
        <Settings progress={progress} update={updateProgress} onClose={() => setPopup({ type: 'pause' })} />
      )}
      {popup && popup.type === 'win' && (
        <Popup title={`Level ${levelNo}`} width={860} height={1000}>
          <Txt className="green head">SPOOKTACULAR!</Txt>
          <StarsAndScore stars={popup.stars} score={popup.score} />
          <Txt className="green small">{popup.newBest ? 'New best score!' : ' '}</Txt>
          {popup.reward >= 0 && (
            <div className="reward">
              <span className="reward-orb"><img src={IMG('boosterOrb' + popup.reward)} alt="" /><img className="booster-icon" src={IMG('booster' + popup.reward)} alt="" /></span>
              <Txt className="cream small">+1 bonus booster</Txt>
            </div>
          )}
          <GemButton label={levelNo >= LEVEL_COUNT ? 'FINISH' : 'NEXT'} gem="gemGreen" size="lg" breathe
            onClick={() => (levelNo >= LEVEL_COUNT ? onHome() : beginLevel(levelNo + 1))} />
          <div className="btn-row">
            <IconButton icon="iconRestart" label="Replay" onClick={() => beginLevel(levelNo)} style={{ position: 'relative', width: U(120), height: U(120) }} />
            <IconButton icon="iconLevels" label="Levels" onClick={onLevels} style={{ position: 'relative', width: U(120), height: U(120) }} />
            <IconButton icon="iconHome" label="Home" onClick={onHome} style={{ position: 'relative', width: U(120), height: U(120) }} />
          </div>
        </Popup>
      )}
      {popup && popup.type === 'lose' && (
        <Popup title={`Level ${levelNo}`} width={840} height={980}>
          <Txt className="red head">OUT OF MOVES</Txt>
          <img className="sad-ghost" src={IMG('treat2')} alt="" />
          <Txt className="cream small">{popup.reason}</Txt>
          {progress.boosters[0] > 0 && (
            <>
              <GemButton label={`+${POTION_MOVES} MOVES`} gem="gemPurple" onClick={continueWithPotion} />
              <Txt className="cream tiny">{`Use 1 potion (${progress.boosters[0]} left)`}</Txt>
            </>
          )}
          <div className="btn-row">
            <GemButton label="RETRY" gem="gemOrange" size="lg" breathe onClick={() => beginLevel(levelNo)} />
            <IconButton icon="iconLevels" label="Levels" onClick={onLevels} style={{ position: 'relative', width: U(130), height: U(130) }} />
            <IconButton icon="iconHome" label="Home" onClick={onHome} style={{ position: 'relative', width: U(130), height: U(130) }} />
          </div>
        </Popup>
      )}
    </div>
  );
}

export { TREAT_COLORS };
