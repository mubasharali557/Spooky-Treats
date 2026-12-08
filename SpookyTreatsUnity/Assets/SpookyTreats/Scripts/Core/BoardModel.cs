using System;
using System.Collections.Generic;
using System.Text;

namespace SpookyTreats.Core
{
    /// <summary>
    /// Grid of treats plus the board shape (some cells may be holes).
    /// Pure data + queries; move resolution lives in <see cref="MoveResolver"/>.
    /// </summary>
    public class BoardModel
    {
        readonly bool[,] active;
        readonly Piece[,] grid;

        public int Width { get; private set; }
        public int Height { get; private set; }
        public int ColorCount { get; private set; }
        public Random Rng { get; private set; }

        public BoardModel(bool[,] activeMask, int colorCount, int seed)
        {
            Width = activeMask.GetLength(0);
            Height = activeMask.GetLength(1);
            ColorCount = colorCount;
            active = (bool[,])activeMask.Clone();
            grid = new Piece[Width, Height];
            Rng = new Random(seed);
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    grid[x, y] = Piece.Empty;
        }

        BoardModel(BoardModel src, int seed)
        {
            Width = src.Width;
            Height = src.Height;
            ColorCount = src.ColorCount;
            active = src.active;
            grid = (Piece[,])src.grid.Clone();
            Rng = new Random(seed);
        }

        /// <summary>Copy of the board with its own random stream (for previews / AI).</summary>
        public BoardModel Clone(int seed) { return new BoardModel(this, seed); }

        public bool InBounds(int x, int y) { return x >= 0 && y >= 0 && x < Width && y < Height; }
        public bool IsActive(int x, int y) { return InBounds(x, y) && active[x, y]; }
        public bool IsActive(Cell c) { return IsActive(c.X, c.Y); }

        public Piece this[int x, int y]
        {
            get { return grid[x, y]; }
            set { grid[x, y] = value; }
        }

        public Piece this[Cell c]
        {
            get { return grid[c.X, c.Y]; }
            set { grid[c.X, c.Y] = value; }
        }

        public int ActiveCellCount
        {
            get
            {
                int n = 0;
                for (int x = 0; x < Width; x++)
                    for (int y = 0; y < Height; y++)
                        if (active[x, y]) n++;
                return n;
            }
        }

        public Piece RandomPiece()
        {
            return new Piece(Rng.Next(ColorCount), SpecialType.None);
        }

