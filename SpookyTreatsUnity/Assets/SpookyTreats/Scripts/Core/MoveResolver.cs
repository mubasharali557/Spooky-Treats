using System.Collections.Generic;

namespace SpookyTreats.Core
{
    public enum EffectType { LineH, LineV, Bomb, BigBomb, Cross, Rainbow, BoosterRow, BoosterBomb, BoosterSingle }

    public struct ClearedPiece
    {
        public Cell Cell;
        public Piece Piece;
        public bool FromMatch;
    }

    public struct CreatedPiece
    {
        public Cell Cell;
        public Piece Piece;
    }

    public struct FallMove
    {
        public int X;
        public int FromY;   // may be >= board height for newly spawned treats
        public int ToY;
        public Piece Piece;
        public bool Spawned;
    }

    public struct EffectEvent
    {
        public EffectType Type;
        public Cell Cell;
        public int Color;
    }

    /// <summary>Floating score label: board-space centre of a match and its points.</summary>
    public struct ScorePopup
    {
        public float X;
        public float Y;
        public int Points;
        public int Color;
    }

    /// <summary>One wave of a move: clears, special creation, falling and refilling.</summary>
    public class CascadeStep
    {
        public int Chain;
        public int Score;
        public int MatchCount;
        public readonly List<ClearedPiece> Cleared = new List<ClearedPiece>();
        public readonly List<CreatedPiece> Created = new List<CreatedPiece>();
        public readonly List<EffectEvent> Effects = new List<EffectEvent>();
        public readonly List<FallMove> Falls = new List<FallMove>();
        public readonly List<ScorePopup> Popups = new List<ScorePopup>();
    }

    public class MoveResult
    {
        public bool Valid;
        public int Score;
        public bool Shuffled;
        public int[] Collected = new int[8];
        public readonly List<CascadeStep> Steps = new List<CascadeStep>();

        public int MaxChain { get { return Steps.Count; } }

        public static MoveResult Invalid() { return new MoveResult(); }
    }

    public enum BoosterKind { Potion = 0, Broom = 1, PumpkinBomb = 2, GhostHand = 3 }

    /// <summary>
    /// Applies moves to a <see cref="BoardModel"/> and records every wave so the view can replay it.
    /// </summary>
    public class MoveResolver
    {
        readonly BoardModel board;

        /// <summary>Level-wide point multiplier (deeper levels make treats worth more).</summary>
        public float PointScale = 1f;

        public MoveResolver(BoardModel board) { this.board = board; }

        int Scaled(int points)
        {
            return (int)System.Math.Round(points * PointScale / 10.0) * 10;
        }

