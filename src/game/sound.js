// Tiny WebAudio synthesiser for game sound effects and a soft looping spooky tune.
// Mirrors the Unity SfxSynth recipes (plucks, sweeps, noise bursts). No audio files needed.

let ctx = null;
let master = null; // sound-effects bus
let musicBus = null;
let soundOn = true;
let musicOn = true;
let sfxVolume = 1;
let musicVolume = 1;
let vibrationOn = true;
let musicTimer = null;
let musicGain = null;

const SFX_LEVEL = 0.55, MUSIC_LEVEL = 0.55;
/** Short haptic pulses (ms) for the punchiest events; only where the device supports vibration. */
const HAPTICS = { invalid: 30, line: 25, bomb: 45, orb: 60, booster: 30, win: [40, 60, 40], lose: 90 };

function ac() {
  if (!ctx) {
    const AC = window.AudioContext || window.webkitAudioContext;
    if (!AC) return null;
    ctx = new AC();
    master = ctx.createGain();
    master.gain.value = SFX_LEVEL * sfxVolume;
    master.connect(ctx.destination);
    musicBus = ctx.createGain();
    musicBus.gain.value = MUSIC_LEVEL * musicVolume;
    musicBus.connect(ctx.destination);
  }
  if (ctx.state === 'suspended') ctx.resume();
  return ctx;
}

function tone(t0, dur, f0, f1, vol, type = 'sine', attack = 0.005, out = master) {
  const c = ctx;
  const o = c.createOscillator(), g = c.createGain();
  o.type = type;
  o.frequency.setValueAtTime(f0, t0);
  o.frequency.exponentialRampToValueAtTime(Math.max(20, f1), t0 + dur);
  g.gain.setValueAtTime(0.0001, t0);
  g.gain.exponentialRampToValueAtTime(vol, t0 + attack);
  g.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
  o.connect(g).connect(out);
  o.start(t0);
  o.stop(t0 + dur + 0.02);
}

function pluck(t0, f, vol, dur = 0.4) {
  tone(t0, dur, f, f * 0.995, vol, 'triangle', 0.003);
  tone(t0, dur * 0.6, f * 2, f * 2, vol * 0.25, 'sine', 0.003);
}

function noise(t0, dur, vol, freq = 1200, q = 0.8) {
  const c = ctx;
  const len = Math.max(1, Math.floor(c.sampleRate * dur));
  const buf = c.createBuffer(1, len, c.sampleRate);
  const d = buf.getChannelData(0);
  for (let i = 0; i < len; i++) d[i] = Math.random() * 2 - 1;
  const src = c.createBufferSource(), f = c.createBiquadFilter(), g = c.createGain();
  src.buffer = buf;
  f.type = 'bandpass';
  f.frequency.value = freq;
  f.Q.value = q;
  g.gain.setValueAtTime(vol, t0);
  g.gain.exponentialRampToValueAtTime(0.0001, t0 + dur);
  src.connect(f).connect(g).connect(master);
  src.start(t0);
}

const RECIPES = {
  swap: (t, p) => { noise(t, 0.16, 0.12, 2400 * p, 0.6); tone(t, 0.15, 520 * p, 880 * p, 0.18); },
  invalid: (t) => { tone(t, 0.13, 260, 220, 0.25, 'triangle'); tone(t + 0.13, 0.17, 200, 150, 0.25, 'triangle'); },
  match: (t, p) => { pluck(t, 784 * p, 0.28); pluck(t + 0.04, 988 * p, 0.22); pluck(t + 0.08, 1175 * p, 0.18); noise(t, 0.06, 0.08, 4000); },
  special: (t) => { [659, 784, 988, 1319, 1568].forEach((f, i) => pluck(t + i * 0.06, f, 0.2)); tone(t, 0.6, 1800, 2600, 0.04); },
  line: (t) => { tone(t, 0.35, 300, 1800, 0.16, 'sawtooth', 0.01); noise(t, 0.35, 0.14, 3000, 0.5); },
  bomb: (t, p) => { tone(t, 0.5, 140 * p, 40, 0.5, 'sine', 0.003); noise(t, 0.45, 0.35, 500, 0.4); },
  orb: (t) => { for (let i = 0; i < 8; i++) pluck(t + i * 0.045, 523 * Math.pow(2, i / 4), 0.14, 0.5); tone(t, 0.8, 200, 1600, 0.08, 'sine', 0.05); },
  tick: (t, p) => tone(t, 0.05, 1500 * p, 1400 * p, 0.12, 'square', 0.002),
  land: (t, p) => { tone(t, 0.09, 180 * p, 90, 0.18, 'sine', 0.002); noise(t, 0.05, 0.05, 800); },
  button: (t) => { tone(t, 0.08, 600, 900, 0.2, 'sine', 0.003); tone(t + 0.04, 0.1, 900, 1200, 0.12); },
  pop: (t, p) => tone(t, 0.09, 700 * p, 1100 * p, 0.16, 'sine', 0.003),
  star: (t, p) => { pluck(t, 1047 * p, 0.25, 0.6); pluck(t + 0.07, 1568 * p, 0.2, 0.6); tone(t, 0.5, 2000, 3000, 0.04); },
  booster: (t) => { [523, 659, 784, 1047].forEach((f, i) => pluck(t + i * 0.05, f, 0.2)); noise(t, 0.4, 0.08, 5000, 0.4); },
  win: (t) => { [523, 659, 784, 1047, 784, 1047, 1319].forEach((f, i) => pluck(t + i * 0.11, f, 0.25, 0.6)); },
  lose: (t) => { [392, 370, 349, 294].forEach((f, i) => tone(t + i * 0.22, 0.32, f, f * 0.97, 0.22, 'triangle', 0.01)); },
};

