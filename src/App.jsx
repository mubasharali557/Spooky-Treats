import { useCallback, useEffect, useRef, useState } from 'react';
import Defs from './components/Defs.jsx';
import Sky from './components/Sky.jsx';
import Castle from './components/Castle.jsx';
import Pumpkin from './components/Pumpkin.jsx';
import Title from './components/Title.jsx';
import PlayButton from './components/PlayButton.jsx';
import Foreground from './components/Foreground.jsx';
import Thorns from './components/Thorns.jsx';
import FlyingBats from './components/FlyingBats.jsx';
import FxCanvas from './components/FxCanvas.jsx';
import Backdrop from './components/Backdrop.jsx';
import { BackClouds, MidClouds } from './components/Clouds.jsx';
import { TreeLeftTop, TreeRight, TreeLeftBottom } from './components/Trees.jsx';
import { MistyHills, Fences, Ground } from './components/Graveyard.jsx';
import { MoonRays, MoonWisps, TitleBacklight, LightPools, FrontFog, AmbientLight } from './components/Lighting.jsx';
import { BATS_SKY, BATS_TITLE, BATS_LOW, PUMPKINS_SIDE } from './data/scene.js';
import { STAGE_FX } from './fx/configs.js';
import Game from './game/Game.jsx';
import LevelSelect from './game/LevelSelect.jsx';
import Settings from './game/Settings.jsx';
import MenuButton from './components/MenuButton.jsx';
import { loadProgress, saveProgress, LEVEL_COUNT } from './game/engine.js';
import { unlockAudio, play, applySettings } from './game/sound.js';

const BUTTON_CENTER = [183, 352]; // PLAY button centre in scene units

export default function App() {
  const [screen, setScreen] = useState('title'); // 'title' | 'levels' | 'game'
  const [gameLevel, setGameLevel] = useState(1);
  const [settingsOpen, setSettingsOpen] = useState(false);
  const [fading, setFading] = useState(false);
  const [progress, setProgress] = useState(loadProgress);
  const [rotateDismissed, setRotateDismissed] = useState(false);
  const starting = useRef(false);
  const busy = useRef(false);
  const prog = useRef(progress);
  prog.current = progress;
  const fx = useRef(null);
  const skyBats = useRef(null);
  const titleBats = useRef(null);
  const lowBats = useRef(null);

  const onProgress = useCallback((p) => {
    prog.current = p;
    setProgress(p);
    saveProgress(p);
  }, []);
  /** Mutates a copy of the progress, saves it and returns it (used by the settings panel). */
  const updateProgress = useCallback((fn) => {
    const p = JSON.parse(JSON.stringify(prog.current));
    fn(p);
    onProgress(p);
    return p;
  }, [onProgress]);

  // Volumes, vibration and music preference from the save (audio itself starts on the first tap).
  useEffect(() => { applySettings(prog.current); }, []);

  /** Fade to another screen. Ignores taps while a fade runs, so one tap can only ever open one screen. */
  const go = useCallback((next, level) => {
    if (busy.current) return;
    busy.current = true;
    setFading(true);
    setTimeout(() => {
      if (level) setGameLevel(level);
      setSettingsOpen(false);
      setScreen(next);
      setFading(false);
      busy.current = false;
    }, 320);
  }, []);

  // PLAY: celebrate, fade out, then start the current (highest unlocked) level.
  // Guarded so repeated taps or click+touch can only start one game.
  const onPlay = useCallback(() => {
    if (starting.current || busy.current) return;
    starting.current = true;
    unlockAudio(progress.sound, progress.music);
    play('button');
    fx.current?.burst(...BUTTON_CENTER, 'big');
    [skyBats, titleBats, lowBats].forEach((b) => b.current?.scatter(...BUTTON_CENTER));
    setTimeout(() => setFading(true), 350);
    setTimeout(() => {
      setGameLevel(Math.min(Math.max(1, prog.current.unlocked), LEVEL_COUNT));
      setSettingsOpen(false);
      setScreen('game');
      setFading(false);
      starting.current = false;
    }, 700);
  }, [progress.sound, progress.music]);

  const goHome = useCallback(() => go('title'), [go]);
  const goLevels = useCallback(() => go('levels'), [go]);
  const pickLevel = useCallback((n) => go('game', n), [go]);
  const menuTap = (fn) => () => {
    if (starting.current || busy.current) return;
    unlockAudio(prog.current.sound, prog.current.music);
    play('button');
    fn();
  };

  const lowFx = progress.quality === 'low';

  const onPoke = useCallback((x, y, size) => {
    fx.current?.burst(x, y - 8 * size, 'small');
    lowBats.current?.scatter(x, y);
  }, []);

  return (
    <main className={`app ${lowFx ? 'fx-low' : ''}`}>
      <Backdrop fx={!lowFx} />
      <div className="stage-wrap">
        <div className="stage">
          {screen === 'game' ? (
            <Game key={gameLevel} startLevel={gameLevel} progress={progress} onProgress={onProgress} onHome={goHome} onLevels={goLevels} lowFx={lowFx} />
          ) : screen === 'levels' ? (
            <LevelSelect progress={progress} onPick={pickLevel} onBack={goHome} lowFx={lowFx} />
          ) : (<>
          <svg className="scene" viewBox="0 0 360 640" preserveAspectRatio="xMidYMid slice"
            role="img" aria-label="Spooky Treats: haunted castle under a full moon">
            <Defs />
            <Sky />
            <MoonRays />
            <MoonWisps />
            <BackClouds />
            <FlyingBats ref={skyBats} bats={BATS_SKY} seed={11} />
            <Castle />
            <TreeLeftTop />
            <TreeRight />
            <TitleBacklight />
            <Title />
            <FlyingBats ref={titleBats} bats={BATS_TITLE} seed={5} />
            {PUMPKINS_SIDE.map((p, i) => (
              <Pumpkin key={i} {...p} delay={i * 0.7} intro={0.75 + i * 0.12} onPoke={onPoke} />
            ))}
            <MidClouds />
            <MistyHills />
            <TreeLeftBottom />
            <FlyingBats ref={lowBats} bats={BATS_LOW} seed={23} />
            <Fences />
            <Ground />
            <LightPools />
            <Foreground onPoke={onPoke} />
            <FrontFog />
            <Thorns />
            <AmbientLight />
            <rect width="360" height="640" fill="url(#vignette)" pointerEvents="none" />
          </svg>
          <FxCanvas ref={fx} className="stage-fx" config={STAGE_FX} />
          <PlayButton onPlay={onPlay} />
          <MenuButton kind="levels" icon="/game/iconLevels.webp" label="Levels" className="menu-left" onClick={menuTap(goLevels)} />
          <MenuButton kind="settings" icon="/game/iconGear.webp" label="Settings" className="menu-right" onClick={menuTap(() => setSettingsOpen(true))} />
          {settingsOpen && (
            <div className="game overlay-host">
              <Settings progress={progress} update={updateProgress} onClose={() => setSettingsOpen(false)} />
            </div>
          )}
          <div className="intro-curtain" aria-hidden="true" />
          </>)}
          <div className={`screen-fade ${fading ? 'on' : ''}`} aria-hidden="true" />
        </div>
      </div>
      {!rotateDismissed && (
        <div className="rotate-hint" role="dialog" aria-label="Rotate your device">
          <div className="rotate-phone" aria-hidden="true" />
          <p>Spooky Treats plays best in portrait.<br />Turn your phone upright!</p>
          <button type="button" onClick={() => setRotateDismissed(true)}>Play anyway</button>
        </div>
      )}
    </main>
  );
}
