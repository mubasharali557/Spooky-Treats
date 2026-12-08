using System;
using System.Collections;
using System.Collections.Generic;
using SpookyTreats.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpookyTreats.Game
{
    /// <summary>
    /// The playable board: stone frame, tiles, treats, swipe/tap input, hints and booster targeting.
    /// All rules live in <see cref="GameSession"/>; this view replays the recorded cascade steps.
    /// </summary>
    public class BoardView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public GameSession Session { get; private set; }
        public FxLayer Fx { get; private set; }
        public bool Busy { get; private set; }
        public bool InputEnabled = true;
        public float CellSize { get { return cell; } }

        /// <summary>When set, the next tap on a cell goes here instead of selecting (booster targeting).</summary>
        public Action<Cell> TargetHandler;

        public event Action MoveBegan;
        public event Action<CascadeStep> StepPlayed;
        public event Action<MoveResult> MoveFinished;

        /// <summary>Seconds of inactivity before a hint wiggles (shorter on the first levels).</summary>
        public float HintDelay = 5f;

        ArtLibrary art;
        AudioManager audioMgr;
        RectTransform root, content, piecesRoot;
        Image selectionImg;
        float cell;
        int W, H;
        PieceView[,] views;

        bool hasSelection;
        Cell selected;
        bool dragging;
        Cell downCell;
        Vector2 downLocal;
        float idle;
        bool hintShown;
        Cell hintA, hintB;

        // ------------------------------------------------------------------ construction

        public static BoardView Create(RectTransform parent, GameSession session, ArtLibrary art, float size)
        {
            RectTransform r = Kit.Rect("Board", parent);
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(size, size);
            // Own canvas (+ raycaster for its input): animating pieces then only rebuild the board, not the whole HUD.
            r.gameObject.AddComponent<Canvas>();
            r.gameObject.AddComponent<GraphicRaycaster>();
            Image catcher = r.gameObject.AddComponent<Image>();
            catcher.sprite = art.White;
            catcher.color = new Color(0, 0, 0, 0);
            catcher.raycastTarget = true;
            BoardView v = r.gameObject.AddComponent<BoardView>();
            v.root = r;
            v.art = art;
            v.Session = session;
            v.audioMgr = GameApp.I != null ? GameApp.I.Audio : null;
            v.Build(size);
            return v;
        }

        void Build(float size)
        {
            BoardModel b = Session.Board;
            W = b.Width;
            H = b.Height;
            cell = size / Mathf.Max(W, H);
            views = new PieceView[W, H];

            content = Kit.Rect("Content", root).Stretch();

            // The stone frame sprite is painted for an 800px grid; scale its border with the board.
            float frameOut = UiPainter.FrameBorder * size / 800f;
            Image backing = Kit.Image("Backing", content, art.White, new Color(0.05f, 0.03f, 0.12f, 0.6f));
            backing.rectTransform.Stretch(-8, -8, -8, -8);
            Image frame = Kit.Image("Frame", content, art.BoardFrame);
            frame.rectTransform.Stretch(-frameOut, -frameOut, -frameOut, -frameOut);

            RectTransform tiles = Kit.Rect("Tiles", content);
            tiles.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W * cell, H * cell));
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (!b.IsActive(x, y)) continue;
                    Image t = Kit.Image("Tile", tiles, (x + y) % 2 == 0 ? art.TileA : art.TileB);
                    t.rectTransform.Place(new Vector2(0.5f, 0.5f), Pos(x, y), new Vector2(cell * 1.02f, cell * 1.02f));
                }

            piecesRoot = Kit.Rect("Pieces", content);
            piecesRoot.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W * cell, H * cell));
            piecesRoot.gameObject.AddComponent<RectMask2D>();

            selectionImg = Kit.Image("Selection", piecesRoot, art.Selection);
            selectionImg.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(cell * 1.15f, cell * 1.15f));
            selectionImg.enabled = false;

            // Cobwebs tucked into all four inner corners, as in the reference.
            for (int corner = 0; corner < 4; corner++)
            {
                int sx = corner % 2, sy = corner < 2 ? 1 : 0;
                Image web = Kit.Image("Cobweb", content, art.Cobweb, new Color(1f, 1f, 1f, 0.75f));
                RectTransform wr = web.rectTransform;
                wr.anchorMin = wr.anchorMax = new Vector2(sx, sy);
                wr.pivot = new Vector2(0f, 1f);
                wr.anchoredPosition = Vector2.zero;
                wr.sizeDelta = new Vector2(cell * 0.84f, cell * 0.84f);
                wr.localScale = new Vector3(sx == 0 ? 1f : -1f, sy == 1 ? 1f : -1f, 1f);
            }

            Fx = FxLayer.Create(content, art, content);

            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    if (b.IsActive(x, y) && !b[x, y].IsEmpty) views[x, y] = NewView(b[x, y], Pos(x, y));
        }

        PieceView NewView(Piece p, Vector2 pos)
        {
            PieceView v = PieceView.Create(piecesRoot, art, cell);
            v.Set(p);
            v.Snap(pos);
            return v;
        }

        public Vector2 Pos(float x, float y)
        {
            return new Vector2((x - (W - 1) * 0.5f) * cell, (y - (H - 1) * 0.5f) * cell);
        }

        public Vector2 Pos(Cell c) { return Pos(c.X, c.Y); }

        /// <summary>Screen-pixel position of a cell's centre (overlay canvas).</summary>
        public Vector2 CellScreenPoint(Cell c) { return RectTransformUtility.WorldToScreenPoint(null, WorldPos(c)); }

        /// <summary>Number of treats currently shown.</summary>
        public int PieceCount
        {
            get
            {
                int n = 0;
                foreach (PieceView v in views) if (v != null) n++;
                return n;
            }
        }

        /// <summary>Converts a board position to the coordinate space of another RectTransform (for HUD fly-to effects).</summary>
        public Vector3 WorldPos(Cell c) { return piecesRoot.TransformPoint(Pos(c)); }

        void Play(Sfx s, float pitch = 1f, float vol = 1f)
        {
            if (audioMgr != null) audioMgr.Play(s, pitch, vol);
        }

        // ------------------------------------------------------------------ intro

        /// <summary>Treats rain into the board at level start.</summary>
        public void PlayIntro()
        {
            StartCoroutine(IntroRoutine());
        }

        IEnumerator IntroRoutine()
        {
            Busy = true;
            float longest = 0f;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    PieceView v = views[x, y];
                    if (v == null) continue;
                    v.Snap(Pos(x, y + H + 1));
                    float d = v.FallTo(Pos(x, y), y * 0.05f + x * 0.025f + 0.15f);
                    longest = Mathf.Max(longest, d);
                }
            yield return new WaitForSeconds(longest * 0.6f);
            Play(Sfx.Land, 1f, 0.7f);
            yield return new WaitForSeconds(longest * 0.4f);
            Busy = false;
        }

        // ------------------------------------------------------------------ input

        bool CanInput
        {
            get { return InputEnabled && !Busy && Session.State == SessionState.Playing && Time.timeScale > 0f; }
        }

        bool LocalPoint(PointerEventData e, out Vector2 local)
        {
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(piecesRoot, e.position, e.pressEventCamera, out local);
        }

        Cell CellAt(Vector2 local)
        {
            int x = Mathf.RoundToInt(local.x / cell + (W - 1) * 0.5f);
            int y = Mathf.RoundToInt(local.y / cell + (H - 1) * 0.5f);
            return new Cell(x, y);
        }

        public void OnPointerDown(PointerEventData e)
        {
            idle = 0f;
            ClearHint();
            if (!CanInput) return;
            Vector2 local;
            if (!LocalPoint(e, out local)) return;
            Cell c = CellAt(local);
            if (!Session.Board.IsActive(c)) return;

            if (TargetHandler != null)
            {
                Action<Cell> h = TargetHandler;
                h(c);
                return;
            }

            if (hasSelection && selected.IsAdjacent(c))
            {
                Cell from = selected;
                Deselect();
                BeginSwap(from, c);
                return;
            }
            if (hasSelection && selected.Equals(c))
            {
                Deselect();
                return;
            }
            Select(c);
            dragging = true;
            downCell = c;
            downLocal = local;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!dragging || !CanInput) return;
            Vector2 local;
            if (!LocalPoint(e, out local)) return;
            Vector2 d = local - downLocal;
            if (d.magnitude < cell * 0.38f) return;
            dragging = false;
            Cell target = Mathf.Abs(d.x) > Mathf.Abs(d.y)
                ? new Cell(downCell.X + (d.x > 0 ? 1 : -1), downCell.Y)
                : new Cell(downCell.X, downCell.Y + (d.y > 0 ? 1 : -1));
            Deselect();
            if (Session.Board.IsActive(target)) BeginSwap(downCell, target);
        }

        public void OnPointerUp(PointerEventData e) { dragging = false; }

        void Select(Cell c)
        {
            Deselect();
            PieceView v = views[c.X, c.Y];
            if (v == null) return;
            hasSelection = true;
            selected = c;
            v.SetSelected(true);
            selectionImg.enabled = true;
            selectionImg.rectTransform.anchoredPosition = Pos(c);
            selectionImg.transform.SetAsFirstSibling();
            Play(Sfx.Pop, 1.2f, 0.5f);
        }

        public void Deselect()
        {
            if (hasSelection)
            {
                PieceView v = views[selected.X, selected.Y];
                if (v != null) v.SetSelected(false);
            }
            hasSelection = false;
            selectionImg.enabled = false;
        }

        // ------------------------------------------------------------------ hints

        void ClearHint()
        {
            if (!hintShown) return;
            hintShown = false;
            SetHint(hintA, false);
            SetHint(hintB, false);
        }

        void SetHint(Cell c, bool on)
        {
            if (!Session.Board.InBounds(c.X, c.Y)) return;
            PieceView v = views[c.X, c.Y];
            if (v != null) v.SetHint(on);
        }

        void Update()
        {
            if (selectionImg.enabled)
            {
                float a = 0.75f + Mathf.Sin(Time.time * 8f) * 0.25f;
                selectionImg.color = new Color(1, 1, 1, a);
            }

            if (!CanInput || TargetHandler != null)
            {
                idle = 0f;
                if (Busy) ClearHint();
                return;
            }
            idle += Time.deltaTime;
            if (!hintShown && idle > HintDelay)
            {
                Cell a, b;
                if (Session.Board.FindHint(out a, out b))
                {
                    hintA = a;
                    hintB = b;
                    hintShown = true;
                    SetHint(a, true);
                    SetHint(b, true);
                }
                idle = 0f;
            }
        }

        // ------------------------------------------------------------------ moves

        void BeginSwap(Cell a, Cell b)
        {
            ClearHint();
            StartCoroutine(SwapRoutine(a, b));
        }

        IEnumerator SwapRoutine(Cell a, Cell b)
        {
            PieceView va = views[a.X, a.Y], vb = views[b.X, b.Y];
            if (va == null || vb == null) yield break;
            Busy = true;
            Play(Sfx.Swap);
            MoveResult r = Session.Swap(a, b);

            va.transform.SetAsLastSibling();
            va.MoveTo(Pos(b), 0.17f, Ease.InOutSine);
            vb.MoveTo(Pos(a), 0.17f, Ease.InOutSine);
            yield return new WaitForSeconds(0.18f);

            if (!r.Valid)
            {
                Play(Sfx.Invalid);
                va.MoveTo(Pos(a), 0.2f, Ease.OutBack);
                vb.MoveTo(Pos(b), 0.2f, Ease.OutBack);
                yield return new WaitForSeconds(0.2f);
                va.Boing(0.18f);
                vb.Boing(0.18f);
                Busy = false;
                yield break;
            }

            views[a.X, a.Y] = vb;
            views[b.X, b.Y] = va;
            if (MoveBegan != null) MoveBegan();
            yield return PlaySteps(r);
            Busy = false;
            if (MoveFinished != null) MoveFinished(r);
        }

        /// <summary>Applies a targeted booster through the session and animates it. Returns false if it could not be used there.</summary>
        public bool UseBooster(BoosterKind kind, Cell target)
        {
            if (Busy || Session.State != SessionState.Playing) return false;
            MoveResult r = Session.UseBooster(kind, target);
            if (!r.Valid) return false;
            ClearHint();
            Deselect();
            StartCoroutine(BoosterRoutine(r));
            return true;
        }

        IEnumerator BoosterRoutine(MoveResult r)
        {
            Busy = true;
            if (MoveBegan != null) MoveBegan();
            yield return PlaySteps(r);
            Busy = false;
            if (MoveFinished != null) MoveFinished(r);
        }

        IEnumerator PlaySteps(MoveResult r)
        {
            foreach (CascadeStep step in r.Steps)
            {
                if (step.Chain >= 2) Fx.ComboBanner(step.Chain);

                // 1. special effects
                bool anyEffect = false;
                foreach (EffectEvent e in step.Effects)
                {
                    PlayEffect(e, step);
                    anyEffect = true;
                }
                if (anyEffect) yield return new WaitForSeconds(0.16f);

                // 2. clears
                bool matchedSound = false;
                int index = 0;
                foreach (ClearedPiece cl in step.Cleared)
                {
                    PieceView v = views[cl.Cell.X, cl.Cell.Y];
                    if (v == null) continue;
                    views[cl.Cell.X, cl.Cell.Y] = null;
                    Color c = cl.Piece.IsMatchable ? Kit.TreatColor(cl.Piece.Color) : new Color(0.85f, 0.65f, 1f);
                    Fx.Burst(Pos(cl.Cell), c, cl.FromMatch ? 10 : 7, 420f, cell * 0.24f);
                    v.Pop(cl.FromMatch ? 0f : Mathf.Min(0.12f, index * 0.004f));
                    if (cl.FromMatch) matchedSound = true;
                    index++;
                }
                if (matchedSound || step.Cleared.Count > 0)
                    Play(Sfx.Match, 1f + Mathf.Min(step.Chain - 1, 8) * 0.07f);

                foreach (ScorePopup pop in step.Popups)
                {
                    Color c = pop.Color >= 0 ? Kit.TreatColor(pop.Color) : Kit.Orange;
                    Fx.FloatText(Pos(pop.X, pop.Y), "+" + pop.Points, c, pop.Points >= 500 ? 78 : 62);
                }
                if (StepPlayed != null) StepPlayed(step);
                yield return new WaitForSeconds(0.2f);

                // 3. newly created specials
                foreach (CreatedPiece cp in step.Created)
                {
                    PieceView v = views[cp.Cell.X, cp.Cell.Y];
                    if (v == null)
                    {
                        v = NewView(cp.Piece, Pos(cp.Cell));
                        views[cp.Cell.X, cp.Cell.Y] = v;
                    }
                    v.Set(cp.Piece);
                    v.Boing(0.35f);
                    Color c = cp.Piece.Special == SpecialType.Rainbow ? new Color(0.8f, 0.6f, 1f) : Kit.TreatColor(cp.Piece.Color);
                    Fx.Ring(Pos(cp.Cell), c, cell * 2.2f);
                    Fx.Sparkles(Pos(cp.Cell), cell * 0.6f, 8, Color.white);
                    Play(Sfx.Special);
                }
                if (step.Created.Count > 0) yield return new WaitForSeconds(0.12f);

                // 4. gravity and refill
                yield return PlayFalls(step.Falls);
            }

            if (r.Shuffled) yield return ShuffleRoutine();
            Sync(true);
        }

        IEnumerator PlayFalls(List<FallMove> falls)
        {
            if (falls.Count == 0) yield break;
            PieceView[,] next = (PieceView[,])views.Clone();
            foreach (FallMove f in falls)
                if (!f.Spawned) next[f.X, f.FromY] = null;

            float longest = 0f;
            int[] spawnedInColumn = new int[W];
            foreach (FallMove f in falls)
            {
                PieceView v;
                float delay = f.X * 0.012f;
                if (f.Spawned)
                {
                    v = NewView(f.Piece, Pos(f.X, f.FromY));
                    delay += 0.03f + spawnedInColumn[f.X] * 0.01f;
                    spawnedInColumn[f.X]++;
                }
                else
                {
                    v = views[f.X, f.FromY];
                    if (v == null) continue;
                }
                next[f.X, f.ToY] = v;
                longest = Mathf.Max(longest, v.FallTo(Pos(f.X, f.ToY), delay));
            }
            views = next;
            yield return new WaitForSeconds(Mathf.Max(0.05f, longest - 0.14f));
            Play(Sfx.Land, UnityEngine.Random.Range(0.95f, 1.08f), 0.6f);
            yield return new WaitForSeconds(0.08f);
        }

        IEnumerator ShuffleRoutine()
        {
            Fx.Banner("Shuffle!", new Color(0.8f, 0.95f, 1f), new Color(0.45f, 0.35f, 1f), 120, 0.6f);
            Play(Sfx.Booster);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    if (views[x, y] != null) views[x, y].MoveTo(Vector2.zero, 0.3f, Ease.InBack);
            yield return new WaitForSeconds(0.34f);
            Sync(false);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    if (views[x, y] != null)
                    {
                        views[x, y].Snap(Vector2.zero);
                        views[x, y].MoveTo(Pos(x, y), 0.4f, Ease.OutBack);
                    }
            yield return new WaitForSeconds(0.42f);
        }

        /// <summary>Makes the views match the model exactly (safety net after every move and after shuffles).</summary>
        void Sync(bool snap)
        {
            BoardModel b = Session.Board;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    PieceView v = views[x, y];
                    Piece p = b[x, y];
                    if (!b.IsActive(x, y) || p.IsEmpty)
                    {
                        if (v != null) Destroy(v.gameObject);
                        views[x, y] = null;
                        continue;
                    }
                    if (v == null)
                    {
                        v = NewView(p, Pos(x, y));
                        views[x, y] = v;
                        v.Boing(0.3f);
                    }
                    else if (v.Piece.Color != p.Color || v.Piece.Special != p.Special)
                    {
                        v.Set(p);
                    }
                    if (snap) v.Snap(Pos(x, y));
                }
        }

        // ------------------------------------------------------------------ effects

        void PlayEffect(EffectEvent e, CascadeStep step)
        {
            Vector2 pos = Pos(e.Cell);
            Color c = e.Color >= 0 && e.Color < CandyPainter.Theme.Length ? Kit.TreatColor(e.Color) : new Color(1f, 0.85f, 0.4f);
            float span = Mathf.Max(W, H) * cell;
            switch (e.Type)
            {
                case EffectType.LineH:
                    Fx.Beam(new Vector2(0, pos.y), true, W * cell, c);
                    Fx.Shake(8f, 0.2f);
                    Play(Sfx.Line);
                    break;
                case EffectType.LineV:
                    Fx.Beam(new Vector2(pos.x, 0), false, H * cell, c);
                    Fx.Shake(8f, 0.2f);
                    Play(Sfx.Line);
                    break;
                case EffectType.Bomb:
                    Fx.Flash(pos, new Color(1f, 0.75f, 0.3f, 0.9f), cell * 4.5f);
                    Fx.Ring(pos, c, cell * 3.6f);
                    Fx.Burst(pos, c, 18, 650f, cell * 0.28f);
                    Fx.Shake(16f, 0.28f);
                    Play(Sfx.Bomb);
                    break;
                case EffectType.BigBomb:
                    Fx.Flash(pos, new Color(1f, 0.7f, 0.25f, 1f), cell * 7f);
                    Fx.Ring(pos, c, cell * 6f, 0.6f);
                    Fx.Ring(pos, Color.white, cell * 4f, 0.45f);
                    Fx.Burst(pos, c, 30, 900f, cell * 0.3f);
                    Fx.Shake(28f, 0.4f);
                    Play(Sfx.Bomb, 0.8f);
                    break;
                case EffectType.Cross:
                    Fx.Beam(new Vector2(0, pos.y), true, W * cell, c);
                    Fx.Beam(new Vector2(pos.x, 0), false, H * cell, c);
                    Fx.Flash(pos, Color.white, cell * 3f);
                    Fx.Shake(18f, 0.3f);
                    Play(Sfx.Line, 0.85f);
                    Play(Sfx.Bomb, 1.2f, 0.7f);
                    break;
                case EffectType.Rainbow:
                {
                    Color orb = new Color(0.8f, 0.6f, 1f);
                    Fx.Flash(pos, orb, cell * 5f, 0.6f);
                    Fx.Ring(pos, orb, cell * 4f, 0.5f);
                    int i = 0;
                    foreach (ClearedPiece cl in step.Cleared)
                    {
                        if (cl.Cell.Equals(e.Cell)) continue;
                        if (e.Color >= 0 && cl.Piece.Color != e.Color) continue;
                        Fx.Bolt(pos, Pos(cl.Cell), Color.Lerp(orb, c, 0.5f), i * 0.015f);
                        i++;
                    }
                    Fx.Shake(12f, 0.35f);
                    Play(Sfx.Orb);
                    break;
                }
                case EffectType.BoosterRow:
                    Fx.Beam(new Vector2(0, pos.y), true, W * cell, new Color(0.75f, 0.5f, 1f));
                    Fx.Motes(new Vector2(0, pos.y), span * 0.5f, 16, new Color(0.85f, 0.7f, 1f));
                    Fx.Shake(8f, 0.25f);
                    Play(Sfx.Booster);
                    break;
                case EffectType.BoosterBomb:
                    Fx.Flash(pos, new Color(1f, 0.6f, 0.15f, 1f), cell * 4.5f);
                    Fx.Ring(pos, Kit.Orange, cell * 3.6f);
                    Fx.Burst(pos, Kit.Orange, 22, 700f, cell * 0.3f);
                    Fx.Shake(18f, 0.3f);
                    Play(Sfx.Bomb);
                    break;
                case EffectType.BoosterSingle:
                    Fx.Ring(pos, new Color(0.6f, 0.85f, 1f), cell * 2f);
                    Fx.Sparkles(pos, cell * 0.5f, 10, new Color(0.75f, 0.9f, 1f));
                    Play(Sfx.Booster, 1.15f);
                    break;
            }
        }
    }
}