        /// <summary>Fills every active cell with no ready-made matches and at least one legal move.</summary>
        public void FillInitial()
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                for (int y = 0; y < Height; y++)
                {
                    for (int x = 0; x < Width; x++)
                    {
                        if (!active[x, y]) { grid[x, y] = Piece.Empty; continue; }
                        int color;
                        int guard = 0;
                        do
                        {
                            color = Rng.Next(ColorCount);
                            guard++;
                        } while (guard < 20 && CreatesRunWithLowerLeft(x, y, color));
                        grid[x, y] = new Piece(color, SpecialType.None);
                    }
                }
                if (!HasAnyMatch() && HasPossibleMove()) return;
            }
        }

        /// <summary>Fills the board from rows (top to bottom) of colour digits. Returns false, leaving the
        /// board to be filled another way, if the rows do not fit, already contain a match or offer no move.</summary>
        public bool FillFromRows(string[] rows)
        {
            if (rows == null || rows.Length != Height) return false;
            for (int row = 0; row < Height; row++)
            {
                if (rows[row].Length != Width) return false;
                int y = Height - 1 - row;
                for (int x = 0; x < Width; x++)
                {
                    char ch = rows[row][x];
                    if (!active[x, y]) { grid[x, y] = Piece.Empty; continue; }
                    int color = ch - '0';
                    if (color < 0 || color >= ColorCount) return false;
                    grid[x, y] = new Piece(color, SpecialType.None);
                }
            }
            return !HasAnyMatch() && HasPossibleMove();
        }

        bool CreatesRunWithLowerLeft(int x, int y, int color)
        {
            if (x >= 2 && SameColor(x - 1, y, color) && SameColor(x - 2, y, color)) return true;
            if (y >= 2 && SameColor(x, y - 1, color) && SameColor(x, y - 2, color)) return true;
            return false;
        }

        bool SameColor(int x, int y, int color)
        {
            return IsActive(x, y) && grid[x, y].IsMatchable && grid[x, y].Color == color;
        }

        /// <summary>True when the piece at (x,y) is part of a horizontal or vertical run of 3+.</summary>
        public bool HasMatchAt(int x, int y)
        {
            if (!IsActive(x, y)) return false;
            Piece p = grid[x, y];
            if (!p.IsMatchable) return false;
            int c = p.Color;

            int h = 1;
            for (int i = x - 1; SameColor(i, y, c); i--) h++;
            for (int i = x + 1; SameColor(i, y, c); i++) h++;
            if (h >= 3) return true;

            int v = 1;
            for (int j = y - 1; SameColor(x, j, c); j--) v++;
            for (int j = y + 1; SameColor(x, j, c); j++) v++;
            return v >= 3;
        }

        public bool HasAnyMatch()
        {
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (HasMatchAt(x, y)) return true;
            return false;
        }

        public void Swap(Cell a, Cell b)
        {
            Piece t = grid[a.X, a.Y];
            grid[a.X, a.Y] = grid[b.X, b.Y];
            grid[b.X, b.Y] = t;
        }

        /// <summary>Would swapping a and b be a legal (scoring) move?</summary>
        public bool IsLegalSwap(Cell a, Cell b)
        {
            if (!IsActive(a) || !IsActive(b) || !a.IsAdjacent(b)) return false;
            Piece pa = this[a], pb = this[b];
            if (pa.IsEmpty || pb.IsEmpty) return false;
            if (pa.Special == SpecialType.Rainbow || pb.Special == SpecialType.Rainbow) return true;
            if (pa.IsSpecial && pb.IsSpecial) return true;
            Swap(a, b);
            bool ok = HasMatchAt(a.X, a.Y) || HasMatchAt(b.X, b.Y);
            Swap(a, b);
            return ok;
        }

        /// <summary>All legal swaps (each pair listed once).</summary>
        public List<Cell[]> FindAllMoves()
        {
            List<Cell[]> moves = new List<Cell[]>();
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    Cell a = new Cell(x, y);
                    Cell right = new Cell(x + 1, y);
                    Cell up = new Cell(x, y + 1);
                    if (IsLegalSwap(a, right)) moves.Add(new[] { a, right });
                    if (IsLegalSwap(a, up)) moves.Add(new[] { a, up });
                }
            }
            return moves;
        }

        public bool FindHint(out Cell a, out Cell b)
        {
            for (int x = 0; x < Width; x++)
            {
                for (int y = 0; y < Height; y++)
                {
                    Cell c = new Cell(x, y);
                    Cell right = new Cell(x + 1, y);
                    Cell up = new Cell(x, y + 1);
                    if (IsLegalSwap(c, right)) { a = c; b = right; return true; }
                    if (IsLegalSwap(c, up)) { a = c; b = up; return true; }
                }
            }
            a = new Cell(-1, -1);
            b = new Cell(-1, -1);
            return false;
        }

        public bool HasPossibleMove()
        {
            Cell a, b;
            return FindHint(out a, out b);
        }

        /// <summary>Rearranges existing treats until there are no matches and at least one move.</summary>
        public void Shuffle()
        {
            List<Cell> cells = new List<Cell>();
            List<Piece> pieces = new List<Piece>();
            for (int x = 0; x < Width; x++)
                for (int y = 0; y < Height; y++)
                    if (active[x, y] && !grid[x, y].IsEmpty)
                    {
                        cells.Add(new Cell(x, y));
                        pieces.Add(grid[x, y]);
                    }

            for (int attempt = 0; attempt < 100; attempt++)
            {
                for (int i = pieces.Count - 1; i > 0; i--)
                {
                    int j = Rng.Next(i + 1);
                    Piece t = pieces[i];
                    pieces[i] = pieces[j];
                    pieces[j] = t;
                }
                for (int i = 0; i < cells.Count; i++) this[cells[i]] = pieces[i];
                if (!HasAnyMatch() && HasPossibleMove()) return;
            }
            // Extremely unlikely: rebuild the colours from scratch (specials are lost).
            FillInitial();
        }

        public string Dump()
        {
            StringBuilder sb = new StringBuilder();
            for (int y = Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < Width; x++)
                {
                    string s = active[x, y] ? grid[x, y].ToString() : "#";
                    sb.Append(s.PadRight(3));
                }
                sb.Append('\n');
            }
            return sb.ToString();
        }
    }
}