        public MoveResult TrySwap(Cell a, Cell b)
        {
            if (!board.IsActive(a) || !board.IsActive(b) || !a.IsAdjacent(b)) return MoveResult.Invalid();
            Piece pa = board[a], pb = board[b];
            if (pa.IsEmpty || pb.IsEmpty) return MoveResult.Invalid();

            HashSet<Cell> forced = new HashSet<Cell>();
            List<EffectEvent> effects = new List<EffectEvent>();

            // Spirit orb (rainbow) combinations.
            if (pa.Special == SpecialType.Rainbow || pb.Special == SpecialType.Rainbow)
            {
                Cell orb = pa.Special == SpecialType.Rainbow ? a : b;
                Cell other = orb.Equals(a) ? b : a;
                Piece op = board[other];
                board.Swap(a, b);
                Cell orbNow = other; // the orb moved onto the other cell
                Cell otherNow = orb;
                if (op.Special == SpecialType.Rainbow)
                {
                    AllActive(forced);
                    effects.Add(Effect(EffectType.Rainbow, orbNow, -1));
                }
                else
                {
                    int color = op.Color;
                    effects.Add(Effect(EffectType.Rainbow, orbNow, color));
                    forced.Add(orbNow);
                    forced.Add(otherNow);
                    bool toggle = false;
                    for (int x = 0; x < board.Width; x++)
                        for (int y = 0; y < board.Height; y++)
                        {
                            if (!board.IsActive(x, y)) continue;
                            Piece p = board[x, y];
                            if (!p.IsMatchable || p.Color != color) continue;
                            if (op.Special == SpecialType.LineH || op.Special == SpecialType.LineV)
                            {
                                board[x, y] = new Piece(color, toggle ? SpecialType.LineH : SpecialType.LineV);
                                toggle = !toggle;
                            }
                            else if (op.Special == SpecialType.Bomb)
                            {
                                board[x, y] = new Piece(color, SpecialType.Bomb);
                            }
                            forced.Add(new Cell(x, y));
                        }
                }
                // The orb itself must not re-trigger.
                board[orbNow] = new Piece(Piece.RainbowColor, SpecialType.None);
                return RunCascade(forced, effects, null, null, false);
            }

            // Two specials swapped together make a combined blast at the destination.
            if (pa.IsSpecial && pb.IsSpecial)
            {
                bool aLine = pa.Special == SpecialType.LineH || pa.Special == SpecialType.LineV;
                bool bLine = pb.Special == SpecialType.LineH || pb.Special == SpecialType.LineV;
                board.Swap(a, b); // pa now sits on b, pb on a
                forced.Add(a);
                forced.Add(b);
                if (aLine && bLine)
                {
                    effects.Add(Effect(EffectType.Cross, b, pa.Color));
                    AddRow(forced, b.Y);
                    AddColumn(forced, b.X);
                }
                else if (aLine || bLine)
                {
                    effects.Add(Effect(EffectType.Cross, b, pa.Color));
                    for (int d = -1; d <= 1; d++)
                    {
                        AddRow(forced, b.Y + d);
                        AddColumn(forced, b.X + d);
                    }
                }
                else
                {
                    effects.Add(Effect(EffectType.BigBomb, b, pa.Color));
                    AddArea(forced, b, 2);
                }
                // Consume both so they do not fire again on their own.
                board[a] = new Piece(pb.Color, SpecialType.None);
                board[b] = new Piece(pa.Color, SpecialType.None);
                return RunCascade(forced, effects, null, null, false);
            }

            board.Swap(a, b);
            if (!board.HasMatchAt(a.X, a.Y) && !board.HasMatchAt(b.X, b.Y))
            {
                board.Swap(a, b);
                return MoveResult.Invalid();
            }
            return RunCascade(null, null, a, b, false);
        }

        public MoveResult ApplyBooster(BoosterKind kind, Cell target)
        {
            if (kind == BoosterKind.Potion || !board.IsActive(target)) return MoveResult.Invalid();
            HashSet<Cell> forced = new HashSet<Cell>();
            List<EffectEvent> effects = new List<EffectEvent>();
            switch (kind)
            {
                case BoosterKind.Broom:
                    AddRow(forced, target.Y);
                    effects.Add(Effect(EffectType.BoosterRow, target, -1));
                    break;
                case BoosterKind.PumpkinBomb:
                    AddArea(forced, target, 1);
                    effects.Add(Effect(EffectType.BoosterBomb, target, -1));
                    break;
                default:
                    forced.Add(target);
                    effects.Add(Effect(EffectType.BoosterSingle, target, -1));
                    break;
            }
            return RunCascade(forced, effects, null, null, true);
        }

