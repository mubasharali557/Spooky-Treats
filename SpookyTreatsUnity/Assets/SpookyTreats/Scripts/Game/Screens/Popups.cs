using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>Modal window: dimmed backdrop, stone panel, ribbon title. Animates on unscaled time (works while paused).</summary>
    public class Popup : MonoBehaviour
    {
        public RectTransform Panel { get; private set; }
        public RectTransform Body { get; private set; }
        CanvasGroup group;
        bool closing;

        public static Popup Open(string title, Vector2 size)
        {
            ArtLibrary art = Kit.Art;
            RectTransform root = Kit.Rect("Popup_" + title, GameApp.I.PopupLayer).Stretch();
            Popup p = root.gameObject.AddComponent<Popup>();
            p.group = root.gameObject.AddComponent<CanvasGroup>();

            Image dim = Kit.Image("Dim", root, art.White, new Color(0.03f, 0.01f, 0.08f, 0.72f), false, true);
            dim.rectTransform.Stretch();

            Image glow = Kit.Image("Glow", root, art.SoftDot, new Color(0.6f, 0.35f, 1f, 0.35f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, size * 1.6f);

            Image panel = Kit.Image("Panel", root, art.Panel, null, true, true);
            p.Panel = panel.rectTransform;
            p.Panel.Place(new Vector2(0.5f, 0.5f), Vector2.zero, size);

            p.Body = Kit.Rect("Body", p.Panel).Stretch(40, 40, 40, 90);

            Image ribbon = Kit.Image("Ribbon", p.Panel, art.Ribbon, null, true);
            ribbon.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, 14), new Vector2(Mathf.Min(size.x + 80f, 900f), 190));
            Text t = Kit.Text("Title", ribbon.transform, title, 84, Color.white, TextAnchor.MiddleCenter, 5f,
                new Color(0.3f, 0.06f, 0.02f), Kit.GoldTop, Kit.GoldBottom);
            t.rectTransform.Stretch(0, 30, 0, 0);

            p.group.alpha = 0f;
            Tween.Fade(p.group, 0f, 1f, 0.22f, Ease.OutQuad);
            Tween.Scale(p.Panel, Vector3.one * 0.6f, Vector3.one, 0.42f, Ease.OutBack);
            if (GameApp.I.Audio != null) GameApp.I.Audio.Play(Sfx.Pop, 0.9f);
            return p;
        }

        public void Close(Action after = null)
        {
            if (closing) return;
            closing = true;
            group.blocksRaycasts = false;
            Tween.Scale(Panel, Vector3.one, Vector3.one * 0.75f, 0.2f, Ease.InBack);
            Tween.Fade(group, 1f, 0f, 0.22f, Ease.InQuad, 0f, true, () =>
            {
                Destroy(gameObject);
                if (after != null) after();
            });
        }

        /// <summary>Label + round icon toggle (sound / music).</summary>
        public static void ToggleRow(RectTransform parent, float y, string label, Func<bool> get, Action<bool> set, Sprite on, Sprite off)
        {
            Text t = Kit.Text("Label_" + label, parent, label, 58, Kit.TextCream, TextAnchor.MiddleLeft);
            t.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-90, y), new Vector2(420, 90));
            Button b = null;
            b = Kit.IconButton(parent, get() ? on : off, 130, () =>
            {
                bool v = !get();
                set(v);
                Kit.SetIcon(b, v ? on : off);
            });
            ((RectTransform)b.transform).Place(new Vector2(0.5f, 1f), new Vector2(230, y), new Vector2(130, 130));
        }
    }

    /// <summary>The game's specific dialogs.</summary>
    public static class Popups
    {
        static ArtLibrary Art { get { return Kit.Art; } }

        public static Popup Pause(int level, Action onResume, Action onRestart, Action onLevels, Action onHome)
        {
            Popup p = Popup.Open("Paused", new Vector2(820, 900));
            RectTransform body = p.Body;
            Text sub = Kit.Text("Level", body, "Level " + level, 56, Kit.TextCream);
            sub.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(600, 80));

            Popup.ToggleRow(body, -190, "Sound", () => GameApp.I.Progress.SoundOn, GameApp.I.SetSound, Art.IconSoundOn, Art.IconSoundOff);
            Popup.ToggleRow(body, -340, "Music", () => GameApp.I.Progress.MusicOn, GameApp.I.SetMusic, Art.IconMusicOn, Art.IconMusicOff);

            Button resume = Kit.GemButton(body, Art.GemGreen, "RESUME", new Vector2(520, 150), () => p.Close(onResume));
            ((RectTransform)resume.transform).Place(new Vector2(0.5f, 0f), new Vector2(0, 200), new Vector2(520, 150));
            resume.GetComponent<ButtonFx>().Breathe = true;

            // Restart, level map, settings (opens on top of this popup), main menu
            Sprite[] icons = { Art.IconRestart, Art.IconLevels, Art.IconGear, Art.IconHome };
            Action[] actions =
            {
                () => p.Close(onRestart), () => p.Close(onLevels), () => Settings(null, false), () => p.Close(onHome),
            };
            for (int i = 0; i < icons.Length; i++)
            {
                Action act = actions[i];
                Button b = Kit.IconButton(body, icons[i], 130, act);
                ((RectTransform)b.transform).Place(new Vector2(0.5f, 0f), new Vector2((i - 1.5f) * 170f, 50), new Vector2(130, 130));
            }
            return p;
        }

        static Text Label(RectTransform body, string text, float y)
        {
            Text t = Kit.Text("Label_" + text, body, text, 58, Kit.TextCream, TextAnchor.MiddleLeft);
            t.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-150, y), new Vector2(440, 90));
            return t;
        }

        /// <summary>Music / sound on-off and volume, vibration, graphics quality; everything applies at once and is saved.</summary>
        public static Popup Settings(Action onClose, bool allowReset)
        {
            GameApp app = GameApp.I;
            Popup p = Popup.Open("Settings", new Vector2(840, allowReset ? 1420 : 1240));
            RectTransform body = p.Body;
            Action close = () => p.Close(() =>
            {
                app.Save();
                if (onClose != null) onClose();
            });

            Button x = Kit.IconButton(p.Panel, Art.IconClose, 110, close);
            ((RectTransform)x.transform).Place(new Vector2(1f, 1f), new Vector2(-10, -10), new Vector2(110, 110));

            Label(body, "Music", -70);
            Button music = Kit.Switch(body, app.Progress.MusicOn, on => app.SetMusic(on));
            ((RectTransform)music.transform).Place(new Vector2(0.5f, 1f), new Vector2(240, -70), new Vector2(220, 104));
            Slider musicVol = Kit.Slider(body, app.Progress.MusicVolume, v => app.SetVolumes(app.Progress.SfxVolume, v));
            ((RectTransform)musicVol.transform).Place(new Vector2(0.5f, 1f), new Vector2(0, -180), new Vector2(660, 90));

            Label(body, "Sound FX", -300);
            Button sound = Kit.Switch(body, app.Progress.SoundOn, on => app.SetSound(on));
            ((RectTransform)sound.transform).Place(new Vector2(0.5f, 1f), new Vector2(240, -300), new Vector2(220, 104));
            Slider sfxVol = Kit.Slider(body, app.Progress.SfxVolume, v => app.SetVolumes(v, app.Progress.MusicVolume));
            ((RectTransform)sfxVol.transform).Place(new Vector2(0.5f, 1f), new Vector2(0, -410), new Vector2(660, 90));

            Label(body, "Vibration", -530);
            Button vib = Kit.Switch(body, app.Progress.VibrationOn, app.SetVibration);
            ((RectTransform)vib.transform).Place(new Vector2(0.5f, 1f), new Vector2(240, -530), new Vector2(220, 104));

            Label(body, "Graphics", -660);
            Button low = null, high = null;
            Action refresh = () =>
            {
                bool hq = app.Progress.HighQuality;
                ((Image)low.targetGraphic).sprite = hq ? Art.GemOrange : Art.GemPurple;
                ((Image)high.targetGraphic).sprite = hq ? Art.GemPurple : Art.GemOrange;
                ((Image)low.targetGraphic).color = new Color(1f, 1f, 1f, hq ? 0.55f : 1f);
                ((Image)high.targetGraphic).color = new Color(1f, 1f, 1f, hq ? 1f : 0.55f);
            };
            low = Kit.GemButton(body, Art.GemOrange, "LOW", new Vector2(190, 104), () => { app.SetHighQuality(false); refresh(); }, 42);
            ((RectTransform)low.transform).Place(new Vector2(0.5f, 1f), new Vector2(110, -660), new Vector2(190, 104));
            high = Kit.GemButton(body, Art.GemPurple, "HIGH", new Vector2(190, 104), () => { app.SetHighQuality(true); refresh(); }, 42);
            ((RectTransform)high.transform).Place(new Vector2(0.5f, 1f), new Vector2(290, -660), new Vector2(190, 104));
            refresh();

            if (allowReset)
            {
                Text resetLabel = null;
                bool armed = false;
                Button reset = Kit.GemButton(body, Art.GemOrange, "RESET", new Vector2(380, 120), null, 52);
                reset.onClick.AddListener(() =>
                {
                    if (!armed)
                    {
                        armed = true;
                        resetLabel.text = "Tap again to erase all progress";
                        resetLabel.color = new Color(1f, 0.6f, 0.5f);
                        return;
                    }
                    GameApp.I.ResetProgress();
                    p.Close(onClose);
                });
                ((RectTransform)reset.transform).Place(new Vector2(0.5f, 1f), new Vector2(0, -820), new Vector2(380, 120));
                resetLabel = Kit.Text("ResetHint", body, "Reset progress", 38, new Color(1f, 1f, 1f, 0.65f), TextAnchor.MiddleCenter, 2f);
                resetLabel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -910), new Vector2(700, 60));
            }

            Button ok = Kit.GemButton(body, Art.GemGreen, "CLOSE", new Vector2(420, 140), close);
            ((RectTransform)ok.transform).Place(new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(420, 140));
            return p;
        }

        public static Popup LevelComplete(int level, int score, int stars, bool newBest, int rewardBooster,
            Action onNext, Action onReplay, Action onMap)
        {
            Popup p = Popup.Open("Level " + level, new Vector2(860, 1000));
            RectTransform body = p.Body;

            Text head = Kit.Text("Head", body, "SPOOKTACULAR!", 76, Color.white, TextAnchor.MiddleCenter, 5f, null,
                new Color(0.85f, 1f, 0.6f), new Color(0.3f, 0.75f, 0.1f));
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(760, 100));

            Image[] starImgs = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 210f;
                float y = i == 1 ? -220f : -250f;
                float s = i == 1 ? 210f : 170f;
                Image off = Kit.Image("StarOff", body, Art.StarOff);
                off.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(s, s));
                Image on = Kit.Image("StarOn", off.transform, Art.StarOn);
                on.rectTransform.Stretch();
                on.enabled = false;
                starImgs[i] = on;
            }

            Text scoreLabel = Kit.Text("ScoreLabel", body, "Score", 46, Kit.TextCream);
            scoreLabel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -400), new Vector2(500, 60));
            Text scoreText = Kit.Text("Score", body, "0", 92, Color.white, TextAnchor.MiddleCenter, 5f, null, Kit.GoldTop, Kit.GoldBottom);
            scoreText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -480), new Vector2(700, 110));
            Text extra = Kit.Text("Extra", body, newBest ? "New best score!" : "", 42, new Color(0.75f, 1f, 0.6f), TextAnchor.MiddleCenter, 3f);
            extra.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -560), new Vector2(760, 60));

            if (rewardBooster >= 0)
            {
                Image orb = Kit.Image("Reward", body, Art.BoosterOrbs[rewardBooster]);
                orb.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-150, -650), new Vector2(110, 110));
                Image icon = Kit.Image("Icon", orb.transform, Art.BoosterIcons[rewardBooster]);
                icon.rectTransform.Stretch(16, 16, 16, 16);
                Text rt = Kit.Text("RewardText", body, "+1 bonus booster", 42, Kit.TextCream, TextAnchor.MiddleLeft, 3f);
                rt.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(90, -650), new Vector2(380, 60));
                Tween.Punch(orb.transform, 0.3f, 0.5f);
            }

            bool last = level >= SpookyTreats.Core.LevelDatabase.Count;
            Button next = Kit.GemButton(body, Art.GemGreen, last ? "FINISH" : "NEXT", new Vector2(460, 150), () => p.Close(last ? onMap : onNext));
            ((RectTransform)next.transform).Place(new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(460, 150));
            next.GetComponent<ButtonFx>().Breathe = true;
            Button replay = Kit.IconButton(body, Art.IconRestart, 120, () => p.Close(onReplay));
            ((RectTransform)replay.transform).Place(new Vector2(0.5f, 0f), new Vector2(-120, 30), new Vector2(120, 120));
            Button map = Kit.IconButton(body, Art.IconLevels, 120, () => p.Close(onMap));
            ((RectTransform)map.transform).Place(new Vector2(0.5f, 0f), new Vector2(120, 30), new Vector2(120, 120));

            p.StartCoroutine(CelebrateRoutine(p, starImgs, stars, scoreText, score));
            return p;
        }

        static IEnumerator CelebrateRoutine(Popup p, Image[] starImgs, int stars, Text scoreText, int score)
        {
            AudioManager audio = GameApp.I.Audio;
            yield return Tween.Wait(0.35f, true);
            for (int i = 0; i < stars && i < 3; i++)
            {
                Image s = starImgs[i];
                s.enabled = true;
                Tween.Scale(s.transform, Vector3.one * 2.2f, Vector3.one, 0.38f, Ease.OutBack);
                audio.Play(Sfx.Star, 1f + i * 0.12f);
                yield return Tween.Wait(0.3f, true);
            }
            const float countTime = 0.9f;
            float t = 0f;
            while (t < countTime)
            {
                if (scoreText == null) yield break;
                float k = Ease.OutCubic(t / countTime);
                scoreText.text = Kit.Num(Mathf.RoundToInt(score * k));
                audio.Play(Sfx.Tick, 1f + k * 0.5f, 0.35f);
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            if (scoreText != null)
            {
                scoreText.text = Kit.Num(score);
                Tween.Punch(scoreText.transform, 0.15f, 0.3f);
            }
        }

        public static Popup LevelFailed(int level, string reason, int potions, Action onContinue, Action onRetry, Action onMap)
        {
            Popup p = Popup.Open("Level " + level, new Vector2(840, 900));
            RectTransform body = p.Body;

            Text head = Kit.Text("Head", body, "OUT OF MOVES", 72, Color.white, TextAnchor.MiddleCenter, 5f, null,
                new Color(1f, 0.75f, 0.6f), new Color(0.85f, 0.15f, 0.2f));
            head.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(760, 100));

            Image ghost = Kit.Image("Ghost", body, Art.Treats[2]);
            ghost.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -220), new Vector2(190, 190));
            ghost.gameObject.AddComponent<Bob>();

            Text why = Kit.Text("Reason", body, reason, 44, Kit.TextCream, TextAnchor.MiddleCenter, 3f);
            why.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0, -370), new Vector2(740, 120));

            if (onContinue != null && potions > 0)
            {
                Button cont = Kit.GemButton(body, Art.GemPurple, "+" + SpookyTreats.Core.GameSession.PotionMoves + " MOVES", new Vector2(520, 140), () => p.Close(onContinue), 54);
                ((RectTransform)cont.transform).Place(new Vector2(0.5f, 0f), new Vector2(0, 330), new Vector2(520, 140));
                Image potion = Kit.Image("Potion", cont.transform, Art.BoosterIcons[0]);
                potion.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(10, 4), new Vector2(110, 110));
                Text cost = Kit.Text("Cost", body, "Use 1 potion (" + potions + " left)", 36, new Color(0.9f, 0.8f, 1f), TextAnchor.MiddleCenter, 2f);
                cost.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 240), new Vector2(700, 50));
            }

            Button retry = Kit.GemButton(body, Art.GemOrange, "RETRY", new Vector2(440, 150), () => p.Close(onRetry));
            ((RectTransform)retry.transform).Place(new Vector2(0.5f, 0f), new Vector2(-90, 80), new Vector2(440, 150));
            retry.GetComponent<ButtonFx>().Breathe = true;
            Button map = Kit.IconButton(body, Art.IconLevels, 130, () => p.Close(onMap));
            ((RectTransform)map.transform).Place(new Vector2(0.5f, 0f), new Vector2(250, 80), new Vector2(130, 130));
            return p;
        }
    }

    /// <summary>Gentle floating motion (ghosts, mascots), unscaled.</summary>
    public class Bob : MonoBehaviour
    {
        public float Amount = 14f, Speed = 2f;
        Vector2 basePos;
        RectTransform rt;
        float phase;

        void Start()
        {
            rt = (RectTransform)transform;
            basePos = rt.anchoredPosition;
            phase = UnityEngine.Random.value * 6f;
        }

        void Update()
        {
            float t = Time.unscaledTime * Speed + phase;
            rt.anchoredPosition = basePos + new Vector2(Mathf.Sin(t * 0.5f) * Amount * 0.4f, Mathf.Sin(t) * Amount);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 0.7f) * 4f);
        }
    }
}
