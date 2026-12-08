using System.Collections;
using System.Collections.Generic;
using SpookyTreats.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>
    /// End-to-end check of the PLAY button inside the running game (menu "Spooky Treats > Test Play Button").
    /// Taps go through the real EventSystem: a raycast at the button finds whatever is on top, exactly like a
    /// finger or mouse would, then pointer down / up / click events are sent to that object.
    /// Results are written to the Console as [SelfTest] PASS / FAIL lines.
    /// </summary>
    public class PlayButtonSelfTest : MonoBehaviour
    {
        const string RequestKey = "spooky_treats_selftest_request";
        readonly List<string> failures = new List<string>();
        int checks;

        public static void Request()
        {
            PlayerPrefs.SetInt(RequestKey, 1);
            PlayerPrefs.Save();
        }

        public static bool ConsumeRequest()
        {
            if (PlayerPrefs.GetInt(RequestKey, 0) != 1) return false;
            PlayerPrefs.DeleteKey(RequestKey);
            PlayerPrefs.Save();
            return true;
        }

        void Check(bool ok, string what)
        {
            checks++;
            if (ok) Debug.Log("[SelfTest] PASS " + what);
            else
            {
                Debug.LogError("[SelfTest] FAIL " + what);
                failures.Add(what);
            }
        }

        static IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                yield return null;
                t += Time.unscaledDeltaTime;
            }
        }

        static GameObject TopHit(Vector2 screenPoint)
        {
            EventSystem es = EventSystem.current;
            if (es == null) return null;
            PointerEventData ev = new PointerEventData(es);
            ev.position = screenPoint;
            List<RaycastResult> hits = new List<RaycastResult>();
            es.RaycastAll(ev, hits);
            return hits.Count > 0 ? hits[0].gameObject : null;
        }

        /// <summary>A full tap (down, up, click) delivered to whatever is on top at that point.</summary>
        static void Tap(Vector2 screenPoint)
        {
            GameObject top = TopHit(screenPoint);
            if (top == null) return;
            PointerEventData ev = new PointerEventData(EventSystem.current);
            ev.position = screenPoint;
            ev.button = PointerEventData.InputButton.Left;
            GameObject pressed = ExecuteEvents.ExecuteHierarchy(top, ev, ExecuteEvents.pointerDownHandler);
            GameObject clickTarget = ExecuteEvents.GetEventHandler<IPointerClickHandler>(top);
            if (pressed == null) pressed = clickTarget;
            if (pressed != null) ExecuteEvents.Execute(pressed, ev, ExecuteEvents.pointerUpHandler);
            if (clickTarget != null) ExecuteEvents.Execute(clickTarget, ev, ExecuteEvents.pointerClickHandler);
        }

        IEnumerator Start()
        {
            Debug.Log("[SelfTest] Play button test started.");
            GameApp app = GameApp.I;

            // 1. Main menu is up and the loading screen has faded away.
            MainMenuScreen menu = null;
            float t = 0f;
            while (t < 30f)
            {
                menu = Object.FindFirstObjectByType<MainMenuScreen>();
                if (menu != null && !app.IsTransitioning) break;
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            Check(menu != null, "main menu is shown");
            if (menu == null) { Finish(); yield break; }
            yield return Wait(1f);

            Check(EventSystem.current != null && EventSystem.current.GetComponent<BaseInputModule>() != null, "an EventSystem with an input module is active");
            Button play = menu.PlayButton;
            Check(play != null && play.interactable && play.onClick != null, "PLAY button exists, is interactable and has a click handler");
            if (play == null) { Finish(); yield break; }

            // 2. Nothing covers the button.
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, play.transform.position);
            GameObject top = TopHit(at);
            Check(top != null && top.transform.IsChildOf(play.transform),
                "PLAY is the top-most element under the pointer (hit: " + (top != null ? top.name : "nothing") + ")");

            // 3. Double tap, like an impatient player.
            int expectedLevel = app.CurrentLevel;
            Tap(at);
            Tap(at);
            Check(!play.interactable, "PLAY disables itself after the first tap");

            // 4. The gameplay screen opens.
            GameScreen game = null;
            t = 0f;
            while (t < 10f)
            {
                game = Object.FindFirstObjectByType<GameScreen>();
                if (game != null && !app.IsTransitioning) break;
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            Check(game != null, "tapping PLAY opened the gameplay screen");
            if (game == null) { Finish(); yield break; }
            Check(Object.FindObjectsByType<GameScreen>(FindObjectsSortMode.None).Length == 1, "exactly one game was started (double tap ignored)");
            Check(Object.FindFirstObjectByType<MainMenuScreen>() == null, "main menu was closed");
            Check(game.LevelNumber == expectedLevel, "started the current level (" + expectedLevel + "), got level " + game.LevelNumber);

            // 5. Board and HUD are ready to play.
            BoardView board = game.Board;
            GameSession session = game.Session;
            t = 0f;
            while ((board.Busy || !board.InputEnabled) && t < 10f)
            {
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            Check(!board.Busy && board.InputEnabled, "board finished its intro and accepts input");
            Check(session.State == SessionState.Playing, "session is in the Playing state");
            Check(board.PieceCount == session.Board.ActiveCellCount && board.PieceCount > 0,
                "every board cell shows a treat (" + board.PieceCount + "/" + session.Board.ActiveCellCount + ")");
            Check(game.TargetLabel.Contains(Kit.Num(session.Level.TargetScore)), "HUD shows the score target (" + game.TargetLabel + ")");
            Check(game.ScoreLabel == "0", "HUD shows the current score (" + game.ScoreLabel + ")");
            Check(game.MovesLabel == session.MovesLeft.ToString() && session.MovesLeft == session.Level.Moves, "HUD shows the moves counter (" + game.MovesLabel + ")");

            // 6. Swipe a real matching move through the EventSystem.
            Cell a, b;
            bool hasMove = session.Board.FindHint(out a, out b);
            Check(hasMove, "the board has a valid move");
            if (hasMove)
            {
                Vector2 pa = board.CellScreenPoint(a), pb = board.CellScreenPoint(b);
                GameObject boardHit = TopHit(pa);
                Check(boardHit == board.gameObject, "touches on the board reach the board (hit: " + (boardHit != null ? boardHit.name : "nothing") + ")");
                int movesBefore = session.MovesLeft;
                PointerEventData ev = new PointerEventData(EventSystem.current);
                ev.position = pa;
                ev.button = PointerEventData.InputButton.Left;
                ExecuteEvents.Execute(board.gameObject, ev, ExecuteEvents.pointerDownHandler);
                yield return null;
                ev.position = Vector2.Lerp(pa, pb, 0.5f);
                ExecuteEvents.Execute(board.gameObject, ev, ExecuteEvents.dragHandler);
                ev.position = pb;
                ExecuteEvents.Execute(board.gameObject, ev, ExecuteEvents.dragHandler);
                ExecuteEvents.Execute(board.gameObject, ev, ExecuteEvents.pointerUpHandler);
                yield return null;
                t = 0f;
                while (board.Busy && t < 15f)
                {
                    yield return null;
                    t += Time.unscaledDeltaTime;
                }
                Check(session.MovesLeft == movesBefore - 1, "the swipe was accepted and used one move");
                Check(session.Score > 0 && game.ScoreLabel == Kit.Num(session.Score), "the match scored points and the HUD updated (" + game.ScoreLabel + ")");
                Check(board.PieceCount == session.Board.ActiveCellCount, "the board refilled after the match");
            }

            Finish();
        }

        void Finish()
        {
            if (failures.Count == 0)
                Debug.Log("[SelfTest] ALL " + checks + " CHECKS PASSED: PLAY starts a fully playable game.");
            else
                Debug.LogError("[SelfTest] " + failures.Count + " of " + checks + " checks FAILED: " + string.Join("; ", failures.ToArray()));
            Destroy(this);
        }
    }
}