export function vibrate(pattern) {
  if (!vibrationOn || typeof navigator === 'undefined' || !navigator.vibrate) return;
  try { navigator.vibrate(pattern); } catch { /* not allowed before a user gesture */ }
}

export function play(name, pitch = 1) {
  if (HAPTICS[name]) vibrate(HAPTICS[name]);
  if (!soundOn || sfxVolume <= 0) return;
  const c = ac();
  if (!c || !RECIPES[name]) return;
  try { RECIPES[name](c.currentTime + 0.005, pitch); } catch { /* ignore audio glitches */ }
}

// ---- music: slow D-minor arpeggio over a soft pad
const BASS = [146.8, 116.5, 130.8, 110];
const ARP = [[293.7, 349.2, 440, 587.3], [233.1, 293.7, 349.2, 466.2], [261.6, 329.6, 392, 523.3], [220, 277.2, 329.6, 440]];

function startMusic() {
  const c = ac();
  if (!c || musicTimer) return;
  musicOn = true;
  musicGain = c.createGain();
  musicGain.gain.value = 0.18;
  musicGain.connect(musicBus);
  let bar = 0;
  const playBar = () => {
    if (c.state !== 'running') return; // suspended in the background: do not queue notes
    const t = c.currentTime + 0.05, chord = bar % 4;
    tone(t, 3.8, BASS[chord], BASS[chord], 0.35, 'triangle', 0.4, musicGain);
    for (let i = 0; i < 8; i++) {
      const f = ARP[chord][[0, 1, 2, 3, 2, 1, 2, 3][i]];
      tone(t + i * 0.5, 0.45, f, f, 0.12, 'sine', 0.01, musicGain);
    }
    bar++;
  };
  playBar();
  musicTimer = setInterval(playBar, 4000);
}

function stopMusic() {
  if (musicTimer) clearInterval(musicTimer);
  musicTimer = null;
  if (musicGain) { try { musicGain.disconnect(); } catch { /* already gone */ } }
  musicGain = null;
}

export function setSound(on) { soundOn = on; }
function ramp(node, v) {
  if (!node || !ctx) return;
  node.gain.cancelScheduledValues(ctx.currentTime);
  node.gain.setTargetAtTime(v, ctx.currentTime, 0.03);
}
/** Volumes 0..1. */
export function setVolumes(sfx, music) {
  sfxVolume = Math.min(1, Math.max(0, sfx));
  musicVolume = Math.min(1, Math.max(0, music));
  ramp(master, SFX_LEVEL * sfxVolume);
  ramp(musicBus, MUSIC_LEVEL * musicVolume);
}
export function setVibration(on) { vibrationOn = on; }
/** Applies every audio / haptic preference from the saved progress. */
export function applySettings(p) {
  soundOn = p.sound;
  setVibration(p.vibration);
  setVolumes(p.sfxVolume, p.musicVolume);
  if (ctx) setMusic(p.music);
}
export function setMusic(on) {
  musicOn = on;
  if (on) startMusic(); else stopMusic();
}
/** Call from a user gesture (browsers only allow audio after one). */
export function unlockAudio(sound, music) {
  soundOn = sound;
  ac();
  setMusic(music);
}

// Silence everything (and stop scheduling music notes) while the tab / app is in the background.
if (typeof document !== 'undefined') {
  document.addEventListener('visibilitychange', () => {
    if (!ctx) return;
    if (document.hidden) ctx.suspend();
    else ctx.resume();
  });
}
export const audioState = () => ({ soundOn, musicOn, sfxVolume, musicVolume, vibrationOn, musicPlaying: !!musicTimer });

// Test hook (like window.__spooky for the board): lets the browser tests read the live audio settings.
if (typeof window !== 'undefined') window.__spookyAudio = audioState;
