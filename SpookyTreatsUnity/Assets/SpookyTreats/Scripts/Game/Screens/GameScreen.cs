using System.Collections;
using System.Collections.Generic;
using SpookyTreats.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>
    /// Gameplay screen, matching the reference layout: wooden HUD (level sign, target bar, score + gear),
    /// stone-framed board with cobwebs, four booster orbs and the big pumpkin move counter.
    /// </summary>
    public class GameScreen : MonoBehaviour
    {
        class ObjectiveChip
        {
            public Objective Objective;
            public RectTransform Rt;
            public Text Count;
            public Image Check;
            public int Shown;
        }

        class BoosterSlot
        {
            public BoosterKind Kind;
            public Button Button;
            public RectTransform Rt;
            public Text Count;
            public Image Badge, Halo;
        }

        static readonly string[] BoosterNames = { "Potion", "Broom", "Pumpkin Bomb", "Ghost Hand" };
        static readonly string[] BoosterHelp =
        {
            "",
            "Tap a row to sweep it clean",
            "Tap a treat to blast a 3x3 area",
            "Tap any treat to snatch it",
        };

        int levelNumber;
        LevelConfig level;
        GameSession session;
        ArtLibrary art;
        AudioManager audioMgr;
        ProgressData progress;

        RectTransform root, boardHolder;
        BoardView board;
        Text levelText, targetText, scoreText, movesText, helpText;
        RectTransform barFill, barFillB, markerA, markerB, movesBadge;
        bool passedA, passedB;
        Image movesPumpkin;
        readonly List<ObjectiveChip> chips = new List<ObjectiveChip>();
        readonly List<BoosterSlot> slots = new List<BoosterSlot>();

        int displayedScore;
        float shownProgress;
        int activeBooster = -1;
        bool ended;
        Popup openPopup;

        // Read-only state for the automated self-test.
        public int LevelNumber { get { return levelNumber; } }
        public GameSession Session { get { return session; } }
        public BoardView Board { get { return board; } }
        public string TargetLabel { get { return targetText.text; } }
        public string ScoreLabel { get { return scoreText.text; } }
        public string MovesLabel { get { return movesText.text; } }

        public static GameObject Create(RectTransform parent, int number)
        {
            RectTransform r = Kit.Rect("GameScreen", parent).Stretch();
            GameScreen g = r.gameObject.AddComponent<GameScreen>();
            g.root = r;
            g.levelNumber = number;
            g.Build();
            return r.gameObject;
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            art = Kit.Art;
            audioMgr = GameApp.I.Audio;
            progress = GameApp.I.Progress;
            level = LevelDatabase.Get(levelNumber);
            int seed = level.BaseSeed + Random.Range(0, 100000);
            session = new GameSession(level, seed);

            BuildBoard();
            BuildHud();
            BuildObjectives();
            BuildBottomBar();
            RefreshAll(true);
            StartCoroutine(IntroRoutine());
        }

        // Layout follows the reference screen, in 1080x1920 frame units measured from the top-left.
        // The HUD hangs from the top edge and the booster row stands on the bottom edge, so taller
        // phones simply get more room around the board.
        const float BottomBarTop = 1660f;          // frame y where the bottom bar's rect starts
        const float MarkerA = 0.3f, MarkerB = 0.75f; // milestone markers on the target bar

        /// <summary>Places a child of a top-left-origin container at frame coordinates.</summary>
        static RectTransform At(RectTransform r, float left, float top, float w, float h)
        {
            r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(left + w * 0.5f, -(top + h * 0.5f));
            return r;
        }

        static readonly Color LabelTop = new Color(1f, 0.95f, 0.62f);
        static readonly Color LabelBottom = new Color(1f, 0.66f, 0.16f);
        static readonly Color LabelInk = new Color(0.24f, 0.08f, 0.02f);

        void BuildHud()
        {
            RectTransform hud = Kit.Rect("HUD", root);
            hud.anchorMin = hud.anchorMax = new Vector2(0.5f, 1f);
            hud.pivot = new Vector2(0.5f, 1f);
            hud.sizeDelta = new Vector2(1080, 240);
            hud.anchoredPosition = Vector2.zero;

            At(Kit.Image("Plank", hud, art.HudPlank).rectTransform, 10, -4, 1060, 220);

            // Level badge: "Level" on the orange banner, number on the purple shield.
            At(Kit.Image("LevelBadge", hud, art.LevelBadge).rectTransform, 76, 18, 220, 210);
            Text lvl = Kit.Text("LevelLabel", hud, "Level", 40, Color.white, TextAnchor.MiddleCenter, 3f, LabelInk, LabelTop, LabelBottom, false);
            At(lvl.rectTransform, 96, 32, 180, 50);
            levelText = Kit.Text("Level", hud, levelNumber.ToString(), 74, Kit.TextCream, TextAnchor.MiddleCenter, 5f, new Color(0.2f, 0.06f, 0.3f));
            At(levelText.rectTransform, 130, 82, 140, 90);

            // Target bar with milestone markers.
            Text tLabel = Kit.Text("TargetLabel", hud, "Target", 46, Color.white, TextAnchor.MiddleCenter, 4f, LabelInk, LabelTop, LabelBottom);
            At(tLabel.rectTransform, 365, 32, 300, 60);
            Image back = Kit.Image("BarBack", hud, art.BarBack, null, true);
            At(back.rectTransform, 345, 92, 340, 58);
            RectTransform fillArea = At(Kit.Rect("FillArea", hud), 355, 102, 320, 38);
            barFill = Kit.Image("BarFill", fillArea, art.BarFill, null, true).rectTransform;
            barFillB = Kit.Image("BarFillOrange", fillArea, art.BarFillOrange, null, true).rectTransform;
            foreach (RectTransform f in new[] { barFill, barFillB })
            {
                f.pivot = new Vector2(0f, 0.5f);
                f.anchorMin = Vector2.zero;
                f.anchorMax = new Vector2(0.1f, 1f);
                f.offsetMin = f.offsetMax = Vector2.zero;
            }
            Image shine = Kit.Image("Shine", fillArea, art.SoftDot, new Color(1f, 0.9f, 0.6f, 0f));
            shine.rectTransform.Place(new Vector2(0f, 0.5f), Vector2.zero, new Vector2(80, 80));
            shine.gameObject.AddComponent<BarShine>().Init(barFill, shine);
            markerA = Kit.Image("MarkerCandy", hud, art.Treats[1]).rectTransform;
            At(markerA, 355 + 320 * MarkerA - 23, 98, 46, 46);
            markerB = Kit.Image("MarkerSkull", hud, art.Treats[5]).rectTransform;
            At(markerB, 355 + 320 * MarkerB - 20, 72, 40, 40);
            Image markerC = Kit.Image("MarkerPumpkin", hud, art.Treats[0]);
            At(markerC.rectTransform, 355 + 320 * MarkerB - 16, 128, 32, 32);
            targetText = Kit.Text("Target", hud, "", 26, Kit.TextCream, TextAnchor.MiddleRight, 2f, new Color(0.08f, 0.03f, 0.14f), null, null, false);
            At(targetText.rectTransform, 520, 102, 150, 38);

            // Score readout and the gear (pause / settings).
            Text sLabel = Kit.Text("ScoreLabel", hud, "Score", 46, Color.white, TextAnchor.MiddleCenter, 4f, LabelInk, LabelTop, LabelBottom);
            At(sLabel.rectTransform, 700, 32, 280, 60);
            At(Kit.Image("ScorePill", hud, art.InsetPill, null, true).rectTransform, 745, 96, 190, 56);
            At(Kit.Image("ScorePumpkin", hud, art.Treats[0]).rectTransform, 712, 84, 80, 80);
            scoreText = Kit.Text("Score", hud, "0", 48, Kit.TextCream, TextAnchor.MiddleLeft, 4f, new Color(0.16f, 0.06f, 0.02f));
            At(scoreText.rectTransform, 800, 96, 135, 56);

            Button gear = Kit.Button("Gear", hud, art.GearButton, new Vector2(88, 88), OpenPause);
            At((RectTransform)gear.transform, 948, 74, 88, 88);
        }

        void BuildObjectives()
        {
            int n = session.Objectives.Count;
            if (n == 0) return;
            // Collection goals sit in a slim pill under the score, clear of the moon and the house.
            RectTransform row = Kit.Rect("Objectives", root);
            float width = 40 + n * 150;
            row.anchorMin = row.anchorMax = new Vector2(1f, 1f);
            row.pivot = new Vector2(1f, 1f);
            row.sizeDelta = new Vector2(width, 84);
            row.anchoredPosition = new Vector2(-24, -228);
            Kit.Image("Plate", row, art.InsetPill, new Color(1, 1, 1, 0.9f), true).rectTransform.Stretch();
            for (int i = 0; i < n; i++)
            {
                ObjectiveChip c = new ObjectiveChip();
                c.Objective = session.Objectives[i];
                c.Rt = Kit.Rect("Goal", row);
                c.Rt.Place(new Vector2(0f, 0.5f), new Vector2(20 + 75 + i * 150, 0), new Vector2(150, 84));
                Image icon = Kit.Image("Icon", c.Rt, art.Treats[Mathf.Clamp(c.Objective.Color, 0, 5)]);
                icon.preserveAspect = true;
                icon.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(36, 0), new Vector2(62, 62));
                c.Count = Kit.Text("Count", c.Rt, "", 38, Color.white, TextAnchor.MiddleLeft, 3f);
                c.Count.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(112, 0), new Vector2(80, 50));
                c.Check = Kit.Image("Check", c.Rt, art.IconCheck);
                c.Check.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(104, 0), new Vector2(52, 52));
                c.Check.enabled = false;
                chips.Add(c);
            }
        }

        void BuildBoard()
        {
            // The holder spans frame y 470..1375 at 1080x1920 (board centre y = 922, as in the reference)
            // and grows on taller screens; FitInside shrinks the board only if it ever gets too small.
            boardHolder = Kit.Rect("BoardHolder", root);
            boardHolder.anchorMin = new Vector2(0f, 0f);
            boardHolder.anchorMax = new Vector2(1f, 1f);
            boardHolder.offsetMin = new Vector2(0, 1920 - 1375);
            boardHolder.offsetMax = new Vector2(0, -470);
            board = BoardView.Create(boardHolder, session, art, 800f);
            if (levelNumber <= 2) board.HintDelay = 2.5f;
            board.StepPlayed += OnStepPlayed;
            board.MoveFinished += OnMoveFinished;
            board.MoveBegan += () => { if (movesText != null) movesText.text = session.MovesLeft.ToString(); };
            boardHolder.gameObject.AddComponent<FitInside>().Init((RectTransform)board.transform,
                new Vector2(UiPainter.FrameSize, UiPainter.FrameSize));

            helpText = Kit.Text("Help", root, "", 42, Kit.TextCream, TextAnchor.MiddleCenter, 4f);
            helpText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0, 1920 - 1418), new Vector2(1000, 60));
            helpText.enabled = false;
        }

        void BuildBottomBar()
        {
            RectTransform bar = Kit.Rect("BottomBar", root);
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.sizeDelta = new Vector2(1080, 1920 - BottomBarTop);
            bar.anchoredPosition = Vector2.zero;

            float[] xs = { 146, 345, 540, 736 };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                BoosterSlot s = new BoosterSlot();
                s.Kind = (BoosterKind)i;
                s.Halo = Kit.Image("Halo", bar, art.SoftDot, new Color(1f, 0.85f, 0.4f, 0f));
                At(s.Halo.rectTransform, xs[i] - 140, 1830 - 140 - BottomBarTop, 280, 280);
                s.Button = Kit.Button("Booster" + i, bar, art.BoosterOrbs[i], new Vector2(176, 176), () => OnBoosterClicked(index));
                s.Rt = At((RectTransform)s.Button.transform, xs[i] - 88, 1742 - BottomBarTop, 176, 176);
                Image icon = Kit.Image("Icon", s.Rt, art.BoosterIcons[i]);
                icon.rectTransform.Stretch(18, 18, 18, 18);
                s.Badge = Kit.Image("Badge", s.Rt, art.CountBadge);
                s.Badge.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(62, 64), new Vector2(64, 64));
                s.Count = Kit.Text("Count", s.Badge.transform, "0", 32, Color.white, TextAnchor.MiddleCenter, 3f, new Color(0.3f, 0.08f, 0.02f));
                s.Count.rectTransform.Stretch(0, 3, 0, 0);
                slots.Add(s);
            }

            // Big jack-o'-lantern move counter; the number rides on an orange badge like the boosters'.
            RectTransform movesRoot = At(Kit.Rect("Moves", bar), 830, 1712 - BottomBarTop, 220, 220);
            Image glow = Kit.Image("Glow", movesRoot, art.SoftDot, new Color(1f, 0.55f, 0.1f, 0.45f));
            glow.rectTransform.Stretch(-50, -50, -50, -50);
            glow.gameObject.AddComponent<Pulse>();
            movesPumpkin = Kit.Image("Pumpkin", movesRoot, art.Treats[0]);
            movesPumpkin.preserveAspect = true;
            movesPumpkin.rectTransform.Stretch();
            movesBadge = Kit.Image("MovesBadge", movesRoot, art.CountBadge).rectTransform;
            movesBadge.Place(new Vector2(0.5f, 0.5f), new Vector2(-60, 62), new Vector2(88, 88));
            movesText = Kit.Text("MovesCount", movesBadge, "0", 42, Color.white, TextAnchor.MiddleCenter, 3f, new Color(0.3f, 0.08f, 0.02f));
            movesText.rectTransform.Stretch(0, 4, 0, 0);
        }

        // ------------------------------------------------------------------ HUD refresh

        void RefreshAll(bool instant)
        {
            targetText.text = Kit.Num(level.TargetScore);
            if (instant) displayedScore = session.Score;
            scoreText.text = Kit.Num(displayedScore);
            movesText.text = session.MovesLeft.ToString();
            foreach (ObjectiveChip c in chips)
            {
                if (instant) c.Shown = c.Objective.Collected;
                UpdateChip(c);
            }
            RefreshBoosters();
        }

        void UpdateChip(ObjectiveChip c)
        {
            int left = Mathf.Max(0, c.Objective.Required - c.Shown);
            c.Count.text = left.ToString();
            bool done = left == 0;
            if (done && !c.Check.enabled)
            {
                c.Check.enabled = true;
                c.Count.enabled = false;
                Tween.Scale(c.Check.transform, Vector3.one * 2f, Vector3.one, 0.35f, Ease.OutBack, 0f, false);
                if (audioMgr != null) audioMgr.Play(Sfx.Star, 1.3f, 0.7f);
            }
        }

        void RefreshBoosters()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                BoosterSlot s = slots[i];
                int count = progress.Boosters[i];
                s.Count.text = count > 0 ? count.ToString() : "+";
                s.Badge.color = count > 0 ? Color.white : new Color(0.6f, 0.6f, 0.6f);
                s.Button.GetComponent<Image>().color = count > 0 ? Color.white : new Color(0.65f, 0.6f, 0.7f);
            }
        }

        void Update()
        {
            // Smooth target bar
            float target = level.TargetScore <= 0 ? 1f : Mathf.Clamp01(displayedScore / (float)level.TargetScore);
            shownProgress = Mathf.Lerp(shownProgress, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f));
            // Per-frame UI writes are skipped once everything has settled, so an idle HUD costs no canvas rebuilds.
            if (Mathf.Abs(shownProgress - barShown) > 0.0005f) UpdateBar();
            UpdateWarnings();

            if (BackPressed() && !ended)
            {
                if (activeBooster >= 0) CancelBooster();
                else if (openPopup == null) OpenPause();
            }
        }

        float barShown = -1f;
        bool lowShown, haloShown;

        void UpdateBar()
        {
            barShown = shownProgress;
            float pA = Mathf.Max(0.1f, Mathf.Min(shownProgress, MarkerA));
            barFill.anchorMax = new Vector2(pA, 1f);
            bool orange = shownProgress > MarkerA + 0.02f;
            barFillB.gameObject.SetActive(orange);
            if (orange)
            {
                barFillB.anchorMin = new Vector2(MarkerA - 0.06f, 0f);
                barFillB.anchorMax = new Vector2(Mathf.Max(MarkerA + 0.06f, shownProgress), 1f);
                barFillB.offsetMin = barFillB.offsetMax = Vector2.zero;
            }
            if (!passedA && shownProgress >= MarkerA) { passedA = true; Tween.Punch(markerA, 0.35f, 0.35f, false); }
            if (!passedB && shownProgress >= MarkerB) { passedB = true; Tween.Punch(markerB, 0.35f, 0.35f, false); }
        }

        void UpdateWarnings()
        {
            // Low-move warning
            bool low = session.State == SessionState.Playing && session.MovesLeft <= 5;
            if (!low && !lowShown && !haloShown && activeBooster < 0) return;
            lowShown = low;
            haloShown = activeBooster >= 0;
            float pulse = low ? 1f + Mathf.Max(0f, Mathf.Sin(Time.time * 7f)) * 0.08f : 1f;
            movesBadge.localScale = new Vector3(pulse, pulse, 1f);
            movesPumpkin.color = low ? Color.Lerp(Color.white, new Color(1f, 0.6f, 0.55f), Mathf.Max(0f, Mathf.Sin(Time.time * 7f))) : Color.white;

            // Booster halo
            for (int i = 0; i < slots.Count; i++)
            {
                float a = i == activeBooster ? 0.55f + Mathf.Sin(Time.unscaledTime * 6f) * 0.2f : 0f;
                slots[i].Halo.color = new Color(1f, 0.85f, 0.4f, a);
            }
        }

        static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.Keyboard k = UnityEngine.InputSystem.Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#else
            return false;
