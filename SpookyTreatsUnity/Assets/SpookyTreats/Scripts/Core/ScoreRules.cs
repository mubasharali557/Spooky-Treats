namespace SpookyTreats.Core
{
    /// <summary>All scoring numbers in one place.</summary>
    public static class ScoreRules
    {
        /// <summary>Points for clearing a match of the given size (before the cascade multiplier).</summary>
        public static int GroupScore(int size)
        {
            if (size <= 3) return 60;
            if (size == 4) return 120;
            if (size == 5) return 200;
            return 200 + (size - 5) * 60;
        }

        /// <summary>Each treat destroyed by a special blast (not part of a match).</summary>
        public const int BlastCellPoints = 40;

        /// <summary>Each treat destroyed by a booster.</summary>
        public const int BoosterCellPoints = 20;

        public static int CreateBonus(SpecialType type)
        {
            switch (type)
            {
                case SpecialType.LineH:
                case SpecialType.LineV: return 60;
                case SpecialType.Bomb: return 120;
                case SpecialType.Rainbow: return 200;
                default: return 0;
            }
        }

        /// <summary>Cascades multiply everything: 1st wave x1, 2nd x1.5, 3rd x2, 4th x2.5 ...</summary>
        public static int ApplyChain(int points, int chain)
        {
            if (chain <= 1) return points;
            return points * (chain + 1) / 2;
        }

        /// <summary>Bonus for each move left when the level is won.</summary>
        public const int LeftoverMoveBonus = 150;
    }
}