        MoveResult RunCascade(HashSet<Cell> forced, List<EffectEvent> initialEffects, Cell? swapA, Cell? swapB, bool booster)
        {
            MoveResult result = new MoveResult();
            result.Valid = true;
            int chain = 0;

            while (true)
            {
                List<MatchGroup> groups = MatchFinder.Find(board);
                HashSet<Cell> clear = new HashSet<Cell>();
                HashSet<Cell> matched = new HashSet<Cell>();
                CascadeStep step = new CascadeStep();

                if (forced != null)
                    foreach (Cell c in forced)
                        if (board.IsActive(c) && !board[c].IsEmpty) clear.Add(c);
                if (initialEffects != null) step.Effects.AddRange(initialEffects);

                foreach (MatchGroup g in groups)
                {
                    foreach (Cell c in g.Cells)
                    {
                        clear.Add(c);
                        matched.Add(c);
                    }
                    SpecialType reward = g.Reward;
                    if (reward != SpecialType.None)
                    {
                        Cell at = g.Cells[g.Cells.Count / 2];
                        if (swapB.HasValue && g.Contains(swapB.Value)) at = swapB.Value;
                        else if (swapA.HasValue && g.Contains(swapA.Value)) at = swapA.Value;
                        CreatedPiece cp = new CreatedPiece();
                        cp.Cell = at;
                        cp.Piece = reward == SpecialType.Rainbow ? Piece.Rainbow : new Piece(g.Color, reward);
                        step.Created.Add(cp);
                    }
                }

                if (clear.Count == 0) break;
                chain++;
                step.Chain = chain;
                step.MatchCount = groups.Count;

                // Chain-react specials caught in the clear.
                Queue<Cell> pending = new Queue<Cell>();
                HashSet<Cell> fired = new HashSet<Cell>();
                foreach (Cell c in clear)
                    if (board[c].IsSpecial) pending.Enqueue(c);
                while (pending.Count > 0)
                {
                    Cell c = pending.Dequeue();
                    if (!fired.Add(c)) continue;
                    List<Cell> area = new List<Cell>();
                    Piece p = board[c];
                    switch (p.Special)
                    {
                        case SpecialType.LineH:
                            step.Effects.Add(Effect(EffectType.LineH, c, p.Color));
                            for (int x = 0; x < board.Width; x++) area.Add(new Cell(x, c.Y));
                            break;
                        case SpecialType.LineV:
                            step.Effects.Add(Effect(EffectType.LineV, c, p.Color));
                            for (int y = 0; y < board.Height; y++) area.Add(new Cell(c.X, y));
                            break;
                        case SpecialType.Bomb:
                            step.Effects.Add(Effect(EffectType.Bomb, c, p.Color));
                            for (int dx = -1; dx <= 1; dx++)
                                for (int dy = -1; dy <= 1; dy++) area.Add(new Cell(c.X + dx, c.Y + dy));
                            break;
                        case SpecialType.Rainbow:
                            int color = MostCommonColor();
                            step.Effects.Add(Effect(EffectType.Rainbow, c, color));
                            for (int x = 0; x < board.Width; x++)
                                for (int y = 0; y < board.Height; y++)
                                    if (board.IsActive(x, y) && board[x, y].IsMatchable && board[x, y].Color == color)
                                        area.Add(new Cell(x, y));
                            break;
                    }
                    foreach (Cell t in area)
                    {
                        if (!board.IsActive(t) || board[t].IsEmpty) continue;
                        if (clear.Add(t) && board[t].IsSpecial) pending.Enqueue(t);
                        else if (board[t].IsSpecial && !fired.Contains(t)) pending.Enqueue(t);
                    }
                }

                // Newly created specials stay on the board.
                foreach (CreatedPiece cp in step.Created) clear.Remove(cp.Cell);

                // Score.
                int score = 0;
                foreach (MatchGroup g in groups)
                {
                    int pts = Scaled(ScoreRules.ApplyChain(ScoreRules.GroupScore(g.Size), chain));
                    score += pts;
                    ScorePopup pop = new ScorePopup();
                    float sx = 0, sy = 0;
                    foreach (Cell c in g.Cells) { sx += c.X; sy += c.Y; }
                    pop.X = sx / g.Cells.Count;
                    pop.Y = sy / g.Cells.Count;
                    pop.Points = pts;
                    pop.Color = g.Color;
                    step.Popups.Add(pop);
                }
                int extraPoints = booster && chain == 1 ? ScoreRules.BoosterCellPoints : ScoreRules.BlastCellPoints;
                int extra = 0;
                foreach (Cell c in clear)
                    if (!matched.Contains(c)) extra += ScoreRules.ApplyChain(extraPoints, chain);
                extra = Scaled(extra);
                foreach (CreatedPiece cp in step.Created) score += Scaled(ScoreRules.CreateBonus(cp.Piece.Special));
                if (extra > 0)
                {
                    score += extra;
                    if (step.Popups.Count == 0 && step.Effects.Count > 0)
                    {
                        ScorePopup pop = new ScorePopup();
                        pop.X = step.Effects[0].Cell.X;
                        pop.Y = step.Effects[0].Cell.Y;
                        pop.Points = extra;
                        pop.Color = -1;
                        step.Popups.Add(pop);
                    }
                }
                step.Score = score;
                result.Score += score;

                // Apply clears.
                foreach (Cell c in clear)
                {
                    Piece p = board[c];
                    ClearedPiece cl = new ClearedPiece();
                    cl.Cell = c;
                    cl.Piece = p;
                    cl.FromMatch = matched.Contains(c);
                    step.Cleared.Add(cl);
                    if (p.IsMatchable && p.Color < result.Collected.Length) result.Collected[p.Color]++;
                    board[c] = Piece.Empty;
                }
                foreach (CreatedPiece cp in step.Created) board[cp.Cell] = cp.Piece;

                ApplyGravity(step.Falls);
                result.Steps.Add(step);

                forced = null;
                initialEffects = null;
                swapA = null;
                swapB = null;
                booster = false;
                if (chain > 60) break; // safety net, never reached in practice
            }

            // A consumed orb placeholder can never survive; clean up just in case.
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                    if (board.IsActive(x, y) && board[x, y].Color == Piece.RainbowColor && board[x, y].Special == SpecialType.None)
                        board[x, y] = board.RandomPiece();

            if (!board.HasPossibleMove())
            {
                board.Shuffle();
                result.Shuffled = true;
            }
            return result;
        }

