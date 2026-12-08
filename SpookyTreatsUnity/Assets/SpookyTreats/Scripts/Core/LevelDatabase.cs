using System.Collections.Generic;

namespace SpookyTreats.Core
{
    /// <summary>
    /// All 50 levels. The design table (colours, moves, board shape, objectives) is hand-authored;
    /// score targets and objective counts were calibrated by simulating thousands of games with a
    /// greedy bot (see Tools/LevelSim) so each level hits its intended win rate.
    /// </summary>
    public static class LevelDatabase
    {
        public const int Count = 50;

        /// <summary>Board shapes, rows from top to bottom ('#' playable, '.' hole).</summary>
        public static readonly string[][] Layouts =
        {
            new[] { "#######", "#######", "#######", "#######", "#######", "#######", "#######" }, // 0 full
            new[] { ".#####.", "#######", "#######", "#######", "#######", "#######", ".#####." }, // 1 rounded
            new[] { "..###..", ".#####.", "#######", "#######", "#######", ".#####.", "..###.." }, // 2 diamond
            new[] { "#######", ".#####.", "..###..", "..###..", ".#####.", "#######", "#######" }, // 3 hourglass
            new[] { "#######", "#######", "###.###", "##...##", "###.###", "#######", "#######" }, // 4 crypt hole
            new[] { "###.###", "###.###", "###.###", "#######", "###.###", "###.###", "###.###" }, // 5 split
            new[] { "..###..", "..###..", "#######", "#######", "#######", "..###..", "..###.." }, // 6 cross
            new[] { "#######", "#######", "##...##", "##...##", "##...##", "#######", "#######" }, // 7 ring
            new[] { "##.#.##", "#######", ".#####.", "#######", ".#####.", "#######", "##.#.##" }, // 8 lattice
            new[] { ".#####.", "#######", "#.###.#", "#######", "#######", ".#.#.#.", "..###.." }, // 9 skull
        };

        struct Design
        {
            public int Colors, Moves, Layout;
            public int[] ObjectiveColors;

            public Design(int colors, int moves, int layout, params int[] objectiveColors)
            {
                Colors = colors;
                Moves = moves;
                Layout = layout;
                ObjectiveColors = objectiveColors;
            }
        }

        // Colour ids: 0 pumpkin, 1 candy corn, 2 ghost, 3 franken, 4 cat, 5 skull.
        static readonly Design[] Designs =
        {
            // ---- Easy 1-10. Level 1 is a tutorial: 30 moves, a very low score target and a hand-made
            // opening board full of obvious matches. Moves then shrink slowly, shaped boards arrive at
            // level 3 and the first collection goal at level 6.
            new Design(5, 30, 0), new Design(5, 28, 0), new Design(5, 26, 1), new Design(5, 25, 0),
            new Design(5, 25, 2), new Design(5, 25, 0, 0), new Design(5, 25, 1, 2), new Design(5, 25, 3),
            new Design(5, 25, 6, 1), new Design(5, 25, 0, 3, 4),
            // ---- Medium 11-25: five types, shaped boards, collection goals
            new Design(5, 25, 1), new Design(5, 24, 2, 3), new Design(5, 25, 4), new Design(5, 24, 0, 0, 2),
            new Design(5, 26, 7), new Design(5, 24, 3, 4), new Design(5, 25, 6), new Design(5, 22, 0),
            new Design(5, 25, 8, 1), new Design(5, 24, 2, 2, 3), new Design(5, 25, 9), new Design(5, 23, 1, 0),
            new Design(5, 26, 5), new Design(5, 24, 4, 4), new Design(5, 22, 7, 1, 2),
            // ---- Hard 26-40: all six types
            new Design(6, 28, 0), new Design(6, 28, 1, 0), new Design(6, 27, 2), new Design(6, 28, 6, 3),
            new Design(6, 26, 0, 1, 4), new Design(6, 28, 3), new Design(6, 27, 8, 2), new Design(6, 28, 4),
            new Design(6, 26, 7, 0, 5), new Design(6, 28, 9, 3), new Design(6, 25, 1), new Design(6, 27, 5, 4),
            new Design(6, 26, 2, 1, 2), new Design(6, 27, 6), new Design(6, 25, 0, 0, 3),
            // ---- Nightmare 41-50: tight boards, double and triple goals
            new Design(6, 26, 8, 5), new Design(6, 25, 3, 2, 4), new Design(6, 26, 7), new Design(6, 24, 9, 1),
            new Design(6, 25, 4, 0, 5), new Design(6, 24, 1, 3, 4), new Design(6, 25, 5, 2), new Design(6, 24, 8, 0, 1),
            new Design(6, 25, 6, 3, 5), new Design(6, 26, 9, 0, 2, 4),
        };

