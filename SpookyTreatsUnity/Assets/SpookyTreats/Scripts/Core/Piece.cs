// Core gameplay model. Deliberately free of UnityEngine so it can be unit-tested and simulated.
// Written in C# 5 syntax so it also compiles with the plain .NET Framework compiler.
using System;

namespace SpookyTreats.Core
{
    /// <summary>Special treat created by big matches.</summary>
    public enum SpecialType
    {
        None = 0,
        LineH = 1,   // clears its whole row
        LineV = 2,   // clears its whole column
        Bomb = 3,    // clears a 3x3 area
        Rainbow = 4  // "spirit orb": clears every treat of the colour it is swapped with
    }

    /// <summary>One treat on the board.</summary>
    public struct Piece
    {
        public const int EmptyColor = -1;
        public const int RainbowColor = 99;

        public int Color;
        public SpecialType Special;

        public Piece(int color, SpecialType special)
        {
            Color = color;
            Special = special;
        }

        public static Piece Empty { get { return new Piece(EmptyColor, SpecialType.None); } }
        public static Piece Rainbow { get { return new Piece(RainbowColor, SpecialType.Rainbow); } }

        public bool IsEmpty { get { return Color == EmptyColor; } }
        public bool IsMatchable { get { return Color >= 0 && Color != RainbowColor; } }
        public bool IsSpecial { get { return Special != SpecialType.None; } }

        public override string ToString()
        {
            if (IsEmpty) return ".";
            if (Special == SpecialType.Rainbow) return "*";
            string c = Color.ToString();
            switch (Special)
            {
                case SpecialType.LineH: return c + "h";
                case SpecialType.LineV: return c + "v";
                case SpecialType.Bomb: return c + "b";
                default: return c;
            }
        }
    }

    /// <summary>Board coordinate. X grows right, Y grows up (row 0 is the bottom row).</summary>
    public struct Cell : IEquatable<Cell>
    {
        public int X;
        public int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool IsAdjacent(Cell other)
        {
            return Math.Abs(X - other.X) + Math.Abs(Y - other.Y) == 1;
        }

        public bool Equals(Cell other) { return X == other.X && Y == other.Y; }
        public override bool Equals(object obj) { return obj is Cell && Equals((Cell)obj); }
        public override int GetHashCode() { return X * 397 ^ Y; }
        public override string ToString() { return "(" + X + "," + Y + ")"; }
    }
}