        /// <summary>Drops treats into gaps and spawns new ones above each column.</summary>
        void ApplyGravity(List<FallMove> falls)
        {
            for (int x = 0; x < board.Width; x++)
            {
                List<int> slots = new List<int>();
                for (int y = 0; y < board.Height; y++)
                    if (board.IsActive(x, y)) slots.Add(y);
                if (slots.Count == 0) continue;

                int k = 0;
                foreach (int y in slots)
                {
                    if (board[x, y].IsEmpty) continue;
                    int to = slots[k++];
                    if (to != y)
                    {
                        FallMove f = new FallMove();
                        f.X = x;
                        f.FromY = y;
                        f.ToY = to;
                        f.Piece = board[x, y];
                        falls.Add(f);
                        board[x, to] = board[x, y];
                        board[x, y] = Piece.Empty;
                    }
                }
                for (int i = k; i < slots.Count; i++)
                {
                    FallMove f = new FallMove();
                    f.X = x;
                    f.FromY = board.Height + (i - k);
                    f.ToY = slots[i];
                    f.Piece = board.RandomPiece();
                    f.Spawned = true;
                    falls.Add(f);
                    board[x, slots[i]] = f.Piece;
                }
            }
        }

        int MostCommonColor()
        {
            int[] counts = new int[board.ColorCount];
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                {
                    Piece p = board[x, y];
                    if (board.IsActive(x, y) && p.IsMatchable && p.Color < counts.Length) counts[p.Color]++;
                }
            int best = 0;
            for (int i = 1; i < counts.Length; i++) if (counts[i] > counts[best]) best = i;
            return best;
        }

        static EffectEvent Effect(EffectType type, Cell c, int color)
        {
            EffectEvent e = new EffectEvent();
            e.Type = type;
            e.Cell = c;
            e.Color = color;
            return e;
        }

        void AllActive(HashSet<Cell> set)
        {
            for (int x = 0; x < board.Width; x++)
                for (int y = 0; y < board.Height; y++)
                    if (board.IsActive(x, y)) set.Add(new Cell(x, y));
        }

        void AddRow(HashSet<Cell> set, int y)
        {
            for (int x = 0; x < board.Width; x++) if (board.IsActive(x, y)) set.Add(new Cell(x, y));
        }

        void AddColumn(HashSet<Cell> set, int x)
        {
            for (int y = 0; y < board.Height; y++) if (board.IsActive(x, y)) set.Add(new Cell(x, y));
        }

        void AddArea(HashSet<Cell> set, Cell c, int radius)
        {
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                    if (board.IsActive(c.X + dx, c.Y + dy)) set.Add(new Cell(c.X + dx, c.Y + dy));
        }
    }
}
