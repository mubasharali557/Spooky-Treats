using System.Collections.Generic;
using UnityEngine;

namespace SpookyTreats.Game
{
    public enum Sfx { Swap, Invalid, Match, Special, Line, Bomb, Orb, Tick, Land, Button, Pop, Star, Booster, Win, Lose }

    /// <summary>Plays synthesised sound effects through a small voice pool and loops the music.</summary>
    public class AudioManager : MonoBehaviour
    {
        readonly Dictionary<Sfx, AudioClip> clips = new Dictionary<Sfx, AudioClip>();
        AudioSource[] voices;
        AudioSource music;
        int nextVoice;
        float lastTick;

        const float MusicLevel = 0.45f;

        public bool SoundOn { get; private set; } = true;
        public bool MusicOn { get; private set; } = true;
        public float SfxVolume { get; private set; } = 1f;
        public float MusicVolume { get; private set; } = 1f;
        public bool VibrationOn { get; set; } = true;
        public bool Ready { get; private set; }

        void Awake()
        {
            voices = new AudioSource[8];
            for (int i = 0; i < voices.Length; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
            }
            music = gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.volume = MusicLevel * MusicVolume;
        }

        static AudioClip Make(string name, float[] data, int rate)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Builds all clips. Split in two halves so the loading screen can keep animating.</summary>
        public void BuildEffects()
        {
            clips[Sfx.Swap] = Make("Swap", SfxSynth.Swap(), SfxSynth.Rate);
            clips[Sfx.Invalid] = Make("Invalid", SfxSynth.Invalid(), SfxSynth.Rate);
            clips[Sfx.Match] = Make("Match", SfxSynth.Match(), SfxSynth.Rate);
            clips[Sfx.Special] = Make("Special", SfxSynth.Special(), SfxSynth.Rate);
            clips[Sfx.Line] = Make("Line", SfxSynth.Line(), SfxSynth.Rate);
            clips[Sfx.Bomb] = Make("Bomb", SfxSynth.Bomb(), SfxSynth.Rate);
            clips[Sfx.Orb] = Make("Orb", SfxSynth.Orb(), SfxSynth.Rate);
            clips[Sfx.Tick] = Make("Tick", SfxSynth.Tick(), SfxSynth.Rate);
            clips[Sfx.Land] = Make("Land", SfxSynth.Land(), SfxSynth.Rate);
            clips[Sfx.Button] = Make("Button", SfxSynth.Button(), SfxSynth.Rate);
            clips[Sfx.Pop] = Make("Pop", SfxSynth.Pop(), SfxSynth.Rate);
            clips[Sfx.Star] = Make("Star", SfxSynth.Star(), SfxSynth.Rate);
            clips[Sfx.Booster] = Make("Booster", SfxSynth.Booster(), SfxSynth.Rate);
            clips[Sfx.Win] = Make("Win", SfxSynth.Win(), SfxSynth.Rate);
            clips[Sfx.Lose] = Make("Lose", SfxSynth.Lose(), SfxSynth.Rate);
        }

        public void BuildMusic()
        {
            music.clip = Make("Music", SfxSynth.Music(), SfxSynth.MusicRate);
            Ready = true;
        }

        public void Apply(bool sound, bool musicOn)
        {
            SoundOn = sound;
            SetMusic(musicOn);
        }

        public void SetSound(bool on) { SoundOn = on; }

        /// <summary>Slider volumes, 0..1.</summary>
        public void SetVolumes(float sfx, float musicVolume)
        {
            SfxVolume = Mathf.Clamp01(sfx);
            MusicVolume = Mathf.Clamp01(musicVolume);
            if (music != null) music.volume = MusicLevel * MusicVolume;
        }

        public void SetMusic(bool on)
        {
            MusicOn = on;
            if (music == null || music.clip == null) return;
            if (on && !music.isPlaying) music.Play();
            else if (!on && music.isPlaying) music.Stop();
        }

        public void Play(Sfx sfx, float pitch = 1f, float volume = 1f)
        {
            if (VibrationOn) Haptics.For(sfx);
            if (!SoundOn || SfxVolume <= 0f) return;
            AudioClip clip;
            if (!clips.TryGetValue(sfx, out clip)) return;
            if (sfx == Sfx.Tick)
            {
                if (Time.unscaledTime - lastTick < 0.05f) return;
                lastTick = Time.unscaledTime;
            }
            AudioSource v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.pitch = pitch;
            v.PlayOneShot(clip, volume * SfxVolume);
        }
    }
}
