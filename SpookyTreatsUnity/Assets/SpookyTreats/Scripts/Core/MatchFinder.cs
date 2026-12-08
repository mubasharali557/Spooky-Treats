using System.Collections.Generic;

namespace SpookyTreats.Core
{
    /// <summary>A connected set of same-coloured runs (straight line, L or T shape).</summary>
    public class MatchGroup
    {
        public readonly List<Cell> Cells = new List<Cell>();
        public int Color;
        public int LongestH;
        public int LongestV;

        public int Size { get { return Cells.Count; } }
        public bool HasH { get { return LongestH >= 3; } }
        public bool HasV { get { return LongestV >= 3; } }

        /// <summary>Special treat this match earns.</summary>
        public SpecialType Reward
        {
            get
            {
                if (LongestH >= 5 || LongestV >= 5) return SpecialType.Rainbow;
                if (HasH && HasV) return SpecialType.Bomb;
                if (LongestH == 4) return SpecialType.LineH;
                if (LongestV == 4) return SpecialType.LineV;
                return SpecialType.None;
            }
        }

        public bool Contains(Cell c) { return Cells.Contains(c); }
    }

    public static class MatchFinder
    {
        class Run
        {
            public readonly List<Cell> Cells = new List<Cell>();
            public bool Horizontal;
            public int Parent;
        }

        public static List<MatchGroup> Find(BoardModel board)
        {
            List<Run> runs = new List<Run>();

            for (int y = 0; y < board.Height; y++)
                ScanLine(board, runs, true, y);
            for (int x = 0; x < board.Width; x++)
                ScanLine(board, runs, false, x);

            for (int i = 0; i < runs.Count; i++) runs[i].Parent = i;

            // Union runs that share a cell.
            Dictionary<Cell, int> owner = new Dictionary<Cell, int>();
            for (int i = 0; i < runs.Count; i++)
            {
                foreach (Cell c in runs[i].Cells)
                {
                    int other;
                    if (owner.TryGetValue(c, out other)) Union(runs, i, other);
                    else owner[c] = i;
                }
            }

            Dictionary<int, MatchGroup> groups = new Dictionary<int, MatchGroup>();
            List<MatchGroup> ordered = new List<MatchGroup>();
            for (int i = 0; i < runs.Count; i++)
            {
                int root = FindRoot(runs, i);
                MatchGroup g;
                if (!groups.TryGetValue(root, out g))
                {
                    g = new MatchGroup();
                    g.Color = board[runs[i].Cells[0]].Color;
                    groups[root] = g;
                    ordered.Add(g);
                }
                Run r = runs[i];
                if (r.Horizontal) { if (r.Cells.Count > g.LongestH) g.LongestH = r.Cells.Count; }
                else if (r.Cells.Count > g.LongestV) g.LongestV = r.Cells.Count;
                foreach (Cell c in r.Cells)
                    if (!g.Cells.Contains(c)) g.Cells.Add(c);
            }
            return ordered;
        }

        static void ScanLine(BoardModel board, List<Run> runs, bool horizontal, int line)
        {
            int length = horizontal ? board.Width : board.Height;
            int start = 0;
            while (start < length)
            {
                Cell s = horizontal ? new Cell(start, line) : new Cell(line, start);
                if (!board.IsActive(s) || !board[s].IsMatchable) { start++; continue; }
                int color = board[s].Color;
                int end = start + 1;
                while (end < length)
                {
                    Cell e = horizontal ? new Cell(end, line) : new Cell(line, end);
                    if (!board.IsActive(e) || !board[e].IsMatchable || board[e].Color != color) break;
                    end++;
                }
                if (end - start >= 3)
                {
                    Run run = new Run();
                    run.Horizontal = horizontal;
                    for (int i = start; i < end; i++)
                        run.Cells.Add(horizontal ? new Cell(i, line) : new Cell(line, i));
                    runs.Add(run);
                }
                start = end;
            }
        }

        static int FindRoot(List<Run> runs, int i)
        {
            while (runs[i].Parent != i)
            {
                runs[i].Parent = runs[runs[i].Parent].Parent;
                i = runs[i].Parent;
            }
            return i;
        }

        static void Union(List<Run> runs, int a, int b)
        {
            int ra = FindRoot(runs, a), rb = FindRoot(runs, b);
            if (ra != rb) runs[rb].Parent = ra;
        }
    }
}