#endif
        }

        // ------------------------------------------------------------------ flow

        IEnumerator IntroRoutine()
        {
            board.InputEnabled = false;
            board.PlayIntro();
            yield return new WaitForSeconds(0.25f);
            string goal = "Score " + Kit.Num(level.TargetScore);
            if (session.Objectives.Count > 0) goal += " + collect the treats";
            board.Fx.Banner("Level " + levelNumber, Kit.GoldTop, Kit.Orange, 140, 0.9f);
            ShowHelp(goal + " in " + level.Moves + " moves", 2.6f);
            yield return new WaitForSeconds(1.2f);
            board.InputEnabled = true;
        }

        void ShowHelp(string text, float seconds)
        {
            helpText.text = text;
            helpText.enabled = true;
            helpText.color = Kit.TextCream;
            if (seconds > 0f) StartCoroutine(HideHelpAfter(text, seconds));
        }

        IEnumerator HideHelpAfter(string text, float seconds)
        {
            yield return new WaitForSeconds(seconds);
            if (helpText.text == text && activeBooster < 0) helpText.enabled = false;
        }

        void OnStepPlayed(CascadeStep step)
        {
            displayedScore += step.Score;
            scoreText.text = Kit.Num(displayedScore);
            Tween.Punch(scoreText.transform, 0.12f, 0.2f, false);
            foreach (ClearedPiece cl in step.Cleared)
            {
                if (!cl.Piece.IsMatchable) continue;
                foreach (ObjectiveChip c in chips)
                {
                    if (c.Objective.Color != cl.Piece.Color || c.Shown >= c.Objective.Required) continue;
                    c.Shown++;
                    UpdateChip(c);
                    FlyToChip(cl.Cell, c);
                }
            }
        }

        void FlyToChip(Cell from, ObjectiveChip chip)
        {
            Image fly = Kit.Image("Fly", root, art.Treats[Mathf.Clamp(chip.Objective.Color, 0, 5)]);
            RectTransform r = fly.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(board.CellSize * 0.8f, board.CellSize * 0.8f);
            Vector3 start = board.WorldPos(from);
            Vector3 end = chip.Rt.TransformPoint(new Vector3(-50, 0, 0));
            r.position = start;
            Vector3 mid = Vector3.Lerp(start, end, 0.5f) + (end - start).magnitude * 0.25f * Vector3.up;
            Tween.Run(r, 0.55f, k =>
            {
                if (r == null) return;
                Vector3 a = Vector3.Lerp(start, mid, k), b = Vector3.Lerp(mid, end, k);
                r.position = Vector3.Lerp(a, b, k);
                float s = Mathf.Lerp(1f, 0.6f, k);
                r.localScale = new Vector3(s, s, 1f);
            }, Ease.InOutSine, 0f, false, () =>
            {
                if (r != null) Destroy(r.gameObject);
                if (chip.Rt != null) Tween.Punch(chip.Rt, 0.2f, 0.25f, false);
            });
        }

        void OnMoveFinished(MoveResult r)
        {
            displayedScore = session.State == SessionState.Won ? session.Score - session.LeftoverBonus : session.Score;
            RefreshAll(false);
            foreach (ObjectiveChip c in chips)
            {
                c.Shown = c.Objective.Collected;
                UpdateChip(c);
            }
            Tween.Punch(movesText.transform, 0.2f, 0.25f, false);

            if (session.State == SessionState.Won) StartCoroutine(WinRoutine());
            else if (session.State == SessionState.Lost) StartCoroutine(LoseRoutine());
        }

        IEnumerator WinRoutine()
        {
            ended = true;
            CancelBooster();
            board.InputEnabled = false;
            yield return new WaitForSeconds(0.3f);
            audioMgr.Play(Sfx.Win);
            board.Fx.Banner("Level Complete!", new Color(0.9f, 1f, 0.65f), new Color(0.3f, 0.75f, 0.1f), 120, 1.0f);
            Rect area = ((RectTransform)board.Fx.transform).rect;
            board.Fx.Confetti(area, 90);
            yield return new WaitForSeconds(1.2f);

            // Leftover moves turn into bonus points, one pumpkin at a time.
            int bonus = session.LeftoverBonus;
            int moves = session.MovesLeft;
            if (moves > 0 && bonus > 0)
            {
                ShowHelp("Bonus for spare moves!", 0f);
                int per = bonus / moves;
                int given = 0;
                for (int i = moves; i > 0; i--)
                {
                    int add = i == 1 ? bonus - given : per;
                    given += add;
                    displayedScore += add;
                    movesText.text = (i - 1).ToString();
                    scoreText.text = Kit.Num(displayedScore);
                    Tween.Punch(movesPumpkin.transform, 0.15f, 0.2f, false);
                    audioMgr.Play(Sfx.Tick, 1f + (moves - i) * 0.05f, 0.8f);
                    float stepTime = Mathf.Clamp(1.6f / moves, 0.05f, 0.14f);
                    yield return new WaitForSeconds(stepTime);
                }
                helpText.enabled = false;
            }
            displayedScore = session.Score;
            scoreText.text = Kit.Num(displayedScore);

            int stars = session.Stars;
            bool firstClear = progress.Stars[levelNumber] == 0;
            bool newBest = session.Score > progress.BestScores[levelNumber] && progress.BestScores[levelNumber] > 0;
            progress.RecordWin(levelNumber, stars, session.Score);
            int reward = -1;
            if (firstClear || stars == 3)
            {
                reward = (levelNumber * 7 + stars) % 4;
                progress.Boosters[reward]++;
            }
            GameApp.I.Save();
            RefreshBoosters();
            yield return new WaitForSeconds(0.4f);

            openPopup = Popups.LevelComplete(levelNumber, session.Score, stars, newBest, reward,
                () => GameApp.I.PlayLevel(Mathf.Min(levelNumber + 1, LevelDatabase.Count)),
                () => GameApp.I.PlayLevel(levelNumber),
                () => GameApp.I.GoToLevelSelect());
        }

        IEnumerator LoseRoutine()
        {
            ended = true;
            CancelBooster();
            board.InputEnabled = false;
            yield return new WaitForSeconds(0.5f);
            audioMgr.Play(Sfx.Lose);
            string reason;
            if (!session.TargetReached)
                reason = "Only " + Kit.Num(session.Score) + " of " + Kit.Num(level.TargetScore) + " points";
            else
                reason = "Some treats are still missing!";
            openPopup = Popups.LevelFailed(levelNumber, reason, progress.Boosters[0], ContinueWithPotion,
                () => GameApp.I.PlayLevel(levelNumber),
                () => GameApp.I.GoToLevelSelect());
        }

        void ContinueWithPotion()
        {
            if (progress.Boosters[0] <= 0) return;
            progress.Boosters[0]--;
            GameApp.I.Save();
            session.Continue(GameSession.PotionMoves);
            ended = false;
            openPopup = null;
            board.InputEnabled = true;
            RefreshAll(false);
            PotionFx();
        }

        void PotionFx()
        {
            audioMgr.Play(Sfx.Booster, 1.1f);
            Tween.Punch(movesPumpkin.transform, 0.3f, 0.4f, false);
            board.Fx.Banner("+" + GameSession.PotionMoves + " Moves!", new Color(1f, 0.85f, 1f), new Color(0.85f, 0.25f, 0.8f), 120, 0.5f);
        }

        // ------------------------------------------------------------------ boosters

        void OnBoosterClicked(int index)
        {
            if (ended || session.State != SessionState.Playing || openPopup != null) return;
            if (activeBooster == index)
            {
                CancelBooster();
                return;
            }
            CancelBooster();
            BoosterSlot s = slots[index];
            if (progress.Boosters[index] <= 0)
            {
                audioMgr.Play(Sfx.Invalid);
                Tween.Punch(s.Rt, 0.15f, 0.25f, false);
                ShowHelp("No " + BoosterNames[index] + "s left - win levels with 3 stars to earn more!", 2.5f);
                return;
            }
            if (board.Busy) return;

            if (s.Kind == BoosterKind.Potion)
            {
                MoveResult r = session.UseBooster(BoosterKind.Potion, new Cell(0, 0));
                if (!r.Valid) return;
                progress.Boosters[index]--;
                GameApp.I.Save();
                RefreshAll(false);
                PotionFx();
                return;
            }

            activeBooster = index;
            ShowHelp(BoosterHelp[index] + "  (tap the orb again to cancel)", 0f);
            board.Deselect();
            board.TargetHandler = cell =>
            {
                int k = activeBooster;
                if (k < 0) return;
                if (board.UseBooster((BoosterKind)k, cell))
                {
                    progress.Boosters[k]--;
                    GameApp.I.Save();
                    CancelBooster();
                    RefreshBoosters();
                }
            };
        }

        void CancelBooster()
        {
            activeBooster = -1;
            if (board != null) board.TargetHandler = null;
            if (helpText != null) helpText.enabled = false;
        }

        // ------------------------------------------------------------------ pause & settings

        void OpenPause()
        {
            if (openPopup != null || ended) return;
            Time.timeScale = 0f;
            openPopup = Popups.Pause(levelNumber,
                () => { Time.timeScale = 1f; openPopup = null; },
                () => GameApp.I.PlayLevel(levelNumber),
                () => GameApp.I.GoToLevelSelect(),
                () => GameApp.I.GoToMainMenu());
        }

        void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }

    /// <summary>Uniformly scales a child so it fits inside this rect (keeps the square board fully visible on any screen).</summary>
    public class FitInside : MonoBehaviour
    {
        RectTransform child, self;
        Vector2 natural;

        public void Init(RectTransform target, Vector2 naturalSize)
        {
            child = target;
            natural = naturalSize;
            self = (RectTransform)transform;
            Apply();
        }

        Rect lastRect;

        void LateUpdate()
        {
            if (self != null && self.rect != lastRect) Apply();
        }

        void Apply()
        {
            if (child == null) return;
            Rect r = self.rect;
            lastRect = r;
            float s = Mathf.Min(1f, Mathf.Min(r.width / natural.x, r.height / natural.y));
            s = Mathf.Max(0.3f, s);
            child.localScale = new Vector3(s, s, 1f);
            child.anchoredPosition = Vector2.zero;
        }
    }

    /// <summary>Soft breathing alpha/scale for glows.</summary>
    public class Pulse : MonoBehaviour
    {
        public float Speed = 2.4f, Amount = 0.08f;
        Image img;
        float baseA;

        void Start()
        {
            img = GetComponent<Image>();
            baseA = img != null ? img.color.a : 1f;
        }

        void Update()
        {
            float k = Mathf.Sin(Time.unscaledTime * Speed);
            transform.localScale = Vector3.one * (1f + k * Amount);
            if (img != null)
            {
                Color c = img.color;
                c.a = baseA * (0.75f + 0.25f * k);
                img.color = c;
            }
        }
    }

    /// <summary>Glint riding the tip of the progress bar.</summary>
    public class BarShine : MonoBehaviour
    {
        RectTransform fill, self, parent;
        Image img;

        public void Init(RectTransform fillRect, Image image)
        {
            fill = fillRect;
            img = image;
            self = (RectTransform)transform;
            parent = (RectTransform)self.parent;
        }

        void Update()
        {
            if (fill == null) return;
            float w = parent.rect.width;
            float x = w * fill.anchorMax.x;
            self.anchoredPosition = new Vector2(x, 0);
            float a = fill.anchorMax.x > 0.05f ? 0.55f + Mathf.Sin(Time.unscaledTime * 5f) * 0.2f : 0f;
            img.color = new Color(1f, 0.92f, 0.6f, a);
        }
    }
}
