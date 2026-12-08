using SpookyTreats.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>Title screen: dripping candy title, floating treats, PLAY gem with Levels / Settings beside it, audio toggles.</summary>
    public class MainMenuScreen : MonoBehaviour
    {
        RectTransform title;

        /// <summary>The PLAY button (exposed for the automated self-test).</summary>
        public Button PlayButton { get; private set; }

        public static GameObject Create(RectTransform parent)
        {
            RectTransform r = Kit.Rect("MainMenu", parent).Stretch();
            MainMenuScreen m = r.gameObject.AddComponent<MainMenuScreen>();
            m.Build(r);
            return r.gameObject;
        }

        void Build(RectTransform root)
        {
            ArtLibrary art = Kit.Art;
            ProgressData progress = GameApp.I.Progress;

            // Title
            title = Kit.Rect("Title", root);
            title.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 430), new Vector2(1000, 420));
            Image glow = Kit.Image("Glow", title, art.SoftDot, new Color(1f, 0.5f, 0.1f, 0.45f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 640));
            glow.gameObject.AddComponent<Pulse>();
            Text spooky = Kit.Text("Spooky", title, "SPOOKY", 200, Color.white, TextAnchor.MiddleCenter, 9f,
                new Color(0.22f, 0.03f, 0.25f), new Color(1f, 0.86f, 0.35f), new Color(1f, 0.38f, 0.05f));
            spooky.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 95), new Vector2(1000, 230));
            Text treats = Kit.Text("Treats", title, "TREATS", 180, Color.white, TextAnchor.MiddleCenter, 9f,
                new Color(0.22f, 0.03f, 0.25f), new Color(0.95f, 0.75f, 1f), new Color(0.6f, 0.2f, 1f));
            treats.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -105), new Vector2(1000, 210));
            Tween.Scale(title, Vector3.one * 0.4f, Vector3.one, 0.7f, Ease.OutElastic, 0.15f);

            // Side pumpkins and floating treats
            AddFloater(root, art.Treats[0], new Vector2(-380, 700), 170, 0f);
            AddFloater(root, art.Treats[0], new Vector2(390, 690), 150, 1.3f);
            AddFloater(root, art.Treats[2], new Vector2(-330, 90), 130, 2.1f);
            AddFloater(root, art.Treats[4], new Vector2(350, 60), 120, 0.7f);
            AddFloater(root, art.Treats[1], new Vector2(-400, -520), 110, 1.7f);
            AddFloater(root, art.Treats[5], new Vector2(410, -540), 110, 2.6f);
            AddFloater(root, art.Treats[3], new Vector2(-180, -700), 100, 0.4f);
            AddFloater(root, art.Orb, new Vector2(200, -720), 110, 3.1f);

            // PLAY
            // PLAY starts the current level immediately. The button disables itself on the first tap so a
            // double tap (or a click arriving with a touch on Android) can never start two games.
            Button play = null;
            play = Kit.GemButton(root, art.GemPurple, "PLAY", new Vector2(560, 210), () =>
            {
                if (!play.interactable) return;
                play.interactable = false;
                GameApp.I.PlayCurrentLevel();
            }, 110);
            PlayButton = play;
            ((RectTransform)play.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(560, 210));
            play.GetComponent<ButtonFx>().Breathe = true;
            Image playGlow = Kit.Image("PlayGlow", root, art.SoftDot, new Color(0.75f, 0.45f, 1f, 0.5f));
            playGlow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(860, 430));
            playGlow.transform.SetSiblingIndex(play.transform.GetSiblingIndex());
            playGlow.gameObject.AddComponent<Pulse>();

            // Levels (left) and Settings (right) beside PLAY
            AddMenuButton(root, art.IconLevels, "LEVELS", -390f, 0.55f, () => GameApp.I.GoToLevelSelect());
            AddMenuButton(root, art.IconGear, "SETTINGS", 390f, 0.65f, () => Popups.Settings(null, true));

            // Progress line
            string line = progress.UnlockedLevel > 1 || progress.TotalStars > 0
                ? "Level " + Mathf.Min(progress.UnlockedLevel, ProgressData.LevelCount) + "     Stars " + progress.TotalStars + " / " + (ProgressData.LevelCount * 3)
                : "Match 3 spooky treats to begin!";
            Text info = Kit.Text("Progress", root, line, 50, Kit.TextCream, TextAnchor.MiddleCenter, 4f);
            info.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -400), new Vector2(900, 70));

            // Bottom buttons: quick sound and music toggles (everything else lives in Settings)
            RectTransform bar = Kit.Rect("Buttons", root);
            bar.Place(new Vector2(0.5f, 0f), new Vector2(0, 170), new Vector2(700, 150));
            Button sound = null;
            sound = Kit.IconButton(bar, progress.SoundOn ? art.IconSoundOn : art.IconSoundOff, 130, () =>
            {
                bool on = !GameApp.I.Progress.SoundOn;
                GameApp.I.SetSound(on);
                Kit.SetIcon(sound, on ? art.IconSoundOn : art.IconSoundOff);
            });
            ((RectTransform)sound.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(-100, 0), new Vector2(130, 130));
            Button music = null;
            music = Kit.IconButton(bar, progress.MusicOn ? art.IconMusicOn : art.IconMusicOff, 130, () =>
            {
                bool on = !GameApp.I.Progress.MusicOn;
                GameApp.I.SetMusic(on);
                Kit.SetIcon(music, on ? art.IconMusicOn : art.IconMusicOff);
            });
            ((RectTransform)music.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(100, 0), new Vector2(130, 130));
        }

        /// <summary>Round gold button with a pulsing glow and a label, popping in after the PLAY gem.</summary>
        static void AddMenuButton(RectTransform root, Sprite icon, string label, float x, float delay, System.Action onClick)
        {
            Vector2 pos = new Vector2(x, -180);
            Image glow = Kit.Image("MenuGlow_" + label, root, Kit.Art.SoftDot, new Color(1f, 0.62f, 0.2f, 0.45f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(330, 330));
            glow.gameObject.AddComponent<Pulse>();
            Button b = Kit.IconButton(root, icon, 180, () =>
            {
                // Ignore taps while a screen transition (e.g. PLAY) is already running.
                if (!GameApp.I.IsTransitioning) onClick();
            });
            ((RectTransform)b.transform).Place(new Vector2(0.5f, 0.5f), pos, new Vector2(180, 180));
            Text t = Kit.Text("MenuLabel_" + label, root, label, 44, Color.white, TextAnchor.MiddleCenter, 4f,
                new Color(0.29f, 0.1f, 0.02f), Kit.GoldTop, Kit.GoldBottom);
            t.rectTransform.Place(new Vector2(0.5f, 0.5f), pos + new Vector2(0, -130), new Vector2(300, 60));
            Tween.Scale(b.transform, Vector3.zero, Vector3.one, 0.5f, Ease.OutBack, delay);
            Tween.Scale(t.transform, Vector3.zero, Vector3.one, 0.5f, Ease.OutBack, delay + 0.08f);
        }

        static void AddFloater(RectTransform root, Sprite s, Vector2 pos, float size, float phase)
        {
            Image glow = Kit.Image("FloaterGlow", root, Kit.Art.SoftDot, new Color(1f, 0.6f, 0.2f, 0.22f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size * 1.8f, size * 1.8f));
            Image img = Kit.Image("Floater", root, s);
            img.preserveAspect = true;
            img.rectTransform.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            Bob b = img.gameObject.AddComponent<Bob>();
            b.Amount = 12f + phase * 2f;
            b.Speed = 1.4f + phase * 0.15f;
        }

        void Update()
        {
            if (title != null)
                title.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 1.1f) * 1.5f);
        }
    }
}
