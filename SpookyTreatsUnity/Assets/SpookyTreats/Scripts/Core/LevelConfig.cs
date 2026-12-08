using System.Collections.Generic;

namespace SpookyTreats.Core
{
    /// <summary>"Collect N treats of colour C" goal.</summary>
    public struct ObjectiveSpec
    {
        public int Color;
        public int Count;

        public ObjectiveSpec(int color, int count)
        {
            Color = color;
            Count = count;
        }
    }

    public enum Difficulty { Easy, Medium, Hard, Nightmare }

    public class LevelConfig
    {
        public int Number;
        public int Colors;
        public int Moves;
        public int TargetScore;
        public Difficulty Difficulty;
        /// <summary>Rows from top to bottom. '#' = playable cell, '.' = hole.</summary>
        public string[] Layout;
        /// <summary>Optional hand-made opening board: rows from top to bottom, one colour digit per cell
        /// ('.' for holes). Used for the tutorial-easy first level; refills stay random.</summary>
        public string[] StartBoard;
        public readonly List<ObjectiveSpec> Objectives = new List<ObjectiveSpec>();

        public int Width { get { return Layout[0].Length; } }
        public int Height { get { return Layout.Length; } }

        /// <summary>Board mask indexed [x, y] with y = 0 at the bottom.</summary>
        public bool[,] BuildMask()
        {
            int w = Width, h = Height;
            bool[,] mask = new bool[w, h];
            for (int row = 0; row < h; row++)
                for (int x = 0; x < w; x++)
                    mask[x, h - 1 - row] = Layout[row][x] == '#';
            return mask;
        }

        /// <summary>Creates the opening board for an attempt: the hand-made start board when there is one,
        /// otherwise a random fill with no ready-made matches and at least one move.</summary>
        public BoardModel CreateBoard(int seed)
        {
            BoardModel board = new BoardModel(BuildMask(), Colors, seed);
            if (StartBoard == null || !board.FillFromRows(StartBoard)) board.FillInitial();
            return board;
        }

        /// <summary>Treat value multiplier: +4% per level (x1.00 at level 1, x2.96 at level 50).</summary>
        public float PointScale { get { return 1f + (Number - 1) * 0.04f; } }

        /// <summary>Seed for the starting board, so a level always opens the same way on first try.</summary>
        public int BaseSeed { get { return 7919 * Number + 104729; } }

        public string DifficultyLabel
        {
            get
            {
                switch (Difficulty)
                {
                    case Difficulty.Easy: return "Easy";
                    case Difficulty.Medium: return "Medium";
                    case Difficulty.Hard: return "Hard";
                    default: return "Nightmare";
                }
            }
        }
    }
}
