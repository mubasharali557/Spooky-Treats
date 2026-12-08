using System;
using System.Collections;
using SpookyTreats.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>Creates the game automatically in whatever scene is playing (no prefabs or scene setup needed).</summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (UnityEngine.Object.FindFirstObjectByType<GameApp>() != null) return;
            new GameObject("SpookyTreats").AddComponent<GameApp>();
        }
    }

    /// <summary>
    /// Root of the game: builds camera, event system and canvas, paints the art, owns save data and
    /// switches between Main Menu, Level Select and Game screens.
    /// </summary>
    public class GameApp : MonoBehaviour
    {
        public static GameApp I { get; private set; }

        /// <summary>Low graphics quality (Settings): fewer particles, no ambient bats / fog / idle breathing.</summary>
        public static bool LowFx { get; private set; }

        public const float RefWidth = 1080f;
        public const float RefHeight = 1920f;

        public ArtLibrary Art { get; private set; }
        public AudioManager Audio { get; private set; }
        public ProgressData Progress { get; private set; }

        public Canvas Canvas { get; private set; }
        public RectTransform CanvasRect { get; private set; }
        /// <summary>1080-wide portrait column where screens are laid out.</summary>
        public RectTransform Frame { get; private set; }
        public RectTransform PopupLayer { get; private set; }
        public RectTransform OverlayLayer { get; private set; }

        CanvasScaler scaler;
        RectTransform backgroundLayer;
        BackgroundView background;
        ScreenFader fader;
        GameObject currentScreen;
        bool transitioning;

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            bool firstRun = !SaveSystem.HasSave;
            Progress = SaveSystem.Load();
            if (firstRun) Progress.HighQuality = !IsWeakDevice();
            LowFx = !Progress.HighQuality;
            ConfigureOrientation();
            EnsureCamera();
            EnsureEventSystem();
            BuildCanvas();
            Audio = gameObject.AddComponent<AudioManager>();
        }

        IEnumerator Start()
        {
            // --- loading screen (only needs the built-in font and a white sprite)
            Kit.Font = ArtLibrary.LoadFont();
            Sprite white = UiPainter.White();
            Image loadBg = Kit.Image("Loading", OverlayLayer, white, new Color(0.07f, 0.04f, 0.16f));
            loadBg.rectTransform.Stretch();
            loadBg.raycastTarget = true;
            Text loadTitle = Kit.Text("Title", loadBg.transform, "SPOOKY TREATS", 110, Color.white, TextAnchor.MiddleCenter, 6f, null, Kit.GoldTop, Kit.GoldBottom);
            loadTitle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 120), new Vector2(1000, 160));
            Text loadLabel = Kit.Text("Label", loadBg.transform, "Summoning treats...", 44, Kit.TextCream);
            loadLabel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(900, 70));
            Image barBack = Kit.Image("Bar", loadBg.transform, white, new Color(1, 1, 1, 0.12f));
            barBack.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(640, 26));
            Image barFill = Kit.Image("Fill", barBack.transform, white, Kit.Orange);
            barFill.rectTransform.anchorMin = Vector2.zero;
            barFill.rectTransform.anchorMax = new Vector2(0f, 1f);
            barFill.rectTransform.offsetMin = barFill.rectTransform.offsetMax = Vector2.zero;
            yield return null;

            Art = new ArtLibrary();
            Kit.Art = Art;
            yield return Art.Build(p => barFill.rectTransform.anchorMax = new Vector2(p * 0.85f, 1f));
            Kit.Font = Art.Font;
            loadLabel.text = "Tuning the organ...";
            yield return null;
            Audio.BuildEffects();
            barFill.rectTransform.anchorMax = new Vector2(0.93f, 1f);
            yield return null;
            Audio.BuildMusic();
            ApplyAudioSettings();
            barFill.rectTransform.anchorMax = Vector2.one;

            background = BackgroundView.Create(backgroundLayer, Art);
            background.SetLowFx(LowFx);
            fader = ScreenFader.Create(OverlayLayer, Art.White);
            ShowScreen(MainMenuScreen.Create);

            if (PlayButtonSelfTest.ConsumeRequest()) gameObject.AddComponent<PlayButtonSelfTest>();

            CanvasGroup g = loadBg.gameObject.AddComponent<CanvasGroup>();
            yield return Tween.Routine(loadBg, 0.45f, k => g.alpha = 1f - k, Ease.OutQuad);
            Destroy(loadBg.gameObject);
        }

        void Update()
        {
            if (scaler == null) return;
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            // Narrow (tall) screens: fit width. Wider screens: fit height and show scenery at the sides.
            scaler.matchWidthOrHeight = aspect < RefWidth / RefHeight ? 0f : 1f;
        }

        // ------------------------------------------------------------------ setup

        static void EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
                cam.orthographic = true;
                cam.transform.position = new Vector3(0, 0, -10);
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.04f, 0.13f);
            if (UnityEngine.Object.FindFirstObjectByType<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        /// <summary>
        /// Makes sure exactly one working EventSystem exists. An EventSystem already in the scene is reused,
        /// but its input module is repaired: with only the new Input System enabled (the Unity 6 default),
        /// a legacy StandaloneInputModule throws every frame and no button can be clicked or tapped.
        /// </summary>
        static void EnsureEventSystem()
        {
            EventSystem es = EventSystem.current != null ? EventSystem.current : UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                GameObject go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
                DontDestroyOnLoad(go);
            }
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            StandaloneInputModule legacy = es.GetComponent<StandaloneInputModule>();
            if (legacy != null)
            {
                Debug.Log("[Spooky Treats] Replaced the legacy StandaloneInputModule with InputSystemUIInputModule (the project uses the new Input System only).");
                UnityEngine.Object.DestroyImmediate(legacy);
            }
#endif
            if (es.GetComponent<BaseInputModule>() == null)
            {
#if ENABLE_INPUT_SYSTEM
                es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
                es.gameObject.AddComponent<StandaloneInputModule>();
#endif
            }
        }

        void BuildCanvas()
        {
            GameObject go = new GameObject("Canvas", typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(transform, false);
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 100; // above any other canvas left in the scene, so nothing can cover the game
            scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.referencePixelsPerUnit = 100f;
            go.AddComponent<GraphicRaycaster>();
            CanvasRect = (RectTransform)go.transform;

            backgroundLayer = Kit.Rect("Background", CanvasRect).Stretch();
            Frame = Kit.Rect("Frame", CanvasRect);
            Frame.anchorMin = new Vector2(0.5f, 0f);
            Frame.anchorMax = new Vector2(0.5f, 1f);
            Frame.pivot = new Vector2(0.5f, 0.5f);
            Frame.sizeDelta = new Vector2(RefWidth, 0f);
            Frame.anchoredPosition = Vector2.zero;
            Frame.gameObject.AddComponent<SafeAreaFitter>();
            PopupLayer = Kit.Rect("Popups", CanvasRect).Stretch();
            OverlayLayer = Kit.Rect("Overlay", CanvasRect).Stretch();
        }

        // ------------------------------------------------------------------ navigation

        void ShowScreen(Func<RectTransform, GameObject> factory)
        {
            Time.timeScale = 1f;
            Kit.Clear(PopupLayer);
            if (currentScreen != null) Destroy(currentScreen);
            currentScreen = factory(Frame);
        }

        public GameObject CurrentScreen { get { return currentScreen; } }
        public bool IsTransitioning { get { return transitioning; } }

        /// <summary>Fades to the next screen. Ignores repeat calls while a transition runs (no double taps),
        /// and can never get stuck: if building the screen fails, the error is logged and the fade still completes.</summary>
        void Transition(Func<RectTransform, GameObject> factory)
        {
            if (transitioning) return;
            if (fader == null)
            {
                ShowScreen(factory);
                return;
            }
            transitioning = true;
            fader.Transition(() =>
            {
                try { ShowScreen(factory); }
                catch (Exception e) { Debug.LogException(e); }
            }, () => transitioning = false);
        }

        public void GoToMainMenu() { Transition(MainMenuScreen.Create); }

        public void GoToLevelSelect() { Transition(parent => LevelSelectScreen.Create(parent)); }

        /// <summary>The level the player is up to: the highest unlocked one (level 1 on a fresh save).</summary>
        public int CurrentLevel { get { return Mathf.Clamp(Progress.UnlockedLevel, 1, ProgressData.LevelCount); } }

        /// <summary>Main-menu PLAY: start the current level straight away.</summary>
        public void PlayCurrentLevel() { PlayLevel(CurrentLevel); }

        public void PlayLevel(int number)
        {
            if (!Progress.IsUnlocked(number)) return;
            Transition(parent => GameScreen.Create(parent, number));
        }

        public void Save() { SaveSystem.Save(Progress); }

        // Android may kill a backgrounded app without warning: write the save whenever we leave the foreground.
        void OnApplicationPause(bool paused) { if (paused && Progress != null) Save(); }

        public void SetSound(bool on)
        {
            Progress.SoundOn = on;
            Audio.SetSound(on);
            Save();
        }

        public void SetMusic(bool on)
        {
            Progress.MusicOn = on;
            Audio.SetMusic(on);
            Save();
        }

        public void SetVolumes(float sfx, float music)
        {
            Progress.SfxVolume = Mathf.Clamp01(sfx);
            Progress.MusicVolume = Mathf.Clamp01(music);
            Audio.SetVolumes(Progress.SfxVolume, Progress.MusicVolume);
        }

        public void SetVibration(bool on)
        {
            Progress.VibrationOn = on;
            Audio.VibrationOn = on;
            if (on) Haptics.Pulse(40);
            Save();
        }

        public void SetHighQuality(bool high)
        {
            Progress.HighQuality = high;
            LowFx = !high;
            if (background != null) background.SetLowFx(LowFx);
            Save();
        }

        void ApplyAudioSettings()
        {
            Audio.SetVolumes(Progress.SfxVolume, Progress.MusicVolume);
            Audio.VibrationOn = Progress.VibrationOn;
            Audio.Apply(Progress.SoundOn, Progress.MusicOn);
        }

        public void ResetProgress()
        {
            SaveSystem.Reset();
            Progress = SaveSystem.Load();
            ApplyAudioSettings();
            SetHighQuality(Progress.HighQuality);
        }

        /// <summary>Phones with little memory or few cores start on low graphics quality.</summary>
        static bool IsWeakDevice()
        {
            if (!Application.isMobilePlatform) return false;
            return SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize <= 3072 || SystemInfo.processorCount > 0 && SystemInfo.processorCount <= 4;
        }

        /// <summary>
        /// Phones stay portrait (the board would be tiny sideways); tablets (7 inch and up) may also turn to
        /// landscape, where the 9:16 game column sits in the middle with the scenery filling the sides.
        /// </summary>
        static void ConfigureOrientation()
        {
            if (!Application.isMobilePlatform) return;
            float dpi = Screen.dpi > 0 ? Screen.dpi : 160f;
            float inches = Mathf.Sqrt(Screen.width * (float)Screen.width + Screen.height * (float)Screen.height) / dpi;
            bool tablet = inches >= 7f;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = tablet;
            Screen.autorotateToLandscapeLeft = tablet;
            Screen.autorotateToLandscapeRight = tablet;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }
    }

    /// <summary>Full-screen fade used between screens.</summary>
    public class ScreenFader : MonoBehaviour
    {
        CanvasGroup group;

        public static ScreenFader Create(RectTransform parent, Sprite white)
        {
            Image img = Kit.Image("Fader", parent, white, new Color(0.04f, 0.02f, 0.1f));
            img.rectTransform.Stretch();
            ScreenFader f = img.gameObject.AddComponent<ScreenFader>();
            f.group = img.gameObject.AddComponent<CanvasGroup>();
            f.group.alpha = 0f;
            f.group.blocksRaycasts = false;
            return f;
        }

        public void Transition(Action midpoint, Action done)
        {
            transform.SetAsLastSibling();
            group.blocksRaycasts = true;
            Tween.Fade(group, group.alpha, 1f, 0.28f, Ease.OutQuad, 0f, true, () =>
            {
                midpoint();
                Tween.Fade(group, 1f, 0f, 0.38f, Ease.InOutSine, 0.05f, true, () =>
                {
                    group.blocksRaycasts = false;
                    if (done != null) done();
                });
            });
        }
    }
}