        /// <summary>Level 1 opening board (0 pumpkin, 1 candy corn, 2 ghost, 3 franken, 4 cat): no ready-made
        /// matches but 34 legal swaps (18 in the lower half, where eyes go first; 10 make four in a row),
        /// so a match is never hard to spot.</summary>
        public static readonly string[] Level1Start =
        {
            "4402103",
            "1411223",
            "1100134",
            "2320021",
            "4221021",
            "2232232",
            "1422421",
        };

        // ---- Calibrated by Tools/LevelSim (do not edit by hand; re-run the simulator instead).
        static readonly int[] TunedTargets =
        {
            1000, 3700, 3900, 4350, 4100, 5200, 5250, 4850, 4900, 7150,
            13250, 10150, 5900, 14850, 5150, 7800, 10650, 16700, 10850, 13250,
            10150, 18900, 8550, 8150, 5250, 11900, 12650, 10500, 9850, 12100,
            9550, 9600, 8400, 6600, 9250, 14650, 8500, 11000, 12100, 14450,
            11350, 11900, 8100, 9450, 8250, 15200, 10000, 12800, 12600, 12350,
        };
        static readonly int[][] TunedObjectiveCounts =
        {
            new int[] {  }, new int[] {  }, new int[] {  }, new int[] {  }, new int[] {  },
            new int[] { 20 }, new int[] { 20 }, new int[] {  }, new int[] { 20 }, new int[] { 25, 25 },
            new int[] {  }, new int[] { 30 }, new int[] {  }, new int[] { 35, 35 }, new int[] {  },
            new int[] { 25 }, new int[] {  }, new int[] {  }, new int[] { 25 }, new int[] { 30, 30 },
            new int[] {  }, new int[] { 35 }, new int[] {  }, new int[] { 20 }, new int[] { 15, 15 },
            new int[] {  }, new int[] { 20 }, new int[] {  }, new int[] { 20 }, new int[] { 20, 20 },
            new int[] {  }, new int[] { 20 }, new int[] {  }, new int[] { 10, 10 }, new int[] { 15 },
            new int[] {  }, new int[] { 15 }, new int[] { 20, 20 }, new int[] {  }, new int[] { 25, 20 },
            new int[] { 20 }, new int[] { 15, 15 }, new int[] {  }, new int[] { 15 }, new int[] { 15, 15 },
            new int[] { 20, 20 }, new int[] { 15 }, new int[] { 15, 15 }, new int[] { 15, 15 }, new int[] { 20, 15, 15 },
        };

        static List<LevelConfig> cache;

        public static List<LevelConfig> All
        {
            get
            {
                if (cache == null) cache = Build(true);
                return cache;
            }
        }

        public static LevelConfig Get(int number)
        {
            if (number < 1) number = 1;
            if (number > Count) number = Count;
            return All[number - 1];
        }

        public static Difficulty DifficultyOf(int number)
        {
            if (number <= 10) return Difficulty.Easy;
            if (number <= 25) return Difficulty.Medium;
            if (number <= 40) return Difficulty.Hard;
            return Difficulty.Nightmare;
        }

        /// <summary>Builds the level list. Without tuning, targets/objective counts are placeholders.</summary>
        public static List<LevelConfig> Build(bool applyTuning)
        {
            List<LevelConfig> list = new List<LevelConfig>();
            for (int i = 0; i < Designs.Length; i++)
            {
                Design d = Designs[i];
                LevelConfig c = new LevelConfig();
                c.Number = i + 1;
                c.Colors = d.Colors;
                c.Moves = d.Moves;
                c.Layout = Layouts[d.Layout];
                c.Difficulty = DifficultyOf(c.Number);
                if (c.Number == 1) c.StartBoard = Level1Start;
                bool tuned = applyTuning && TunedTargets != null && TunedObjectiveCounts != null;
                c.TargetScore = tuned ? TunedTargets[i] : 1000 + i * 200;
                for (int k = 0; k < d.ObjectiveColors.Length; k++)
                {
                    int count = tuned ? TunedObjectiveCounts[i][k] : 15;
                    c.Objectives.Add(new ObjectiveSpec(d.ObjectiveColors[k], count));
                }
                list.Add(c);
            }
            return list;
        }
    }
}
